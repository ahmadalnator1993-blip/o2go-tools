#!/bin/bash
# TrustTalk 1.6 on the emulator: record, live review (look + voice + seek), export, camera again. Screenshots + files.
set -u
out=/tmp/emu/trusttalk; mkdir -p $out
P=com.ahmad.trusttalk
adb install -r apk/TrustTalk.apk > $out/install.txt 2>&1
adb shell pm grant $P android.permission.CAMERA; adb shell pm grant $P android.permission.RECORD_AUDIO
adb logcat -c
adb shell am start -W -n $P/com.ahmad.prompter.MainActivity >> $out/install.txt 2>&1
sleep 15
pid=$(adb shell pidof $P | tr -d '\r')
echo "pid $pid" >> $out/install.txt
adb forward tcp:9222 localabstract:webview_devtools_remote_$pid
python3 .github/scripts/tt_cdp.py $out $P || echo "driver failed" >> $out/steps.txt
for f in $(adb shell run-as $P ls files/rec | tr -d '\r'); do
  case "$f" in *.mp4) adb exec-out run-as $P cat files/rec/$f > $out/$f ;; esac
done
for f in $out/*.mp4; do
  [ -f "$f" ] || continue
  ffprobe -v error -show_entries stream=codec_type,codec_name,width,height,r_frame_rate,duration -of compact "$f" >> $out/probe.txt 2>&1
  ffmpeg -v error -y -ss 1.5 -i "$f" -frames:v 1 -vf scale=270:-1 "${f%.mp4}-frame.jpg"
  ffmpeg -v error -i "$f" -af astats=metadata=1:reset=0 -f null - 2>&1 | grep -E "RMS level dB|Peak level dB" | head -3 >> $out/probe.txt
  echo "-- $(basename $f)" >> $out/probe.txt
  rm -f "$f"
done
adb logcat -d > $out/logcat-full.txt
grep -E "FATAL EXCEPTION|AndroidRuntime|chromium.*CONSOLE" $out/logcat-full.txt > $out/crashes.txt || true
grep -iE "prompter|trusttalk|MediaCodec.*(error|fail)|EGL.*(error|fail)|AudioTrack|MediaPlayer.*error" $out/logcat-full.txt | tail -150 > $out/log.txt || true
rm -f $out/logcat-full.txt
echo "== TrustTalk: $(wc -l < $out/crashes.txt) crash/console lines"
