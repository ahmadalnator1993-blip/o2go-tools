package com.techevo.halaqat;

import android.app.Activity;
import android.content.Context;
import android.content.SharedPreferences;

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
import java.util.Arrays;
import java.util.Collections;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

/**
 * Google Play Billing 8.
 *  - Consumable coin packs (INAPP): coins_100, coins_300, coins_600, coins_1500 — the page credits coins, then calls consume(token).
 *  - VIP subscriptions (SUBS): vip_weekly, vip_monthly — each with one auto-renewing base plan.
 * Create the products in Play Console with exactly these IDs.
 */
final class Billing {
    static final List<String> COINS = Arrays.asList("coins_100", "coins_300", "coins_600", "coins_1500");
    static final List<String> SUBS = Arrays.asList("vip_weekly", "vip_monthly");

    interface Listener { void onState(); void onCoins(String productId, String token); void onFail(String why); }

    private final Listener l;
    private final BillingClient client;
    private final SharedPreferences prefs;
    private final Map<String, ProductDetails> details = new ConcurrentHashMap<>();
    private volatile boolean vip;
    private volatile String vipProduct = "";

    Billing(Context c, Listener listener) {
        Context ctx = c.getApplicationContext(); l = listener;
        prefs = ctx.getSharedPreferences("billing", Context.MODE_PRIVATE);
        vip = prefs.getBoolean("vip", false);
        vipProduct = prefs.getString("vipProduct", "");
        client = BillingClient.newBuilder(ctx)
            .setListener((res, purchases) -> {
                int code = res.getResponseCode();
                if (code == BillingClient.BillingResponseCode.OK && purchases != null) handle(purchases, false);
                else if (code == BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED) refresh();
                else if (code != BillingClient.BillingResponseCode.USER_CANCELED) l.onFail("error");
            })
            .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().build())
            .enableAutoServiceReconnection()
            .build();
        connect();
    }

    boolean isVip() { return vip; }
    String vipProduct() { return vipProduct; }

    void connect() {
        if (client.isReady()) { refresh(); query(); return; }
        client.startConnection(new BillingClientStateListener() {
            @Override public void onBillingSetupFinished(@NonNull BillingResult r) {
                if (r.getResponseCode() == BillingClient.BillingResponseCode.OK) { refresh(); query(); }
            }
            @Override public void onBillingServiceDisconnected() { }
        });
    }

    /** Re-reads owned subscriptions and any coin purchase that was paid but not consumed yet. */
    void refresh() {
        if (!client.isReady()) { connect(); return; }
        client.queryPurchasesAsync(QueryPurchasesParams.newBuilder().setProductType(BillingClient.ProductType.SUBS).build(),
            (r, list) -> { if (r.getResponseCode() == BillingClient.BillingResponseCode.OK) handle(list, true); });
        client.queryPurchasesAsync(QueryPurchasesParams.newBuilder().setProductType(BillingClient.ProductType.INAPP).build(),
            (r, list) -> { if (r.getResponseCode() == BillingClient.BillingResponseCode.OK) handle(list, false); });
    }

    private void handle(List<Purchase> list, boolean fullSubsList) {
        boolean anySub = false; String subId = "";
        for (Purchase pu : list) {
            if (pu.getPurchaseState() != Purchase.PurchaseState.PURCHASED || pu.getProducts().isEmpty()) continue;
            String id = pu.getProducts().get(0);
            if (COINS.contains(id)) {
                l.onCoins(id, pu.getPurchaseToken());
            } else if (SUBS.contains(id)) {
                anySub = true; subId = id;
                if (!pu.isAcknowledged())
                    client.acknowledgePurchase(AcknowledgePurchaseParams.newBuilder().setPurchaseToken(pu.getPurchaseToken()).build(), r -> { });
            }
        }
        if (fullSubsList || anySub) {
            vip = anySub; vipProduct = subId;
            prefs.edit().putBoolean("vip", vip).putString("vipProduct", vipProduct).apply();
            l.onState();
        }
    }

    void consume(String token) {
        if (token == null || token.isEmpty() || token.startsWith("mock")) return;
        if (!client.isReady()) { connect(); return; }
        client.consumeAsync(ConsumeParams.newBuilder().setPurchaseToken(token).build(), (r, t) -> { });
    }

    private void query() {
        queryType(COINS, BillingClient.ProductType.INAPP);
        queryType(SUBS, BillingClient.ProductType.SUBS);
    }

    private void queryType(List<String> ids, String type) {
        List<QueryProductDetailsParams.Product> ps = new ArrayList<>();
        for (String id : ids) ps.add(QueryProductDetailsParams.Product.newBuilder().setProductId(id).setProductType(type).build());
        client.queryProductDetailsAsync(QueryProductDetailsParams.newBuilder().setProductList(ps).build(), (r, res) -> {
            if (r.getResponseCode() != BillingClient.BillingResponseCode.OK || res == null || res.getProductDetailsList() == null) return;
            for (ProductDetails d : res.getProductDetailsList()) details.put(d.getProductId(), d);
            l.onState();
        });
    }

    JSONObject prices() {
        JSONObject o = new JSONObject();
        for (ProductDetails d : details.values()) {
            try {
                String p = "";
                if (d.getOneTimePurchaseOfferDetails() != null) p = d.getOneTimePurchaseOfferDetails().getFormattedPrice();
                else if (d.getSubscriptionOfferDetails() != null && !d.getSubscriptionOfferDetails().isEmpty()) {
                    List<ProductDetails.PricingPhase> ph = basePlan(d).getPricingPhases().getPricingPhaseList();
                    if (!ph.isEmpty()) p = ph.get(ph.size() - 1).getFormattedPrice();
                }
                if (!p.isEmpty()) o.put(d.getProductId(), p);
            } catch (Exception ignored) { }
        }
        return o;
    }

    /** The plain base plan (no promo offer) so the price shown is the real renewal price. */
    private static ProductDetails.SubscriptionOfferDetails basePlan(ProductDetails d) {
        List<ProductDetails.SubscriptionOfferDetails> offers = d.getSubscriptionOfferDetails();
        for (ProductDetails.SubscriptionOfferDetails o : offers) if (o.getOfferId() == null) return o;
        return offers.get(0);
    }

    void buy(Activity a, String id) {
        ProductDetails d = details.get(id);
        if (d == null) { l.onFail("store_not_ready"); connect(); return; }
        BillingFlowParams.ProductDetailsParams.Builder pb = BillingFlowParams.ProductDetailsParams.newBuilder().setProductDetails(d);
        if (d.getSubscriptionOfferDetails() != null && !d.getSubscriptionOfferDetails().isEmpty()) pb.setOfferToken(basePlan(d).getOfferToken());
        client.launchBillingFlow(a, BillingFlowParams.newBuilder().setProductDetailsParamsList(Collections.singletonList(pb.build())).build());
    }
}
