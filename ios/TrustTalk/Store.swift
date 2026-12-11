import Foundation
import StoreKit

/// StoreKit 2 one-time purchases, mirroring the Android SKUs: "ad_free" and "pro" (pro also removes ads).
@MainActor
final class Store {
    static let ids: [String: String] = ["ad_free": "com.ahmad.trusttalk.ad_free", "pro": "com.ahmad.trusttalk.pro"]
    private(set) var products: [String: Product] = [:]
    private(set) var adFree = false
    private(set) var pro = false
    var onChange: (() -> Void)?
    private var updates: Task<Void, Never>?

    init() {
        let d = UserDefaults.standard
        adFree = d.bool(forKey: "tt_adFree"); pro = d.bool(forKey: "tt_pro")
        updates = Task { [weak self] in
            for await r in Transaction.updates {
                if case .verified(let t) = r { await t.finish() }
                await self?.refresh()
            }
        }
        Task { await load(); await refresh() }
    }

    deinit { updates?.cancel() }

    func load() async {
        do {
            for p in try await Product.products(for: Array(Self.ids.values)) {
                if let sku = Self.ids.first(where: { $0.value == p.id })?.key { products[sku] = p }
            }
            onChange?()
        } catch { }
    }

    func refresh() async {
        var a = false, p = false
        for await r in Transaction.currentEntitlements {
            guard case .verified(let t) = r, t.revocationDate == nil else { continue }
            if t.productID == Self.ids["pro"] { p = true }
            if t.productID == Self.ids["ad_free"] { a = true }
        }
        pro = p; adFree = a || p
        UserDefaults.standard.set(adFree, forKey: "tt_adFree"); UserDefaults.standard.set(pro, forKey: "tt_pro")
        onChange?()
    }

    func price(_ sku: String) -> String { products[sku]?.displayPrice ?? "" }

    func buy(_ sku: String) async -> String {
        if products[sku] == nil { await load() }
        guard let p = products[sku] else { return "unavailable" }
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

    func stateJSON() -> String {
        let o: [String: Any] = ["app": true, "adFree": adFree, "pro": pro, "priceAdFree": price("ad_free"), "pricePro": price("pro")]
        guard let d = try? JSONSerialization.data(withJSONObject: o), let s = String(data: d, encoding: .utf8) else { return "{}" }
        return s
    }
}
