import sys, subprocess, numpy as np, json
from faster_whisper import WhisperModel
FF=r"C:\Users\delfa\Downloads\ffmpeg.exe"
raw=subprocess.run([FF,"-v","error","-i",sys.argv[1],"-ac","1","-ar","16000","-f","f32le","-"],capture_output=True).stdout
a=np.frombuffer(raw,np.float32)
m=WhisperModel("small",device="cpu",compute_type="int8")
segs,_=m.transcribe(a,language=sys.argv[2],word_timestamps=True,vad_filter=False)
out=[]
for s in segs:
    for w in s.words: out.append((round(w.start,2),round(w.end,2),w.word))
json.dump(out,open(sys.argv[3],"w",encoding="utf-8"),ensure_ascii=False)
print(len(out))
