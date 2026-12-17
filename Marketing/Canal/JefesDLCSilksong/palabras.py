"""Tiempos por palabra de Voz/p1.mp3 y p2.mp3 -> Voz/palabras.json (para buscar cada "DLC" y la frase a cortar)."""
import os, json, wave, numpy as np
from faster_whisper import WhisperModel
H = os.path.dirname(os.path.abspath(__file__))
m = WhisperModel("small", device="cpu", compute_type="int8")
out = {}
for take in ("p1", "p2"):
    w = wave.open(os.path.join(H, "Voz", take + ".mp3.wav"))
    a = np.frombuffer(w.readframes(w.getnframes()), np.int16).astype(np.float32) / 32768
    segs, _ = m.transcribe(a, language="es", word_timestamps=True, initial_prompt="DLC, Silksong, Blueblood.")
    out[take] = [(round(x.start, 2), round(x.end, 2), x.word.strip()) for s in segs for x in s.words]
json.dump(out, open(os.path.join(H, "Voz", "palabras.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=0)
for take, ws in out.items():
    for i, (a, b, t) in enumerate(ws):
        if "dlc" in t.lower() or "opini" in t.lower() or "ordenar" in t.lower():
            print(take, a, b, " ".join(x[2] for x in ws[max(0, i - 2):i + 3]))
