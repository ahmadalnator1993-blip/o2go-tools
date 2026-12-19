import UIKit
import AppTrackingTransparency
import GoogleMobileAds
import UserMessagingPlatform
import StoreKit

/// AdMob banner at the bottom of the setup screen (hidden for ad-free / Pro), with UMP consent + ATT first.
@MainActor
final class Ads: NSObject, GADBannerViewDelegate, GADFullScreenContentDelegate {
    // TODO: replace with the real iOS AdMob ids once the iOS app is added in AdMob (these are Google's test ids)
    static let bannerUnit = "ca-app-pub-4647899953334911/5561669936"
    static let rewardedUnit = "ca-app-pub-4647899953334911/7582464083"
    static let interstitialUnit = "ca-app-pub-4647899953334911/6726857034"
    static let appOpenUnit = "ca-app-pub-4647899953334911/5511491054"
    // "strong" launch settings (Ahmad, 18 Dec): lower these numbers = more ads. Calmer values were 180 s and 4 h.
    static let interGap: TimeInterval = 60           // never two full-screen ads within 1 minute
    static let appOpenGap: TimeInterval = 30 * 60    // app-open ad at most once every 30 minutes
    private var startedAt = Date.distantPast
    private var coldDone = false
    private var rewarded: GADRewardedAd?
    private var inter: GADInterstitialAd?
    private var appOpen: GADAppOpenAd?
    private var appOpenAt = Date.distantPast         // when the app-open ad was loaded (they expire after 4h)
    private var lastFull = Date.distantPast          // last time any full-screen ad closed
    private var showingFull = false
    private var wasBackground = false
    /// true while the camera is recording: nothing full-screen may appear then
    var busy: (() -> Bool)?
    /// true while the camera screen is open: no app-open ad on top of it
    var inCamera: (() -> Bool)?
    private var ready = false, earned = false
    private var rewardDone: ((Bool) -> Void)?
    private weak var host: UIViewController?
    private var banner: GADBannerView?
    private var started = false
    private var wantShow = false
    private var loaded = false          // an ad has actually arrived; an empty banner must never cover the page
    var onVisible: ((Bool) -> Void)?
    var disabled = false { didSet { apply(); if disabled { inter = nil; appOpen = nil } else { loadFull() } } }

    init(host: UIViewController) {
        self.host = host
        super.init()
        let nc = NotificationCenter.default
        nc.addObserver(forName: UIApplication.didEnterBackgroundNotification, object: nil, queue: .main) { [weak self] _ in
            Task { @MainActor in self?.wasBackground = true }
        }
        nc.addObserver(forName: UIApplication.didBecomeActiveNotification, object: nil, queue: .main) { [weak self] _ in
            Task { @MainActor in self?.cameBack() }
        }
    }

    func start() {
        guard !started, let vc = host else { return }
        started = true
        let params = UMPRequestParameters()
        UMPConsentInformation.sharedInstance.requestConsentInfoUpdate(with: params) { [weak self] _ in
            UMPConsentForm.loadAndPresentIfRequired(from: vc) { _ in
                ATTrackingManager.requestTrackingAuthorization { _ in
                    DispatchQueue.main.async {
                        guard UMPConsentInformation.sharedInstance.canRequestAds else { return }
                        GADMobileAds.sharedInstance().start(completionHandler: nil)
                        self?.ready = true
                        self?.startedAt = Date()
                        self?.makeBanner()
                        self?.loadRewarded(nil)
                        self?.loadFull()
                    }
                }
            }
        }
    }

    private func makeBanner() {
        guard let vc = host, banner == nil else { return }
        let w = vc.view.bounds.width
        let b = GADBannerView(adSize: GADCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(w))
        b.adUnitID = Self.bannerUnit
        b.rootViewController = vc
        b.delegate = self
        b.translatesAutoresizingMaskIntoConstraints = false
        b.isHidden = true
        vc.view.addSubview(b)
        NSLayoutConstraint.activate([
            b.centerXAnchor.constraint(equalTo: vc.view.centerXAnchor),
            b.bottomAnchor.constraint(equalTo: vc.view.safeAreaLayoutGuide.bottomAnchor)
        ])
        banner = b
        b.load(GADRequest())
        apply()
    }

    private func loadRewarded(_ then: ((Bool) -> Void)?) {
        guard ready else { then?(false); return }
        if rewarded != nil { then?(true); return }
        GADRewardedAd.load(withAdUnitID: Self.rewardedUnit, request: GADRequest()) { [weak self] ad, _ in
            DispatchQueue.main.async { self?.rewarded = ad; ad?.fullScreenContentDelegate = self; then?(ad != nil) }
        }
    }

    /// rewarded ad that opens one Pro feature for the current video; done(true) only when the reward was earned
    func showRewarded(_ done: @escaping (Bool) -> Void) {
        if !started { start() }
        loadRewarded { [weak self] ok in
            guard let s = self, ok, let ad = s.rewarded, let vc = s.host, vc.presentedViewController == nil else { done(false); return }
            s.rewarded = nil; s.earned = false; s.rewardDone = done; s.showingFull = true
            ad.present(fromRootViewController: vc) { s.earned = true }
        }
    }

    /// interstitial + app-open ads: only for users who still see ads (not Pro, not No Ads)
    private func loadFull() {
        guard ready, !disabled else { return }
        if inter == nil {
            GADInterstitialAd.load(withAdUnitID: Self.interstitialUnit, request: GADRequest()) { [weak self] ad, _ in
                DispatchQueue.main.async { self?.inter = ad; ad?.fullScreenContentDelegate = self }
            }
        }
        if appOpen == nil || Date().timeIntervalSince(appOpenAt) > 4 * 3600 - 300 {
            GADAppOpenAd.load(withAdUnitID: Self.appOpenUnit, request: GADRequest()) { [weak self] ad, _ in
                DispatchQueue.main.async {
                    guard let ad = ad else { return }
                    self?.appOpen = ad; self?.appOpenAt = Date(); ad.fullScreenContentDelegate = self
                    self?.coldOpen()
                }
            }
        }
    }

    private var canFull: Bool {
        guard ready, !disabled, !showingFull, busy?() != true, let vc = host else { return false }
        return vc.presentedViewController == nil && vc.view.window != nil
    }

    /// Apple's own rating sheet, asked on the 2nd and the 8th saved video (Apple itself limits it to 3 times a year).
    /// Returns true when it was asked, so no ad is shown on top of it.
    private func askRating() -> Bool {
        let d = UserDefaults.standard
        let n = d.integer(forKey: "tt_saves") + 1
        d.set(n, forKey: "tt_saves")
        guard n == 2 || n == 8, !showingFull, let vc = host, vc.presentedViewController == nil,
              let scene = vc.view.window?.windowScene else { return false }
        SKStoreReviewController.requestReview(in: scene)
        lastFull = Date()   // keeps the next full-screen ad away from the rating sheet
        return true
    }

    /// called after a video was saved: a natural break. Skipped when a share sheet is up or an ad was seen recently.
    func afterSave() {
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.5) { [weak self] in
            if self?.askRating() == true { return }
            guard let s = self, s.canFull, let ad = s.inter, let vc = s.host,
                  Date().timeIntervalSince(s.lastFull) > Self.interGap else { self?.loadFull(); return }
            s.inter = nil; s.showingFull = true
            ad.present(fromRootViewController: vc)
        }
    }

    /// a natural break that is not a save (leaving the review for a new take): full-screen ad if none was seen in the last minute
    func adBreak() {
        guard canFull, let ad = inter, let vc = host, Date().timeIntervalSince(lastFull) > Self.interGap else { loadFull(); return }
        inter = nil; showingFull = true
        ad.present(fromRootViewController: vc)
    }

    /// first launch of this session: show the app-open ad once if it arrives within 20 s and the user is still on the setup screen
    private func coldOpen() {
        guard !coldDone else { return }
        coldDone = true
        let last = Date(timeIntervalSince1970: UserDefaults.standard.double(forKey: "tt_ao"))
        guard Date().timeIntervalSince(startedAt) < 20, canFull, inCamera?() != true, let ad = appOpen, let vc = host,
              Date().timeIntervalSince(last) > Self.appOpenGap else { return }
        appOpen = nil; showingFull = true
        UserDefaults.standard.set(Date().timeIntervalSince1970, forKey: "tt_ao")
        ad.present(fromRootViewController: vc)
    }

    /// app came back from the background: app-open ad, at most once every appOpenGap
    private func cameBack() {
        guard wasBackground else { return }
        wasBackground = false
        let last = Date(timeIntervalSince1970: UserDefaults.standard.double(forKey: "tt_ao"))
        guard canFull, inCamera?() != true, let ad = appOpen, let vc = host,
              Date().timeIntervalSince(appOpenAt) < 4 * 3600 - 300,
              Date().timeIntervalSince(last) > Self.appOpenGap,
              Date().timeIntervalSince(lastFull) > Self.interGap else { loadFull(); return }
        appOpen = nil; showingFull = true
        UserDefaults.standard.set(Date().timeIntervalSince1970, forKey: "tt_ao")
        ad.present(fromRootViewController: vc)
    }

    private func fullClosed(_ ok: Bool) {
        showingFull = false; lastFull = Date()
        let d = rewardDone; rewardDone = nil; d?(ok && earned)
        loadRewarded(nil); loadFull()
    }
    nonisolated func adDidDismissFullScreenContent(_ ad: GADFullScreenPresentingAd) {
        Task { @MainActor in self.fullClosed(true) }
    }
    nonisolated func ad(_ ad: GADFullScreenPresentingAd, didFailToPresentFullScreenContentWithError error: Error) {
        Task { @MainActor in self.fullClosed(false) }
    }

    /// Privacy settings entry point: Google's consent form where it applies, otherwise the app's page in iOS Settings (tracking permission).
    func privacyOptions() {
        guard let vc = host else { return }
        if UMPConsentInformation.sharedInstance.privacyOptionsRequirementStatus == .required {
            UMPConsentForm.presentPrivacyOptionsForm(from: vc) { _ in }
        } else if let u = URL(string: UIApplication.openSettingsURLString) {
            UIApplication.shared.open(u)
        }
    }

    func show(_ on: Bool) { wantShow = on; apply() }

    private func apply() {
        let vis = !disabled && wantShow && loaded
        banner?.isHidden = !vis
        banner?.isUserInteractionEnabled = vis
        onVisible?(vis)
    }

    nonisolated func bannerViewDidReceiveAd(_ bannerView: GADBannerView) {
        Task { @MainActor in self.loaded = true; self.apply() }
    }
    nonisolated func bannerView(_ bannerView: GADBannerView, didFailToReceiveAdWithError error: Error) {
        Task { @MainActor in self.loaded = false; self.apply() }
    }
}
