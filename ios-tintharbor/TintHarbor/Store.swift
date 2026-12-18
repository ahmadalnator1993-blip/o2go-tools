import Foundation
import StoreKit

/// StoreKit 2 shop: one lifetime item (No-Ads Pass) and two coin packs that can be bought again.
/// The page uses the same names as on Android (no_ads_pass, coins_small, coins_big).
@MainActor
final class Store {
    static let prefix = "com.techevo.tintharbor."
    static let skus = ["no_ads_pass", "coins_small", "coins_big"]
    static let packs: Set<String> = ["coins_small", "coins_big"]
    private var products: [String: Product] = [:]
    private var updates: Task<Void, Never>?
    private var started = false
    var send: ((String) -> Void)?

    private var given: Set<String> {
        get { Set(UserDefaults.standard.stringArray(forKey: "th_given_tx") ?? []) }
        set { UserDefaults.standard.set(Array(newValue.suffix(400)), forKey: "th_given_tx") }
    }

    func start() {
        guard !started else { return }
        started = true
        updates = Task { [weak self] in
            for await r in Transaction.updates { await self?.handle(r) }
        }
        Task {
            await load()
            for await r in Transaction.unfinished { await handle(r) }
            restore(announce: false)
        }
    }

    private static func sku(_ productID: String) -> String { productID.hasPrefix(prefix) ? String(productID.dropFirst(prefix.count)) : productID }

    private func load() async {
        guard let list = try? await Product.products(for: Self.skus.map { Self.prefix + $0 }) else { return }
        var prices: [String: String] = [:]
        for p in list { let k = Self.sku(p.id); products[k] = p; prices[k] = p.displayPrice }
        if let d = try? JSONSerialization.data(withJSONObject: prices), let j = String(data: d, encoding: .utf8) {
            send?("window.onPrices && onPrices(\(GameViewController.q(j)))")
        }
    }

    private func tell(_ sku: String, _ ok: Bool, _ why: String) {
        if sku == "no_ads_pass" && ok { UserDefaults.standard.set(true, forKey: "th_noads") }   // Ads.swift reads this
        send?("window.onPurchase && onPurchase(\(GameViewController.q(sku)),\(ok),\(GameViewController.q(why)))")
    }

    /// Gives the item for a verified transaction once, then finishes it. Coins can never be counted twice.
    @discardableResult
    private func handle(_ r: VerificationResult<Transaction>) async -> Bool {
        guard case .verified(let t) = r else { return false }
        let sku = Self.sku(t.productID)
        guard Self.skus.contains(sku) else { await t.finish(); return false }
        if t.revocationDate != nil { await t.finish(); return false }
        let id = String(t.id)
        if Self.packs.contains(sku) {
            if !given.contains(id) { var g = given; g.insert(id); given = g; tell(sku, true, "") }
        } else {
            tell(sku, true, "")
        }
        await t.finish()
        return true
    }

    func buy(_ sku: String) {
        guard Self.skus.contains(sku) else { return }
        Task {
            if products[sku] == nil { await load() }
            guard let p = products[sku] else { tell(sku, false, "unavailable"); return }
            do {
                switch try await p.purchase() {
                case .success(let r): if !(await handle(r)) { tell(sku, false, "failed") }
                case .userCancelled: tell("", false, "cancelled")
                case .pending: tell(sku, false, "pending")
                @unknown default: tell(sku, false, "failed")
                }
            } catch { tell(sku, false, "failed") }
        }
    }

    /// Gives back the No-Ads Pass. With announce, asks the App Store to sync first and says when there is nothing.
    func restore(announce: Bool) {
        guard started else { return }
        Task {
            if announce { do { try await AppStore.sync() } catch { tell("", false, "unavailable"); return } }
            var any = false
            for await r in Transaction.currentEntitlements {
                if case .verified(let t) = r, t.revocationDate == nil, Self.sku(t.productID) == "no_ads_pass" { tell("no_ads_pass", true, ""); any = true }
            }
            if announce && !any { tell("", false, "nothing") }
        }
    }
}
