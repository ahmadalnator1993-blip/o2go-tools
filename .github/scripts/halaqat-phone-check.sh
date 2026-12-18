#!/bin/bash
# Halaqat on the emulator: launch, open an episode by deep link, open a locked episode, open the rewards tab.
set -u
out=/tmp/emu/halaqat; mkdir -p $out
P=com.techevo.halaqat
shot(){ adb shell screencap -p /sdcard/s.png && adb pull /sdcard/s.png $out/$1.png >/dev/null; }
adb install -r /tmp/apk/Halaqat-debug.apk > $out/install.txt 2>&1
adb logcat -c
adb shell am start -W -n $P/.MainActivity >> $out/install.txt 2>&1
sleep 25; shot 1-home
adb shell am start -W -a android.intent.action.VIEW -d "halaqat://series/anbar?ep=1" $P >> $out/install.txt 2>&1
sleep 12; shot 2-episode1
adb shell input swipe 540 1700 540 500 250; sleep 8; shot 3-swipe-ep2
adb shell am start -W -a android.intent.action.VIEW -d "halaqat://series/sahr?ep=4" $P >> $out/install.txt 2>&1
sleep 8; shot 4-locked-ep4
adb shell input keyevent KEYCODE_BACK; sleep 2
adb shell am start -W -a android.intent.action.VIEW -d "halaqat://rewards" $P >> $out/install.txt 2>&1
sleep 5; shot 5-rewards
adb shell dumpsys activity activities | grep -m1 -E 'topResumedActivity|mResumedActivity' >> $out/install.txt || true
adb logcat -d > $out/logcat-full.txt
grep -E "FATAL EXCEPTION|AndroidRuntime|Uncaught|chromium.*CONSOLE.*(Error|error)" $out/logcat-full.txt > $out/crashes.txt || true
grep -E "Ads|UserMessaging|Billing|chromium" $out/logcat-full.txt | tail -60 > $out/log.txt || true
rm -f $out/logcat-full.txt
echo "== Halaqat: $(wc -l < $out/crashes.txt) crash/console-error lines"
