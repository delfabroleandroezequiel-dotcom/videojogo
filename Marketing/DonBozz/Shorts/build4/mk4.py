r"""Shorts A de Don Bozz, lote 4 (2026-12-15): "verdades" de Calamardo, Patricio y Plankton, 8-10 s, Fallen Down debajo.
Frases propias con la voz del canal ("Bozz Killer" seOn15qLHcKLOg5XXTjt, eleven_v3, flow "Don Bozz - Shorts"), tomas en voz/.
Planos de varias fuentes limpias por short (las 4:3 se escalan a 1440x1080, las 16:9 se recortan al centro).
Formato igual a build2/mk2.py: 4:3 al centro 1080x810 sobre el mismo plano desenfocado, subtitulo Georgia Bold arriba.
tail = segundos de Fallen Down sola despues de la ultima palabra (para llegar a 8 s); tempo = atempo de la voz (k2 dura 10.6)."""
import os, sys, subprocess
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "build2"))
from mk2 import HDR, ts, FF, FD, MUS_VOL
DL = r"C:\Users\delfa\Downloads"
D = r"C:\Users\delfa\Desktop\Videojogo\Marketing\DonBozz"
V = lambda n: os.path.join(HERE, "voz", n + ".mp3")
NL = "\\N"
C169 = "crop=1440:1080:240:0"
def g(pat):
    import glob
    r = glob.glob(os.path.join(DL, pat)); assert len(r) == 1, pat; return r[0]
SRC = {
 "sq1": (g("Squilliam Returns - Part 1 *"), ""),
 "sv1": (g("*Squidville-clip1 *"), ""),
 "sv4": (g("*Squidville-clip4 *"), ""),
 "bg6": (g("*Band Geeks   part6 *"), ""),
 "pl":  (os.path.join(DL, "Patricio", "LtVNn6kIDBA.mp4"), C169),
 "pt":  (os.path.join(DL, "Patricio", "uRLmcO5ffVk.mp4"), C169),
 "sca": (g("*Single Cell Anniversary 01 *"), ""),
 "pa1": (g("Plankton’s Army Spongebob (Part 1)*"), ""),
 "kl":  (os.path.join(D, "Plankton", "Plankton_DonBozz.mp4"), C169),
}
S = {
 "Short_A_Calamardo_IbaIgual": dict(voice="c1", tail=0.64, mus=4.0,
   shots=[("sq1", 21.6, 2.4), ("sq1", 11.4, 1.4), ("sq1", 100.0, 2.2), ("sq1", 15.6, 2.8)],
   cards=[(0, 2.5, f"De chico, Calamardo{NL}era el amargado."), (2.5, 5.16, f"De grande entiendes que iba{NL}a trabajar todos los días"),
          (5.16, 6.85, f"a una vida{NL}que no soñó…"), (6.85, 9, "y aun así, iba.")]),
 "Short_A_Calamardo_LeMolestaba": dict(voice="c2", tail=1.0, mus=20.0,
   shots=[("sv1", 70.9, 2.3), ("sv1", 26.3, 1.9), ("sv1", 55.4, 1.5), ("sv1", 100.4, 2.66)],
   cards=[(0, 2.36, f"A Calamardo no le molestaba{NL}Bob Esponja."), (2.36, 5.3, f"Le molestaba ver a alguien feliz,{NL}todos los días,"),
          (5.3, 9, f"con la misma vida{NL}que él odiaba.")]),
 "Short_A_Calamardo_CasaVacia": dict(voice="c3", tail=0.9, mus=36.0,
   shots=[("pl", 144.15, 1.05), ("pl", 145.6, 1.45), ("sq1", 82.0, 1.6), ("sv4", 40.0, 1.7), ("sv1", 60.5, 1.2), ("bg6", 28.5, 1.42)],
   cards=[(0, 2.95, f"Nadie te avisa de chico que{NL}puedes tener talento"), (2.95, 4.1, "y no tener público."),
          (4.1, 6.44, f"Calamardo pasó toda la serie{NL}tocando"), (6.44, 9, "para una casa vacía.")]),
 "Short_A_Patricio_QueSeQueda": dict(voice="p1", tail=0.6, mus=8.0,
   shots=[("pl", 137.0, 2.5), ("pl", 22.6, 1.8), ("pt", 1075.3, 1.5), ("pl", 108.2, 3.04)],
   cards=[(0, 2.55, f"De chico, todos queríamos{NL}un amigo inteligente."), (2.55, 5.72, f"De grande entiendes que lo que{NL}necesitas es un Patricio:"),
          (5.72, 7.08, f"alguien que no{NL}entiende nada…"), (7.08, 9, f"y que igual{NL}se queda.")]),
 "Short_A_Patricio_NuncaPidio": dict(voice="p2", tail=0.8, mus=27.0,
   shots=[("pl", 27.6, 2.6), ("pl", 72.0, 1.3), ("pl", 114.5, 1.6), ("pt", 1024.2, 2.9)],
   cards=[(0, 2.7, f"Patricio nunca le pidió a Bob Esponja{NL}que cambiara."), (2.7, 3.8, "Ni una sola vez."),
          (3.8, 5.02, f"Y de grande{NL}te das cuenta"), (5.02, 9, f"de lo difícil que es{NL}encontrar a alguien así.")]),
 "Short_A_Patricio_LaPaz": dict(voice="p3", tail=0.9, mus=44.0,
   shots=[("pt", 1011.6, 2.0), ("pt", 1092.0, 1.5), ("pt", 1039.5, 1.5), ("pt", 1136.0, 3.42)],
   cards=[(0, 2.1, f"Patricio vive debajo{NL}de una piedra"), (2.1, 3.55, f"y no le debe{NL}nada a nadie."),
          (3.55, 5.5, f"De chico era{NL}el tonto del grupo."), (5.5, 9, f"De grande, es al que{NL}le envidias la paz.")]),
 "Short_A_Plankton_TuEnemigo": dict(voice="k1", tail=0.9, mus=12.0,
   shots=[("pa1", 106.7, 2.1), ("sca", 40.5, 1.7), ("sca", 10.1, 1.8), ("sca", 16.85, 2.74)],
   cards=[(0, 2.15, f"Hay gente que prefiere{NL}ser tu enemigo"), (2.15, 3.9, f"antes que no ser{NL}nadie para ti."),
          (3.9, 6.0, f"Plankton lleva más{NL}de veinte años"), (6.0, 9, f"cruzando la calle{NL}por eso.")]),
 "Short_A_Plankton_UnaPelea": dict(voice="k2", tail=0.0, tempo=1.07, mus=2.0,
   shots=[("kl", 264.35, 2.4), ("kl", 184.1, 1.85), ("kl", 196.25, 2.45), ("kl", 248.5, 1.5), ("pa1", 9.0, 1.74)],
   cards=[(0, 2.6, f"Don Cangrejo y Plankton{NL}eran mejores amigos."), (2.6, 4.34, f"Inventaron la Cangreburger{NL}juntos."),
          (4.34, 6.88, f"Y una sola pelea{NL}que nadie arregló"), (6.88, 10, f"los dejó veinte años{NL}de cada lado de la calle.")]),
 "Short_A_Plankton_NoPuedeGanar": dict(voice="k3", tail=0.6, mus=30.0,
   shots=[("sca", 46.6, 1.9), ("kl", 244.7, 1.6), ("kl", 304.0, 2.0), ("pa1", 32.0, 3.1)],
   cards=[(0, 1.92, "Plankton no puede ganar."), (1.92, 3.58, f"Si un día robara{NL}la fórmula,"),
          (3.58, 5.52, f"se acabaría la única{NL}excusa que tiene"), (5.52, 9, f"para tocarle la puerta{NL}a su viejo amigo.")]),
}


def dur_of(f):
    p = subprocess.run([FF.replace("ffmpeg.exe", "ffprobe.exe"), "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", f],
                       capture_output=True, text=True)
    return float(p.stdout)


def build(name, s, out_dir="../Verdades"):
    tempo = s.get("tempo", 1.0)
    vdur = round(dur_of(V(s["voice"])) / tempo, 3)
    dur = round(vdur + s["tail"], 3)
    sdur = round(sum(d for _, _, d in s["shots"]), 3)
    assert abs(dur - sdur) < 0.05, (name, dur, sdur)
    assert s["mus"] + dur < 57.5, name
    with open(name + ".ass", "w", encoding="utf-8") as f:
        f.write(HDR)
        for t0, t1, txt in s["cards"]:
            f.write(f"Dialogue: 0,{ts(t0)},{ts(min(t1, dur))},Short,,0,0,0,,{txt}\n")
    ins, fc = [], ""
    for i, (k, t, d) in enumerate(s["shots"]):
        src, crop = SRC[k]
        ins += ["-ss", str(t), "-t", str(d + 0.2), "-i", src]
        pre = (crop + ",") if crop else ""
        fc += f"[{i}:v]{pre}scale=1440:1080,setsar=1,fps=60,trim=0:{d},setpts=PTS-STARTPTS[v{i}];"
    n = len(s["shots"])
    fc += "".join(f"[v{i}]" for i in range(n)) + f"concat=n={n}:v=1:a=0[cv];"
    fc += ("[cv]split=2[fg][bg];[bg]scale=-2:1920,crop=1080:1920,boxblur=28:2,eq=brightness=-0.18:saturation=0.8[bgb];"
           f"[fg]scale=1080:810[fgs];[bgb][fgs]overlay=0:(H-h)/2,subtitles={name}.ass,format=yuv420p,trim=0:{dur}[vout];")
    ins += ["-i", V(s["voice"])]
    at = f"atempo={tempo}," if tempo != 1.0 else ""
    fc += f"[{n}:a]aresample=48000,aformat=channel_layouts=stereo,{at}afade=t=out:st={vdur - 0.05:.3f}:d=0.05,apad[voz];"
    ins += ["-ss", f"{s['mus']:.3f}", "-t", str(dur + 0.5), "-i", FD]
    fc += (f"[{n + 1}:a]aresample=48000,aformat=channel_layouts=stereo,volume={MUS_VOL},afade=t=in:d=0.15,"
           f"afade=t=out:st={dur - 0.35:.3f}:d=0.35[mus];"
           f"[voz][mus]amix=inputs=2:normalize=0:duration=longest,loudnorm=I=-14:TP=-1:LRA=11,aresample=48000,atrim=0:{dur}[aout]")
    subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y"] + ins + ["-filter_complex", fc, "-map", "[vout]", "-map", "[aout]",
                    "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-r", "60", "-c:a", "aac", "-b:a", "192k",
                    "-movflags", "+faststart", "-t", str(dur), os.path.join(out_dir, name + ".mp4")], check=True)
    print("ok", name, dur)


if __name__ == "__main__":
    os.chdir(HERE)
    for nm in (sys.argv[1:] or S):
        build(nm, S[nm])
