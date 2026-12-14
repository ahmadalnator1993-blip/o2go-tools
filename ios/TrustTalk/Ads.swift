import UIKit
import AppTrackingTransparency
import GoogleMobileAds
import UserMessagingPlatform

/// AdMob banner at the bottom of the setup screen (hidden for ad-free / Pro), with UMP consent + ATT first.
@MainActor
final class Ads: NSObject, GADBannerViewDelegate {
    // TODO: replace with the real iOS AdMob ids once the iOS app is added in AdMob (these are Google's test ids)
    static let bannerUnit = "ca-app-pub-4647899953334911/5561669936"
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
                        self?.makeBanner()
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
