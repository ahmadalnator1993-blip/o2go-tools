package com.ahmad.prompter;

/** AdMob ad unit IDs: Google test IDs in debug builds, real TrustTalk IDs in release (see build.gradle). */
final class Ads {
    static final String BANNER = BuildConfig.AD_BANNER;
    static final String INTERSTITIAL = BuildConfig.AD_INTERSTITIAL;
    static final String REWARDED = BuildConfig.AD_REWARDED;
    static final String APP_OPEN = BuildConfig.AD_APP_OPEN;
    private Ads() { }
}
