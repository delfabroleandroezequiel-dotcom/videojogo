#!/bin/bash
# Une la imagen original con la mezcla en inglés (build/mix.raw de mix.py) y normaliza a -14 LUFS.
# Imagen: "0,78" y "0,58" pasan a "0.78" / "0.58" (se borra la coma con delogo y se dibuja el punto,
# que es la cabeza cuadrada de la coma: x 844-906, y 638-685). Tiempos medidos cuadro a cuadro.
FF=/c/Users/delfa/Downloads/ffmpeg.exe
cd "$(dirname "$0")/.."
EN="between(t,227.19,229.67)+between(t,234.82,237.30)"
"$FF" -v error -y -i fuente/original.mp4 -f f32le -ar 44100 -ac 2 -i build/mix.raw \
  -vf "delogo=x=834:y=630:w=82:h=104:enable='$EN',drawbox=x=844:y=638:w=62:h=47:color=white:t=fill:enable='$EN'" \
  -map 0:v -map 1:a -c:v libx264 -preset slow -crf 18 -pix_fmt yuv420p \
  -af "loudnorm=I=-14:TP=-1.5:LRA=11" -ar 48000 -c:a aac -b:a 192k -shortest -movflags +faststart \
  MaleniaHongo_EN.mp4
