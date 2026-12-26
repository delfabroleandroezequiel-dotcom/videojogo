import sys,subprocess,numpy as np
from faster_whisper import WhisperModel
FF=r"C:\Users\delfa\Downloads\ffmpeg.exe"
m=WhisperModel("medium",device="cpu",compute_type="int8")
for f in sys.argv[1:]:
    a=np.frombuffer(subprocess.run([FF,"-v","error","-i",f,"-ac","1","-ar","16000","-f","f32le","-"],capture_output=True,check=True).stdout,np.float32)
    s,_=m.transcribe(a,language="es",word_timestamps=True)
    r=20*np.log10(np.sqrt([np.mean(a[i:i+320]**2)+1e-12 for i in range(0,len(a),320)]))
    sil=[];st=None
    for i,v in enumerate(list(r)+[0]):
        if v<-38 and st is None: st=i
        elif v>=-38 and st is not None:
            if i-st>=4: sil.append((round(st*.02,2),round(i*.02,2)))
            st=None
    print(f,round(len(a)/16000,2)," ".join(w.word.strip()+f"@{w.start:.2f}" for x in s for w in x.words),"\n  silencios",sil,flush=True)
