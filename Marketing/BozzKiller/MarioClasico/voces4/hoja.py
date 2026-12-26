"""Hoja con seek exacto: py hoja.py salida.jpg t0 t1 paso [cols]"""
import subprocess, sys, os
from concurrent.futures import ThreadPoolExecutor
from io import BytesIO
from PIL import Image, ImageDraw
FF=r"C:\Users\delfa\Downloads\ffmpeg.exe"
SRC=os.environ.get("SRC", r"C:\Users\delfa\Desktop\Videojogo\Marketing\BozzKiller\Descargas\G98T8f-IWpc\fuente.mp4")
o,a,b,p=sys.argv[1],*map(float,sys.argv[2:5]); C=int(sys.argv[5]) if len(sys.argv)>5 else 8
T=[round(a+i*p,2) for i in range(int((b-a)/p)+1)]
def g(t): return Image.open(BytesIO(subprocess.run([FF,"-v","error","-ss",str(t),"-i",SRC,"-frames:v","1","-vf","scale=240:-2","-f","image2pipe","-c:v","png","-"],capture_output=True).stdout))
with ThreadPoolExecutor(4) as ex: I=list(ex.map(g,T))
h=I[0].height; S=Image.new("RGB",(240*C,h*((len(I)+C-1)//C)))
for i,(t,im) in enumerate(zip(T,I)):
    ImageDraw.Draw(im).text((3,3),str(t),fill=(255,255,0),stroke_width=2,stroke_fill=(0,0,0)); S.paste(im,(i%C*240,i//C*h))
S.save(o,quality=88)
