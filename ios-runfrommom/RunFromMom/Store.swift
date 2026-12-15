import Foundation
import StoreKit

/// StoreKit 2 shop for Run from Mom. The page uses the same item names as on Android:
/// no_ads (lifetime), coins_1000 / coins_3000 / coins_8000 and season_pass (can be bought again).
@MainActor
final class Store {
    static let prefix = "com.techevo.runfromyourmom."
    static let skus = ["no_ads", "coins_1000", "coins_3000", "coins_8000", "season_pass"]
    static let again: Set<String> = ["coins_1000", "coins_3000", "coins_8000", "season_pass"]
    private var products: [String: Product] = [:]
    private var updates: Task<Void, Never>?
    private var started = false
    var send: ((String) -> Void)?

    private var given: Set<String> {
        get { Set(UserDefaults.standard.stringArray(forKey: "rfm_given_tx") ?? []) }
        set { UserDefaults.standard.set(Array(newValue.suffix(400)), forKey: "rfm_given_tx") }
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

    /// Prices in the player's own currency; the page reads them through Android.getPrice(sku).
    private func load() async {
        guard let list = try? await Product.products(for: Self.skus.map { Self.prefix + $0 }) else { return }
        var prices: [String: String] = [:]
        for p in list { let k = Self.sku(p.id); products[k] = p; prices[k] = p.displayPrice }
        if let d = try? JSONSerialization.data(withJSONObject: prices), let j = String(data: d, encoding: .utf8) {
            send?("window.__rfmPrices = JSON.parse(\(GameViewController.q(j)));")
        }
    }

    private func tell(_ sku: String, _ ok: Bool, _ why: String) {
        send?("window.onPurchase && onPurchase(\(GameViewController.q(sku)),\(ok),\(GameViewController.q(why)))")
    }

    /// Gives the item for a verified transaction once, then finishes it. Coins and passes can never be counted twice.
    @discardableResult
    private func handle(_ r: VerificationResult<Transaction>) async -> Bool {
        guard case .verified(let t) = r else { return false }
        let sku = Self.sku(t.productID)
        guard Self.skus.contains(sku) else { await t.finish(); return false }
        if t.revocationDate != nil { await t.finish(); return false }
        let id = String(t.id)
        if Self.again.contains(sku) {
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
            guard let p = products[sku] else { tell(sku, false, "not_ready"); return }
            do {
                switch try await p.purchase() {
                case .success(let r): if !(await handle(r)) { tell(sku, false, "error") }
                case .userCancelled: tell(sku, false, "cancelled")
                case .pending: tell(sku, false, "pending")
                @unknown default: tell(sku, false, "error")
                }
            } catch { tell(sku, false, "error") }
        }
    }

    /// Gives back the No-Ads item. With announce (the Restore button), asks the App Store to sync first and tells the page how many came back.
    func restore(announce: Bool) {
        guard started else { return }
        Task {
            if announce { do { try await AppStore.sync() } catch { send?("window.onRestore && onRestore(0)"); return } }
            var n = 0
            for await r in Transaction.currentEntitlements {
                if case .verified(let t) = r, t.revocationDate == nil, Self.sku(t.productID) == "no_ads" {
                    send?("window.onOwned && onOwned('no_ads')"); n += 1
                }
            }
            if announce { send?("window.onRestore && onRestore(\(n))") }
        }
    }
}
