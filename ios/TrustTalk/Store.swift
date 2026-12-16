import Foundation
import StoreKit
import UIKit

/// StoreKit 2 auto-renewable subscription "TrustTalk Pro" (monthly / yearly). Pro = everything + no ads.
/// Non-subscribers get FREE_PRO_VIDEOS saved videos with full Pro features first.
@MainActor
final class Store {
    static let ids: [String: String] = ["monthly": "com.ahmad.trusttalk.monthly", "yearly": "com.ahmad.trusttalk.yearly"]
    /// cheaper tier in the same group: removes the ads only, no Pro features
    static let noAdsId = "com.ahmad.trusttalk.noads"
    static let freeProVideos = 2
    private(set) var products: [String: Product] = [:]
    private(set) var trialYearly = false   // yearly plan has a free-trial intro offer and this Apple ID may still use it
    private(set) var pro = false
    private(set) var noAds = false
    var adFree: Bool { pro || noAds }
    var onChange: (() -> Void)?
    private var updates: Task<Void, Never>?

    init() {
        pro = UserDefaults.standard.bool(forKey: "tt_pro")
        noAds = UserDefaults.standard.bool(forKey: "tt_noads")
        updates = Task { [weak self] in
            for await r in Transaction.updates {
                if case .verified(let t) = r { await t.finish() }
                await self?.refresh()
            }
        }
        Task { await load(); await refresh() }
    }

    deinit { updates?.cancel() }

    var freeLeft: Int {
        let d = UserDefaults.standard
        if d.object(forKey: "tt_freePro") == nil { return Self.freeProVideos }
        return d.integer(forKey: "tt_freePro")
    }

    /// every saved video while not subscribed uses one free Pro video
    func useFreeVideo() {
        if pro { return }
        let left = freeLeft
        if left > 0 { UserDefaults.standard.set(left - 1, forKey: "tt_freePro") }
        onChange?()
    }

    func load() async {
        do {
            for p in try await Product.products(for: Array(Self.ids.values) + [Self.noAdsId]) {
                if p.id == Self.noAdsId { products["noads"] = p }
                else if let plan = Self.ids.first(where: { $0.value == p.id })?.key { products[plan] = p }
            }
            if let sub = products["yearly"]?.subscription, sub.introductoryOffer?.paymentMode == .freeTrial {
                trialYearly = await sub.isEligibleForIntroOffer
            } else { trialYearly = false }
            onChange?()
        } catch { }
    }

    func refresh() async {
        var p = false, na = false
        for await r in Transaction.currentEntitlements {
            guard case .verified(let t) = r, t.revocationDate == nil else { continue }
            if Self.ids.values.contains(t.productID) { p = true }
            if t.productID == Self.noAdsId { na = true }
        }
        pro = p
        UserDefaults.standard.set(p, forKey: "tt_pro")
        noAds = na
        UserDefaults.standard.set(na, forKey: "tt_noads")
        onChange?()
    }

    func price(_ plan: String) -> String { products[plan]?.displayPrice ?? "" }

    func buy(_ sku: String) async -> String {
        let plan = sku == "noads" ? "noads" : sku.contains("year") ? "yearly" : "monthly"
        if products[plan] == nil { await load() }
        guard let p = products[plan] else { return "unavailable" }
        do {
            switch try await p.purchase() {
            case .success(let v):
                if case .verified(let t) = v { await t.finish(); await refresh(); return "ok" }
                return "unverified"
            case .userCancelled: return "cancel"
            case .pending: return "pending"
            @unknown default: return "unknown"
            }
        } catch { return "error" }
    }

    func restore() async {
        do { try await AppStore.sync() } catch { }
        await refresh()
    }

    func manage() async {
        guard let scene = UIApplication.shared.connectedScenes.first(where: { $0 is UIWindowScene }) as? UIWindowScene else { return }
        do { try await AppStore.showManageSubscriptions(in: scene) } catch { }
    }

    func stateJSON() -> String {
        let o: [String: Any] = ["app": true, "adFree": adFree, "pro": pro, "priceMonthly": price("monthly"), "priceYearly": price("yearly"),
                                "noAds": true, "priceNoAds": price("noads"), "reward": !pro, "trialYearly": trialYearly,
                                "freeLeft": pro ? 0 : freeLeft]
        guard let d = try? JSONSerialization.data(withJSONObject: o), let s = String(data: d, encoding: .utf8) else { return "{}" }
        return s
    }
}
