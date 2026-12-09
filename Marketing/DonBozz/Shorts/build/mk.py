# mk.py name src audio_start audio_dur "vs-ve,vs-ve,..." "t0|t1|text;;..."
import sys, subprocess
name, src, a0, ad, vsegs, cards = sys.argv[1:7]
FF = r"C:\Users\delfa\Downloads\ffmpeg.exe"
def ts(x):
    h=int(x//3600); m=int(x%3600//60); s=x-h*3600-m*60; return f"{h}:{m:02d}:{s:05.2f}"
hdr = """[Script Info]
ScriptType: v4.00+
PlayResX: 1080
PlayResY: 1920
WrapStyle: 0
ScaledBorderAndShadow: yes

[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: Short,Georgia,84,&H00D0E8F6,&H00D0E8F6,&H00000000,&H96000000,1,0,0,0,100,100,0,0,1,6,3,8,70,70,330,1

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
"""
with open(name+".ass","w",encoding="utf-8") as f:
    f.write(hdr)
    for c in cards.split(";;"):
        t0,t1,txt=c.split("|"); f.write(f"Dialogue: 0,{ts(float(t0))},{ts(float(t1))},Short,,0,0,0,,{txt}\n")
fc=""; cat=""
segs=[s.split("-") for s in vsegs.split(",")]
for i,(s,e) in enumerate(segs):
    fc+=f"[0:v]trim={s}:{e},setpts=PTS-STARTPTS,fps=60[v{i}];"; cat+=f"[v{i}]"
ad=float(ad)
fc+=f"{cat}concat=n={len(segs)}:v=1:a=0[cv];"
fc+=f"[1:a]afade=t=in:d=0.04,afade=t=out:st={ad-0.12:.3f}:d=0.12[ca];"
fc+="[cv]crop=1440:1080:240:0,split=2[fg][bg];[bg]scale=-2:1920,crop=1080:1920,boxblur=28:2,eq=brightness=-0.18:saturation=0.8[bgb];"
fc+=f"[fg]scale=1080:810[fgs];[bgb][fgs]overlay=0:(H-h)/2,subtitles={name}.ass:fontsdir=fonts,format=yuv420p,trim=0:{ad}[vout]"
cmd=[FF,"-hide_banner","-loglevel","warning","-y","-i",src,"-ss",a0,"-t",str(ad),"-i",src,"-filter_complex",fc,"-map","[vout]","-map","[ca]",
     "-c:v","libx264","-preset","medium","-crf","18","-c:a","aac","-b:a","192k","-movflags","+faststart",name+".mp4"]
subprocess.run(cmd,check=True); print("ok",name)
