# Busca el desfase exacto entre un tramo del original (doblaje latino) y el clip en inglés
# correlacionando la pista sin voz de ambos (música y efectos del show son los mismos).
import subprocess,numpy as np,sys
FF=r"C:\Users\delfa\Downloads\ffmpeg.exe";SR=8000
def load(p,a=None,b=None):
    cmd=[FF,"-v","error"]+(["-ss",str(a),"-to",str(b)] if a is not None else [])+["-i",p,"-ac","1","-ar",str(SR),"-f","f32le","-"]
    return np.frombuffer(subprocess.run(cmd,capture_output=True).stdout,np.float32)
def env(x):
    h=SR//100; e=np.array([np.sqrt(np.mean(x[i:i+h]**2)) for i in range(0,len(x)-h,h)])
    d=np.diff(e,prepend=e[0]); d[d<0]=0; return (d-d.mean())/(d.std()+1e-9)
for name,a,b,src in [("nolanecesito",20.7,32.0,"fuente/en/m5uayeTCYJQ.mp4"),("acercate",82.9,88.7,"fuente/en/pRDY6lmvAF4.mp4")]:
    es=env(load("sep/htdemucs/original/no_vocals.wav",a,b)); en=env(load(src))
    c=np.correlate(en,es,mode="valid"); k=int(np.argmax(c))
    top=np.sort(c)[-3:]
    print(name,"offset en =",round(k/100,2),"-> es",a,"; score",round(c[k]/len(es),3),"next",[round(t/len(es),3) for t in top])
