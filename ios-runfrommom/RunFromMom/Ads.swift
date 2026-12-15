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
    private let unit = (Bundle.main.object(forInfoDictionaryKey: "RFMRewardedUnit") as? String) ?? ""

    init(host: UIViewController) { self.host = host }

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
                    DispatchQueue.main.async { self?.ready = true; self?.load() }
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
        ad.present(fromRootViewController: vc) { [weak self] in self?.earned = true }
    }

    nonisolated func adDidDismissFullScreenContent(_ ad: GADFullScreenPresentingAd) {
        Task { @MainActor in
            self.onResult?(self.pendingTag, self.earned, self.earned ? "" : "closed")
            self.load()
        }
    }

    nonisolated func ad(_ ad: GADFullScreenPresentingAd, didFailToPresentFullScreenContentWithError error: Error) {
        Task { @MainActor in
            self.onResult?(self.pendingTag, false, "not_ready")
            self.load()
        }
    }

    func privacyOptions() {
        guard let vc = host else { return }
        UMPConsentForm.presentPrivacyOptionsForm(from: vc) { _ in }
    }
}
