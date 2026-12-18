import Foundation
import StoreKit
import UIKit

/// StoreKit 2. Same contract as Android Billing:
///  - coin packs (consumable): page ids coins_100 / coins_300 / coins_600 / coins_1500
///  - VIP (auto-renewable, one group "VIP"): vip_weekly / vip_monthly
/// App Store product ids are "com.techevo.halaqat.<page id>". A paid coin transaction is handed to the page
/// (onPurchased) and only finished when the page calls consume(token) after crediting the coins,
/// so a crash in between never loses coins — unfinished transactions come back on the next launch.
@MainActor
final class Store {
    static let prefix = "com.techevo.halaqat."
    static let coins = ["coins_100", "coins_300", "coins_600", "coins_1500"]
    static let subs = ["vip_weekly", "vip_monthly"]

    private(set) var products: [String: Product] = [:]
    private(set) var vip = UserDefaults.standard.bool(forKey: "h_vip")
    private var pending: [String: Transaction] = [:]
    var onChange: (() -> Void)?
    var onCoins: ((String, String) -> Void)?
    var onFail: ((String) -> Void)?
    private var updates: Task<Void, Never>?

    init() {
        updates = Task { [weak self] in
            for await r in Transaction.updates { await self?.handle(r) }
        }
        Task { await self.load(); await self.refresh() }
    }

    deinit { updates?.cancel() }

    static func pageId(_ appStoreId: String) -> String { appStoreId.hasPrefix(prefix) ? String(appStoreId.dropFirst(prefix.count)) : appStoreId }

    func load() async {
        do {
            let list = try await Product.products(for: (Self.coins + Self.subs).map { Self.prefix + $0 })
            for p in list { products[Self.pageId(p.id)] = p }
            onChange?()
        } catch { }
    }

    /// VIP state + any coin purchase that was paid but not credited yet.
    func refresh() async {
        var v = false
        for await r in Transaction.currentEntitlements {
            guard case .verified(let t) = r, t.revocationDate == nil, Self.subs.contains(Self.pageId(t.productID)) else { continue }
            if let exp = t.expirationDate, exp < Date() { continue }
            v = true
        }
        vip = v
        UserDefaults.standard.set(v, forKey: "h_vip")
        for await r in Transaction.unfinished { await handle(r) }
        onChange?()
    }

    private func handle(_ r: VerificationResult<Transaction>) async {
        guard case .verified(let t) = r else { return }
        let id = Self.pageId(t.productID)
        if Self.coins.contains(id) {
            if t.revocationDate != nil { await t.finish(); return }
            let token = String(t.id)
            pending[token] = t
            onCoins?(id, token)
        } else {
            await t.finish()
            await refreshVipOnly()
        }
    }

    private func refreshVipOnly() async {
        var v = false
        for await r in Transaction.currentEntitlements {
            guard case .verified(let t) = r, t.revocationDate == nil, Self.subs.contains(Self.pageId(t.productID)) else { continue }
            if let exp = t.expirationDate, exp < Date() { continue }
            v = true
        }
        vip = v; UserDefaults.standard.set(v, forKey: "h_vip"); onChange?()
    }

    func consume(_ token: String) {
        guard let t = pending.removeValue(forKey: token) else { return }
        Task { await t.finish() }
    }

    func buy(_ id: String) async {
        guard let p = products[id] else { onFail?("store_not_ready"); await load(); return }
        do {
            let r = try await p.purchase()
            switch r {
            case .success(let v): await handle(v)
            case .pending, .userCancelled: break
            @unknown default: break
            }
        } catch { onFail?("error") }
    }

    func restore() async {
        try? await AppStore.sync()
        await refresh()
    }

    func manage(from vc: UIViewController) {
        Task {
            if let scene = vc.view.window?.windowScene { try? await AppStore.showManageSubscriptions(in: scene) }
        }
    }

    func prices() -> [String: String] {
        var o: [String: String] = [:]
        for (k, p) in products { o[k] = p.displayPrice }
        return o
    }
}
