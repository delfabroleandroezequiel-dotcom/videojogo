"""Build the Don Bozz Trinity video from edl.txt (copied from the Homero build, 2026-12-08).

Trinity additions:
  SUB|<offset>|<dur>|<text>               Spanish subtitle inside the current CLIP (clips in English)

EDL lines (fields separated by '|', '#' comments):
  NARR|<take>|<para>[|pad=<s>][|bg=SEP]   narration paragraph; following SHOT lines fill its length
  SHOT|<src>|<start>|<nominal>            a picture shot (no audio)
  TXT|<phrase in narration>|<text to show>[|dur]   kinetic text, timed to the phrase (current NARR)
  CTXT|<offset>|<text>[|dur]              kinetic text at offset inside the current CLIP / card
  CLIP|<src>|<start>|<end>[|vol=<x>]      clip with its original audio, no narration
  SEP|<dur>[|<text>]                      grain separator (optional centered text)
  CARD|<kind>|<dur>                       placa | tesis | proximo
  MEME|<src>|<t>|<dur>|<caption>          freeze frame on black with caption
  COUNT|<value or off>                    attempts counter shown from the next item on
Usage: py build.py [--preview]  (preview = 540p, fast)
"""
import difflib
import os
import re
import subprocess
import sys
import unicodedata

B = os.path.dirname(os.path.abspath(__file__))
SCR = os.path.dirname(B)
DL = r"C:\Users\delfa\Downloads"
FF = os.path.join(DL, "ffmpeg.exe")
PROJ = r"C:\Users\delfa\Desktop\Videojogo\Marketing\DonBozz\Trinity"
VOZ = os.path.join(PROJ, "Voz")
WORDS = os.path.join(SCR, "words")
TRACKS = {  # same Undertale set as the Calamardo long video; base level -27 dB
    "snowdin": os.path.join(DL, "Snowdin Town [vYyLL9QstbI].mp3"),
    "ruins": os.path.join(DL, "005. Ruins (UNDERTALE Soundtrack) - Toby Fox [oHZDWwW6iXs].mp3"),  # Trinity: más oscuro
    "home": os.path.join(DL, "012. Home (UNDERTALE Soundtrack) - Toby Fox [0UkRqMFMZic].mp3"),
    "fallen": os.path.join(DL, "Fallen Down [qH5hM1ILuFQ].mp3"),
    "memory": os.path.join(DL, "Memory [-PuXRXftkDA].mp3"),
}
FPS = 30
PREVIEW = "--preview" in sys.argv
W, H = (960, 540) if PREVIEW else (1920, 1080)
OUT = os.path.join(B, "out_preview" if PREVIEW else "out")
SEP_COLOR = "0x2b1a0e"
CREAM = "0xF6E8D0"

# ---------------------------------------------------------------- sources
SRC = {}
with open(os.path.join(B, "sources.sh"), encoding="utf-8") as fh:
    for line in fh:
        m = re.match(r'^"([A-Z0-9]+)\|(.*)"?\s*$', line.strip())
        if m:
            SRC[m.group(1)] = os.path.join(DL, m.group(2).rstrip('"'))

# active picture area of each source (ffmpeg cropdetect, 2026-11-18)
CROP = {}  # all Dexter sources are full 16:9
_DIM = {}


def dims(src):
    if src not in _DIM:
        if src in CROP:
            w, h = CROP[src][:2]
        else:
            r = subprocess.run([os.path.join(DL, "ffprobe.exe"), "-v", "error", "-select_streams", "v:0", "-show_entries",
                                "stream=width,height", "-of", "csv=p=0", SRC[src]], capture_output=True, text=True)
            w, h = map(int, r.stdout.strip().split(",")[:2])
        _DIM[src] = (w, h)
    return _DIM[src]


# zoom-crop inside the active area to cut channel watermarks (w, h, x, y as fractions; w == h keeps the aspect)
MM = (0.82, 0.82, 0.18, 0.18)  # Master Movies: logo arriba a la izquierda
PP = (0.86, 0.86, 0.02, 0.02)  # Paramount+/Showtime: logo abajo a la derecha
WM = {k: MM for k in ("E01", "E03", "E04", "E05", "E06", "E08", "E09", "E10", "E12")}
WM.update({k: PP for k in ("CENA", "MUERTE", "RITA", "FAMILIA", "R4", "BEST", "RIT", "METRO", "CLUE")})


def base_crop(src):
    out = ""
    if src in CROP:
        w, h, x, y = CROP[src]
        out = f"crop={w}:{h}:{x}:{y},"
    if src in WM:
        w, h, x, y = WM[src]
        out += f"crop=trunc(iw*{w}/2)*2:trunc(ih*{h}/2)*2:trunc(iw*{x}):trunc(ih*{y}),"
    return out


def is_wide(src):
    w, h = dims(src)
    return w / h > 1.6


def frame_filter(src):
    pre = base_crop(src)
    if is_wide(src):
        return (f"{pre}scale={W}:{H}:force_original_aspect_ratio=increase:flags=lanczos,crop={W}:{H},"
                f"setsar=1,fps={FPS},format=yuv420p")
    fw = H * 4 // 3
    return (f"{pre}fps={FPS},setsar=1,split[a][b];"
            f"[a]scale={W}:{H}:force_original_aspect_ratio=increase,crop={W}:{H},boxblur=24:2,eq=brightness=-0.13[bg];"
            f"[b]scale={fw}:{H}:flags=lanczos[fg];[bg][fg]overlay={(W - fw) // 2}:0,format=yuv420p")


# ---------------------------------------------------------------- narration alignment
def norm(s):
    s = unicodedata.normalize("NFD", s.lower())
    s = "".join(c for c in s if unicodedata.category(c) != "Mn")
    return re.findall(r"[a-z0-9ñ]+", s)


def load_words(path):
    out = []
    with open(path, encoding="utf-8") as fh:
        for line in fh:
            p = line.rstrip("\n").split("\t")
            if len(p) == 3:
                for tok in norm(p[2]):
                    out.append((float(p[0]), float(p[1]), tok))
    return out


TAKES = {}  # take -> dict(paras=[(start,end)], tokens per para, mapping)


def align_take(n):
    with open(os.path.join(VOZ, f"toma{n}.txt"), encoding="utf-8") as fh:
        paras = [p.strip() for p in fh.read().split("\n\n") if p.strip()]
    words = load_words(os.path.join(WORDS, f"toma{n}.words.tsv"))
    script, owner = [], []
    for i, p in enumerate(paras):
        for t in norm(p):
            script.append(t)
            owner.append(i)
    sm = difflib.SequenceMatcher(None, script, [w[2] for w in words], autojunk=False)
    smap = {}
    for a, b, size in sm.get_matching_blocks():
        for k in range(size):
            smap[a + k] = b + k

    def t_of(idx, end=False):  # time of script token idx (interpolate if unmatched)
        if idx in smap:
            w = words[smap[idx]]
            return w[1] if end else w[0]
        lo = max([k for k in smap if k < idx], default=None)
        hi = min([k for k in smap if k > idx], default=None)
        if lo is None:
            return words[smap[hi]][0]
        if hi is None:
            return words[smap[lo]][1]
        a, b = words[smap[lo]][1], words[smap[hi]][0]
        return a + (b - a) * (idx - lo) / (hi - lo)

    spans = []
    for i in range(len(paras)):
        idxs = [k for k, o in enumerate(owner) if o == i]
        spans.append([t_of(idxs[0]), t_of(idxs[-1], end=True)])
    # cut points: the quietest spot of the real audio around each paragraph boundary
    import numpy as np
    raw = subprocess.run([FF, "-v", "error", "-i", os.path.join(VOZ, f"toma{n}.mp3"), "-ac", "1", "-ar", "16000",
                          "-f", "f32le", "-"], capture_output=True, check=True).stdout
    au = np.frombuffer(raw, dtype=np.float32)
    hop = 160  # 10 ms
    env = np.sqrt(np.convolve(au[: len(au) // hop * hop].reshape(-1, hop).astype(np.float64).__pow__(2).mean(1),
                              np.ones(6) / 6, mode="same"))
    dur = len(au) / 16000

    def quietest(a, b):
        i0, i1 = max(0, int(a * 100)), min(len(env) - 1, int(b * 100))
        if i1 <= i0:
            return (a + b) / 2
        seg = env[i0:i1 + 1]
        lo = seg.min()
        # middle of the run of near-minimum frames
        idx = np.where(seg <= lo * 1.5 + 1e-5)[0]
        return (i0 + (idx[0] + idx[-1]) / 2) / 100

    cuts = []
    for i in range(len(spans) - 1):
        e, s = spans[i][1], spans[i + 1][0]
        a, b = min(e, s) - 0.30, max(e, s) + 0.30
        cuts.append(quietest(a, b))
    starts = [max(0.0, spans[0][0] - 0.12)] + cuts
    ends = cuts + [min(dur, spans[-1][1] + 0.35)]
    # trim long silences at the edges of each piece (keep ~0.08 s)
    for i in range(len(spans)):
        a, b = starts[i], ends[i]
        ia, ib = int(a * 100), int(b * 100)
        seg = env[ia:ib]
        thr = max(env.max() * 0.04, 1e-4)
        loud = np.where(seg > thr)[0]
        if len(loud):
            a2 = (ia + loud[0]) / 100 - 0.08
            b2 = (ia + loud[-1]) / 100 + 0.12
            a, b = max(a, a2), min(b, b2)
        spans[i] = [a, b]
    TAKES[n] = dict(paras=paras, spans=spans, script=script, owner=owner, t_of=t_of)


def phrase_time(take, para, phrase):
    tk = TAKES[take]
    toks = norm(phrase)
    idxs = [k for k, o in enumerate(tk["owner"]) if o == para]
    seq = [tk["script"][k] for k in idxs]
    for j in range(len(seq) - len(toks) + 1):
        if seq[j:j + len(toks)] == toks:
            return tk["t_of"](idxs[j]) - tk["spans"][para][0]
    raise SystemExit(f"phrase not found in toma{take} p{para + 1}: {phrase}")


# ---------------------------------------------------------------- parse EDL
items = []
cur = None
for raw in open(os.path.join(B, "edl.txt"), encoding="utf-8"):
    line = raw.split("#", 1)[0].strip()
    if not line:
        continue
    f = line.split("|")
    k = f[0]
    opts = dict(x.split("=", 1) for x in f if "=" in x and not x.startswith("phrase"))
    if k == "NARR":
        cur = dict(kind="NARR", take=int(f[1]), para=int(f[2]) - 1, pad=float(opts.get("pad", 0.35)),
                   bg=opts.get("bg"), shots=[], txt=[])
        items.append(cur)
    elif k == "SHOT":
        # start "cont" = keep playing the same source from where its previous shot/clip ended (no visible cut)
        # optional at=<phrase>: the shot starts exactly when the narration says that phrase
        cur["shots"].append((f[1] + ("*" if len(f) > 4 and f[4] == "freeze" else ""),
                             None if f[2] == "cont" else float(f[2]), float(f[3]), opts.get("at")))
    elif k == "SFX":
        # SFX|<file in Downloads>|<offset s inside the current item>|<volume>
        cur.setdefault("sfx", []).append((f[1], float(f[2]), float(f[3]) if len(f) > 3 else 1.0))
    elif k == "TXT":
        cur["txt"].append((f[1], f[2], float(f[3]) if len(f) > 3 else 2.6))
    elif k == "SUB":
        cur.setdefault("subs", []).append((float(f[1]), float(f[2]), f[3]))
    elif k == "CTXT":
        cur["txt"].append((float(f[1]), f[2], float(f[3]) if len(f) > 3 else 2.6))
    elif k == "CLIP":
        cur = dict(kind="CLIP", src=f[1], s=float(f[2]), e=float(f[3]), vol=float(opts.get("vol", 1.0)), txt=[],
                   pic=opts.get("pic"))  # pic=SEP: keep the clip's audio over a dark card (no picture)
        items.append(cur)
    elif k == "SEP":
        cur = dict(kind="SEP", dur=float(f[1]), text=f[2] if len(f) > 2 else "", txt=[])
        items.append(cur)
    elif k == "CARD":
        cur = dict(kind="CARD", card=f[1], dur=float(f[2]), txt=[])
        items.append(cur)
    elif k == "MEME":
        cur = dict(kind="MEME", src=f[1], t=float(f[2]), dur=float(f[3]), cap=f[4] if len(f) > 4 else "", txt=[])
        items.append(cur)
    elif k == "MUSIC":
        items.append(dict(kind="MUSIC", track=f[1]))
    elif k == "COUNT":
        items.append(dict(kind="COUNT", value=f[1], phrase=f[2] if len(f) > 2 else None,
                          narr=cur if cur is not None and cur["kind"] == "NARR" else None))
    else:
        raise SystemExit("bad line: " + line)

for n in sorted({it["take"] for it in items if it["kind"] == "NARR"}):
    align_take(n)

# ---------------------------------------------------------------- timeline
t = 0.0
for it in items:
    if it["kind"] in ("COUNT", "MUSIC"):
        if it.get("phrase"):
            nr = it["narr"]
            it["t0"] = nr["t0"] + phrase_time(nr["take"], nr["para"], it["phrase"])
        else:
            it["t0"] = t
        continue
    if it["kind"] == "NARR":
        a, b = TAKES[it["take"]]["spans"][it["para"]]
        it["a"], it["b"] = a, b
        it["dur"] = (b - a) + it["pad"]
    elif it["kind"] == "CLIP":
        it["dur"] = it["e"] - it["s"]
    it["t0"] = t
    f0 = round(t * FPS)
    t += it["dur"]
    it["frames"] = round(t * FPS) - f0
TOTAL = t
print(f"total {TOTAL:.1f}s = {int(TOTAL // 60)}:{TOTAL % 60:04.1f}")

# ---------------------------------------------------------------- render segments
os.makedirs(os.path.join(OUT, "seg"), exist_ok=True)
FONT = "C\\:/Windows/Fonts/georgiab.ttf"


def run(args):
    r = subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y"] + args, capture_output=True, text=True)
    if r.returncode:
        raise SystemExit(r.stderr[-2000:])


def enc(frames):
    return ["-frames:v", str(frames), "-an", "-c:v", "libx264", "-preset", "veryfast" if not PREVIEW else "ultrafast",
            "-crf", "18", "-pix_fmt", "yuv420p", "-r", str(FPS)]


def esc(s):
    return s.replace("\\", "\\\\").replace(":", "\\:").replace("'", "\u2019").replace(",", "\\,").replace("%", "\\%")


def sep_src(frames):
    return ["-f", "lavfi", "-i", f"color=c={SEP_COLOR}:s={W}x{H}:r={FPS}"]


def sep_vf(extra=""):
    return f"noise=alls=14:allf=t,vignette=PI/4{extra},format=yuv420p"


def dtext(text, size, y, start=0.0, fade=0.4, color=CREAM):
    s = size * H // 1080
    return (f",drawtext=fontfile='{FONT}':text='{esc(text)}':fontsize={s}:fontcolor={color}:"
            f"x=(w-text_w)/2:y={y}:alpha='if(lt(t,{start}),0,min(1,(t-{start})/{fade}))'")


# ---------------------------------------------------------------- shots without the sources' own fast cuts
# The recaps (and the TV scenes) cut every ~1 s. Under narration we only play stretches with no internal cut:
# if the stretch at the wanted time is too short, look ahead in the same scene for a longer one; if there is
# none, play the longest one found and hold its last frame. Cuts then happen only between our own shots (≥ ~4 s).
CUTS, BLACKS = {}, {}
MIN_PLAN = 4.0
HOLD_OK = 1.5      # a clean stretch this long is played and then held, instead of jumping elsewhere
LOOKAHEAD = 10.0   # how far ahead (s) we may jump in the same source when the stretch is shorter


def cuts_of(src):
    if src not in CUTS:
        p = os.path.join(B, "cortes", src + ".txt")
        pb = os.path.join(B, "cortes", src + ".negro.txt")
        if not os.path.exists(pb):
            os.makedirs(os.path.dirname(p), exist_ok=True)
            r = subprocess.run([FF, "-hide_banner", "-i", SRC[src], "-an", "-vf",
                                "scale=320:-1,blackdetect=d=0.15:pix_th=0.12,select='gt(scene,0.3)',showinfo",
                                "-f", "null", "-"], capture_output=True, text=True)
            with open(p, "w") as fh:
                fh.write("\n".join(re.findall(r"pts_time:([0-9.]+)", r.stderr)))
            with open(pb, "w") as fh:
                fh.write("\n".join(f"{x} {y}" for x, y in
                                   re.findall(r"black_start:([0-9.]+) black_end:([0-9.]+)", r.stderr)))
        blacks = [tuple(map(float, l.split())) for l in open(pb) if l.strip()]
        cuts = [float(x) for x in open(p).read().split()] + [x for ab in blacks for x in ab]
        CUTS[src], BLACKS[src] = sorted(cuts), blacks
    return CUTS[src]


def next_cut(cuts, t):
    return next((c for c in cuts if c > t + 0.05), 1e9)


def unblack(src, t):
    for (a, b) in BLACKS[src]:
        if a - 0.1 <= t < b:
            return b + 0.1
    return t


MIN_STRETCH = 2.0  # source shots shorter than this are skipped under narration (no freezes, ever)


def clean_shot(src, st, frames):
    """[(start, frames, play_frames)] covering `frames` with moving footage only: chain the source's own shots
    that last >= MIN_STRETCH, skipping the shorter ones, moving forward through the scene. Short shots (<= 3.5 s)
    play as they are. Returns (pieces, end position)."""
    cuts = cuts_of(src)
    out, left, p = [], frames, unblack(src, st)
    while left > 0:
        p = unblack(src, p)
        start, length = p, next_cut(cuts, p) - p - 0.05
        if length < MIN_STRETCH:  # skip ahead to the next stretch that is long enough
            for c in [c for c in cuts if p < c < p + 60]:
                a2 = unblack(src, c + 0.05)
                ln = next_cut(cuts, a2) - a2 - 0.05
                if ln >= MIN_STRETCH:
                    start, length = a2, ln
                    break
            else:
                length = left / FPS  # nothing found: play straight through
        n = min(left, max(1, round(length * FPS)))
        sliver = left - n
        if 0 < sliver < round(MIN_STRETCH * FPS):  # don't leave a sliver for the next piece
            if n - (round(MIN_STRETCH * FPS) - sliver) >= round(MIN_STRETCH * FPS):
                n = left - round(MIN_STRETCH * FPS)  # shorten this one so the last piece gets a full 2 s
            else:
                n = left  # too short to split: let it run on
        out.append((round(start, 3), n, n))
        left -= n
        p = start + n / FPS + 0.05
    return out, p


segs = []
k = 0
LAST = {}  # source -> where it stopped playing (for "cont" shots)
for it in items:
    kind = it["kind"]
    if kind in ("COUNT", "MUSIC"):
        continue
    if kind == "NARR" and it["shots"]:
        shots = it["shots"]
        tot = sum(s[2] for s in shots)
        # frame where each shot ends: next shot's phrase anchor if it has one, else by nominal weight
        bounds, acc = [], 0.0
        for j in range(len(shots)):
            acc += shots[j][2]
            nxt = shots[j + 1][3] if j + 1 < len(shots) else None
            if nxt:
                bounds.append(round((phrase_time(it["take"], it["para"], nxt) - 0.08) * FPS))
            else:
                bounds.append(round(it["frames"] * acc / tot))
        bounds[-1] = it["frames"]
        f_prev = 0
        for j, (src, st, nom, _at) in enumerate(shots):
            f_end = bounds[j]
            if st is None:
                st = LAST[src.rstrip("*")]
            if src.endswith("*"):
                segs.append(("SHOT", src, round(st, 3), f_end - f_prev, f_end - f_prev))
            else:
                pieces, LAST[src] = clean_shot(src, st, f_end - f_prev)
                for (s0, n, play) in pieces:
                    segs.append(("SHOT", src, s0, n, play))
            f_prev = f_end
        continue
    if kind == "CLIP":
        LAST[it["src"]] = it["e"]
    if False:
        pass
    elif kind == "NARR":
        bg = it["bg"] or "SEP"
        if bg.startswith("SEP:"):
            segs.append(("SEPT", bg[4:], 0, it["frames"]))
        else:
            segs.append(("SEP", "", 0, it["frames"]) if bg == "SEP" else ("CARD", bg, 0, it["frames"]))
    elif kind == "CLIP" and it.get("pic") == "SEP":
        segs.append(("SEP", "", 0, it["frames"]))
    elif kind == "CLIP":
        segs.append(("SHOT", it["src"], it["s"], it["frames"]))
    elif kind == "SEP":
        segs.append(("SEPT", it["text"], 0, it["frames"]))
    elif kind == "CARD":
        segs.append(("CARD", it["card"], 0, it["frames"]))
    elif kind == "MEME":
        segs.append(("MEME", (it["src"], it["t"], it["cap"]), 0, it["frames"]))

# visible shots: join segments that continue the same source without a jump, list each run's length
runs, fr = [], 0
for (kind, a, st, frames, *_p) in segs:
    cont = (runs and kind == "SHOT" and runs[-1][1] == a and not str(a).endswith("*")
            and abs(runs[-1][2] + runs[-1][3] / FPS - st) < 0.15)
    if cont:
        runs[-1][3] += frames
    else:
        runs.append([fr, a, st, frames])
    fr += frames
with open(os.path.join(OUT, "planos.txt"), "w", encoding="utf-8") as fh:
    for (f0, a, st, frames) in runs:
        flag = "  <-- CORTO" if frames < 3 * FPS else ""
        fh.write(f"{int(f0 / FPS // 60)}:{f0 / FPS % 60:05.2f}  {frames / FPS:6.2f}s  {a}@{st}{flag}\n")
if "--planos" in sys.argv:
    print(open(os.path.join(OUT, "planos.txt"), encoding="utf-8").read())
    raise SystemExit

files = []
for i, (kind, a, st, frames, *pl) in enumerate(segs):
    play = pl[0] if pl else frames
    out = os.path.join(OUT, "seg", f"{i:04d}.mp4")
    files.append(out)
    if frames <= 0:
        raise SystemExit(f"segment {i} has {frames} frames")
    sig = f"{kind}|{a}|{st}|{frames}|{play}|{W}|" + (base_crop(str(a[0] if kind == "MEME" else a).rstrip("*")) if kind in ("SHOT", "MEME") else "")
    sigf = out + ".sig"
    if os.path.exists(out) and os.path.exists(sigf) and open(sigf, encoding="utf-8").read() == sig:
        continue
    if kind == "SHOT" and a.endswith("*"):  # freeze frame with a slow push-in
        src = a[:-1]
        png = out + ".png"
        run(["-ss", f"{st:.3f}", "-i", SRC[src], "-frames:v", "1", png])
        zf = f"zoompan=z='1+0.06*on/{frames}':x='iw/2-iw/zoom/2':y='ih/2-ih/zoom/2':d={frames}:s={W}x{H}:fps={FPS}"
        fl = frame_filter(src).replace(f"fps={FPS},", "")
        run(["-loop", "1", "-i", png, "-filter_complex", fl + "," + zf + ",format=yuv420p"] + enc(frames) + [out])
    elif kind == "SHOT":
        hold = f",trim=end_frame={play},tpad=stop_mode=clone:stop={frames - play}" if play < frames else ""
        run(["-ss", f"{st:.3f}", "-i", SRC[a], "-filter_complex", frame_filter(a) + hold] + enc(frames) + [out])
    elif kind == "SEP":
        run(sep_src(frames) + ["-vf", sep_vf()] + enc(frames) + [out])
    elif kind == "SEPT":
        run(sep_src(frames) + ["-vf", sep_vf(dtext(a, 84, "(h-text_h)/2", 0.15) if a else "")] + enc(frames) + [out])
    elif kind == "CARD":
        if a == "placa":
            vf = sep_vf(dtext("Don Bozz", 120, "h/2-150*h/1080", 0.1) + dtext("presenta", 64, "h/2+10*h/1080", 0.45))
        elif a == "tesis":
            vf = sep_vf(dtext("Por qué Homero sigue en la planta", 84, "190*h/1080", 0.1, color="0xE8B04B")
                        + dtext("1.  Renunció una vez y fue feliz", 64, "420*h/1080", 1.2)
                        + dtext("2.  Volvió por Maggie", 64, "560*h/1080", 3.4)
                        + dtext("3.  La condena ahora tiene una cara", 64, "700*h/1080", 5.8))
        elif a == "proximo":
            vf = sep_vf(dtext("Próximo video", 60, "h/2-170*h/1080", 0.1, color="0xE8B04B")
                        + dtext("Bob Esponja", 120, "h/2-80*h/1080", 0.3)
                        + dtext("Patricio Estrella", 84, "h/2+90*h/1080", 0.9))
        else:
            raise SystemExit("unknown card " + a)
        run(sep_src(frames) + ["-vf", vf] + enc(frames) + [out])
    elif kind == "MEME":
        src, tt, cap = a
        png = out + ".png"
        run(["-ss", f"{tt:.3f}", "-i", SRC[src], "-frames:v", "1", "-vf", base_crop(src) + "scale=-2:" + str(H * 62 // 100), png])
        vf = (f"[0][1]overlay=(W-w)/2:{H * 8 // 100},noise=alls=10:allf=t" +
              (dtext(cap, 72, f"h-{H * 22 // 100}", 0.0, fade=0.01) if cap else "") + ",format=yuv420p")
        run(["-f", "lavfi", "-i", f"color=c=black:s={W}x{H}:r={FPS}", "-loop", "1", "-i", png,
             "-filter_complex", vf] + enc(frames) + [out])
    with open(sigf, "w", encoding="utf-8") as fh:
        fh.write(sig)
    if i % 20 == 0:
        print(f"  seg {i}/{len(segs)}", flush=True)

with open(os.path.join(OUT, "list.txt"), "w", encoding="utf-8") as fh:
    for p in files:
        fh.write(f"file '{p}'\n")
run(["-f", "concat", "-safe", "0", "-i", os.path.join(OUT, "list.txt"), "-c", "copy", os.path.join(OUT, "video.mp4")])

# ---------------------------------------------------------------- subtitles (kinetic text + counter)
def ts(x):
    x = max(0.0, x)
    return f"{int(x // 3600)}:{int(x % 3600 // 60):02d}:{x % 60:05.2f}"


ass = [
    "[Script Info]", "ScriptType: v4.00+", f"PlayResX: 1920", f"PlayResY: 1080", "WrapStyle: 0",
    "ScaledBorderAndShadow: yes", "", "[V4+ Styles]",
    "Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, "
    "Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, "
    "MarginV, Encoding",
    "Style: Kin,Georgia,96,&H00D0E8F6,&H00D0E8F6,&H00101010,&H96000000,1,0,0,0,100,100,0,0,1,5,3,2,140,140,120,1",
    "Style: Cnt,Georgia,62,&H00D0E8F6,&H00D0E8F6,&H00101010,&H96000000,1,0,0,0,100,100,0,0,1,4,2,7,60,60,48,1",
    "Style: Sub,Georgia,58,&H00FFFFFF,&H00FFFFFF,&H00000000,&H96000000,1,0,0,0,100,100,0,0,1,4,1,2,160,160,70,1",
    "", "[Events]", "Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text",
]


def kinetic(t0, text, dur):
    words = text.split()
    step = 0.11
    for j in range(len(words)):
        s = t0 + j * step
        e = t0 + (j + 1) * step if j < len(words) - 1 else t0 + dur
        vis = " ".join(words[:j + 1])
        hid = " ".join(words[j + 1:])
        body = "{\\fad(0,250)}" if j == len(words) - 1 else ""
        body += vis + ("{\\alpha&HFF&} " + hid if hid else "")
        ass.append(f"Dialogue: 0,{ts(s)},{ts(e)},Kin,,0,0,0,,{body}")


count_val, count_t = None, 0.0
counter_spans = []
for it in items:
    if it["kind"] == "MUSIC":
        continue
    if it["kind"] == "COUNT":
        if count_val is not None:
            counter_spans.append((count_t, it["t0"], count_val))
        count_val = None if it["value"] == "off" else it["value"]
        count_t = it["t0"]
        continue
    for (off, dur, text) in it.get("subs", []):
        ass.append(f"Dialogue: 0,{ts(it['t0'] + off)},{ts(it['t0'] + off + dur)},Sub,,0,0,0,,{text}")
    for (key, text, dur) in it["txt"]:
        if it["kind"] == "NARR":
            off = key if isinstance(key, float) else phrase_time(it["take"], it["para"], key)
        else:
            off = key
        kinetic(it["t0"] + off, text, dur)
if count_val is not None:
    counter_spans.append((count_t, TOTAL, count_val))
for (a, b, v) in counter_spans:
    pop = "{\\fscx130\\fscy130\\t(0,220,\\fscx100\\fscy100)}"
    ass.append(f"Dialogue: 1,{ts(a)},{ts(b)},Cnt,,0,0,0,,{pop}Pelos de Homero: {v}")
with open(os.path.join(OUT, "textos.ass"), "w", encoding="utf-8-sig") as fh:
    fh.write("\n".join(ass) + "\n")

# ---------------------------------------------------------------- audio
inputs, fc, labels = [], [], []
AF = "aresample=48000,aformat=sample_fmts=fltp:channel_layouts=stereo"
quiet = []  # spans where the music ducks harder (clips with dialogue)
for it in items:
    if it["kind"] == "NARR":
        inputs += ["-i", os.path.join(VOZ, f"toma{it['take']}.mp3")]
        n = inputs.count("-i") - 1
        d = it["b"] - it["a"]
        fc.append(f"[{n}:a]atrim={it['a']:.3f}:{it['b']:.3f},asetpts=PTS-STARTPTS,{AF},"
                  f"afade=t=in:d=0.02,afade=t=out:st={d - 0.04:.3f}:d=0.04,volume=1.15,"
                  f"adelay={int(it['t0'] * 1000)}:all=1[n{n}]")
        labels.append(f"[n{n}]")
    elif it["kind"] == "CLIP":
        inputs += ["-ss", f"{it['s']:.3f}", "-t", f"{it['dur']:.3f}", "-i", SRC[it["src"]]]
        n = len([x for x in inputs if x == "-i"]) - 1
        fc.append(f"[{n}:a]{AF},afade=t=in:d=0.06,afade=t=out:st={it['dur'] - 0.12:.3f}:d=0.12,"
                  f"volume={it['vol']},adelay={int(it['t0'] * 1000)}:all=1[c{n}]")
        labels.append(f"[c{n}]")
        quiet.append((it["t0"], it["t0"] + it["dur"]))
for it in items:  # one-shot sound effects (SFX lines)
    for (fname, off, vol) in it.get("sfx", []):
        inputs += ["-i", os.path.join(DL, fname)]
        n = inputs.count("-i") - 1
        fc.append(f"[{n}:a]{AF},volume={vol},adelay={int((it['t0'] + off) * 1000)}:all=1[s{n}]")
        labels.append(f"[s{n}]")
# music: one track per block (MUSIC cues in the EDL), looped inside its block, like the Calamardo mix
cues = [it for it in items if it["kind"] == "MUSIC"]
mlabels = []
for j, cue in enumerate(cues):
    if cue["track"] == "off":
        continue
    a = cue["t0"]
    b = cues[j + 1]["t0"] if j + 1 < len(cues) else TOTAL
    seg = b - a
    inputs += ["-stream_loop", "-1", "-i", TRACKS[cue["track"]]]
    n = inputs.count("-i") - 1
    fin = 0.01 if a < 0.5 else 1.5
    fout = 3.0 if b >= TOTAL - 0.5 else 2.0
    fc.append(f"[{n}:a]{AF},atrim=0:{seg:.3f},asetpts=PTS-STARTPTS,afade=t=in:d={fin},"
              f"afade=t=out:st={max(0, seg - fout):.3f}:d={fout},adelay={int(a * 1000)}:all=1[m{j}]")
    mlabels.append(f"[m{j}]")
    print(f"  música {ts(a)}-{ts(b)}  {cue['track']}")
duck = "+".join(f"between(t,{a - 0.3:.2f},{b + 0.3:.2f})" for a, b in quiet) or "0"
fc.append("".join(mlabels) + f"amix=inputs={len(mlabels)}:normalize=0:duration=longest,apad=whole_dur={TOTAL:.3f},"
          f"atrim=0:{TOTAL:.3f},volume='if({duck},0.018,0.045)':eval=frame[mus]")
labels.append("[mus]")
fc.append("".join(labels) + f"amix=inputs={len(labels)}:normalize=0:duration=longest,"
          f"apad=whole_dur={TOTAL:.3f},atrim=0:{TOTAL:.3f},alimiter=limit=0.95[aout]")
fcfile = os.path.join(OUT, "audio_fc.txt")
with open(fcfile, "w", encoding="utf-8") as fh:
    fh.write(";\n".join(fc))
run(inputs + ["-/filter_complex", fcfile, "-map", "[aout]", "-c:a", "pcm_s16le", os.path.join(OUT, "audio.wav")])

# ---------------------------------------------------------------- final
final = os.path.join(OUT, "Trinity_preview.mp4" if PREVIEW else "Trinity_DonBozz.mp4")
os.makedirs(os.path.join(OUT, "fonts"), exist_ok=True)
for fnt in ("georgia.ttf", "georgiab.ttf"):
    dst = os.path.join(OUT, "fonts", fnt)
    if not os.path.exists(dst):
        with open(os.path.join(r"C:\Windows\Fonts", fnt), "rb") as a, open(dst, "wb") as b2:
            b2.write(a.read())
cwd = os.getcwd()
os.chdir(OUT)
run(["-i", "video.mp4", "-i", "audio.wav", "-vf", "subtitles=textos.ass:fontsdir=fonts",
     "-map", "0:v", "-map", "1:a", "-c:v", "libx264", "-preset", "ultrafast" if PREVIEW else "medium",
     "-crf", "28" if PREVIEW else "18", "-profile:v", "high", "-pix_fmt", "yuv420p",
     "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-t", f"{TOTAL:.3f}", final])
os.chdir(cwd)
# timeline dump for review
with open(os.path.join(OUT, "timeline.txt"), "w", encoding="utf-8") as fh:
    for it in items:
        if it["kind"] in ("COUNT", "MUSIC"):
            continue
        lab = it["kind"] + (f" t{it['take']} p{it['para'] + 1}" if it["kind"] == "NARR" else
                            f" {it.get('src', it.get('card', ''))}")
        fh.write(f"{ts(it['t0'])}  {it['dur']:6.2f}s  {lab}\n")
print("OK", final)
