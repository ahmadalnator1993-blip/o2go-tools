package com.ahmad.mawaqeet;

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

/** Google Play Billing 8 — one one-time (INAPP) product "remove_ads". Create it in Play Console with the same ID. */
final class Billing {
    static final String PRODUCT = "remove_ads";
    interface Listener { void onState(); void onMessage(String what); }

    private final Listener l;
    private final BillingClient client;
    private final SharedPreferences prefs;
    private ProductDetails details;
    private volatile boolean owned;

    Billing(Context c, Listener listener) {
        Context ctx = c.getApplicationContext(); l = listener;
        prefs = ctx.getSharedPreferences("billing", Context.MODE_PRIVATE);
        owned = prefs.getBoolean("owned", false);
        client = BillingClient.newBuilder(ctx)
            .setListener((res, purchases) -> {
                int code = res.getResponseCode();
                if (code == BillingClient.BillingResponseCode.OK && purchases != null) handle(purchases);
                else if (code == BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED) refresh();
                else if (code != BillingClient.BillingResponseCode.USER_CANCELED) l.onMessage("error");
            })
            .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().build())
            .build();
        connect();
    }

    boolean isOwned() { return owned; }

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
        client.queryPurchasesAsync(QueryPurchasesParams.newBuilder().setProductType(BillingClient.ProductType.INAPP).build(),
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
        owned = p;
        prefs.edit().putBoolean("owned", p).apply();
        l.onState();
    }

    private void query() {
        QueryProductDetailsParams.Product prod = QueryProductDetailsParams.Product.newBuilder()
            .setProductId(PRODUCT).setProductType(BillingClient.ProductType.INAPP).build();
        client.queryProductDetailsAsync(QueryProductDetailsParams.newBuilder().setProductList(Collections.singletonList(prod)).build(), (r, res) -> {
            if (r.getResponseCode() != BillingClient.BillingResponseCode.OK || res == null || res.getProductDetailsList() == null) return;
            for (ProductDetails d : res.getProductDetailsList()) if (PRODUCT.equals(d.getProductId())) details = d;
            l.onState();
        });
    }

    @SuppressWarnings("deprecation")
    String price() {
        if (details == null || details.getOneTimePurchaseOfferDetails() == null) return "";
        return details.getOneTimePurchaseOfferDetails().getFormattedPrice();
    }

    void buy(Activity a) {
        if (details == null) { l.onMessage("store_not_ready"); connect(); return; }
        BillingFlowParams.ProductDetailsParams p = BillingFlowParams.ProductDetailsParams.newBuilder().setProductDetails(details).build();
        client.launchBillingFlow(a, BillingFlowParams.newBuilder().setProductDetailsParamsList(Collections.singletonList(p)).build());
    }
}
