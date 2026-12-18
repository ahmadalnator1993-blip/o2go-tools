#!/bin/bash
# Placeholder 9:16 episodes until the real AI episodes are generated.
set -e
OUT=${1:-media}
FONT=/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf
mk(){ sid=$1; name=$2; c1=$3; c2=$4; mkdir -p $OUT/$sid
 for i in $(seq 1 10); do
  f=$OUT/$sid/e$i.mp4
  ffmpeg -y -loglevel error -f lavfi -i "gradients=s=540x960:c0=$c1:c1=$c2:x0=0:y0=0:x1=540:y1=960:d=16:speed=0.02,format=yuv420p" \
   -f lavfi -i "anullsrc=r=44100:cl=mono" -t 16 \
   -vf "drawtext=fontfile=$FONT:text='$name':fontcolor=white:fontsize=64:x=(w-tw)/2:y=h*0.36,drawtext=fontfile=$FONT:text='EPISODE $i':fontcolor=white@0.9:fontsize=44:x=(w-tw)/2:y=h*0.46,drawtext=fontfile=$FONT:text='PLACEHOLDER':fontcolor=white@0.55:fontsize=26:x=(w-tw)/2:y=h*0.53,drawtext=fontfile=$FONT:text='%{eif\:t\:d}s':fontcolor=white@0.6:fontsize=28:x=(w-tw)/2:y=h*0.80" \
   -c:v libx264 -preset veryfast -crf 34 -r 24 -g 48 -c:a aac -b:a 24k -shortest -movflags +faststart $f
  ffmpeg -y -loglevel error -ss 2 -i $f -frames:v 1 -vf scale=270:480 -q:v 6 $OUT/$sid/e$i.jpg
 done; }
mk anbar AMBER 0xC77A1E 0x1a2d4a
mk sahr "SON-IN-LAW" 0x9B1B3A 0x12060a
mk aqd "1-YEAR CONTRACT" 0xB0456E 0x2a3570
