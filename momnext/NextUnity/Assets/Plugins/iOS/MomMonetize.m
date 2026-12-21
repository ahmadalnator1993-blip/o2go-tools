// Ads (Google Mobile Ads + UMP consent + App Tracking Transparency) for the Unity game on iPhone, and the C entry points
// that Runtime/MonetizeIos.cs calls with [DllImport("__Internal")]. Port of Assets/Plugins/Android/MomMonetize.java and of
// the earlier iPhone app's ios-runfrommom/RunFromMom/Ads.swift: same UnitySendMessage targets and payloads as Android
// (OnAdState "1"/"0", OnReward "placement|1|" / "placement|0|why", OnInterstitial "1"/"0", OnPrivacy "1"/"0").
// The store lives in MomStore.swift (StoreKit 2); its C functions are declared below and get this file's sender.
// Order at start, as the earlier iPhone app: Google's consent form when the law needs it, then the ATT prompt, then ads.
// Google Mobile Ads comes in with CocoaPods (pod Google-Mobile-Ads-SDK on the UnityFramework target).

#import <Foundation/Foundation.h>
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

static UIViewController* MomTopController(void)
{
    UIWindow* window = nil;
    for (UIScene* scene in UIApplication.sharedApplication.connectedScenes)
    {
        if (![scene isKindOfClass:[UIWindowScene class]]) continue;
        for (UIWindow* w in ((UIWindowScene*)scene).windows) if (w.isKeyWindow) { window = w; break; }
        if (window == nil && ((UIWindowScene*)scene).windows.count > 0) window = ((UIWindowScene*)scene).windows.firstObject;
        if (window) break;
    }
    UIViewController* vc = window.rootViewController;
    while (vc.presentedViewController != nil && !vc.presentedViewController.isBeingDismissed) vc = vc.presentedViewController;
    return vc;
}

@interface MomIosAds : NSObject <GADFullScreenContentDelegate>
@property (nonatomic, copy) NSString* rewardedUnit;
@property (nonatomic, copy) NSString* interstitialUnit;
@property (nonatomic, strong) GADRewardedAd* rewarded;
@property (nonatomic, strong) GADInterstitialAd* interstitial;
@property (nonatomic, strong) id showing;   // keeps the ad alive while it is on screen
@property (nonatomic, copy) NSString* placement;
@property (nonatomic) BOOL earned, loadingRewarded, loadingInter, adsStarted, flowStarted;
@property (nonatomic) int rewardedFailures, interFailures;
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
    UMPRequestParameters* params = [UMPRequestParameters new];
    [UMPConsentInformation.sharedInstance requestConsentInfoUpdateWithParameters:params completionHandler:^(NSError* error) {
        dispatch_async(dispatch_get_main_queue(), ^{
            if (error) NSLog(@"[MomNext] consent update: %@", error.localizedDescription);
            UIViewController* vc = MomTopController();
            if (vc == nil) { [self reportPrivacy]; [self askTracking]; return; }
            [UMPConsentForm loadAndPresentIfRequiredFromViewController:vc completionHandler:^(NSError* formError) {
                dispatch_async(dispatch_get_main_queue(), ^{
                    if (formError) NSLog(@"[MomNext] consent form: %@", formError.localizedDescription);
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
        dispatch_async(dispatch_get_main_queue(), ^{ [self startAds]; });
    }];
}

- (void)startAds
{
    if (self.adsStarted) return;
    if (!UMPConsentInformation.sharedInstance.canRequestAds) { MomSend("OnAdState", "0"); return; }
    self.adsStarted = YES;
    [[GADMobileAds sharedInstance] startWithCompletionHandler:^(GADInitializationStatus* status) {
        dispatch_async(dispatch_get_main_queue(), ^{ [self loadRewarded]; [self loadInterstitial]; });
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
                MomSend("OnAdState", "0");
                // back off 5 s, 10 s, 20 s ... up to 2 minutes, so a phone with no network doesn't spin
                int tries = self.rewardedFailures < 5 ? self.rewardedFailures : 5; self.rewardedFailures++;
                double wait = MIN(120.0, 5.0 * (double)(1 << tries));
                dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(wait * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{ [self loadRewarded]; });
                return;
            }
            self.rewardedFailures = 0;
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
        MomSendNS(@"OnReward", [placement stringByAppendingString:@"|0|not_ready"]);
        [self loadRewarded];
        return;
    }
    self.rewarded = nil;
    MomSend("OnAdState", "0");
    self.placement = placement; self.earned = NO; self.showing = ad;
    [ad presentFromRootViewController:vc userDidEarnRewardHandler:^{ self.earned = YES; }];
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
                int tries = self.interFailures < 5 ? self.interFailures : 5; self.interFailures++;
                double wait = MIN(120.0, 5.0 * (double)(1 << tries));
                dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(wait * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{ [self loadInterstitial]; });
                return;
            }
            self.interFailures = 0;
            ad.fullScreenContentDelegate = self;
            self.interstitial = ad;
        });
    }];
}

- (void)showInterstitial
{
    GADInterstitialAd* ad = self.interstitial;
    UIViewController* vc = MomTopController();
    if (ad == nil || vc == nil || self.showing != nil) { MomSend("OnInterstitial", "0"); [self loadInterstitial]; return; }
    self.interstitial = nil;
    self.showing = ad;
    [ad presentFromRootViewController:vc];
}

// ---- full-screen callbacks ----

- (void)finish:(id)ad shown:(BOOL)shown
{
    if (ad != self.showing) return;
    self.showing = nil;
    if ([ad isKindOfClass:[GADRewardedAd class]])
    {
        NSString* p = self.placement ?: @""; self.placement = nil;
        MomSendNS(@"OnReward", [p stringByAppendingString:(shown ? (self.earned ? @"|1|" : @"|0|closed") : @"|0|show_failed")]);
        [self loadRewarded];
    }
    else
    {
        MomSend("OnInterstitial", shown ? "1" : "0");
        [self loadInterstitial];
    }
}

- (void)adDidDismissFullScreenContent:(id<GADFullScreenPresentingAd>)ad
{
    dispatch_async(dispatch_get_main_queue(), ^{ [self finish:ad shown:YES]; });
}

- (void)ad:(id<GADFullScreenPresentingAd>)ad didFailToPresentFullScreenContentWithError:(NSError*)error
{
    dispatch_async(dispatch_get_main_queue(), ^{ [self finish:ad shown:NO]; });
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
