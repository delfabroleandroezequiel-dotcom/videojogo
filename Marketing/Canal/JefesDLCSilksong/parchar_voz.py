"""Arregla la voz sin regenerarla: reemplaza cada "DLC" por el "de ele cé" grabado aparte (Voz/dlc.mp3)
y corta la frase de la opinión al final del aviso. Lee Voz/p*_orig.mp3, escribe Voz/p*.mp3."""
import os, json, subprocess, numpy as np
H = os.path.dirname(os.path.abspath(__file__)); V = os.path.join(H, "Voz")
FF = r"C:\Users\delfa\Downloads\ffmpeg.exe"; SR = 44100


def leer(f):
    r = subprocess.run([FF, "-v", "error", "-i", f, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True)
    return np.frombuffer(r.stdout, np.float32).copy()


def escribir(x, f):
    subprocess.run([FF, "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-", "-c:a", "libmp3lame", "-b:a", "192k", f],
                   input=x.astype(np.float32).tobytes(), check=True)


def rms(x):
    return float(np.sqrt(np.mean(x ** 2)) + 1e-9)


def valle(x, t, ancho=0.10):
    """Punto de menor energía (ventanas de 10 ms) cerca de t: corte limpio entre palabras."""
    w = int(0.01 * SR); c = int(t * SR); a = max(0, c - int(ancho * SR)); b = min(len(x) - w, c + int(ancho * SR))
    mejor = min(range(a, b, w // 2), key=lambda i: rms(x[i:i + w]))
    return mejor + w // 2


def fundir(a, b, n=int(0.012 * SR)):
    r = np.linspace(0, 1, n, dtype=np.float32)
    return np.concatenate([a[:-n], a[-n:] * (1 - r) + b[:n] * r, b[n:]])


REEMPLAZAR_DLC = False  # 2026-12-14: el usuario prefirió el "DLC" original, lo acomoda él
clip = leer(os.path.join(V, "dlc.mp3"))
# dos tomas del "de ele cé" (tiempos de alineación de ElevenLabs): la del medio de frase y la del final
DLC = {'medio': clip[valle(clip, 0.345, 0.015):valle(clip, 0.89, 0.015)], 'final': clip[valle(clip, 1.465, 0.015):]}
PW = json.load(open(os.path.join(V, "palabras.json"), encoding="utf-8"))
for take in ("p1", "p2"):
    x = leer(os.path.join(V, take + "_orig.mp3")); cortes = []
    for a, b, t in PW[take]:
        if REEMPLAZAR_DLC and "dlc" in t.lower():
            # Whisper corta la palabra antes de tiempo cuando sigue una coma: ahí el final se busca más adelante,
            # si no queda la cola del DLC viejo (Whisper la oye como "sí")
            ia = valle(x, a + 0.02, 0.025)
            ib = valle(x, b + 0.1, 0.08) if t.endswith(",") else valle(x, b, 0.035)
            nuevo = DLC['medio']  # el corte 'final' arrastraba el "el" de antes (Whisper lo oye)
            nuevo = nuevo * (rms(x[ia:ib]) / rms(nuevo))
            cortes.append((ia, ib, nuevo))
    if take == "p1":  # "Y para ordenarlas no usé mi opinión: usé la de los que ya las pasaron." (fin del aviso)
        w = PW[take]; i = next(k for k, p in enumerate(w) if p[2].lower().startswith("ordenarlas")) - 3  # "peleas."
        fin = next(p for p in w[i:] if p[2].lower().startswith("pasaron"))
        cortes.append((valle(x, w[i][1], 0.06), valle(x, fin[1] + 0.05, 0.08), np.zeros(0, np.float32)))
    cortes.sort(key=lambda c: c[0]); out, pos = [], 0
    for ia, ib, nuevo in cortes:
        out.append(x[pos:ia]); out.append(nuevo); pos = ib
    out.append(x[pos:])
    y = out[0]
    for seg in out[1:]:
        y = fundir(y, seg) if len(seg) > 600 and len(y) > 600 else np.concatenate([y, seg])
    escribir(y, os.path.join(V, take + ".mp3"))
    print(take, len(cortes), "cambios", round(len(x) / SR, 2), "->", round(len(y) / SR, 2), "s")
