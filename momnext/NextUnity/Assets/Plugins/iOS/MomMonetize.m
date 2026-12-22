// Ads (Google Mobile Ads + UMP consent + App Tracking Transparency) for the Unity game on iPhone, and the C entry points
// that Runtime/MonetizeIos.cs calls with [DllImport("__Internal")]. Port of Assets/Plugins/Android/MomMonetize.java and of
// the earlier iPhone app's ios-runfrommom/RunFromMom/Ads.swift: same UnitySendMessage targets and payloads as Android
// (OnAdState "1"/"0", OnReward "placement|1|" / "placement|0|why", OnInterstitial "1"/"0", OnPrivacy "1"/"0").
// The other formats are the port of Assets/Plugins/Android/MomMoreAds.java, with its messages: OnBanner "1|heightPx" shown /
// "0" hidden or none; OnAppOpen "1" shown and closed / "0" not shown; OnRiState "1"/"0" a rewarded interstitial is loaded;
// OnRewardInter "1|" earned / "0|reason"; OnNativeState "1"/"0". Pixels are Unity's Screen pixels (the C# side passes
// Screen.width so points convert exactly). The game (C#) decides when the app-open ad is due; this side only refuses while
// another full-screen ad is up or closed less than 3 s ago. Nothing of these loads before consent and MobileAds start.
// The store lives in MomStore.swift (StoreKit 2); its C functions are declared below and get this file's sender.
// Order at start, as the earlier iPhone app: Google's consent form when the law needs it, then the ATT prompt, then ads.
// Google Mobile Ads comes in with CocoaPods (pod Google-Mobile-Ads-SDK on the UnityFramework target).

#import <Foundation/Foundation.h>
#import <dlfcn.h>
#import <UIKit/UIKit.h>
#import <AppTrackingTransparency/AppTrackingTransparency.h>
#import <GoogleMobileAds/GoogleMobileAds.h>
#import <UserMessagingPlatform/UserMessagingPlatform.h>

void UnitySendMessage(const char* obj, const char* method, const char* msg);

typedef void (*MomSender)(const char* method, const char* payload);
void MomStore_Start(MomSender sender, const char* prefix, const char* consumables, const char* permanents);
void MomStore_Buy(const char* sku);
void MomStore_Restore(void);
void MomStore_Refresh(void);

static NSString* MomStr(const char* s) { return s ? [NSString stringWithUTF8String:s] : @""; }

static char* momReceiver = NULL;

static void MomSend(const char* method, const char* payload)
{
    if (momReceiver == NULL || method == NULL) return;
    UnitySendMessage(momReceiver, method, payload ? payload : "");
}

static void MomSendNS(NSString* method, NSString* payload) { MomSend(method.UTF8String, (payload ?: @"").UTF8String); }

static UIWindow* MomKeyWindow(void)
{
    UIWindow* window = nil;
    for (UIScene* scene in UIApplication.sharedApplication.connectedScenes)
    {
        if (![scene isKindOfClass:[UIWindowScene class]]) continue;
        for (UIWindow* w in ((UIWindowScene*)scene).windows) if (w.isKeyWindow) { window = w; break; }
        if (window == nil && ((UIWindowScene*)scene).windows.count > 0) window = ((UIWindowScene*)scene).windows.firstObject;
        if (window) break;
    }
    return window;
}

// Unity's own view controller (its view is the game's view): the banner and the native card go on top of it
static UIViewController* MomRootController(void) { return MomKeyWindow().rootViewController; }

static UIViewController* MomTopController(void)
{
    UIViewController* vc = MomRootController();
    while (vc.presentedViewController != nil && !vc.presentedViewController.isBeingDismissed) vc = vc.presentedViewController;
    return vc;
}

static double MomNow(void) { return [NSDate timeIntervalSinceReferenceDate]; }

// back off 5 s, 10 s, 20 s ... up to 2 minutes, so a phone with no network doesn't spin
static double MomBackoff(int failures) { int t = failures < 5 ? failures : 5; return MIN(120.0, 5.0 * (double)(1 << t)); }

static void MomAfter(double seconds, dispatch_block_t block)
{
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(seconds * NSEC_PER_SEC)), dispatch_get_main_queue(), block);
}

// Unity's Screen pixels per UIKit point of the game's view (screenWidthPx: Screen.width from C#, 0 when unknown)
static CGFloat MomPxPerPoint(UIView* view, int screenWidthPx)
{
    CGFloat w = view.bounds.size.width;
    if (screenWidthPx > 0 && w > 1) return (CGFloat)screenWidthPx / w;
    CGFloat s = view.contentScaleFactor;
    return s > 0 ? s : UIScreen.mainScreen.scale;
}

static CGFloat MomSafeWidth(UIView* view)
{
    CGFloat w = view.safeAreaLayoutGuide.layoutFrame.size.width;
    return w > 0 ? w : view.bounds.size.width;
}

static UIColor* MomRgb(int r, int g, int b) { return [UIColor colorWithRed:r / 255.0 green:g / 255.0 blue:b / 255.0 alpha:1.0]; }

static const double MomAppOpenLife = 4.0 * 3600.0;   // Google: an app-open ad expires after 4 hours

// every step of every format goes to the log as "[MomAds] <format> <step>", so a device or simulator log shows what happened
static NSString* MomKind(id ad)
{
    if ([ad isKindOfClass:[GADRewardedInterstitialAd class]]) return @"rewarded_interstitial";
    if ([ad isKindOfClass:[GADRewardedAd class]]) return @"rewarded";
    if ([ad isKindOfClass:[GADAppOpenAd class]]) return @"app_open";
    if ([ad isKindOfClass:[GADInterstitialAd class]]) return @"interstitial";
    return NSStringFromClass([ad class]);
}

static NSString* MomErr(NSError* e)
{
    if (e == nil) return @"(no error)";
    return [NSString stringWithFormat:@"code %ld %@: %@", (long)e.code, e.domain, e.localizedDescription];
}

@interface MomIosAds : NSObject <GADFullScreenContentDelegate, GADBannerViewDelegate, GADNativeAdLoaderDelegate, GADNativeAdDelegate>
@property (nonatomic, copy) NSString* rewardedUnit;
@property (nonatomic, copy) NSString* interstitialUnit;
@property (nonatomic, strong) GADRewardedAd* rewarded;
@property (nonatomic, strong) GADInterstitialAd* interstitial;
@property (nonatomic, strong) id showing;   // keeps the ad alive while it is on screen
@property (nonatomic, copy) NSString* placement;
@property (nonatomic) BOOL earned, loadingRewarded, loadingInter, adsStarted, flowStarted;
@property (nonatomic) int rewardedFailures, interFailures;
// the other formats (MomMoreAds.java); an empty unit turns that format off
@property (nonatomic, copy) NSString* bannerUnit;
@property (nonatomic, copy) NSString* appOpenUnit;
@property (nonatomic, copy) NSString* riUnit;
@property (nonatomic, copy) NSString* nativeUnit;
@property (nonatomic) BOOL moreReady;   // MobileAds started (consent allows ads)
@property (nonatomic) double lastFullScreenClose;
// banner
@property (nonatomic, strong) GADBannerView* banner;
@property (nonatomic, strong) NSLayoutConstraint* bannerBottom;
@property (nonatomic) BOOL bannerWanted, bannerLoaded;
@property (nonatomic) int bannerBottomPx, bannerScreenWidthPx;
// app open
@property (nonatomic, strong) GADAppOpenAd* appOpen;
@property (nonatomic) double appOpenLoadedAt;
@property (nonatomic) BOOL appOpenLoading;
@property (nonatomic) int appOpenFailures;
// rewarded interstitial
@property (nonatomic, strong) GADRewardedInterstitialAd* ri;
@property (nonatomic) BOOL riLoading, riEarned;
@property (nonatomic) int riFailures;
// native
@property (nonatomic, strong) GADAdLoader* nativeLoader;
@property (nonatomic, strong) GADNativeAd* nativeAd;
@property (nonatomic, strong) GADNativeAdView* nativeView;
@property (nonatomic) BOOL nativeLoading, nativeWanted, nativeHasRect;
@property (nonatomic) int nativeFailures, nativeScreenWidthPx;
@property (nonatomic) CGRect nativeRectPx;
@property (nonatomic, copy) NSString* nativeLabel;
@end

@implementation MomIosAds

+ (instancetype)shared
{
    static MomIosAds* one = nil;
    static dispatch_once_t once;
    dispatch_once(&once, ^{ one = [MomIosAds new]; });
    return one;
}

// ---- consent, tracking prompt, start ----

- (void)startFlow
{
    if (self.flowStarted) return;
    if (UIApplication.sharedApplication.applicationState != UIApplicationStateActive)
    {
        // the ATT prompt and the consent form only show while the app is active: wait for that
        __block id token = [[NSNotificationCenter defaultCenter] addObserverForName:UIApplicationDidBecomeActiveNotification object:nil
            queue:[NSOperationQueue mainQueue] usingBlock:^(NSNotification* n) {
                [[NSNotificationCenter defaultCenter] removeObserver:token];
                [self startFlow];
            }];
        return;
    }
    self.flowStarted = YES;
#ifdef MOM_TEST_ADS
    // iOS Simulator ad test only: no consent form and no tracking prompt (nobody can tap them), straight to the ads
    NSLog(@"[MomAds] TEST build (MOM_TEST_ADS): consent form and tracking prompt skipped, Google's test units");
    [self startAds];
    return;
#endif
    UMPRequestParameters* params = [UMPRequestParameters new];
    [UMPConsentInformation.sharedInstance requestConsentInfoUpdateWithParameters:params completionHandler:^(NSError* error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            if (error) NSLog(@"[MomNext] consent update: %@", error.localizedDescription);
            NSLog(@"[MomAds] consent info: status %ld canRequestAds %d error %@", (long)UMPConsentInformation.sharedInstance.consentStatus,
                  UMPConsentInformation.sharedInstance.canRequestAds, MomErr(error));
            UIViewController* vc = MomTopController();
            if (vc == nil) { [self reportPrivacy]; [self askTracking]; return; }
            [UMPConsentForm loadAndPresentIfRequiredFromViewController:vc completionHandler:^(NSError* formError) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    if (formError) NSLog(@"[MomNext] consent form: %@", formError.localizedDescription);
                    NSLog(@"[MomAds] consent form done: status %ld canRequestAds %d error %@", (long)UMPConsentInformation.sharedInstance.consentStatus,
                          UMPConsentInformation.sharedInstance.canRequestAds, MomErr(formError));
                    [self reportPrivacy];
                    [self askTracking];
                });
            }];
        });
    }];
}

- (void)reportPrivacy
{
    BOOL required = UMPConsentInformation.sharedInstance.privacyOptionsRequirementStatus == UMPPrivacyOptionsRequirementStatusRequired;
    MomSend("OnPrivacy", required ? "1" : "0");
}

- (void)askTracking
{
    [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
        NSLog(@"[MomAds] tracking prompt answered: status %lu", (unsigned long)status);
        dispatch_async(dispatch_get_main_queue(), ^{ [self startAds]; });
    }];
}

- (void)startAds
{
    if (self.adsStarted) return;
#ifndef MOM_TEST_ADS
    if (!UMPConsentInformation.sharedInstance.canRequestAds)
    {
        NSLog(@"[MomAds] ads NOT started: consent says no ads may be requested (status %ld)", (long)UMPConsentInformation.sharedInstance.consentStatus);
        MomSend("OnAdState", "0"); return;
    }
#endif
    self.adsStarted = YES;
    NSLog(@"[MomAds] starting Google Mobile Ads (rewarded %@, interstitial %@)", self.rewardedUnit, self.interstitialUnit);
    {
        Dl_info info; const char* where = dladdr((__bridge const void*)[GADMobileAds class], &info) && info.dli_fname ? info.dli_fname : "?";
        NSLog(@"[MomAds] GADMobileAds class lives in %s, SDK %@, app id %@", where, GADGetStringFromVersionNumber(GADMobileAds.sharedInstance.versionNumber),
              [NSBundle.mainBundle objectForInfoDictionaryKey:@"GADApplicationIdentifier"]);
    }
    // as Android (MomMoreAds.configure): ads in this game are rated for teens at most
    GADMobileAds.sharedInstance.requestConfiguration.maxAdContentRating = GADMaxAdContentRatingTeen;
    [[GADMobileAds sharedInstance] startWithCompletionHandler:^(GADInitializationStatus* status) {
        for (NSString* name in status.adapterStatusesByClassName)
        {
            GADAdapterStatus* a = status.adapterStatusesByClassName[name];
            NSLog(@"[MomAds] Google Mobile Ads start: %@ state %ld (1 = ready) latency %.1f s: %@", name, (long)a.state, a.latency, a.description);
        }
        dispatch_async(dispatch_get_main_queue(), ^{ [self loadRewarded]; [self loadInterstitial]; [self moreStarted]; });
    }];
}

// ---- rewarded ----

- (void)loadRewarded
{
    if (!self.adsStarted || self.loadingRewarded || self.rewarded != nil || self.rewardedUnit.length == 0) return;
    self.loadingRewarded = YES;
    [GADRewardedAd loadWithAdUnitID:self.rewardedUnit request:[GADRequest request] completionHandler:^(GADRewardedAd* ad, NSError* error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            self.loadingRewarded = NO;
            if (ad == nil)
            {
                NSLog(@"[MomAds] rewarded load FAILED: %@", MomErr(error));
                MomSend("OnAdState", "0");
                // back off 5 s, 10 s, 20 s ... up to 2 minutes, so a phone with no network doesn't spin
                int tries = self.rewardedFailures < 5 ? self.rewardedFailures : 5; self.rewardedFailures++;
                double wait = MIN(120.0, 5.0 * (double)(1 << tries));
                dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(wait * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{ [self loadRewarded]; });
                return;
            }
            self.rewardedFailures = 0;
            NSLog(@"[MomAds] rewarded loaded");
            ad.fullScreenContentDelegate = self;
            self.rewarded = ad;
            MomSend("OnAdState", "1");
        });
    }];
}

- (void)showRewarded:(NSString*)placement
{
    GADRewardedAd* ad = self.rewarded;
    UIViewController* vc = MomTopController();
    if (ad == nil || vc == nil || self.showing != nil)
    {
        NSLog(@"[MomAds] rewarded show refused (%@): loaded %d controller %d busy %d", placement, ad != nil, vc != nil, self.showing != nil);
        MomSendNS(@"OnReward", [placement stringByAppendingString:@"|0|not_ready"]);
        [self loadRewarded];
        return;
    }
    self.rewarded = nil;
    MomSend("OnAdState", "0");
    self.placement = placement; self.earned = NO; self.showing = ad;
    NSLog(@"[MomAds] rewarded show (%@)", placement);
    [ad presentFromRootViewController:vc userDidEarnRewardHandler:^{ self.earned = YES; NSLog(@"[MomAds] rewarded reward earned"); }];
    [self testCloseLater:ad after:40];
}

// ---- interstitial (only when a unit is set) ----

- (void)loadInterstitial
{
    if (!self.adsStarted || self.loadingInter || self.interstitial != nil || self.interstitialUnit.length == 0) return;
    self.loadingInter = YES;
    [GADInterstitialAd loadWithAdUnitID:self.interstitialUnit request:[GADRequest request] completionHandler:^(GADInterstitialAd* ad, NSError* error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            self.loadingInter = NO;
            if (ad == nil)
            {
                NSLog(@"[MomAds] interstitial load FAILED: %@", MomErr(error));
                int tries = self.interFailures < 5 ? self.interFailures : 5; self.interFailures++;
                double wait = MIN(120.0, 5.0 * (double)(1 << tries));
                dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(wait * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{ [self loadInterstitial]; });
                return;
            }
            self.interFailures = 0;
            NSLog(@"[MomAds] interstitial loaded");
            ad.fullScreenContentDelegate = self;
            self.interstitial = ad;
        });
    }];
}

- (void)showInterstitial
{
    GADInterstitialAd* ad = self.interstitial;
    UIViewController* vc = MomTopController();
    if (ad == nil || vc == nil || self.showing != nil)
    {
        NSLog(@"[MomAds] interstitial show refused: loaded %d controller %d busy %d", ad != nil, vc != nil, self.showing != nil);
        MomSend("OnInterstitial", "0"); [self loadInterstitial]; return;
    }
    self.interstitial = nil;
    self.showing = ad;
    NSLog(@"[MomAds] interstitial show");
    [ad presentFromRootViewController:vc];
    [self testCloseLater:ad after:12];
}

// ---- full-screen callbacks ----

- (void)finish:(id)ad shown:(BOOL)shown
{
    if (ad != self.showing) return;
    self.showing = nil;
    self.lastFullScreenClose = MomNow();
    if ([ad isKindOfClass:[GADRewardedAd class]])
    {
        NSString* p = self.placement ?: @""; self.placement = nil;
        MomSendNS(@"OnReward", [p stringByAppendingString:(shown ? (self.earned ? @"|1|" : @"|0|closed") : @"|0|show_failed")]);
        [self loadRewarded];
    }
    else if ([ad isKindOfClass:[GADRewardedInterstitialAd class]])
    {
        if (!shown) { MomSend("OnRewardInter", "0|show_failed"); [self loadRi]; return; }
        // as Android: the reward callback normally comes first; wait a moment in case it arrives just after the close
        MomAfter(0.25, ^{
            MomSend("OnRewardInter", self.riEarned ? "1|" : "0|closed");
            [self loadRi];
        });
    }
    else if ([ad isKindOfClass:[GADAppOpenAd class]])
    {
        MomSend("OnAppOpen", shown ? "1" : "0");
        [self loadAppOpen];
    }
    else
    {
        MomSend("OnInterstitial", shown ? "1" : "0");
        [self loadInterstitial];
    }
}

- (void)adWillPresentFullScreenContent:(id<GADFullScreenPresentingAd>)ad
{
    NSLog(@"[MomAds] %@ presenting full screen", MomKind(ad));
}

- (void)adDidRecordImpression:(id<GADFullScreenPresentingAd>)ad
{
    NSLog(@"[MomAds] %@ IMPRESSION recorded (on screen)", MomKind(ad));
}

- (void)adDidDismissFullScreenContent:(id<GADFullScreenPresentingAd>)ad
{
    NSLog(@"[MomAds] %@ dismissed", MomKind(ad));
    dispatch_async(dispatch_get_main_queue(), ^{ [self finish:ad shown:YES]; });
}

- (void)ad:(id<GADFullScreenPresentingAd>)ad didFailToPresentFullScreenContentWithError:(NSError*)error
{
    NSLog(@"[MomAds] %@ show FAILED: %@", MomKind(ad), MomErr(error));
    dispatch_async(dispatch_get_main_queue(), ^{ [self finish:ad shown:NO]; });
}

// iOS Simulator ad test only (MOM_TEST_ADS): nobody taps the close button in the simulator, so the full-screen test ad is
// taken down after a while, as if closed. A store build never does this.
- (void)testCloseLater:(id)ad after:(double)seconds
{
#ifdef MOM_TEST_ADS
    MomAfter(seconds, ^{
        if (self.showing != ad) return;
        NSLog(@"[MomAds] TEST auto-close %@ after %.0f s", MomKind(ad), seconds);
        [MomRootController() dismissViewControllerAnimated:NO completion:^{
            dispatch_async(dispatch_get_main_queue(), ^{ if (self.showing == ad) { NSLog(@"[MomAds] %@ closed by the test", MomKind(ad)); [self finish:ad shown:YES]; } });
        }];
    });
#endif
}

// ================================================================== the other formats (port of MomMoreAds.java)

- (void)moreStarted
{
    self.moreReady = YES;
    [self loadAppOpen]; [self loadRi]; [self loadNative];
    if (self.bannerWanted) [self applyBanner];
}

- (void)setUnitsBanner:(NSString*)banner appOpen:(NSString*)appOpen ri:(NSString*)ri native:(NSString*)native
{
    self.bannerUnit = banner ?: @""; self.appOpenUnit = appOpen ?: @""; self.riUnit = ri ?: @""; self.nativeUnit = native ?: @"";
    NSLog(@"[MomAds] units: banner %@ app_open %@ rewarded_interstitial %@ native %@", self.bannerUnit, self.appOpenUnit, self.riUnit, self.nativeUnit);
    if (self.moreReady) { [self loadAppOpen]; [self loadRi]; [self loadNative]; }
}

// ---- banner: anchored adaptive, bottom of the safe area, main menu only ----

- (void)showBanner:(BOOL)show bottomPx:(int)bottomPx screenWidthPx:(int)screenWidthPx
{
    if (show != self.bannerWanted) NSLog(@"[MomAds] banner %@ (ads started %d)", show ? @"wanted on the menu" : @"not wanted", self.moreReady);
    self.bannerWanted = show; self.bannerBottomPx = MAX(0, bottomPx); self.bannerScreenWidthPx = screenWidthPx;
    if (self.moreReady) [self applyBanner];
}

- (void)applyBanner
{
    UIViewController* root = MomRootController();
    UIView* host = root.view;
    if (root == nil || host == nil || self.bannerUnit.length == 0) { MomSend("OnBanner", "0"); return; }
    if (!self.bannerWanted)
    {
        if (self.banner != nil) self.banner.hidden = YES;
        MomSend("OnBanner", "0");
        return;
    }
    CGFloat k = MomPxPerPoint(host, self.bannerScreenWidthPx);
    CGFloat bottom = (CGFloat)self.bannerBottomPx / k;
    if (self.banner == nil)
    {
        GADAdSize size = GADCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(MomSafeWidth(host));
        GADBannerView* b = [[GADBannerView alloc] initWithAdSize:size];
        b.adUnitID = self.bannerUnit;
        b.rootViewController = root;
        b.delegate = self;
        b.translatesAutoresizingMaskIntoConstraints = NO;
        [host addSubview:b];
        // bottomPx (the game's safe-area bottom) above the screen's edge, never below the safe area
        NSLayoutConstraint* edge = [b.bottomAnchor constraintEqualToAnchor:host.bottomAnchor constant:-bottom];
        edge.priority = UILayoutPriorityDefaultHigh;
        [NSLayoutConstraint activateConstraints:@[
            [b.centerXAnchor constraintEqualToAnchor:host.safeAreaLayoutGuide.centerXAnchor],
            [b.widthAnchor constraintEqualToConstant:CGSizeFromGADAdSize(size).width],
            [b.heightAnchor constraintEqualToConstant:CGSizeFromGADAdSize(size).height],
            [b.bottomAnchor constraintLessThanOrEqualToAnchor:host.safeAreaLayoutGuide.bottomAnchor],
            edge
        ]];
        self.bannerBottom = edge;
        self.banner = b;
        NSLog(@"[MomAds] banner load (%.0fx%.0f pt)", CGSizeFromGADAdSize(size).width, CGSizeFromGADAdSize(size).height);
        [b loadRequest:[GADRequest request]];
    }
    if (self.bannerBottom != nil && fabs(self.bannerBottom.constant + bottom) > 0.5) self.bannerBottom.constant = -bottom;
    self.banner.hidden = NO;
    [host bringSubviewToFront:self.banner];
    [self reportBanner];
}

- (void)reportBanner
{
    UIView* host = self.banner.superview;
    if (self.banner == nil || host == nil || !self.bannerWanted || !self.bannerLoaded) { MomSend("OnBanner", "0"); return; }
    CGFloat h = CGSizeFromGADAdSize(self.banner.adSize).height * MomPxPerPoint(host, self.bannerScreenWidthPx);
    MomSendNS(@"OnBanner", [NSString stringWithFormat:@"1|%d", (int)lround(h)]);
}

- (void)bannerViewDidReceiveAd:(GADBannerView*)bannerView
{
    NSLog(@"[MomAds] banner loaded (hidden %d)", bannerView.hidden);
    dispatch_async(dispatch_get_main_queue(), ^{ self.bannerLoaded = YES; [self reportBanner]; });
}

- (void)bannerViewDidRecordImpression:(GADBannerView*)bannerView
{
    NSLog(@"[MomAds] banner IMPRESSION recorded (on screen)");
}

- (void)bannerView:(GADBannerView*)bannerView didFailToReceiveAdWithError:(NSError*)error
{
    dispatch_async(dispatch_get_main_queue(), ^{
        NSLog(@"[MomNext] banner load failed: %@", error.localizedDescription);
        NSLog(@"[MomAds] banner load FAILED: %@", MomErr(error));
        // the banner keeps its slot; AdMob retries at the refresh rate set for the unit
        if (!self.bannerLoaded) [self reportBanner];
    });
}

// the height in Unity pixels the banner will take (the menu leaves room before it loads); 0 when unknown
- (int)bannerHeightPx:(int)screenWidthPx
{
    UIView* host = MomRootController().view;
    if (host == nil) return 0;
    GADAdSize size = GADCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(MomSafeWidth(host));
    return (int)lround(CGSizeFromGADAdSize(size).height * MomPxPerPoint(host, screenWidthPx));
}

// ---- app open: shown when the game asks (it decides when the player came back) ----

- (BOOL)appOpenReady { return self.appOpen != nil && MomNow() - self.appOpenLoadedAt < MomAppOpenLife; }

- (void)loadAppOpen
{
    if (!self.moreReady || self.appOpenLoading || self.appOpenUnit.length == 0) return;
    if ([self appOpenReady]) return;
    self.appOpen = nil; self.appOpenLoading = YES;
    [GADAppOpenAd loadWithAdUnitID:self.appOpenUnit request:[GADRequest request] completionHandler:^(GADAppOpenAd* ad, NSError* error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            self.appOpenLoading = NO;
            if (ad == nil)
            {
                NSLog(@"[MomNext] app open load failed: %@", error.localizedDescription);
                NSLog(@"[MomAds] app_open load FAILED: %@", MomErr(error));
                double wait = MomBackoff(self.appOpenFailures); self.appOpenFailures++;
                MomAfter(wait, ^{ [self loadAppOpen]; });
                return;
            }
            self.appOpenFailures = 0;
            NSLog(@"[MomAds] app_open loaded");
            ad.fullScreenContentDelegate = self;
            self.appOpen = ad; self.appOpenLoadedAt = MomNow();
        });
    }];
}

- (void)showAppOpen
{
    UIViewController* vc = MomTopController();
    if (![self appOpenReady] || vc == nil || self.showing != nil || MomNow() - self.lastFullScreenClose < 3.0)
    {
        NSLog(@"[MomAds] app_open show refused: loaded %d controller %d busy %d", [self appOpenReady], vc != nil, self.showing != nil);
        MomSend("OnAppOpen", "0");
        [self loadAppOpen];
        return;
    }
    GADAppOpenAd* ad = self.appOpen;
    self.appOpen = nil;
    self.showing = ad;
    NSLog(@"[MomAds] app_open show");
    [ad presentFromRootViewController:vc];
    [self testCloseLater:ad after:12];
}

// ---- rewarded interstitial: only after the game's skippable "bonus" intro ----

- (void)loadRi
{
    if (!self.moreReady || self.riLoading || self.ri != nil || self.riUnit.length == 0) return;
    self.riLoading = YES;
    [GADRewardedInterstitialAd loadWithAdUnitID:self.riUnit request:[GADRequest request] completionHandler:^(GADRewardedInterstitialAd* ad, NSError* error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            self.riLoading = NO;
            if (ad == nil)
            {
                self.ri = nil;
                MomSend("OnRiState", "0");
                NSLog(@"[MomNext] rewarded interstitial load failed: %@", error.localizedDescription);
                NSLog(@"[MomAds] rewarded_interstitial load FAILED: %@", MomErr(error));
                double wait = MomBackoff(self.riFailures); self.riFailures++;
                MomAfter(wait, ^{ [self loadRi]; });
                return;
            }
            self.riFailures = 0;
            NSLog(@"[MomAds] rewarded_interstitial loaded");
            ad.fullScreenContentDelegate = self;
            self.ri = ad;
            MomSend("OnRiState", "1");
        });
    }];
}

- (void)showRewardedInter
{
    GADRewardedInterstitialAd* ad = self.ri;
    UIViewController* vc = MomTopController();
    if (ad == nil || vc == nil || self.showing != nil)
    {
        NSLog(@"[MomAds] rewarded_interstitial show refused: loaded %d controller %d busy %d", ad != nil, vc != nil, self.showing != nil);
        MomSend("OnRewardInter", "0|not_ready");
        [self loadRi];
        return;
    }
    self.ri = nil;
    MomSend("OnRiState", "0");
    self.riEarned = NO; self.showing = ad;
    NSLog(@"[MomAds] rewarded_interstitial show");
    [ad presentFromRootViewController:vc userDidEarnRewardHandler:^{ self.riEarned = YES; NSLog(@"[MomAds] rewarded_interstitial reward earned"); }];
    [self testCloseLater:ad after:40];
}

// ---- native card: labelled "Ad", in the rectangle the result screen gives (Unity pixels from the top-left) ----

- (void)loadNative
{
    UIViewController* root = MomRootController();
    if (!self.moreReady || root == nil || self.nativeLoading || self.nativeAd != nil || self.nativeUnit.length == 0) return;
    self.nativeLoading = YES;
    GADNativeAdViewAdOptions* place = [GADNativeAdViewAdOptions new];
    place.preferredAdChoicesPosition = GADAdChoicesPositionTopRightCorner;
    GADAdLoader* loader = [[GADAdLoader alloc] initWithAdUnitID:self.nativeUnit rootViewController:root
        adTypes:@[ GADAdLoaderAdTypeNative ] options:@[ place ]];
    loader.delegate = self;
    self.nativeLoader = loader;   // the loader must live until it answers
    NSLog(@"[MomAds] native load");
    [loader loadRequest:[GADRequest request]];
}

- (void)adLoader:(GADAdLoader*)adLoader didReceiveNativeAd:(GADNativeAd*)nativeAd
{
    dispatch_async(dispatch_get_main_queue(), ^{
        self.nativeLoading = NO; self.nativeFailures = 0; self.nativeLoader = nil;
        self.nativeAd = nativeAd;
        nativeAd.delegate = self;   // only for the impression line in the log
        NSLog(@"[MomAds] native loaded: \"%@\"", nativeAd.headline);
        MomSend("OnNativeState", "1");
        if (self.nativeWanted) [self placeNative];
    });
}

- (void)adLoader:(GADAdLoader*)adLoader didFailToReceiveAdWithError:(NSError*)error
{
    dispatch_async(dispatch_get_main_queue(), ^{
        self.nativeLoading = NO; self.nativeLoader = nil;
        MomSend("OnNativeState", "0");
        NSLog(@"[MomNext] native load failed: %@", error.localizedDescription);
        NSLog(@"[MomAds] native load FAILED: %@", MomErr(error));
        double wait = MomBackoff(self.nativeFailures); self.nativeFailures++;
        MomAfter(wait, ^{ [self loadNative]; });
    });
}

- (void)showNativeX:(int)x y:(int)y w:(int)w h:(int)h label:(NSString*)label screenWidthPx:(int)screenWidthPx
{
    self.nativeWanted = YES; self.nativeHasRect = YES;
    NSLog(@"[MomAds] native wanted at %d,%d %dx%d px (loaded %d)", x, y, w, h, self.nativeAd != nil);
    self.nativeRectPx = CGRectMake(x, y, w, h); self.nativeScreenWidthPx = screenWidthPx;
    self.nativeLabel = label.length > 0 ? label : @"Ad";
    if (self.nativeAd != nil) [self placeNative]; else [self loadNative];
}

- (void)removeNativeView
{
    if (self.nativeView == nil) return;
    [self.nativeView removeFromSuperview];
    self.nativeView = nil;
}

// removes the card; the next result screen gets a new ad
- (void)hideNative
{
    BOOL had = self.nativeView != nil;
    if (had) NSLog(@"[MomAds] native card hidden");
    self.nativeWanted = NO;
    [self removeNativeView];
    if (had && self.nativeAd != nil)
    {
        self.nativeAd = nil;
        MomSend("OnNativeState", "0");
        [self loadNative];
    }
}

- (void)placeNative
{
    UIView* host = MomRootController().view;
    GADNativeAd* ad = self.nativeAd;
    if (host == nil || ad == nil || !self.nativeHasRect) return;
    [self removeNativeView];
    CGFloat k = MomPxPerPoint(host, self.nativeScreenWidthPx);
    CGRect px = self.nativeRectPx;
    CGRect frame = CGRectMake(px.origin.x / k, px.origin.y / k, px.size.width / k, px.size.height / k);
    if (frame.size.width < 1 || frame.size.height < 1) return;
    CGFloat W = frame.size.width, H = frame.size.height, pad = 8;
    UIColor* orange = MomRgb(255, 176, 59);

    GADNativeAdView* v = [[GADNativeAdView alloc] initWithFrame:frame];
    v.backgroundColor = UIColor.whiteColor;
    v.layer.cornerRadius = 14; v.layer.borderWidth = 2; v.layer.borderColor = orange.CGColor;
    v.clipsToBounds = YES;

    // left: the icon (or the main image in a media view when the ad has no icon)
    CGFloat inner = MAX(0, H - 2 * pad);
    CGFloat side = MIN(MAX(32, inner), H);
    CGFloat left = pad;
    CGRect square = CGRectMake(pad, (H - side) / 2, side, side);
    if (ad.icon.image != nil)
    {
        UIImageView* icon = [[UIImageView alloc] initWithFrame:square];
        icon.image = ad.icon.image; icon.contentMode = UIViewContentModeScaleAspectFit;
        icon.layer.cornerRadius = 8; icon.clipsToBounds = YES;
        [v addSubview:icon]; v.iconView = icon;
        left = pad + side + pad;
    }
    else if (ad.mediaContent != nil)
    {
        GADMediaView* media = [[GADMediaView alloc] initWithFrame:square];
        media.contentMode = UIViewContentModeScaleAspectFit;
        media.mediaContent = ad.mediaContent;
        [v addSubview:media]; v.mediaView = media;
        left = pad + side + pad;
    }

    // right: the call to action (the ad view takes the tap, so the button itself ignores touches)
    CGFloat right = W - pad;
    if (ad.callToAction.length > 0)
    {
        UIButton* cta = [UIButton buttonWithType:UIButtonTypeCustom];
        [cta setTitle:ad.callToAction forState:UIControlStateNormal];
        [cta setTitleColor:UIColor.whiteColor forState:UIControlStateNormal];
        UIFont* ctaFont = [UIFont boldSystemFontOfSize:13];
        cta.titleLabel.font = ctaFont;
        cta.titleLabel.lineBreakMode = NSLineBreakByTruncatingTail;
        cta.backgroundColor = MomRgb(76, 175, 80);
        cta.layer.cornerRadius = 10; cta.clipsToBounds = YES;
        cta.userInteractionEnabled = NO;
        CGFloat textW = ceil([ad.callToAction sizeWithAttributes:@{ NSFontAttributeName: ctaFont }].width);
        CGFloat bw = MIN(textW + 24, W * 0.4);
        CGFloat bh = MIN(inner, 40);
        cta.frame = CGRectMake(W - pad - bw, (H - bh) / 2, bw, bh);
        [v addSubview:cta]; v.callToActionView = cta;
        right = W - pad - bw - pad;
    }

    // middle: the "Ad" badge and the headline on one line, the body under them
    CGFloat colW = MAX(0, right - left);
    UILabel* badge = [UILabel new];
    badge.text = self.nativeLabel; badge.textColor = UIColor.whiteColor; badge.font = [UIFont boldSystemFontOfSize:11];
    badge.textAlignment = NSTextAlignmentCenter; badge.backgroundColor = orange;
    badge.layer.cornerRadius = 4; badge.clipsToBounds = YES;
    CGSize bs = [badge sizeThatFits:CGSizeMake(CGFLOAT_MAX, CGFLOAT_MAX)];
    CGFloat badgeW = MIN(ceil(bs.width) + 10, colW), badgeH = ceil(bs.height) + 2;

    UILabel* head = [UILabel new];
    head.text = ad.headline; head.textColor = MomRgb(40, 30, 60); head.font = [UIFont boldSystemFontOfSize:15];
    head.numberOfLines = 1; head.lineBreakMode = NSLineBreakByTruncatingTail;
    CGFloat headH = ceil(head.font.lineHeight);
    CGFloat topH = MAX(badgeH, headH);

    UILabel* body = nil;
    CGFloat bodyH = 0;
    if (ad.body.length > 0)
    {
        body = [UILabel new];
        body.text = ad.body; body.textColor = MomRgb(90, 80, 110); body.font = [UIFont systemFontOfSize:12];
        body.numberOfLines = 2; body.lineBreakMode = NSLineBreakByTruncatingTail;
        bodyH = ceil(MIN([body sizeThatFits:CGSizeMake(colW, CGFLOAT_MAX)].height, body.font.lineHeight * 2 + 1));
        bodyH = MAX(0, MIN(bodyH, H - pad - topH - 2 - pad / 2));
    }
    CGFloat total = topH + (bodyH > 0 ? 2 + bodyH : 0);
    CGFloat y0 = MAX(pad / 2, (H - total) / 2);
    badge.frame = CGRectMake(left, y0 + (topH - badgeH) / 2, badgeW, badgeH);
    CGFloat headX = left + badgeW + 6;
    head.frame = CGRectMake(headX, y0 + (topH - headH) / 2, MAX(0, left + colW - headX), headH);
    [v addSubview:badge];
    [v addSubview:head]; v.headlineView = head;
    if (body != nil && bodyH > 0)
    {
        body.frame = CGRectMake(left, y0 + topH + 2, colW, bodyH);
        [v addSubview:body]; v.bodyView = body;
    }

    v.nativeAd = ad;   // after every asset view is registered
    [host addSubview:v];
    self.nativeView = v;
    NSLog(@"[MomAds] native card shown at %.0f,%.0f %.0fx%.0f pt", frame.origin.x, frame.origin.y, frame.size.width, frame.size.height);
}

- (void)nativeAdDidRecordImpression:(GADNativeAd*)nativeAd
{
    NSLog(@"[MomAds] native IMPRESSION recorded (on screen)");
}

- (void)privacyOptions
{
    UIViewController* vc = MomTopController();
    if (vc == nil) return;
    [UMPConsentForm presentPrivacyOptionsFormFromViewController:vc completionHandler:^(NSError* error) {
        dispatch_async(dispatch_get_main_queue(), ^{ [self reportPrivacy]; });
    }];
}

@end

// ---- C entry points for Runtime/MonetizeIos.cs ----

static BOOL momStarted = NO;

void MomIos_Init(const char* receiver, const char* rewardedUnit, const char* interstitialUnit, const char* consumableCsv, const char* permanentCsv, const char* productPrefix)
{
    NSString* r = MomStr(receiver), *ru = MomStr(rewardedUnit), *iu = MomStr(interstitialUnit);
    NSString* c = MomStr(consumableCsv), *k = MomStr(permanentCsv), *p = MomStr(productPrefix);
    dispatch_async(dispatch_get_main_queue(), ^{
        if (momStarted) { MomStore_Refresh(); return; }
        momStarted = YES;
        if (r.length > 0) { free(momReceiver); momReceiver = strdup(r.UTF8String); }
        MomIosAds* ads = [MomIosAds shared];
        ads.rewardedUnit = ru; ads.interstitialUnit = iu;
        MomStore_Start(MomSend, p.UTF8String, c.UTF8String, k.UTF8String);
        [ads startFlow];
    });
}

void MomIos_ShowRewarded(const char* placement)
{
    NSString* p = MomStr(placement);
    dispatch_async(dispatch_get_main_queue(), ^{ [[MomIosAds shared] showRewarded:p]; });
}

void MomIos_ShowInterstitial(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{ [[MomIosAds shared] showInterstitial]; });
}

void MomIos_PrivacyOptions(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{ [[MomIosAds shared] privacyOptions]; });
}

void MomIos_Buy(const char* sku) { MomStore_Buy(sku); }

void MomIos_Restore(void) { MomStore_Restore(); }

void MomIos_Resume(void) { if (momStarted) MomStore_Refresh(); }

// ---- C entry points of the other formats (Monetize.Formats.cs through MonetizeIos.cs) ----

void MomIos_SetUnits(const char* bannerUnit, const char* appOpenUnit, const char* rewardedInterUnit, const char* nativeUnit)
{
    NSString* b = MomStr(bannerUnit), *a = MomStr(appOpenUnit), *r = MomStr(rewardedInterUnit), *n = MomStr(nativeUnit);
    dispatch_async(dispatch_get_main_queue(), ^{ [[MomIosAds shared] setUnitsBanner:b appOpen:a ri:r native:n]; });
}

void MomIos_ShowBanner(int show, int bottomPx, int screenWidthPx)
{
    dispatch_async(dispatch_get_main_queue(), ^{ [[MomIosAds shared] showBanner:(show != 0) bottomPx:bottomPx screenWidthPx:screenWidthPx]; });
}

int MomIos_BannerHeightPx(int screenWidthPx)
{
    // Unity calls this on the main thread; anywhere else the game falls back to its own estimate
    if (![NSThread isMainThread]) return 0;
    return [[MomIosAds shared] bannerHeightPx:screenWidthPx];
}

void MomIos_ShowAppOpen(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{ [[MomIosAds shared] showAppOpen]; });
}

void MomIos_ShowRewardedInter(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{ [[MomIosAds shared] showRewardedInter]; });
}

void MomIos_ShowNative(int x, int y, int w, int h, const char* label, int screenWidthPx)
{
    NSString* l = MomStr(label);
    dispatch_async(dispatch_get_main_queue(), ^{ [[MomIosAds shared] showNativeX:x y:y w:w h:h label:l screenWidthPx:screenWidthPx]; });
}

void MomIos_HideNative(void)
{
    dispatch_async(dispatch_get_main_queue(), ^{ [[MomIosAds shared] hideNative]; });
}
