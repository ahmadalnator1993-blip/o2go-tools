# WebView JS bridge: keep methods called from index.html
-keepattributes JavascriptInterface,*Annotation*,Signature,InnerClasses,EnclosingMethod
-keepclassmembers class * { @android.webkit.JavascriptInterface <methods>; }
-keep class com.ahmad.prompter.MainActivity$Bridge { *; }
# Play Billing / Ads / UMP ship their own consumer rules; keep extra safety
-keep class com.android.vending.billing.** { *; }
-dontwarn com.google.android.gms.**
