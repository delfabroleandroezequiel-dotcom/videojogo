#!/bin/bash
# Arma Gigantes_PrimerCorte.mp4 desde plan.txt + Voz/tiempos.txt. Correr desde esta carpeta.
set -e
FF=/c/Users/delfa/Downloads/ffmpeg.exe
FP=/c/Users/delfa/Downloads/ffprobe.exe
FONT="../../Recursos/Fuentes/Anton-Regular.ttf"
DL=C:/Users/delfa/Downloads
declare -A MUS=([Y]="C:/Users/delfa/Downloads/SonicOST/S1_SpringYard.mp3" [E]="C:/Users/delfa/Downloads/SonicOST/S2_EmeraldHill.mp3" [R]="C:/Users/delfa/Downloads/SonicOST/S1_Boss.mp3" [B]="C:/Users/delfa/Downloads/SonicOST/S2_Boss.mp3" [D]="C:/Users/delfa/Downloads/SonicOST/SK_Doomsday.mp3" [F]="C:/Users/delfa/Downloads/SonicOST/S3_FinalBoss.mp3" [M]="C:/Users/delfa/Downloads/SonicOST/ImHere_Instrumental [jeFjj2b9TAU].mp3")   # temas originales, bajos y en escalada de ritmo
calc() { awk "BEGIN{printf \"%.3f\", $1}"; }
t=$(awk -F"|" "{s=\$2+\$3} END{printf \"%.3f\", s}" tmp/music.txt)
# Música: tramos seguidos con la misma pista; cada tramo arranca el tema desde el principio.
awk -F'|' '{ if ($1!=prev) { if (NR>1) print prev"|"start"|"(s+0); prev=$1; start=$2; s=0 } s+=$3 } END { print prev"|"start"|"s }' tmp/music.txt > tmp/music_runs.txt
inputs=(); filt=""; k=0
while IFS='|' read -r m st d; do
  [[ "$m" == "0" ]] && continue
  # en loop: los temas clásicos duran ~2 min
  inputs+=(-stream_loop -1 -i "${MUS[$m]}"); ms=$(awk "BEGIN{printf \"%d\", $st*1000}")
  filt="$filt[$k:a]atrim=0:$d,asetpts=PTS-STARTPTS,aresample=48000,aformat=channel_layouts=stereo,afade=t=in:d=1.2,afade=t=out:st=$(calc "$d-1.5"):d=1.5,adelay=${ms}|${ms}[m$k];"; k=$((k+1))
done < tmp/music_runs.txt
mix=""; for ((i=0;i<k;i++)); do mix="$mix[m$i]"; done
"$FF" -v error -y "${inputs[@]}" -filter_complex "${filt}${mix}amix=inputs=$k:normalize=0,apad,atrim=0:$t[out]" -map "[out]" -c:a pcm_s16le tmp/music.wav

./mix.sh
echo listo
