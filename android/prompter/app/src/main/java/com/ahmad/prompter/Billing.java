package com.ahmad.prompter;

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

/** Google Play Billing 8 — subscription "trusttalk_pro" (base plans "monthly" and "yearly", each may carry a free-trial offer)
 *  and the cheaper "trusttalk_noads" (base plan "monthly") that only removes the ads. */
final class Billing {
    static final String PRODUCT = "trusttalk_pro", NOADS = "trusttalk_noads";
    interface Listener { void onState(); void onMessage(String what); }

    private final Context ctx;
    private final Listener l;
    private final BillingClient client;
    private final SharedPreferences prefs;
    private ProductDetails details, noAdsDetails;
    private volatile boolean pro, noAds;

    Billing(Context c, Listener listener) {
        ctx = c.getApplicationContext(); l = listener;
        prefs = ctx.getSharedPreferences("billing", Context.MODE_PRIVATE);
        pro = prefs.getBoolean("pro", false); noAds = prefs.getBoolean("noads", false);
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

    boolean isPro() { return pro; }
    boolean isNoAds() { return noAds; }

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
        boolean p = false, na = false;
        for (Purchase pu : list) {
            if (pu.getPurchaseState() != Purchase.PurchaseState.PURCHASED) continue;
            boolean isPro = pu.getProducts().contains(PRODUCT), isNa = pu.getProducts().contains(NOADS);
            if (!isPro && !isNa) continue;
            if (isPro) p = true;
            if (isNa) na = true;
            if (!pu.isAcknowledged())
                client.acknowledgePurchase(AcknowledgePurchaseParams.newBuilder().setPurchaseToken(pu.getPurchaseToken()).build(), r -> { });
        }
        pro = p; noAds = na;
        prefs.edit().putBoolean("pro", p).putBoolean("noads", na).apply();
        l.onState();
    }

    private void query() {
        for (String id : new String[]{PRODUCT, NOADS}) {
            QueryProductDetailsParams.Product prod = QueryProductDetailsParams.Product.newBuilder()
                .setProductId(id).setProductType(BillingClient.ProductType.SUBS).build();
            client.queryProductDetailsAsync(QueryProductDetailsParams.newBuilder().setProductList(Collections.singletonList(prod)).build(), (r, res) -> {
                if (r.getResponseCode() != BillingClient.BillingResponseCode.OK || res == null || res.getProductDetailsList() == null) return;
                for (ProductDetails d : res.getProductDetailsList()) {
                    if (PRODUCT.equals(d.getProductId())) details = d;
                    if (NOADS.equals(d.getProductId())) noAdsDetails = d;
                }
                l.onState();
            });
        }
    }

    /** Pick the offer for a base plan: prefer one with a free-trial phase, else the base plan itself. */
    private ProductDetails.SubscriptionOfferDetails offer(String basePlan) { return offer(details, basePlan); }
    private static ProductDetails.SubscriptionOfferDetails offer(ProductDetails details, String basePlan) {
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

    /** monthly price of the "no ads" tier, "" when unknown */
    String priceNoAds() {
        ProductDetails.SubscriptionOfferDetails o = offer(noAdsDetails, "monthly");
        if (o == null) return "";
        List<ProductDetails.PricingPhase> ph = o.getPricingPhases().getPricingPhaseList();
        return ph.isEmpty() ? "" : ph.get(ph.size() - 1).getFormattedPrice();
    }

    /** sku: "monthly" | "yearly" | "noads" (from the page) */
    void buy(Activity a, String sku) {
        boolean na = "noads".equals(sku);
        String plan = !na && sku != null && sku.contains("year") ? "yearly" : "monthly";
        ProductDetails d = na ? noAdsDetails : details;
        ProductDetails.SubscriptionOfferDetails o = offer(d, plan);
        if (o == null) { l.onMessage("store_not_ready"); connect(); return; }
        BillingFlowParams.ProductDetailsParams p = BillingFlowParams.ProductDetailsParams.newBuilder()
            .setProductDetails(d).setOfferToken(o.getOfferToken()).build();
        client.launchBillingFlow(a, BillingFlowParams.newBuilder().setProductDetailsParamsList(Collections.singletonList(p)).build());
    }
}
