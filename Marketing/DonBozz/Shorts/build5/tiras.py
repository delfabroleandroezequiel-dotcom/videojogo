"""Tiras de cuadros (cada 0.5 s) de los planos elegidos, para ver donde corta cada uno."""
import os,re,subprocess
from concurrent.futures import ThreadPoolExecutor
H=os.path.dirname(os.path.abspath(__file__)); DL=r"C:\Users\delfa\Downloads"; FF=os.path.join(DL,"ffmpeg.exe")
SRC={}
for l in open(os.path.join(H,"..","..","Trinity","build","sources.sh"),encoding="utf-8"):
    m=re.match(r'^"([A-Z0-9]+)\|(.*?)"?\s*$',l.strip())
    if m: SRC[m[1]]=os.path.join(DL,m[2])
P=[(5,"BEST",625.425),(4,"BEST",618),(62,"E08",711.027),(9,"BEST",452),(65,"R4",928.383),(54,"E09",931.414),(7,"R4",780),(55,"E09",970.753),(47,"E08",1242.525),(1,"R4",925),(31,"FAMILIA",.3),(69,"E08",1191.173),(10,"BEST",457.841),(75,"E06",1328.744),(46,"E12",826),(83,"RITA",20),(64,"E08",728.678),(63,"E08",717.834),(76,"E06",1352.768)]
def f(p):
    n,k,t=p
    subprocess.run([FF,"-v","error","-y","-ss",str(t),"-t","6","-i",SRC[k],"-vf","fps=2,scale=192:108:force_original_aspect_ratio=increase,crop=192:108,tile=12x1","-frames:v","1",f"{H}/hoja/t{n:02d}.png"],check=True)
with ThreadPoolExecutor(3) as ex: list(ex.map(f,P))
a=[]
for n,_,_ in P: a+=["-i",f"{H}/hoja/t{n:02d}.png"]
subprocess.run([FF,"-v","error","-y"]+a+["-filter_complex",f"vstack=inputs={len(P)}",f"{H}/tiras.png"],check=True)
print([p[0] for p in P])
