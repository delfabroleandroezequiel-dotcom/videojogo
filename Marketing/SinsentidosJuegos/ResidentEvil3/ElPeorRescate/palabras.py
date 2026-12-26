import wave,numpy as np,json
from faster_whisper import WhisperModel
w=wave.open('voz16.wav');a=np.frombuffer(w.readframes(w.getnframes()),np.int16).astype(np.float32)/32768
m=WhisperModel('small',device='cpu',compute_type='int8')
s,_=m.transcribe(a,language='es',word_timestamps=True)
W=[(round(x.start,2),round(x.end,2),x.word.strip()) for g in s for x in g.words]
json.dump(W,open('palabras.json','w',encoding='utf-8'),ensure_ascii=False)
r=np.array([np.sqrt((a[i:i+320]**2).mean()) for i in range(0,len(a)-320,320)])
q=r<0.012; i=0
while i<len(q):
    if q[i]:
        j=i
        while j<len(q) and q[j]:j+=1
        if (j-i)*.02>.3:print('PAUSA',round(i*.02,2),round(j*.02,2))
        i=j
    i+=1
print(' '.join(f'{x[2]}@{x[0]}' for x in W))
