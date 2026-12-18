import UIKit
import AppTrackingTransparency
import GoogleMobileAds
import UserMessagingPlatform

/// AdMob: rewarded (unlock an episode / get coins), interstitial (every few free episodes, the page decides),
/// app-open (coming back after a break). No banners over the video. VIP never sees interstitial or app-open.
/// UMP consent, then the ATT prompt, run first. Unit ids are Google's TEST ids until the real AdMob app exists.
@MainActor
final class Ads: NSObject, GADFullScreenContentDelegate {
    static let rewardedUnit = "ca-app-pub-3940256099942544/1712485313"
    static let interstitialUnit = "ca-app-pub-3940256099942544/4411468910"
    static let appOpenUnit = "ca-app-pub-3940256099942544/5575463023"

    private weak var host: UIViewController?
    private var started = false, ready = false
    private var rewarded: GADRewardedAd?, loadingRewarded = false
    private var inter: GADInterstitialAd?
    private var appOpen: GADAppOpenAd?, appOpenAt = Date.distantPast, loadingAppOpen = false
    private var rewardDone: ((Bool) -> Void)?, earned = false
    private var waiting: ((Bool) -> Void)?
    private var lastFull = Date.distantPast, lastAppOpen = Date.distantPast
    private(set) var showing = false
    var vip = false
    var onReady: (() -> Void)?

    init(host: UIViewController) { self.host = host }

    var canShowPrivacyOptions: Bool { ConsentInformation.shared.privacyOptionsRequirementStatus == .required }

    func start() {
        guard !started, let vc = host else { return }
        started = true
        ConsentInformation.shared.requestConsentInfoUpdate(with: RequestParameters()) { [weak self] _ in
            ConsentForm.loadAndPresentIfRequired(from: vc) { _ in
                ATTrackingManager.requestTrackingAuthorization { _ in
                    DispatchQueue.main.async {
                        guard let s = self, ConsentInformation.shared.canRequestAds else { return }
                        GADMobileAds.sharedInstance().start(completionHandler: nil)
                        s.ready = true
                        s.loadRewarded(); s.loadInter(); s.loadAppOpen()
                        s.onReady?()
                    }
                }
            }
        }
    }

    func privacyOptions() {
        guard let vc = host else { return }
        ConsentForm.presentPrivacyOptionsForm(from: vc) { _ in }
    }

    /* rewarded */
    private func loadRewarded() {
        guard ready, rewarded == nil, !loadingRewarded else { return }
        loadingRewarded = true
        GADRewardedAd.load(withAdUnitID: Self.rewardedUnit, request: GADRequest()) { [weak self] ad, _ in
            DispatchQueue.main.async {
                guard let s = self else { return }
                s.loadingRewarded = false; s.rewarded = ad; ad?.fullScreenContentDelegate = s
                if let w = s.waiting { s.waiting = nil; if ad != nil { s.showRewarded(w) } else { w(false) } }
            }
        }
    }

    func showRewarded(_ done: @escaping (Bool) -> Void) {
        if !started { start() }
        guard let vc = host, vc.presentedViewController == nil else { done(false); return }
        guard let ad = rewarded else {
            // wait a few seconds for one instead of failing straight away
            waiting?(false); waiting = done
            loadRewarded()
            DispatchQueue.main.asyncAfter(deadline: .now() + 8) { [weak self] in
                if let w = self?.waiting { self?.waiting = nil; w(false) }
            }
            return
        }
        rewarded = nil; earned = false; rewardDone = done; showing = true
        ad.present(fromRootViewController: vc) { [weak self] in self?.earned = true }
    }

    /* interstitial */
    private func loadInter() {
        guard ready, inter == nil else { return }
        GADInterstitialAd.load(withAdUnitID: Self.interstitialUnit, request: GADRequest()) { [weak self] ad, _ in
            DispatchQueue.main.async { self?.inter = ad; ad?.fullScreenContentDelegate = self }
        }
    }

    func showInterstitial() {
        guard !vip, !showing, let vc = host, vc.presentedViewController == nil, let ad = inter,
              Date().timeIntervalSince(lastFull) > 60 else { loadInter(); return }
        inter = nil; showing = true
        ad.present(fromRootViewController: vc)
    }

    /* app-open */
    private func loadAppOpen() {
        guard ready, !vip, !loadingAppOpen else { return }
        if appOpen != nil && Date().timeIntervalSince(appOpenAt) < 4 * 3600 { return }
        loadingAppOpen = true
        GADAppOpenAd.load(withAdUnitID: Self.appOpenUnit, request: GADRequest()) { [weak self] ad, _ in
            DispatchQueue.main.async {
                guard let s = self else { return }
                s.loadingAppOpen = false; s.appOpen = ad; s.appOpenAt = Date(); ad?.fullScreenContentDelegate = s
            }
        }
    }

    /// Coming back to the app after a real break; at most every 30 minutes.
    func maybeAppOpen() {
        guard ready, !vip, !showing, let vc = host, vc.presentedViewController == nil else { return }
        guard let ad = appOpen, Date().timeIntervalSince(appOpenAt) < 4 * 3600 else { appOpen = nil; loadAppOpen(); return }
        guard Date().timeIntervalSince(lastFull) > 60, Date().timeIntervalSince(lastAppOpen) > 30 * 60 else { return }
        appOpen = nil; lastAppOpen = Date(); showing = true
        ad.present(fromRootViewController: vc)
    }

    /* delegate */
    nonisolated func adDidDismissFullScreenContent(_ ad: GADFullScreenPresentingAd) {
        Task { @MainActor in
            self.showing = false; self.lastFull = Date()
            if let d = self.rewardDone { self.rewardDone = nil; d(self.earned) }
            self.loadRewarded(); self.loadInter(); self.loadAppOpen()
        }
    }
    nonisolated func ad(_ ad: GADFullScreenPresentingAd, didFailToPresentFullScreenContentWithError error: Error) {
        Task { @MainActor in
            self.showing = false
            if let d = self.rewardDone { self.rewardDone = nil; d(false) }
            self.loadRewarded(); self.loadInter(); self.loadAppOpen()
        }
    }
}
