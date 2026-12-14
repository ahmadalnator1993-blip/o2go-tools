import UIKit
import AppTrackingTransparency
import GoogleMobileAds
import UserMessagingPlatform

/// AdMob for the free version: a banner under the page and an interstitial after a video is saved.
/// Hidden / skipped for Pro and for the "No Ads" tier. UMP consent + ATT run first.
@MainActor
final class Ads: NSObject, GADBannerViewDelegate, GADFullScreenContentDelegate {
    static let bannerUnit = "ca-app-pub-4647899953334911/2541056247"
    static let interstitialUnit = "ca-app-pub-4647899953334911/5629740668"
    private weak var host: UIViewController?
    private var banner: GADBannerView?
    private var inter: GADInterstitialAd?
    private var started = false, ready = false
    private var loaded = false          // an ad has actually arrived; an empty banner never takes space
    private var lastInter = Date.distantPast
    /// height the banner needs at the bottom (0 when hidden)
    var onHeight: ((CGFloat) -> Void)?
    var disabled = false { didSet { apply() } }

    init(host: UIViewController) { self.host = host }

    func start() {
        guard !started, !disabled, let vc = host else { return }
        started = true
        UMPConsentInformation.sharedInstance.requestConsentInfoUpdate(with: UMPRequestParameters()) { [weak self] _ in
            UMPConsentForm.loadAndPresentIfRequired(from: vc) { _ in
                ATTrackingManager.requestTrackingAuthorization { _ in
                    DispatchQueue.main.async {
                        guard let s = self, UMPConsentInformation.sharedInstance.canRequestAds else { return }
                        GADMobileAds.sharedInstance().start(completionHandler: nil)
                        s.ready = true
                        s.makeBanner()
                        s.loadInter()
                    }
                }
            }
        }
    }

    private func makeBanner() {
        guard let vc = host, banner == nil, !disabled else { return }
        let b = GADBannerView(adSize: GADCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(vc.view.bounds.width))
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
    }

    private func loadInter() {
        guard ready, !disabled, inter == nil else { return }
        GADInterstitialAd.load(withAdUnitID: Self.interstitialUnit, request: GADRequest()) { [weak self] ad, _ in
            DispatchQueue.main.async { self?.inter = ad; ad?.fullScreenContentDelegate = self }
        }
    }

    /// after a saved video; at most one every 90 seconds, never for ad-free users
    func showInterstitial() {
        guard !disabled, let vc = host, let ad = inter, vc.presentedViewController == nil,
              Date().timeIntervalSince(lastInter) > 90 else { loadInter(); return }
        lastInter = Date()
        inter = nil
        ad.present(fromRootViewController: vc)
    }

    private func apply() {
        let vis = !disabled && loaded
        banner?.isHidden = !vis
        banner?.isUserInteractionEnabled = vis
        onHeight?(vis ? (banner?.adSize.size.height ?? 0) : 0)
        if disabled { inter = nil }
    }

    nonisolated func bannerViewDidReceiveAd(_ bannerView: GADBannerView) {
        Task { @MainActor in self.loaded = true; self.apply() }
    }
    nonisolated func bannerView(_ bannerView: GADBannerView, didFailToReceiveAdWithError error: Error) {
        Task { @MainActor in self.loaded = false; self.apply() }
    }
    nonisolated func adDidDismissFullScreenContent(_ ad: GADFullScreenPresentingAd) {
        Task { @MainActor in self.loadInter() }
    }
    nonisolated func ad(_ ad: GADFullScreenPresentingAd, didFailToPresentFullScreenContentWithError error: Error) {
        Task { @MainActor in self.loadInter() }
    }
}
