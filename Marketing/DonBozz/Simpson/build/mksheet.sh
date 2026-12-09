#!/bin/bash
# mksheet.sh <id> <step_s> [start] [dur] -> sheets/<id>_<start>.jpg
B="$(dirname "$0")"; F=/c/Users/delfa/Downloads/ffmpeg.exe; P=/c/Users/delfa/Downloads/ffprobe.exe
id=$1; step=$2; st=${3:-0}
src="C:/Users/delfa/Downloads/$(grep "^\"$id|" "$B/sources.sh" | cut -d'|' -f2 | tr -d '"')"
dur=${4:-$($P -v error -show_entries format=duration -of csv=p=0 "$src")}
n=$(awk -v d=$dur -v s=$step 'BEGIN{print int(d/s)+1}'); rows=$(( (n+5)/6 ))
"$F" -v error -y -ss $st -t $dur -i "$src" -vf "fps=1/$step,scale=320:180:force_original_aspect_ratio=decrease,pad=320:180:(ow-iw)/2:(oh-ih)/2,drawtext=fontfile=/Windows/Fonts/arial.ttf:text='$id %{eif\:t+$st\:d}':x=3:y=3:fontsize=16:fontcolor=yellow:box=1:boxcolor=black,tile=6x$rows" -frames:v 1 -q:v 4 "$B/sheets/${id}_$st.jpg"
