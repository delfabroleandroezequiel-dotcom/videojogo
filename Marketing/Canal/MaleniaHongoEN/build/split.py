import subprocess,numpy as np,json
FF=r"C:\Users\delfa\Downloads\ffmpeg.exe";SR=44100
def load(p):
    r=subprocess.run([FF,"-v","error","-i",p,"-ac","1","-ar",str(SR),"-f","f32le","-"],capture_output=True).stdout
    return np.frombuffer(r,np.float32).copy()
pars=[]
for t in ["Voz/toma1.mp3","Voz/toma2.mp3"]:
    a=load(t);hop=int(SR*0.02)
    rms=np.array([np.sqrt(np.mean(a[i:i+hop]**2)) for i in range(0,len(a)-hop,hop)])
    on=rms>0.01
    # speech regions
    segs=[];i=0;N=len(on)
    while i<N:
        if on[i]:
            j=i
            while j<N and on[j]: j+=1
            segs.append([i,j]);i=j
        else: i+=1
    # merge gaps < 0.8s
    m=[segs[0]]
    for s in segs[1:]:
        if (s[0]-m[-1][1])*0.02<0.8: m[-1][1]=s[1]
        else: m.append(s)
    for s,e in m:
        if (e-s)*0.02<0.4: continue
        pars.append(a[max(0,s*hop-int(0.05*SR)):e*hop+int(0.08*SR)])
print(len(pars),[round(len(p)/SR,1) for p in pars])
np.save("build/pars.npy",np.array(pars,dtype=object),allow_pickle=True)
