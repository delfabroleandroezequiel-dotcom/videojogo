"""Review sheets: one labelled frame per timeline item of the preview (revision/hojaN.jpg)."""
import re, subprocess, os
from PIL import Image, ImageDraw, ImageFont
FF = r"C:\Users\delfa\Downloads\ffmpeg.exe"
items = []
for l in open("out_preview/timeline.txt", encoding="utf-8"):
    h, mi, s, d, lab = re.match(r"(\d+):(\d+):([\d.]+)\s+([\d.]+)s\s+(.*)", l.strip()).groups()
    items.append((int(h) * 3600 + int(mi) * 60 + float(s), float(d), lab.strip()))
os.makedirs("revision", exist_ok=True)
font = ImageFont.truetype(r"C:\Windows\Fonts\arialbd.ttf", 20)
thumbs = []
for i, (t, d, lab) in enumerate(items):
    for frac in ((0.2, 0.8) if d > 10 else (0.5,)):
        p = f"revision/f{i:03d}_{int(frac * 10)}.png"
        subprocess.run([FF, "-v", "error", "-y", "-ss", f"{t + d * frac:.2f}", "-i", "out_preview/Trinity_preview.mp4",
                        "-frames:v", "1", "-vf", "scale=320:-1", p])
        im = Image.open(p).convert("RGB"); dr = ImageDraw.Draw(im)
        dr.rectangle((0, 0, 320, 24), fill=(0, 0, 0))
        dr.text((4, 1), f"{int(t // 60)}:{int(t % 60):02d} {lab}", fill=(255, 255, 0), font=font)
        thumbs.append(im)
for k in range(0, len(thumbs), 40):
    chunk = thumbs[k:k + 40]; rows = (len(chunk) + 7) // 8
    sheet = Image.new("RGB", (320 * 8, 180 * rows))
    for j, im in enumerate(chunk):
        sheet.paste(im, ((j % 8) * 320, (j // 8) * 180))
    sheet.save(f"revision/hoja{k // 40 + 1}.jpg", quality=80)
