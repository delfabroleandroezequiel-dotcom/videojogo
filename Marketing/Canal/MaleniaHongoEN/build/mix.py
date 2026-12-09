# Arma la pista de audio en inglés: fondo sin voz (Demucs) + párrafos de Tess en el lugar de los párrafos en español.
# En los huecos sin narración (memes, grito) vuelve el audio original completo.
import subprocess,numpy as np,json,os,tempfile
FF=r"C:\Users\delfa\Downloads\ffmpeg.exe";SR=44100
def load(p,ch=2):
    r=subprocess.run([FF,"-v","error","-i",p,"-ac",str(ch),"-ar",str(SR),"-f","f32le","-"],capture_output=True).stdout
    a=np.frombuffer(r,np.float32).copy();return a.reshape(-1,ch) if ch>1 else a
def tempo(x,f):
    d=tempfile.mkdtemp();i=os.path.join(d,"i.raw");o=os.path.join(d,"o.raw");x.astype(np.float32).tofile(i)
    subprocess.run([FF,"-v","error","-y","-f","f32le","-ar",str(SR),"-ac","1","-i",i,"-af",f"atempo={f:.4f}","-f","f32le",o]);return np.fromfile(o,np.float32)
bed=load("sep/htdemucs/original/no_vocals.wav");orig=load("sep/original.wav");voc_es=load("sep/htdemucs/original/vocals.wav",1)
N=len(bed);es=json.load(open("build/es_par.json"))
pars=list(np.load("build/pars.npy",allow_pickle=True))
pars=pars[:8]+[np.concatenate([pars[8],pars[9]])]+pars[10:]  # P09 venía partido en dos
# P09: los dos trozos se separaron por una pausa larga; la recorto a 0.35 s
assert len(pars)==16
starts=[s for s,e in es];starts[1]=6.6;starts[11]=241.3  # P12 arranca apenas termina P11, así no hay que acelerarla
# nivel: igualar al RMS de la voz en español
def rms(x): x=x[np.abs(x)>0.01]; return np.sqrt(np.mean(x**2))
g=rms(voc_es)/np.mean([rms(p) for p in pars])
voice=np.zeros(N,np.float32);spans=[];log=[]
for k,p in enumerate(pars):
    st=starts[k];nxt=starts[k+1] if k<15 else N/SR
    avail=min(nxt-0.25, es[k][1]+1.2); avail=21.0 if k==1 else avail
    L=len(p)/SR;f=1.0
    if L>avail-st: f=L/(avail-st); p=tempo(p,f)
    a=int(st*SR);voice[a:a+len(p)]+=p*g;spans.append((st,st+len(p)/SR))
    log.append(f"{k+1:02d} start {st:7.2f} len {L:5.1f} slot {avail-st:5.1f} tempo {f:.3f}")
print("\n".join(log))
# máscara: 1 = audio original completo (huecos sin narración entre párrafos con hueco >1.5 s en español)
mask=np.zeros(N,np.float32)
for k in range(15):
    gs=max(es[k][1],spans[k][1])+0.1; ge=min(starts[k+1],spans[k+1][0])-0.1
    if es[k+1][0]-es[k][1]>1.5 and ge-gs>0.3: mask[int(gs*SR):int(ge*SR)]=1; print(f"original {gs:.2f}-{ge:.2f}")
# fundidos de 0.12 s en los bordes de la máscara
w=int(0.12*SR);mask=np.convolve(mask,np.ones(w)/w,mode="same").astype(np.float32)
out=bed*(1-mask[:,None])+orig*mask[:,None]+voice[:,None]
# Clips de Bob Esponja: el audio del doblaje latino se cambia por el original en inglés.
# (inicio_es, fin_es, archivo, desfase: t_en = t_es + desfase)
#  - "No la necesito… ¡La necesito!" → "I don't need it… I NEED IT!" (desfase por correlación de música/efectos, align.py)
#  - "Acércate, viejo, acércate" → "Bring it on, old man! Bring it on!" (Band Geeks; alineado al arranque de la voz)
for a,b,src,off in [(20.67,32.0,"fuente/en/m5uayeTCYJQ.mp4",87.07),(82.85,85.5,"fuente/en/pRDY6lmvAF4.mp4",-66.89)]:
    en=load(src);i0=int(a*SR);i1=int(b*SR);j0=int((a+off)*SR);seg=en[j0:j0+(i1-i0)]
    seg=seg*(np.sqrt(np.mean(orig[i0:i1]**2))/np.sqrt(np.mean(seg**2)))
    f=int(0.1*SR);ramp=np.ones(i1-i0,np.float32);ramp[:f]=np.linspace(0,1,f);ramp[-f:]=np.linspace(1,0,f)
    out[i0:i1]=out[i0:i1]*(1-ramp[:,None])+seg*ramp[:,None]
    print(f"clip EN {a}-{b} <- {src} @ {a+off:.2f}")
out.astype(np.float32).tofile("build/mix.raw");json.dump(spans,open("build/en_spans.json","w"))
