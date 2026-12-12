package com.techevo.tintharbor;

import android.app.Activity;

import androidx.annotation.NonNull;

import com.android.billingclient.api.AcknowledgePurchaseParams;
import com.android.billingclient.api.BillingClient;
import com.android.billingclient.api.BillingClientStateListener;
import com.android.billingclient.api.BillingFlowParams;
import com.android.billingclient.api.BillingResult;
import com.android.billingclient.api.ConsumeParams;
import com.android.billingclient.api.PendingPurchasesParams;
import com.android.billingclient.api.ProductDetails;
import com.android.billingclient.api.Purchase;
import com.android.billingclient.api.QueryProductDetailsParams;
import com.android.billingclient.api.QueryPurchasesParams;

import org.json.JSONObject;

import java.util.ArrayList;
import java.util.Collections;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;

/**
 * Google Play Billing for the shop: one lifetime item (no_ads_pass) and two coin packs that can be bought again.
 * Coins are given only after Play confirms the pack was consumed, so a pack can never be counted twice.
 */
final class Billing {
    interface Sink { void send(String js); }

    static final String NO_ADS = "no_ads_pass";
    static final Set<String> PACKS = new HashSet<>(java.util.Arrays.asList("coins_small", "coins_big"));
    private static final List<String> ALL = java.util.Arrays.asList(NO_ADS, "coins_small", "coins_big");

    private final Activity act;
    private final Sink out;
    private final BillingClient client;
    private final Map<String, ProductDetails> details = new HashMap<>();
    private final Set<String> handled = new HashSet<>();
    private boolean ready = false, connecting = false;

    Billing(Activity act, Sink out) {
        this.act = act; this.out = out;
        client = BillingClient.newBuilder(act)
            .setListener(this::onUpdated)
            .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().build())
            .build();
        connect(null);
    }

    private void connect(Runnable then) {
        if (ready) { if (then != null) then.run(); return; }
        if (connecting) return;
        connecting = true;
        client.startConnection(new BillingClientStateListener() {
            @Override public void onBillingSetupFinished(@NonNull BillingResult r) {
                connecting = false;
                ready = r.getResponseCode() == BillingClient.BillingResponseCode.OK;
                if (!ready) return;
                loadDetails();
                restore(false);
                if (then != null) act.runOnUiThread(then);
            }
            @Override public void onBillingServiceDisconnected() { ready = false; connecting = false; }
        });
    }

    private void loadDetails() {
        List<QueryProductDetailsParams.Product> list = new ArrayList<>();
        for (String id : ALL) list.add(QueryProductDetailsParams.Product.newBuilder().setProductId(id).setProductType(BillingClient.ProductType.INAPP).build());
        client.queryProductDetailsAsync(QueryProductDetailsParams.newBuilder().setProductList(list).build(), (r, result) -> {
            if (r.getResponseCode() != BillingClient.BillingResponseCode.OK || result == null) return;
            List<ProductDetails> found = result.getProductDetailsList();
            if (found == null) return;
            JSONObject prices = new JSONObject();
            for (ProductDetails d : found) {
                details.put(d.getProductId(), d);
                ProductDetails.OneTimePurchaseOfferDetails o = d.getOneTimePurchaseOfferDetails();
                try { if (o != null) prices.put(d.getProductId(), o.getFormattedPrice()); } catch (Exception ignored) { }
            }
            out.send("window.onPrices && onPrices(" + JSONObject.quote(prices.toString()) + ")");
        });
    }

    void buy(String sku) {
        if (!ALL.contains(sku)) return;
        connect(() -> {
            ProductDetails d = details.get(sku);
            if (d == null) { tell(sku, false, "unavailable"); loadDetails(); return; }
            BillingFlowParams p = BillingFlowParams.newBuilder()
                .setProductDetailsParamsList(Collections.singletonList(BillingFlowParams.ProductDetailsParams.newBuilder().setProductDetails(d).build()))
                .build();
            BillingResult r = client.launchBillingFlow(act, p);
            if (r.getResponseCode() == BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED) restore(true);
            else if (r.getResponseCode() != BillingClient.BillingResponseCode.OK) tell(sku, false, "failed");
        });
        if (!ready && !connecting) tell(sku, false, "unavailable");
    }

    /** Looks up what the player already owns: gives back the No-Ads Pass and finishes any coin pack that was paid but not yet given. */
    void restore(boolean announce) {
        if (!ready) { if (announce) connect(() -> restore(true)); return; }
        client.queryPurchasesAsync(QueryPurchasesParams.newBuilder().setProductType(BillingClient.ProductType.INAPP).build(), (r, list) -> {
            if (r.getResponseCode() != BillingClient.BillingResponseCode.OK) { if (announce) tell("", false, "unavailable"); return; }
            boolean any = false;
            if (list != null) for (Purchase p : list) any |= handle(p);
            if (announce && !any) tell("", false, "nothing");
        });
    }

    private void onUpdated(@NonNull BillingResult r, List<Purchase> list) {
        int code = r.getResponseCode();
        if (code == BillingClient.BillingResponseCode.OK && list != null) { for (Purchase p : list) handle(p); return; }
        if (code == BillingClient.BillingResponseCode.USER_CANCELED) tell("", false, "cancelled");
        else if (code == BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED) restore(true);
        else tell("", false, "failed");
    }

    private boolean handle(Purchase p) {
        if (p.getPurchaseState() == Purchase.PurchaseState.PENDING) { tell(first(p), false, "pending"); return true; }
        if (p.getPurchaseState() != Purchase.PurchaseState.PURCHASED) return false;
        String sku = first(p);
        if (PACKS.contains(sku)) {
            final String token = p.getPurchaseToken();
            if (!handled.add(token)) return true;
            client.consumeAsync(ConsumeParams.newBuilder().setPurchaseToken(token).build(), (cr, t) -> {
                if (cr.getResponseCode() == BillingClient.BillingResponseCode.OK) tell(sku, true, "");
                else handled.remove(token);
            });
            return true;
        }
        if (NO_ADS.equals(sku)) {
            if (!p.isAcknowledged()) client.acknowledgePurchase(AcknowledgePurchaseParams.newBuilder().setPurchaseToken(p.getPurchaseToken()).build(), ar -> { });
            tell(sku, true, "");
            return true;
        }
        return false;
    }

    private static String first(Purchase p) { List<String> ids = p.getProducts(); return ids.isEmpty() ? "" : ids.get(0); }

    private void tell(String sku, boolean ok, String why) {
        out.send("window.onPurchase && onPurchase(" + JSONObject.quote(sku) + "," + ok + "," + JSONObject.quote(why) + ")");
    }

    void onResume() { if (ready) restore(false); }
    void end() { client.endConnection(); }
}
