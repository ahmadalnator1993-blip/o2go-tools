#!/bin/bash
# TrustTalk Captions: install the minified release build (debug-signed copy), open it, share a video into it, look for crashes.
set -u
out=/tmp/emu/captions; mkdir -p $out
P=com.ahmad.ttcaptions
adb install -r /tmp/captions-release.apk > $out/install.txt 2>&1
adb shell dumpsys package $P | grep -E "versionCode|versionName" >> $out/install.txt
adb logcat -c
adb shell am start -W -n $P/.MainActivity >> $out/install.txt 2>&1
sleep 12; adb exec-out screencap -p > $out/1-start.png
adb shell input keyevent 4; sleep 2; adb exec-out screencap -p > $out/2-after-back.png
echo "pid after back: $(adb shell pidof $P)" >> $out/install.txt
ffmpeg -v error -y -f lavfi -i testsrc=size=540x960:rate=30:duration=4 -f lavfi -i sine=440:duration=4 -c:v libx264 -pix_fmt yuv420p -c:a aac /tmp/t.mp4
adb push /tmp/t.mp4 /sdcard/Movies/t.mp4 >/dev/null
adb shell am broadcast -a android.intent.action.MEDIA_SCANNER_SCAN_FILE -d file:///sdcard/Movies/t.mp4 >/dev/null
sleep 3
id=$(adb shell content query --uri content://media/external/video/media --projection _id | tail -1 | sed 's/.*_id=//' | tr -d '\r')
adb shell am start -W -a android.intent.action.VIEW -t video/mp4 -d content://media/external/video/media/$id --grant-read-uri-permission -n $P/.MainActivity >> $out/install.txt 2>&1
sleep 8; python3 .github/scripts/captions_drive.py $out || echo "driver failed" >> $out/steps.txt
v=$(adb shell ls /sdcard/Movies/TrustTalk/ | tr -d '\r' | grep mp4 | tail -1)
[ -n "$v" ] && adb pull "/sdcard/Movies/TrustTalk/$v" /tmp/out.mp4 >/dev/null && ffprobe -v error -show_entries stream=codec_type,codec_name,width,height,duration -of compact /tmp/out.mp4 > $out/probe.txt && ffmpeg -v error -y -ss 1 -i /tmp/out.mp4 -frames:v 1 -vf scale=270:-1 $out/7-saved-frame.jpg
echo "pid at end: $(adb shell pidof $P)" >> $out/install.txt
adb logcat -d > /tmp/lc.txt; grep -E "FATAL EXCEPTION|AndroidRuntime|chromium.*CONSOLE|ttcaptions.*(Exception|Error)" /tmp/lc.txt | head -80 > $out/crashes.txt
exit 0
