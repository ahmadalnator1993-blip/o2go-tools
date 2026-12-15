package com.techevo.runfromyourmom;

import android.app.Activity;
import android.content.Context;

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

import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

/** Google Play Billing 8. One-time products, created in Play Console with these exact IDs:
 *  no_ads (kept for good), coins_1000 / coins_3000 / coins_8000 (used up, can be bought again).
 *  Coins are given only after Play confirms the purchase has been consumed, so a coin pack is never given twice. */
final class Billing {
    static final String NO_ADS = "no_ads";
    static final String[] COINS = {"coins_1000", "coins_3000", "coins_8000", "season_pass"};
    interface Listener { void granted(String sku, boolean restored); void failed(String sku, String why); }

    private final Listener l;
    private final BillingClient client;
    private final Map<String, ProductDetails> details = new ConcurrentHashMap<>();
    private final Map<String, Boolean> handled = new ConcurrentHashMap<>();
    private String pending = "";

    Billing(Context c, Listener listener) {
        l = listener;
        client = BillingClient.newBuilder(c.getApplicationContext())
            .setListener((res, purchases) -> {
                int code = res.getResponseCode();
                if (code == BillingClient.BillingResponseCode.OK && purchases != null) handle(purchases, false);
                else if (code == BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED) refresh();
                else l.failed(pending, code == BillingClient.BillingResponseCode.USER_CANCELED ? "cancel" : "error");
            })
            .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().build())
            .build();
        connect();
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

    /** Restores "no ads" and finishes any coin pack whose purchase was not finished (for example the app was closed). */
    void refresh() {
        if (!client.isReady()) { connect(); return; }
        client.queryPurchasesAsync(QueryPurchasesParams.newBuilder().setProductType(BillingClient.ProductType.INAPP).build(),
            (r, list) -> { if (r.getResponseCode() == BillingClient.BillingResponseCode.OK && list != null) handle(list, true); });
    }

    private static boolean isCoins(String sku) { for (String c : COINS) if (c.equals(sku)) return true; return false; }

    private void handle(List<Purchase> list, boolean restored) {
        for (Purchase pu : list) {
            if (pu.getPurchaseState() != Purchase.PurchaseState.PURCHASED) continue;
            final String token = pu.getPurchaseToken();
            for (String sku : pu.getProducts()) {
                if (NO_ADS.equals(sku)) {
                    if (!pu.isAcknowledged())
                        client.acknowledgePurchase(AcknowledgePurchaseParams.newBuilder().setPurchaseToken(token).build(), r -> { });
                    l.granted(sku, restored);
                } else if (isCoins(sku)) {
                    if (handled.putIfAbsent(token, true) != null) continue;
                    client.consumeAsync(ConsumeParams.newBuilder().setPurchaseToken(token).build(), (r, t) -> {
                        if (r.getResponseCode() == BillingClient.BillingResponseCode.OK) l.granted(sku, false);
                        else handled.remove(token);
                    });
                }
            }
        }
    }

    private void query() {
        List<QueryProductDetailsParams.Product> prods = new ArrayList<>();
        List<String> ids = new ArrayList<>(); ids.add(NO_ADS); Collections.addAll(ids, COINS);
        for (String id : ids) prods.add(QueryProductDetailsParams.Product.newBuilder().setProductId(id).setProductType(BillingClient.ProductType.INAPP).build());
        client.queryProductDetailsAsync(QueryProductDetailsParams.newBuilder().setProductList(prods).build(), (r, res) -> {
            if (r.getResponseCode() != BillingClient.BillingResponseCode.OK || res == null || res.getProductDetailsList() == null) return;
            for (ProductDetails d : res.getProductDetailsList()) details.put(d.getProductId(), d);
        });
    }

    @SuppressWarnings("deprecation")
    String price(String sku) {
        ProductDetails d = details.get(sku);
        if (d == null || d.getOneTimePurchaseOfferDetails() == null) return "";
        return d.getOneTimePurchaseOfferDetails().getFormattedPrice();
    }

    void buy(Activity a, String sku) {
        ProductDetails d = details.get(sku);
        if (d == null) { l.failed(sku, "not_ready"); connect(); return; }
        pending = sku;
        BillingFlowParams.ProductDetailsParams p = BillingFlowParams.ProductDetailsParams.newBuilder().setProductDetails(d).build();
        client.launchBillingFlow(a, BillingFlowParams.newBuilder().setProductDetailsParamsList(Collections.singletonList(p)).build());
    }
}
