# Run from your mom / اهرب من أمك — Android

WebView shell (com.techevo.runfromyourmom) around the 3D game in app/src/main/assets/index.html.
Three.js r149 is bundled as assets/three.min.js, so the game works offline.

Bridge (window.Android): showRewarded(tag) -> window.onRewardResult(tag, ok, reason); vibrate(ms); shareFile(b64, mime, name, text);
privacyOptions(); privacyRequired(). The app calls window.onBack(), onAppPause(), onAppResume().

Ads: Google TEST AdMob IDs in app/build.gradle until the real Run from your mom IDs exist.
CI: .github/workflows/build-runfrommom-apk.yml on branch run-from-your-mom commits apk/RunFromYourMom-test.apk,
apk/RunFromYourMom-release-unsigned.aab, store/screenshots and store/emulator.
Privacy page: runfrommom/privacy.html.
