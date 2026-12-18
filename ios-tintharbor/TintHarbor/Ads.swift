import UIKit
import AppTrackingTransparency
import GoogleMobileAds
import UserMessagingPlatform

/// AdMob rewarded videos, shown only when the player asks for one. Google consent form (UMP) and ATT come first.
@MainActor
final class Ads: NSObject, GADFullScreenContentDelegate {
    private weak var host: UIViewController?
    private var rewarded: GADRewardedAd?
    private var loading = false
    private var started = false
    private var ready = false
    private var pendingTag = ""
    private var earned = false
    var onResult: ((String, Bool, String) -> Void)?
    private let unit = (Bundle.main.object(forInfoDictionaryKey: "THRewardedUnit") as? String) ?? ""
    private let interUnit = (Bundle.main.object(forInfoDictionaryKey: "THInterstitialUnit") as? String) ?? ""
    private let openUnit = (Bundle.main.object(forInfoDictionaryKey: "THAppOpenUnit") as? String) ?? ""
    // full-screen ads between rounds and when the app opens; never for No-Ads Pass owners
    static let interGap: TimeInterval = 60
    static let appOpenGap: TimeInterval = 30 * 60
    private var inter: GADInterstitialAd?
    private var appOpen: GADAppOpenAd?
    private var appOpenAt = Date.distantPast, lastFull = Date.distantPast, startedAt = Date.distantPast
    private var showingFull = false, wasBackground = false, coldDone = false, rewardShowing = false
    private var noAds: Bool { UserDefaults.standard.bool(forKey: "th_noads") }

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

    private func loadFull() {
        guard ready, !noAds else { return }
        if inter == nil, !interUnit.isEmpty {
            GADInterstitialAd.load(withAdUnitID: interUnit, request: GADRequest()) { [weak self] ad, _ in
                DispatchQueue.main.async { self?.inter = ad; ad?.fullScreenContentDelegate = self }
            }
        }
        if !openUnit.isEmpty, appOpen == nil || Date().timeIntervalSince(appOpenAt) > 4 * 3600 - 300 {
            GADAppOpenAd.load(withAdUnitID: openUnit, request: GADRequest()) { [weak self] ad, _ in
                DispatchQueue.main.async {
                    guard let ad = ad else { return }
                    self?.appOpen = ad; self?.appOpenAt = Date(); ad.fullScreenContentDelegate = self
                    self?.openAd(cold: true)
                }
            }
        }
    }

    private var canFull: Bool {
        guard ready, !noAds, !showingFull, let vc = host else { return false }
        return vc.presentedViewController == nil && vc.view.window != nil
    }

    /// the game asks for this at natural breaks (it has its own pacing as well)
    func showInterstitial() {
        guard canFull, let ad = inter, let vc = host, Date().timeIntervalSince(lastFull) > Self.interGap else { loadFull(); return }
        inter = nil; showingFull = true
        ad.present(fromRootViewController: vc)
    }

    private func cameBack() {
        guard wasBackground else { return }
        wasBackground = false
        openAd(cold: false)
    }

    /// app-open ad: once at launch if it arrives within 12 s, then at most once every appOpenGap when the player comes back
    private func openAd(cold: Bool) {
        if cold { guard !coldDone else { return }; coldDone = true; guard Date().timeIntervalSince(startedAt) < 12 else { return } }
        let last = Date(timeIntervalSince1970: UserDefaults.standard.double(forKey: "th_ao"))
        guard canFull, let ad = appOpen, let vc = host,
              Date().timeIntervalSince(appOpenAt) < 4 * 3600 - 300,
              Date().timeIntervalSince(last) > Self.appOpenGap,
              Date().timeIntervalSince(lastFull) > Self.interGap else { if !cold { loadFull() }; return }
        appOpen = nil; showingFull = true
        UserDefaults.standard.set(Date().timeIntervalSince1970, forKey: "th_ao")
        ad.present(fromRootViewController: vc)
    }

    func start() {
        guard !started, let vc = host else { return }
        started = true
        UMPConsentInformation.sharedInstance.requestConsentInfoUpdate(with: UMPRequestParameters()) { [weak self] _ in
            DispatchQueue.main.async {
                UMPConsentForm.loadAndPresentIfRequired(from: vc) { _ in
                    DispatchQueue.main.async { self?.askTrackingThenStart() }
                }
            }
        }
    }

    private func askTrackingThenStart() {
        ATTrackingManager.requestTrackingAuthorization { _ in
            DispatchQueue.main.async { [weak self] in
                guard UMPConsentInformation.sharedInstance.canRequestAds else { return }
                GADMobileAds.sharedInstance().start { _ in
                    DispatchQueue.main.async { self?.ready = true; self?.startedAt = Date(); self?.load(); self?.loadFull() }
                }
            }
        }
    }

    private func load() {
        guard ready, !loading, rewarded == nil, !unit.isEmpty else { return }
        loading = true
        GADRewardedAd.load(withAdUnitID: unit, request: GADRequest()) { [weak self] ad, _ in
            DispatchQueue.main.async {
                self?.loading = false
                self?.rewarded = ad
                ad?.fullScreenContentDelegate = self
            }
        }
    }

    func showRewarded(tag: String) {
        guard let ad = rewarded, let vc = host else { onResult?(tag, false, "not_ready"); load(); return }
        rewarded = nil
        pendingTag = tag
        earned = false
        showingFull = true; rewardShowing = true
        ad.present(fromRootViewController: vc) { [weak self] in self?.earned = true }
    }

    nonisolated func adDidDismissFullScreenContent(_ ad: GADFullScreenPresentingAd) {
        Task { @MainActor in
            self.showingFull = false; self.lastFull = Date()
            if self.rewardShowing { self.rewardShowing = false; self.onResult?(self.pendingTag, self.earned, self.earned ? "" : "closed") }
            self.load(); self.loadFull()
        }
    }

    nonisolated func ad(_ ad: GADFullScreenPresentingAd, didFailToPresentFullScreenContentWithError error: Error) {
        Task { @MainActor in
            self.showingFull = false
            if self.rewardShowing { self.rewardShowing = false; self.onResult?(self.pendingTag, false, "not_ready") }
            self.load(); self.loadFull()
        }
    }

    func privacyOptions() {
        guard let vc = host else { return }
        UMPConsentForm.presentPrivacyOptionsForm(from: vc) { _ in }
    }
}
