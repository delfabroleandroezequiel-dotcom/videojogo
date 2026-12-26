import subprocess, numpy as np, sys, glob, os
from faster_whisper import WhisperModel
sys.stdout.reconfigure(encoding="utf-8")
FF=r"C:\Users\delfa\Downloads\ffmpeg.exe"
A={v:np.frombuffer(subprocess.run([FF,"-v","error","-i",f"voz/{v}.mp3","-ac","1","-ar","16000","-f","f32le","-"],capture_output=True).stdout,np.float32) for v in("h1","h2","c2")}
for d in glob.glob(os.path.expanduser("~/.cache/huggingface/hub/models--*whisper*")):
    n=d.split("whisper-")[-1]
    if "medium" in n: continue
    try: m=WhisperModel(n,device="cpu",compute_type="int8",local_files_only=True)
    except Exception as e: print(n,"no carga",str(e)[:80]); continue
    for v in A: print(n,v,"".join(s.text for s in m.transcribe(A[v],language="es")[0]))
