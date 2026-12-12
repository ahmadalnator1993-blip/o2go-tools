package com.ahmad.ttcaptions;

import android.app.Activity;
import android.content.Context;
import android.content.SharedPreferences;

import androidx.annotation.NonNull;

import com.android.billingclient.api.AcknowledgePurchaseParams;
import com.android.billingclient.api.BillingClient;
import com.android.billingclient.api.BillingClientStateListener;
import com.android.billingclient.api.BillingFlowParams;
import com.android.billingclient.api.BillingResult;
import com.android.billingclient.api.PendingPurchasesParams;
import com.android.billingclient.api.ProductDetails;
import com.android.billingclient.api.Purchase;
import com.android.billingclient.api.QueryProductDetailsParams;
import com.android.billingclient.api.QueryPurchasesParams;

import java.util.Collections;
import java.util.List;

/** Google Play Billing 8 — one subscription "captions_pro" with base plans "monthly" and "yearly" (each may carry a free-trial offer). */
final class Billing {
    static final String PRODUCT = "captions_pro";
    interface Listener { void onState(); void onMessage(String what); }

    private final Context ctx;
    private final Listener l;
    private final BillingClient client;
    private final SharedPreferences prefs;
    private ProductDetails details;
    private volatile boolean pro;

    Billing(Context c, Listener listener) {
        ctx = c.getApplicationContext(); l = listener;
        prefs = ctx.getSharedPreferences("billing", Context.MODE_PRIVATE);
        pro = prefs.getBoolean("pro", false);
        client = BillingClient.newBuilder(ctx)
            .setListener((res, purchases) -> {
                int code = res.getResponseCode();
                if (code == BillingClient.BillingResponseCode.OK && purchases != null) handle(purchases);
                else if (code == BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED) refresh();
                else if (code != BillingClient.BillingResponseCode.USER_CANCELED) l.onMessage("error " + code);
            })
            .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().enablePrepaidPlans().build())
            .build();
        connect();
    }

    boolean isPro() { return pro || prefs.getBoolean("rc", false); }

    private static final String RC_HASH = "e590e0ee51d3596bedefa4e74a34c4fafd20fb3768573516d41c6c53bdb23eaa";
    boolean redeem(String code) {
        try {
            String c = code == null ? "" : code.trim().toUpperCase(java.util.Locale.ROOT);
            byte[] d = java.security.MessageDigest.getInstance("SHA-256").digest(c.getBytes(java.nio.charset.StandardCharsets.UTF_8));
            StringBuilder sb = new StringBuilder(); for (byte b : d) sb.append(String.format("%02x", b));
            if (!RC_HASH.equals(sb.toString())) return false;
            prefs.edit().putBoolean("rc", true).apply();
            return true;
        } catch (Exception e) { return false; }
    }

    void connect() {
        if (client.isReady()) { refresh(); query(); return; }
        client.startConnection(new BillingClientStateListener() {
            @Override public void onBillingSetupFinished(@NonNull BillingResult r) {
                if (r.getResponseCode() == BillingClient.BillingResponseCode.OK) { refresh(); query(); }
            }
            @Override public void onBillingServiceDisconnected() { }
        });
    }

    void refresh() {
        if (!client.isReady()) { connect(); return; }
        client.queryPurchasesAsync(QueryPurchasesParams.newBuilder().setProductType(BillingClient.ProductType.SUBS).build(),
            (r, list) -> { if (r.getResponseCode() == BillingClient.BillingResponseCode.OK) handle(list); });
    }

    private void handle(List<Purchase> list) {
        boolean p = false;
        for (Purchase pu : list) {
            if (!pu.getProducts().contains(PRODUCT) || pu.getPurchaseState() != Purchase.PurchaseState.PURCHASED) continue;
            p = true;
            if (!pu.isAcknowledged())
                client.acknowledgePurchase(AcknowledgePurchaseParams.newBuilder().setPurchaseToken(pu.getPurchaseToken()).build(), r -> { });
        }
        pro = p;
        prefs.edit().putBoolean("pro", p).apply();
        l.onState();
    }

    private void query() {
        QueryProductDetailsParams.Product prod = QueryProductDetailsParams.Product.newBuilder()
            .setProductId(PRODUCT).setProductType(BillingClient.ProductType.SUBS).build();
        client.queryProductDetailsAsync(QueryProductDetailsParams.newBuilder().setProductList(Collections.singletonList(prod)).build(), (r, res) -> {
            if (r.getResponseCode() != BillingClient.BillingResponseCode.OK || res == null || res.getProductDetailsList() == null) return;
            for (ProductDetails d : res.getProductDetailsList()) if (PRODUCT.equals(d.getProductId())) details = d;
            l.onState();
        });
    }

    /** Pick the offer for a base plan: prefer one with a free-trial phase, else the base plan itself. */
    private ProductDetails.SubscriptionOfferDetails offer(String basePlan) {
        if (details == null || details.getSubscriptionOfferDetails() == null) return null;
        ProductDetails.SubscriptionOfferDetails base = null, trial = null;
        for (ProductDetails.SubscriptionOfferDetails o : details.getSubscriptionOfferDetails()) {
            if (!basePlan.equals(o.getBasePlanId())) continue;
            if (o.getOfferId() == null) base = o;
            else for (ProductDetails.PricingPhase ph : o.getPricingPhases().getPricingPhaseList())
                if (ph.getPriceAmountMicros() == 0) { trial = o; break; }
        }
        return trial != null ? trial : base;
    }

    /** Recurring price of a base plan (last pricing phase), e.g. "$9.99" — "" when unknown. */
    String price(String basePlan) {
        ProductDetails.SubscriptionOfferDetails o = offer(basePlan);
        if (o == null) return "";
        List<ProductDetails.PricingPhase> ph = o.getPricingPhases().getPricingPhaseList();
        return ph.isEmpty() ? "" : ph.get(ph.size() - 1).getFormattedPrice();
    }

    boolean hasTrial(String basePlan) {
        ProductDetails.SubscriptionOfferDetails o = offer(basePlan);
        if (o == null) return false;
        for (ProductDetails.PricingPhase ph : o.getPricingPhases().getPricingPhaseList()) if (ph.getPriceAmountMicros() == 0) return true;
        return false;
    }

    /** sku: "captions_monthly" | "captions_yearly" (from the page) */
    void buy(Activity a, String sku) {
        String plan = sku != null && sku.contains("year") ? "yearly" : "monthly";
        ProductDetails.SubscriptionOfferDetails o = offer(plan);
        if (o == null) { l.onMessage("store_not_ready"); connect(); return; }
        BillingFlowParams.ProductDetailsParams p = BillingFlowParams.ProductDetailsParams.newBuilder()
            .setProductDetails(details).setOfferToken(o.getOfferToken()).build();
        client.launchBillingFlow(a, BillingFlowParams.newBuilder().setProductDetailsParamsList(Collections.singletonList(p)).build());
    }
}
