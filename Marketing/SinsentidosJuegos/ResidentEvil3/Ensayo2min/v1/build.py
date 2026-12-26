"""Ensayo de 2 minutos: voz + clips de la partida. Uso: py -3.12 -X utf8 build.py"""
import subprocess,os,sys
from concurrent.futures import ThreadPoolExecutor
H=os.path.expanduser('~').replace('\\','/')+'/Downloads/'
FF=H+'ffmpeg.exe'; V=H+'ResidentEvil3/re3_video.webm'; A=H+'ResidentEvil3/re3_audio.m4a'
T=sys.argv[1]; os.makedirs(T,exist_ok=True)
def s(x):
    r=0.
    for p in str(x).split(':'): r=r*60+float(p)
    return r
# N: tramo de voz (desde, hasta) con planos (inicio en la partida, duracion; la ultima None = resto)
# J: juego con su sonido (inicio, duracion).  R: recorrido acelerado con reloj
E=[
('N',0,6.58,[('1:37.6',1.7),('2:10.2',1.6),('2:12',1.5),('2:14',None)]),
('J','36:50.6',3.2),
('N',6.58,16.1,[('56:52.2',1.5),('57:28',2.0),('57:09',3.6),('57:13',None)]),
('J','56:59.6',3.2),
('N',16.1,20.38,[('57:01',2.3),('57:21.5',None)]),
('N',20.38,28.08,[('1:21:06',1.6),('F1:21:14.2',4.0),('1:32:32',None)]),
('N',28.08,35.1,[('1:27:17',1.4),('1:24:58',2.2),('1:29:05',1.9),('1:32:00',None)]),
('N',35.1,36.8,[('1:32:33',None)]),
('J','1:32:44.2',9.0),
('N',36.8,42.38,[('1:32:57.6',2.9),('14:31.6',1.2),('1:32:50.6',None)]),
('N',42.38,50.95,[('1:34:00.5',1.9),('1:34:47',1.0),('1:35:33',1.4),('1:36:12.5',1.6),('1:38:35.5',None)]),
('R','1:36:41','1:38:41',5.0),
('N',50.95,53.76,[('1:37:53.3',None)]),
('N',53.76,59.06,[('1:39:51.3',2.4),('1:39:59.2',None)]),
('N',59.06,65.6,[('1:45:09',2.2),('F1:45:05',1.5),('1:45:36',1.6),('1:46:09.6',None)]),
('N',65.6,68.82,[('1:49:41.5',1.6),('1:49:43.7',None)]),
('J','1:50:05.2',4.4),
('N',68.82,76.25,[('14:17.8',1.6),('1:32:59.3',1.5),('1:35:35',1.9),('14:31',None)]),
('N',76.25,82.35,[('2:04:45',2.0),('2:05:00',2.8),('2:05:22',None)]),
('N',82.35,89.92,[('2:31:03.8',2.7),('2:31:19.6',3.0),('2:31:39.5',None)]),
('J','2:31:42.6',4.4),
('N',89.92,93.76,[('2:39:21.5',1.8),('2:39:45.8',None)]),
('J','2:39:52.8',3.0),
]
VF="scale=1920:1080:flags=lanczos,setsar=1,eq=gamma=1.12,fps=30"
j=[];t=0.;aud=[]
def add(a,d,vf=VF,pre=()):
    j.append((a,d,vf)); return
for e in E:
    if e[0]=='J':
        add(s(e[1]),e[2]); aud.append(('g',s(e[1]),e[2],t,.95)); t+=e[2]
    elif e[0]=='R':
        a,b,d=s(e[1]),s(e[2]),e[3]; k=(b-a)/d
        add(a,d,f"setpts=PTS/{k},"+VF+f",drawtext=fontfile='C\\:/Windows/Fonts/bahnschrift.ttf':text='%{{eif\\:floor(t*{k}/60)\\:d}}\\:%{{eif\\:mod(floor(t*{k})\\,60)\\:d\\:2}}':fontsize=170:fontcolor=white:borderw=8:bordercolor=black:x=(w-tw)/2:y=70")
        aud.append(('g',s('1:36:49'),d,t,.6)); t+=d
    else:
        n=e[2]-e[1]; aud.append(('v',e[1],n,t,1)); r=n
        for a,d in e[3]:
            d=r if d is None else d; r-=d; assert d>.6,(e,d)
            z=a[0]=='F'; a=a.lstrip('F')
            add(s(a),d,('trim=end_frame=1,tpad=stop_mode=clone:stop_duration=6,' if z else '')+VF); aud.append(('g',s(a),d,t,.10)); t+=d
# cuadros exactos
c=[];x=0.
for a,d,vf in j:
    f0=round(x*30);x+=d;c.append(round(x*30)-f0)
print('duracion',round(t,2),'planos',len(j))
def rv(i):
    a,d,vf=j[i];src=130 if 'setpts' in vf else d+1
    subprocess.run([FF,'-v','error','-y','-ss',str(a),'-t',str(src),'-i',V,'-an','-vf',vf,'-frames:v',str(c[i]),'-c:v','libx264','-preset','veryfast','-crf','17','-pix_fmt','yuv420p','-threads','3',f'{T}/p{i:02d}.mp4'],check=True)
def ra(i):
    k,a,d,t0,v=aud[i]; src='voz48.wav' if k=='v' else A
    fd=.012 if k=='v' else .08
    subprocess.run([FF,'-v','error','-y','-ss',str(a),'-t',str(d),'-i',src,'-af',f'aresample=48000,volume={v},afade=t=in:d={fd},afade=t=out:st={max(0,d-fd)}:d={fd}','-ac','2',f'{T}/a{i:02d}.wav'],check=True)
with ThreadPoolExecutor(5) as p: list(p.map(rv,range(len(j)))); list(p.map(ra,range(len(aud))))
import wave,numpy as np
M=np.zeros((int(t*48000)+4800,2))
for i,(k,a,d,t0,v) in enumerate(aud):
    w=wave.open(f'{T}/a{i:02d}.wav');b=np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,2)/32768.
    o=int(t0*48000);b=b[:len(M)-o]
    M[o:o+len(b)]+=b*(1 if k=='v' or v<.5 else .8)
M=np.clip(M,-1,1);w=wave.open(f'{T}/mix.wav','wb');w.setnchannels(2);w.setsampwidth(2);w.setframerate(48000);w.writeframes((M*32767).astype(np.int16).tobytes());w.close()
open(f'{T}/l.txt','w').write(''.join(f"file 'p{i:02d}.mp4'\n" for i in range(len(j))))
subprocess.run([FF,'-v','error','-y','-f','concat','-safe','0','-i',f'{T}/l.txt','-i',f'{T}/mix.wav','-c:v','copy','-af','loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000','-c:a','aac','-b:a','192k','-t',str(round(t,2)),'-movflags','+faststart','ResidentEvil3_Ensayo.mp4'],check=True)
