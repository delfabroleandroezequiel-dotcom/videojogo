#!/bin/bash
# uso: bajar.sh Nombre anim jobid  -> assets/external/Chars/PixelLab/InterioresNix/Nombre/anim_i.png
cd C:/Users/delfa/Desktop/Videojogo
out=assets/external/Chars/PixelLab/InterioresNix/$1; mkdir -p $out
start=0; [ "$2" = walk ] && start=1
n=0
for i in $(seq $start 16); do
  code=$(curl -sS -o "$out/tmp.png" -w "%{http_code}" "https://api.pixellab.ai/mcp/images/$3/download?index=$i")
  [ "$code" != 200 ] && break
  mv "$out/tmp.png" "$out/$2_$n.png"; n=$((n+1))
done
rm -f "$out/tmp.png"; echo "$1 $2 $n frames"
