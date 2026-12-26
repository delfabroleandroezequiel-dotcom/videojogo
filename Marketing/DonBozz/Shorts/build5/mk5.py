r"""Shorts A de Don Bozz, lote 5 (2026-12-22): reflexiones de Trinity, 8-10 s, Fallen Down debajo. Formato de build4/mk4.py.
Tiempos de split, shots y cards en segundos de la toma original; la voz va a tempo 0.95 con una pausa en cada split.
shots = (fuente, segundo, centro horizontal 0-1, hasta que segundo de la toma)."""
import os, re, sys, subprocess
from concurrent.futures import ThreadPoolExecutor
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(H, "..", "build2"))
from mk2 import HDR, ts, FF, FD, MUS_VOL
SRC = {}
for l in open(os.path.join(H, "..", "..", "Trinity", "build", "sources.sh"), encoding="utf-8"):
    m = re.match(r'^"([A-Z0-9]+)\|(.*?)"?\s*$', l.strip())
    if m: SRC[m[1]] = os.path.join(r"C:\Users\delfa\Downloads", m[2])
TEMPO, MIN, TAIL = 0.95, 8.2, 0.6
E = 99
S = {
 "LaPregunta": dict(v="t1", split=[(2.38, .4), (4.58, .4)], mus=4,
   shots=[("BEST", 625.45, .42, 2.38), ("BEST", 618.1, .45, 4.58), ("E08", 711.1, .64, E)],
   cards=[(0, r"Dexter pudo matar\Na Trinity"), (1.46, "muchas veces."), (2.38, r"No lo hizo porque\Nquería saber una cosa:"), (4.58, r"si un monstruo\Npuede tener familia.")]),
 "ElVecino": dict(v="t2", split=[(2.78, .5), (4.54, .3)], mus=20,
   shots=[("BEST", 453.4, .6, 1.88), ("R4", 928.45, .4, 4.54), ("E09", 931.5, .4, E)],
   cards=[(0, r"Todos en el barrio\Nadmiraban"), (1.78, "a Arthur Mitchell."), (2.78, r"Los únicos que\Nle tenían miedo"), (4.54, r"eran los que\Nvivían con él.")]),
 "LaMesa": dict(v="t3", split=[(2.66, .4), (4.94, .4)], mus=36,
   shots=[("R4", 781.2, .4, 2.66), ("E09", 973.3, .4, 4.94), ("E08", 1242.6, .42, E)],
   cards=[(0, r"Una familia perfecta no es\Nla que nunca discute."), (2.66, r"A veces, si nadie\Ndiscute en la mesa,"), (4.94, r"es porque todos\Ntienen miedo.")]),
 "ElEscudo": dict(v="t4", split=[(2.0, .4), (3.14, .4)], mus=8,
   shots=[("R4", 925.0, .6, 2.0), ("FAMILIA", 3.0, .5, 3.14), ("E08", 1191.3, .42, E)],
   cards=[(0, r"Trinity no tenía\Nuna familia."), (2.0, r"Tenía una coartada."), (3.14, r"Y los que vivían en esa casa\Nlo sabían mejor que nadie.")]),
 "LaDemora": dict(v="t5", split=[(1.75, .4), (4.37, .4)], mus=27,
   shots=[("BEST", 457.9, .5, 1.6), ("E06", 1328.85, .65, 4.37), ("E12", 826.1, .44, 5.66), ("RITA", 20.0, .5, E)],
   cards=[(0, r"Dexter creyó\Nque tenía tiempo."), (1.75, r"Que podía aprender\Nde Trinity"), (3.22, "y matarlo después."), (4.37, r"Ese “después”\Nle costó a Rita.")]),
 "ElEspejo": dict(v="t6", split=[(2.49, .4), (4.75, .4)], mus=44,
   shots=[("E08", 728.8, .5, 2.49), ("E08", 717.9, .64, 4.75), ("E06", 1352.85, .4, E)],
   cards=[(0, r"Lo que más asusta\Nde Trinity"), (1.46, "no es lo que hace."), (2.49, r"Es que Dexter lo mira\Ny, por un rato,"), (4.75, r"quiere ser como él.")]),
}
def crop(k, cx):
    y, h = (.18, .82) if re.match(r"E\d", k) else (.02, .86)  # logo arriba izq / abajo der
    return f"crop=trunc(ih*{h}*4/3/2)*2:trunc(ih*{h}/2)*2:'min(max(iw*{cx}-ow/2,0),iw-ow)':trunc(ih*{y})"
def build(n):
    s = S[n]; name = "Short_A_Trinity_" + n; voz = f"voz/{s['v']}.mp3"
    vd = float(subprocess.run([FF.replace("ffmpeg.exe", "ffprobe.exe"), "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", voz], capture_output=True, text=True).stdout)
    mp = lambda t: t / TEMPO + sum(p if t > a else p / 2 if t == a else 0 for a, p in s["split"])
    vout = vd / TEMPO + sum(p for _, p in s["split"])
    dur = round(max(vout + TAIL, MIN) * 60) / 60
    T = lambda t: dur if t >= vd else round(mp(t) * 60) / 60
    with open(name + ".ass", "w", encoding="utf-8") as f:
        f.write(HDR)
        c = s["cards"]
        for i, (t, x) in enumerate(c):
            f.write(f"Dialogue: 0,{ts(T(t) if t else 0)},{ts(T(c[i+1][0]) if i + 1 < len(c) else dur)},Short,,0,0,0,,{x}\n")
    ins, fc, prev, N = [], "", 0, len(s["shots"])
    for i, (k, t, cx, end) in enumerate(s["shots"]):
        d = T(end) - prev; prev = T(end); print(n, k, t, round(d, 2))
        ins += ["-ss", str(t), "-t", str(d + .3), "-i", SRC[k]]
        fc += f"[{i}:v]{crop(k, cx)},scale=1440:1080:flags=lanczos,setsar=1,fps=60,trim=0:{d:.4f},setpts=PTS-STARTPTS[v{i}];"
    fc += "".join(f"[v{i}]" for i in range(N)) + f"concat=n={N}:v=1:a=0[cv];"
    fc += ("[cv]split=2[fg][bg];[bg]scale=-2:1920,crop=1080:1920,boxblur=28:2,eq=brightness=-0.18:saturation=0.8[bgb];"
           f"[fg]scale=1080:810[fgs];[bgb][fgs]overlay=0:(H-h)/2,subtitles={name}.ass,format=yuv420p,trim=0:{dur}[vo];")
    ins += ["-i", voz, "-ss", str(s["mus"]), "-t", str(dur + .5), "-i", FD]
    cuts = [0] + [a for a, _ in s["split"]] + [vd]; P = len(cuts) - 1
    fc += f"[{N}:a]aresample=48000,aformat=channel_layouts=stereo,asplit={P}" + "".join(f"[p{i}]" for i in range(P)) + ";"
    for i in range(P):
        L = cuts[i+1] - cuts[i]; pad = s["split"][i][1] if i < P - 1 else 0
        fc += f"[p{i}]atrim={cuts[i]}:{cuts[i+1]},asetpts=PTS-STARTPTS,afade=t=in:d=0.01,afade=t=out:st={L-.03:.3f}:d=0.03,atempo={TEMPO},apad=pad_dur={pad}[q{i}];"
    fc += "".join(f"[q{i}]" for i in range(P)) + f"concat=n={P}:v=0:a=1,apad[voz];"
    fc += (f"[{N+1}:a]aresample=48000,aformat=channel_layouts=stereo,volume={MUS_VOL},afade=t=in:d=0.15,afade=t=out:st={dur-.35:.3f}:d=0.35[mus];"
           f"[voz][mus]amix=inputs=2:normalize=0:duration=longest,loudnorm=I=-14:TP=-1:LRA=11,aresample=48000,atrim=0:{dur}[ao]")
    subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y"] + ins + ["-filter_complex", fc, "-map", "[vo]", "-map", "[ao]", "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-r", "60",
                    "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-t", str(dur), f"../Verdades/{name}.mp4"], check=True)
    return n, round(dur, 2), round(vout, 2)
if __name__ == "__main__":
    os.chdir(H)
    with ThreadPoolExecutor(2) as ex:
        for r in ex.map(build, sys.argv[1:] or S): print("ok", *r)
