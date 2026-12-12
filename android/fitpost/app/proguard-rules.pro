# WebView JS bridge: keep methods called from index.html
-keepattributes JavascriptInterface,*Annotation*,Signature,InnerClasses,EnclosingMethod
-keepclassmembers class * { @android.webkit.JavascriptInterface <methods>; }
-keep class com.ahmad.fitpost.MainActivity$Bridge { *; }
-keep class com.ahmad.fitpost.Extras { *; }
-dontwarn com.google.android.gms.**
