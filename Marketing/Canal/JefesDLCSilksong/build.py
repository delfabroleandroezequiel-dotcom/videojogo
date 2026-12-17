"""Primer corte de "Las 7 peleas del DLC de Silksong" (Bozz Killer). Adaptado del build de JefesOlvidadosSonic.
Cambios: intro con el tráiler, fuentes recortadas (sin logos de los youtubers), cama de música = audio del juego.
Uso: py -3.12 build.py  |  py -3.12 build.py audio"""
import os, sys, json, subprocess
from concurrent.futures import ThreadPoolExecutor
from edl import PARRAFOS, RESPIROS, INTRO, INTRO_AUDIO, MUSICA, TEXTOS

H = os.path.dirname(os.path.abspath(__file__))
FF = r"C:\Users\delfa\Downloads\ffmpeg.exe"
ANTON = "C\\:/Users/delfa/Desktop/Videojogo/Marketing/Recursos/Fuentes/Anton-Regular.ttf"
D = r"C:\Users\delfa\Desktop\Videojogo\Marketing\BozzKiller\Descargas"
FUENTES = {'S': (D + r"\y_038NYC5uM\fuente.mp4", "crop=1760:990:0:0"),
           'H': (D + r"\t_k95EOymRM\fuente.mp4", "crop=1470:827:450:110"),
           'T': (D + r"\trailer\fuente.mp4", None)}
P = os.path.join(H, "parts"); os.makedirs(P, exist_ok=True)
ENC = ["-c:v", "libx264", "-preset", "fast", "-crf", "18", "-pix_fmt", "yuv420p", "-r", "30"]
GAP = 0.35  # silencio entre párrafos
NPAR = 11


def run(a):
    subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y"] + a, check=True)


def esc(s):
    return s.replace("\\", "\\\\").replace(":", "\\:").replace("'", "\u2019").replace("%", "\\%").replace(",", "\\,")


def linea():
    T = json.load(open(os.path.join(H, "Voz", "tiempos.json"), encoding="utf-8"))
    segs, t = [], 0.0
    di = round(sum(x[2] for x in INTRO), 3)
    if di:
        segs.append(dict(tipo='I', t0=0.0, dur=di)); t = di
    resp = {r[0]: r for r in RESPIROS}
    for i in range(1, NPAR + 1):
        if i in resp:
            _, s, a, d = resp[i]
            segs.append(dict(tipo='R', t0=t, dur=d, src=s, ss=a)); t += d
        p = T[i - 1]
        a, b = max(0, p['start'] - 0.05), p['end'] + 0.12
        segs.append(dict(tipo='V', i=i, t0=t, dur=round(b - a + GAP, 3), take=p['take'], a=a, b=b, sent=p['sent']))
        t += b - a + GAP
    return segs, round(t, 3)


def render(job):
    k, s, ss, d = job
    out = os.path.join(P, f"{k:03d}.mp4")
    if os.path.exists(out) and os.path.getmtime(out) > os.path.getmtime(os.path.join(H, "edl.py")):
        return
    f, crop = FUENTES[s]
    vf = (crop + "," if crop else "") + "scale=1920:1080:flags=lanczos,fps=30,setsar=1"
    run(["-ss", str(ss), "-t", str(d), "-i", f, "-vf", vf] + ENC + ["-an", "-t", str(d), out])


def video(segs):
    jobs, k = [], 0
    for g in segs:
        if g['tipo'] == 'I':
            for s, ss, d in INTRO:
                jobs.append((k, s, ss, d)); k += 1
        elif g['tipo'] == 'R':
            jobs.append((k, g['src'], g['ss'], g['dur'])); k += 1
        else:
            shots = PARRAFOS[g['i']]; n = len(shots)
            base = round(g['dur'] / n, 3); acc = 0.0
            for j, (s, ss) in enumerate(shots):
                d = base if j < n - 1 else round(g['dur'] - acc, 3)
                jobs.append((k, s, ss, d)); k += 1; acc += d
    with ThreadPoolExecutor(6) as ex:
        list(ex.map(render, jobs))
    for j in jobs:
        if os.path.getsize(os.path.join(P, f"{j[0]:03d}.mp4")) < 2000:
            raise SystemExit(f"plano vacío {j}")
    with open(os.path.join(P, "list.txt"), "w") as f:
        for j in jobs:
            f.write(f"file '{j[0]:03d}.mp4'\n")
    run(["-f", "concat", "-safe", "0", "-i", os.path.join(P, "list.txt"), "-c", "copy", os.path.join(H, "video_mudo.mp4")])
    json.dump(jobs, open(os.path.join(H, "planos.json"), "w"))


def tramo(f, ss, d, out, fade_in=0.15, fade_out=0.3, vol=0.8):
    run(["-ss", str(ss), "-t", str(d), "-i", f, "-vn", "-af",
         f"aresample=48000,aformat=channel_layouts=stereo,apad=whole_dur={d},afade=t=in:d={fade_in},"
         f"afade=t=out:st={d - fade_out:.3f}:d={fade_out},volume={vol}", "-ac", "2", "-ar", "48000", "-c:a", "pcm_s16le", out])


def audio(segs, total):
    V = os.path.join(H, "Voz")
    ins, fc, n, voz, juego = [], "", 0, [], []
    for g in segs:
        if g['tipo'] == 'V':
            ins += ["-ss", str(g['a']), "-t", str(round(g['b'] - g['a'], 3)), "-i", os.path.join(V, g['take'] + ".mp3")]
            fc += (f"[{n}:a]aresample=48000,aformat=channel_layouts=stereo,apad,atrim=0:{g['dur']},"
                   f"adelay={int(g['t0'] * 1000)}|{int(g['t0'] * 1000)}[v{n}];"); voz.append(f"[v{n}]"); n += 1
        w = os.path.join(P, f"j{len(juego):02d}.wav")
        if g['tipo'] == 'I':
            tramo(FUENTES['T'][0], INTRO_AUDIO, g['dur'], w, 0.3, 0.6, 1.0)
        elif g['tipo'] == 'R':
            tramo(FUENTES[g['src']][0], g['ss'], g['dur'], w)
        else:
            run(["-f", "lavfi", "-i", "anullsrc=r=48000:cl=stereo", "-t", str(g['dur']), "-c:a", "pcm_s16le", w])
        juego.append(w)
    # cama: audio del juego de cada pelea, un wav por tramo, en serie con silencio donde no hay
    T = {g['i']: g for g in segs if g['tipo'] == 'V'}
    cama = []; t = 0.0
    for k, (s, i0, i1, off) in enumerate(MUSICA):
        a = T[i0]['t0']; b = T[i1]['t0'] + T[i1]['dur']
        if a > t + 0.01:
            w = os.path.join(P, f"c{k:02d}s.wav")
            run(["-f", "lavfi", "-i", "anullsrc=r=48000:cl=stereo", "-t", f"{a - t:.3f}", "-c:a", "pcm_s16le", w]); cama.append(w)
        w = os.path.join(P, f"c{k:02d}.wav"); tramo(FUENTES[s][0], off, round(b - a, 3), w, 0.6, 0.6, 1.0); cama.append(w); t = b
    for nombre, lista in (("juego", juego), ("cama", cama)):
        with open(os.path.join(P, nombre + ".txt"), "w") as f:
            for w in lista:
                f.write(f"file '{os.path.basename(w)}'\n")
        run(["-f", "concat", "-safe", "0", "-i", os.path.join(P, nombre + ".txt"), "-c", "copy", os.path.join(P, nombre + ".wav")])
    fc += "".join(voz) + f"amix=inputs={len(voz)}:normalize=0,apad,atrim=0:{total}[voz];"
    ins += ["-i", os.path.join(P, "cama.wav"), "-i", os.path.join(P, "juego.wav")]
    fc += f"[{n}:a]aresample=48000,apad,atrim=0:{total},volume=0.18[mus];"
    fc += f"[{n + 1}:a]aresample=48000,apad,atrim=0:{total}[jue];"
    fc += f"[voz][mus][jue]amix=inputs=3:normalize=0,loudnorm=I=-14:TP=-1:LRA=11,aresample=48000,atrim=0:{total}[a]"
    run(ins + ["-filter_complex", fc, "-map", "[a]", "-c:a", "pcm_s16le", os.path.join(H, "audio.wav")])


def textos(segs):
    T = {g['i']: g for g in segs if g['tipo'] == 'V'}
    f = []
    for i, clave, txt in TEXTOS:
        g = T[i]; s = next(x for x in g['sent'] if clave.lower() in x[2].lower())
        a = round(g['t0'] + (s[1] - g['a']) - 1.6, 2); b = round(a + 2.6, 2)  # el remate suele cerrar la frase
        f.append(f"drawtext=fontfile='{ANTON}':text='{esc(txt)}':fontsize=110:fontcolor=0xFFD23C:borderw=8:bordercolor=black:"
                 f"x=(w-text_w)/2:y=h*0.16:enable='between(t,{a},{b})'")
    return ",".join(f)


if __name__ == "__main__":
    segs, total = linea()
    json.dump(segs, open(os.path.join(H, "linea.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("duración", total)
    if "audio" not in sys.argv[1:]:
        video(segs)
    audio(segs, total)
    run(["-i", os.path.join(H, "video_mudo.mp4"), "-i", os.path.join(H, "audio.wav"), "-filter_complex", f"[0:v]{textos(segs)}[v]",
         "-map", "[v]", "-map", "1:a"] + ENC + ["-c:a", "aac", "-b:a", "192k", "-t", str(total), "-movflags", "+faststart",
         os.path.join(H, "JefesDLCSilksong_PrimerCorte.mp4")])
    print("ok")
