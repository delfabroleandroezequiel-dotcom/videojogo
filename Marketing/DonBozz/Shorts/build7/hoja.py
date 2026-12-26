"""Hoja de planos candidatos del lote 7: cada fila = un plano, cuadros a +0, +1, +2 y +3 s."""
import os, re, subprocess, sys
from PIL import Image, ImageDraw
H = os.path.dirname(os.path.abspath(__file__)); DL = r"C:\Users\delfa\Downloads"; FF = os.path.join(DL, "ffmpeg.exe")
SRC = {}
for d in ("BrianMoser", "Simpson", "Chavo"):
    for l in open(os.path.join(H, "..", "..", d, "build", "sources.sh"), encoding="utf-8"):
        m = re.match(r'^"([A-Z0-9]+)\|(.*?)"?\s*$', l.strip())
        if m: SRC[m[1]] = os.path.join(DL, m[2])
C = {
 "brian": [("R07",232),("R01",777),("R01",1209.5),("R01",118.5),("EV",1193.4),("EV",1032.2),("EV",1051.2),("R12",952.7),("R12",883.8),("FAN",20),("HB",145.4),("HB",265),("HB",427.1),("BEBE",199.6),("BEBE",212.2),("EV",1065.9),("EV",1220.5),("TL",1534.5)],
 "homero": [("SUENO",6),("SUENO",12),("SUENO",72),("SUENO",102),("APU",72),("APU",78),("APU",96),("APU",135),("LECH",19),("LECH",31),("MAG",88),("MAG",92),("MAG",96),("MAG",236),("MAG",330),("MAG",334),("MAGH",175),("MAGH",198),("MAG",402),("MAG",410),("REN",29.5),("REN",64)],
 "chavo": [("NAV",788),("NAV",802),("NAV",810),("NAV",825),("NAV",840),("NAV",862),("NAV2",335),("NAV2",375),("NAV2",426),("NAV2",322),("NAV2",280),("RAT",80),("RAT",160),("RAT",240),("RAT",275),("RAT",305),("RAT",340),("RAT",640),("RAT",660),("RAT",780),("RAT",800),("RAT",810)],
}
if __name__ == "__main__":
    os.chdir(H)
    for n, L in C.items():
        W, Hh = 240, 150; R = (len(L) + 1) // 2; sheet = Image.new("RGB", (W * 8 + 20, Hh * R)); dr = ImageDraw.Draw(sheet)
        for i, (k, t) in enumerate(L):
            for j in range(4):
                subprocess.run([FF, "-v", "error", "-y", "-ss", str(t + j), "-i", SRC[k], "-frames:v", "1", "-vf", "scale=240:135:force_original_aspect_ratio=decrease,pad=240:135:-1:-1", "hoja/_t.png"])
                x = (i % 2) * (W * 4 + 20) + j * W; y = i // 2 * Hh
                sheet.paste(Image.open("hoja/_t.png"), (x, y + 15))
                if j == 0: dr.text((x + 3, y + 1), f"{k} {t}", fill=(255, 255, 0))
        sheet.save(f"hoja/{n}.jpg", quality=88)
