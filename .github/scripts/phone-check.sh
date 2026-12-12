#!/bin/bash
# Installs each weekly app's debug APK on the emulator, launches it, screenshots it and saves crash/console logs.
set -u
check() { # $1 dir  $2 Name  $3 package
  local out=/tmp/emu/$1; mkdir -p $out
  adb shell input keyevent KEYCODE_HOME; adb shell am force-stop com.android.chrome || true; sleep 1
  adb install -r /tmp/apk/$2/$2-debug.apk > $out/install.txt 2>&1
  adb logcat -c
  adb shell am start -W -n $3/.MainActivity >> $out/install.txt 2>&1
  sleep 25
  adb shell dumpsys activity activities | grep -m1 -E 'topResumedActivity|mResumedActivity' >> $out/install.txt || true
  adb shell screencap -p /sdcard/s.png && adb pull /sdcard/s.png $out/1-launch.png >/dev/null
  # tap the 2nd and 4th bottom tabs (1080x2400 screen)
  adb shell input tap 405 2250; sleep 3
  adb shell screencap -p /sdcard/s.png && adb pull /sdcard/s.png $out/2-tab2.png >/dev/null
  adb shell input tap 945 2250; sleep 4
  adb shell screencap -p /sdcard/s.png && adb pull /sdcard/s.png $out/3-tab4.png >/dev/null
  adb shell input keyevent KEYCODE_BACK; sleep 2
  adb shell dumpsys activity activities | grep -m1 -E 'topResumedActivity|mResumedActivity' >> $out/install.txt || true
  adb logcat -d > $out/logcat-full.txt
  grep -E "FATAL EXCEPTION|AndroidRuntime|Uncaught|chromium.*CONSOLE.*(Error|error)" $out/logcat-full.txt > $out/crashes.txt || true
  grep -E "Ads|UserMessaging|Billing" $out/logcat-full.txt | tail -40 > $out/ads.txt || true
  pidof=$(adb shell pidof $3 || true)
  echo "pid after back: ${pidof:-none}" >> $out/install.txt
  rm -f $out/logcat-full.txt
  echo "== $2: $(wc -l < $out/crashes.txt) crash/console-error lines"
}
check mawaqeet Mawaqeet com.ahmad.mawaqeet
check fitpost FitPost com.ahmad.fitpost
check arkhas Arkhas com.ahmad.arkhas
