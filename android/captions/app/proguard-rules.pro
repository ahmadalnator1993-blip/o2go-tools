-keepattributes JavascriptInterface,*Annotation*
-keepclassmembers class * { @android.webkit.JavascriptInterface <methods>; }
-keep class com.ahmad.ttcaptions.MainActivity$Bridge { *; }

-keep class com.ahmad.ttcaptions.Whisper { native <methods>; *; }
-keep interface com.ahmad.ttcaptions.Whisper$Progress { *; }
-keep class * implements com.ahmad.ttcaptions.Whisper$Progress { *; }

-keep class com.android.vending.billing.** { *; }
-keep class com.google.mlkit.** { *; }
-dontwarn com.google.mlkit.**
