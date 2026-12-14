import Foundation
import StoreKit
import CryptoKit
import UIKit

/// StoreKit 2 auto-renewable subscriptions ("Captions Pro" group). Mirrors the Android billing contract:
/// Android.buy('captions_monthly' | 'captions_yearly'), restore(), manage(), isPro(), window.onStore({...}).
/// Prices come from the App Store; the page keeps its own text as fallback (monthly $9.99, yearly $59.99).
@MainActor
final class Store {
    static let ids: [String: String] = [
        "monthly": "com.ahmad.ttcaptions.monthly",
        "yearly": "com.ahmad.ttcaptions.yearly",
    ]
    /// cheaper tier in the same group: removes the ads only, no Pro features
    static let noAdsId = "com.ahmad.ttcaptions.noads"
    private(set) var noAds = UserDefaults.standard.bool(forKey: "tt_noads")
    var adFree: Bool { pro || noAds }
    private(set) var products: [String: Product] = [:]
    private(set) var trial: [String: Bool] = [:]
    private(set) var pro = UserDefaults.standard.bool(forKey: "tt_pro") || UserDefaults.standard.bool(forKey: "tt_rc")
    var onChange: (() -> Void)?
    private var updates: Task<Void, Never>?

    init() {
        updates = Task { [weak self] in
            for await r in Transaction.updates {
                if case .verified(let t) = r { await t.finish() }
                await self?.refresh()
            }
        }
        Task { await self.load(); await self.refresh() }
    }

    deinit { updates?.cancel() }

    static func plan(for sku: String) -> String { sku.hasSuffix("noads") ? "noads" : sku.hasSuffix("yearly") ? "yearly" : "monthly" }

    func load() async {
        do {
            let list = try await Product.products(for: Array(Self.ids.values) + [Self.noAdsId])
            for p in list {
                if p.id == Self.noAdsId { products["noads"] = p; continue }
                guard let key = Self.ids.first(where: { $0.value == p.id })?.key else { continue }
                products[key] = p
                var t = false
                if let sub = p.subscription, sub.introductoryOffer != nil { t = await sub.isEligibleForIntroOffer }
                trial[key] = t
            }
            onChange?()
        } catch { }
    }

    func refresh() async {
        var p = false, na = false
        for await r in Transaction.currentEntitlements {
            guard case .verified(let t) = r, t.revocationDate == nil else { continue }
            if t.productID == Self.noAdsId {
                if let exp = t.expirationDate, exp < Date() { continue }
                na = true
            }
            if Self.ids.values.contains(t.productID) {
                if let exp = t.expirationDate, exp < Date() { continue }
                p = true
            }
        }
        pro = p || UserDefaults.standard.bool(forKey: "tt_rc")
        UserDefaults.standard.set(p, forKey: "tt_pro")
        noAds = na
        UserDefaults.standard.set(na, forKey: "tt_noads")
        onChange?()
    }

    private static let rcHash = "e590e0ee51d3596bedefa4e74a34c4fafd20fb3768573516d41c6c53bdb23eaa"
    /// Review / promo code that unlocks Pro on this device (same code as Android).
    func redeem(_ code: String) -> Bool {
        let c = code.trimmingCharacters(in: .whitespacesAndNewlines).uppercased()
        let hex = SHA256.hash(data: Data(c.utf8)).map { String(format: "%02x", $0) }.joined()
        guard hex == Self.rcHash else { return false }
        UserDefaults.standard.set(true, forKey: "tt_rc")
        pro = true
        onChange?()
        return true
    }

    func buy(_ sku: String) async {
        let key = Self.plan(for: sku)
        if products[key] == nil { await load() }
        guard let p = products[key] else { return }
        do {
            if case .success(let v) = try await p.purchase(), case .verified(let t) = v {
                await t.finish()
                await refresh()
            }
        } catch { }
    }

    func restore() async {
        do { try await AppStore.sync() } catch { }
        await refresh()
    }

    func manage(from scene: UIWindowScene?) async {
        if let s = scene {
            do { try await AppStore.showManageSubscriptions(in: s); return } catch { }
        }
        if let u = URL(string: "https://apps.apple.com/account/subscriptions") { await UIApplication.shared.open(u) }
    }

    func stateJSON() -> String {
        let o: [String: Any] = [
            "pro": pro,
            "adFree": adFree, "noAds": true, "reward": !pro, "priceNoAds": products["noads"]?.displayPrice ?? "",
            "priceMonthly": products["monthly"]?.displayPrice ?? "",
            "priceYearly": products["yearly"]?.displayPrice ?? "",
            "trialMonthly": trial["monthly"] ?? false,
            "trialYearly": trial["yearly"] ?? false,
        ]
        guard let d = try? JSONSerialization.data(withJSONObject: o), let s = String(data: d, encoding: .utf8) else { return "{}" }
        return s
    }
}
