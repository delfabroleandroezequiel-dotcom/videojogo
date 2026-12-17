"""Voz/p1.mp3, p2.mp3 -> Voz/tiempos.json: un párrafo por tramo entre pausas >0.8 s, con frases (inicio, fin, texto) y palabras."""
import os, json, wave, subprocess, numpy as np
from faster_whisper import WhisperModel
H = os.path.dirname(os.path.abspath(__file__)); FF = r"C:\Users\delfa\Downloads\ffmpeg.exe"
m = WhisperModel("small", device="cpu", compute_type="int8")
out = []
for take in ("p1", "p2"):
    f = os.path.join(H, "Voz", take + ".mp3"); w16 = f + ".wav"
    subprocess.run([FF, "-v", "error", "-y", "-i", f, "-ac", "1", "-ar", "16000", w16], check=True)
    w = wave.open(w16); a = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(np.float32) / 32768
    segs, _ = m.transcribe(a, language="es", word_timestamps=True, initial_prompt="Silksong, Blueblood, Abersham, Plasmalax, Dreadclaw, Plasmidia, Pharloom Bay.")
    words = [(x.start, x.end, x.word.strip()) for s in segs for x in s.words]
    pars, cur = [], []
    for wd in words:
        if cur and wd[0] - cur[-1][1] > 0.8:
            pars.append(cur); cur = []
        cur.append(wd)
    pars.append(cur)
    for p in pars:
        sent, s = [], []
        for wd in p:
            s.append(wd)
            if wd[2][-1:] in ".?!…":
                sent.append([round(s[0][0], 2), round(s[-1][1], 2), " ".join(x[2] for x in s)]); s = []
        if s: sent.append([round(s[0][0], 2), round(s[-1][1], 2), " ".join(x[2] for x in s)])
        out.append(dict(take=take, start=round(p[0][0], 2), end=round(p[-1][1], 2), sent=sent))
json.dump(out, open(os.path.join(H, "Voz", "tiempos.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
for i, p in enumerate(out, 1):
    print(i, p['take'], p['start'], p['end'], p['sent'][0][2][:50], "...", p['sent'][-1][2][-40:])
