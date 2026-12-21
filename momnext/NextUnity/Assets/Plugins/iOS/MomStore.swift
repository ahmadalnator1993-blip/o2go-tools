import Foundation
import StoreKit

// StoreKit 2 shop for the Unity game on iPhone (port of ios-runfrommom/RunFromMom/Store.swift). Called through the C entry
// points at the bottom (from MomMonetize.m), answers through the C sender MomMonetize.m hands over, with the same payloads
// as Assets/Plugins/Android/MomMonetize.java:
//   OnStoreState "1" | "0|reason", OnPrices "sku=price\n...", OnPurchase "sku|1|new|tx" | "sku|1|restored|tx" | "sku|0|why",
//   OnRestoreDone "n" (kept products found).
// App Store product ids are prefix + sku (com.techevo.runfromyourmom.coins_1000 ...). Coin packs are granted once per
// transaction (ids remembered), then the transaction is finished.

public typealias MomSender = @convention(c) (UnsafePointer<CChar>?, UnsafePointer<CChar>?) -> Void

@MainActor
final class MomStore {
    static let shared = MomStore()
    private var sender: MomSender?
    private var prefix = ""
    private var consumables = Set<String>()
    private var permanents = Set<String>()
    private var products: [String: Product] = [:]
    private var updates: Task<Void, Never>?
    private var started = false
    private var restoring = false

    private var given: Set<String> {
        get { Set(UserDefaults.standard.stringArray(forKey: "momnext_ios_given_tx") ?? []) }
        set { UserDefaults.standard.set(Array(newValue.suffix(400)), forKey: "momnext_ios_given_tx") }
    }

    private func send(_ method: String, _ payload: String) {
        guard let s = sender else { return }
        method.withCString { m in payload.withCString { p in s(m, p) } }
    }

    private func sku(_ productID: String) -> String {
        productID.hasPrefix(prefix) ? String(productID.dropFirst(prefix.count)) : productID
    }

    private var allSkus: [String] { Array(consumables) + Array(permanents) }

    func start(sender: MomSender?, prefix: String, consumables: String, permanents: String) {
        if started { refresh(); return }
        started = true
        self.sender = sender
        self.prefix = prefix
        self.consumables = Set(consumables.split(separator: ",").map { $0.trimmingCharacters(in: .whitespaces) }.filter { !$0.isEmpty })
        self.permanents = Set(permanents.split(separator: ",").map { $0.trimmingCharacters(in: .whitespaces) }.filter { !$0.isEmpty })
        updates = Task { [weak self] in
            for await r in Transaction.updates { await self?.handle(r, fromBuy: false) }
        }
        Task { [weak self] in
            guard let self = self else { return }
            if AppStore.canMakePayments { self.send("OnStoreState", "1") } else { self.send("OnStoreState", "0|cannot_pay") }
            await self.load()
            for await r in Transaction.unfinished { await self.handle(r, fromBuy: false) }
            _ = await self.entitlements()
        }
    }

    /// Prices in the player's own currency.
    @discardableResult
    private func load() async -> Bool {
        let ids = allSkus.map { prefix + $0 }
        guard !ids.isEmpty, let list = try? await Product.products(for: ids) else { return false }
        var lines = ""
        for p in list {
            let k = sku(p.id); products[k] = p
            lines += k + "=" + p.displayPrice.replacingOccurrences(of: "\n", with: " ") + "\n"
        }
        if !lines.isEmpty { send("OnPrices", lines) }
        return !list.isEmpty
    }

    /// Gives the item for a verified transaction once, then finishes it. Returns the sku it answered, or nil.
    @discardableResult
    private func handle(_ r: VerificationResult<Transaction>, fromBuy: Bool) async -> String? {
        guard case .verified(let t) = r else { return nil }
        let k = sku(t.productID)
        guard consumables.contains(k) || permanents.contains(k) else { await t.finish(); return nil }
        if t.revocationDate != nil { await t.finish(); return nil }
        let id = String(t.id)
        if !given.contains(id) {
            var g = given; g.insert(id); given = g
            send("OnPurchase", k + "|1|new|" + id)
        } else if fromBuy {
            send("OnPurchase", k + "|1|restored|" + id)
        }
        await t.finish()
        return k
    }

    /// Kept products the player owns (no_ads ...), sent as "restored". Returns how many.
    private func entitlements() async -> Int {
        var n = 0
        for await r in Transaction.currentEntitlements {
            guard case .verified(let t) = r, t.revocationDate == nil else { continue }
            let k = sku(t.productID)
            guard permanents.contains(k) else { continue }
            n += 1
            send("OnPurchase", k + "|1|restored|" + String(t.id))
        }
        return n
    }

    func buy(_ k: String) {
        Task { [weak self] in
            guard let self = self else { return }
            if !AppStore.canMakePayments { self.send("OnPurchase", k + "|0|store_off"); return }
            if self.products[k] == nil { await self.load() }
            guard let p = self.products[k] else { self.send("OnPurchase", k + "|0|not_ready"); return }
            do {
                switch try await p.purchase() {
                case .success(let r):
                    if await self.handle(r, fromBuy: true) == nil { self.send("OnPurchase", k + "|0|error") }
                case .userCancelled: self.send("OnPurchase", k + "|0|cancel")
                case .pending: self.send("OnPurchase", k + "|0|pending")
                @unknown default: self.send("OnPurchase", k + "|0|error")
                }
            } catch {
                self.send("OnPurchase", k + "|0|error")
            }
        }
    }

    /// The Restore button: asks the App Store to sync (it may ask the player to sign in), then reports the kept products.
    func restore() {
        if restoring { return }
        restoring = true
        Task { [weak self] in
            guard let self = self else { return }
            do { try await AppStore.sync() } catch { }
            let n = await self.entitlements()
            self.restoring = false
            self.send("OnRestoreDone", String(n))
        }
    }

    /// The game came back to the front: finish anything that cleared meanwhile, reload prices if they never came.
    func refresh() {
        guard started else { return }
        Task { [weak self] in
            guard let self = self else { return }
            if self.products.isEmpty { await self.load() }
            for await r in Transaction.unfinished { await self.handle(r, fromBuy: false) }
        }
    }
}

private func momString(_ p: UnsafePointer<CChar>?) -> String { p.map { String(cString: $0) } ?? "" }

@_cdecl("MomStore_Start")
public func MomStore_Start(_ sender: MomSender?, _ prefix: UnsafePointer<CChar>?, _ consumables: UnsafePointer<CChar>?, _ permanents: UnsafePointer<CChar>?) {
    let p = momString(prefix), c = momString(consumables), k = momString(permanents)
    Task { @MainActor in MomStore.shared.start(sender: sender, prefix: p, consumables: c, permanents: k) }
}

@_cdecl("MomStore_Buy")
public func MomStore_Buy(_ sku: UnsafePointer<CChar>?) {
    let s = momString(sku)
    Task { @MainActor in MomStore.shared.buy(s) }
}

@_cdecl("MomStore_Restore")
public func MomStore_Restore() {
    Task { @MainActor in MomStore.shared.restore() }
}

@_cdecl("MomStore_Refresh")
public func MomStore_Refresh() {
    Task { @MainActor in MomStore.shared.refresh() }
}
