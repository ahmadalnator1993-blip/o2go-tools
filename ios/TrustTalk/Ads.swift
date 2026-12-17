import UIKit
import AppTrackingTransparency
import GoogleMobileAds
import UserMessagingPlatform

/// AdMob banner at the bottom of the setup screen (hidden for ad-free / Pro), with UMP consent + ATT first.
@MainActor
final class Ads: NSObject, GADBannerViewDelegate, GADFullScreenContentDelegate {
    // TODO: replace with the real iOS AdMob ids once the iOS app is added in AdMob (these are Google's test ids)
    static let bannerUnit = "ca-app-pub-4647899953334911/5561669936"
    static let rewardedUnit = "ca-app-pub-4647899953334911/7582464083"
    private var rewarded: GADRewardedAd?
    private var ready = false, earned = false
    private var rewardDone: ((Bool) -> Void)?
    private weak var host: UIViewController?
    private var banner: GADBannerView?
    private var started = false
    private var wantShow = false
    private var loaded = false          // an ad has actually arrived; an empty banner must never cover the page
    var onVisible: ((Bool) -> Void)?
    var disabled = false { didSet { apply() } }

    init(host: UIViewController) { self.host = host }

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
                        self?.makeBanner()
                        self?.loadRewarded(nil)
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
            s.rewarded = nil; s.earned = false; s.rewardDone = done
            ad.present(fromRootViewController: vc) { s.earned = true }
        }
    }

    nonisolated func adDidDismissFullScreenContent(_ ad: GADFullScreenPresentingAd) {
        Task { @MainActor in let d = self.rewardDone; self.rewardDone = nil; d?(self.earned); self.loadRewarded(nil) }
    }
    nonisolated func ad(_ ad: GADFullScreenPresentingAd, didFailToPresentFullScreenContentWithError error: Error) {
        Task { @MainActor in let d = self.rewardDone; self.rewardDone = nil; d?(false); self.loadRewarded(nil) }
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
