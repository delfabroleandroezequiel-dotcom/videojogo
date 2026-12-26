"""Hoja de planos candidatos para los shorts de Trinity: un cuadro por plano, con fuente y segundo."""
import re, os, subprocess, sys
H=os.path.dirname(os.path.abspath(__file__)); T=os.path.join(H,"..","..","Trinity","build"); DL=r"C:\Users\delfa\Downloads"; FF=os.path.join(DL,"ffmpeg.exe")
SRC={}
for l in open(os.path.join(T,"sources.sh"),encoding="utf-8"):
    m=re.match(r'^"([A-Z0-9]+)\|(.*?)"?\s*$',l.strip())
    if m: SRC[m[1]]=os.path.join(DL,m[2])
P=[]
for l in open(os.path.join(T,"out","planos.txt"),encoding="utf-8"):
    m=re.match(r'\S+\s+([\d.]+)s\s+([A-Z0-9]+)@([\d.]+)',l)
    if m and m[2] in SRC and m[2] not in("CENA","RESU") and float(m[1])>=1.9 and (m[2],m[3]) not in [(a,b) for a,b,_ in P]: P.append((m[2],m[3],float(m[1])))
os.chdir(os.path.join(H,"hoja"))
for f in os.listdir("."): os.remove(f)
for i,(k,t,d) in enumerate(P):
    lab=f"{i+1}  {k} {float(t):.0f}s"
    subprocess.run([FF,"-v","error","-y","-ss",str(float(t)+min(d/2,1.5)),"-i",SRC[k],"-frames:v","1","-vf",f"scale=384:216:force_original_aspect_ratio=increase,crop=384:216,drawtext=fontfile='C\\:/Windows/Fonts/arialbd.ttf':text='{lab}':x=6:y=6:fontsize=22:fontcolor=yellow:box=1:boxcolor=black@0.7",f"{i:03d}.png"],check=True)
subprocess.run([FF,"-v","error","-y","-i","%03d.png","-vf","tile=6x7:padding=4","../hoja%d.jpg"],check=True)
for i,p in enumerate(P): print(i+1,*p)
