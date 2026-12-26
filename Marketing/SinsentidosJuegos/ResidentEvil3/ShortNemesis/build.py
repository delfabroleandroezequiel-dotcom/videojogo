"""Short vertical: Nemesis espera afuera. Uso: py -3.12 -X utf8 build.py <temporal>"""
import subprocess,sys,os
from concurrent.futures import ThreadPoolExecutor
D=os.path.dirname(os.path.abspath(__file__)).replace('\\','/');T=sys.argv[1]
H=os.path.expanduser('~').replace('\\','/')+'/Downloads/';FF=H+'ffmpeg.exe';V=H+'ResidentEvil3/re3_video.webm';A=H+'ResidentEvil3/re3_audio.m4a'
MUS=H+'005. Ruins (UNDERTALE Soundtrack) - Toby Fox [oHZDWwW6iXs].mp3'
s=lambda x:sum(float(p)*60**i for i,p in enumerate(reversed(str(x).split(':'))))
CJ,DJ=14.93,2.5   # la voz para en CJ y habla Carlos DJ segundos
# hasta (tiempo de voz), inicio en el juego, centro x, centro y, alto de recorte, zoom por segundo, congelado
P=[(1.46,'14:18',.6,.42,.9,.05,0),(2.2,'14:20',.53,.42,.9,.04,0),(3.55,'14:31.65',.45,.42,.86,.04,0),
(4.49,'14:11.05',.5,.5,1,.05,1),(5.9,'1:33:48.2',.62,.5,.8,.05,0),(6.42,'14:15.6',.47,.42,.95,.05,0),
(7.1,'1:32:48.5',.45,.45,.95,0.05,1),(7.85,'1:32:52.9',.5,.5,.86,0,0),(9.38,'1:32:59.9',.55,.45,.86,.05,0),
(10.74,'1:33:12.6',.55,.5,.9,.03,0),(12.34,'1:35:34',.5,.5,.7,.1,0),(13.56,'1:35:45',.7,.42,.62,.1,1),(CJ,'14:31.65',.45,.4,.7,.1,1),
('J','1:50:07.2',.28,.42,.74,0,0),
(16.5,'1:33:01.3',.53,.45,.8,.08,1),(17.49,'1:35:45',.72,.42,.52,.1,1),(18.77,'1:49:41',.75,.42,.75,.12,1),(20.43,'1:33:49.6',.62,.45,.85,.06,1),(21.9,'14:20',.59,.42,.8,.1,1),
(23.35,'1:33:00',.47,.45,.95,.05,1),(25.24,'1:33:00',.47,.35,.6,.05,1),(27.5,'1:33:01.3',.53,.45,.8,.05,1)]
sh=[];t=v=0
for q in P:
    if q[0]=='J': d=DJ
    else: d=q[0]-v;v=q[0]
    sh.append((t,d,*q[1:]));t+=d
TOT=t;tr=lambda x:x if x<CJ else x+DJ
def rv(i):
    t0,d,a,x,y,h,z,fr=sh[i];n=round((t0+d)*30)-round(t0*30);k=1920/(1080*h)
    # escala que crece con el tiempo y recorte centrado en (x,y)
    e=f"{k:.4f}*(1+{z}*t)"
    vf=("trim=end_frame=1,tpad=stop_mode=clone:stop_duration=9," if fr else '')+f"fps=30,setpts=PTS-STARTPTS,eq=gamma=1.22:saturation=1.15,scale=w='2*trunc(1920*{e}/2)':h='2*trunc(1080*{e}/2)':eval=frame:flags=bicubic,crop=1080:1920:'min(max(iw*{x}-540,0),iw-1080)':'min(max(ih*{y}-960,0),ih-1920)',setsar=1"
    subprocess.run([FF,'-v','error','-y','-ss',str(s(a)),'-t',str(d+1),'-i',V,'-an','-vf',vf,'-frames:v',str(n),'-c:v','libx264','-preset','veryfast','-crf','14','-pix_fmt','yuv420p',f'{T}/p{i:02d}.mp4'],check=True)
with ThreadPoolExecutor(5) as p: list(p.map(rv,range(len(sh))))
open(f'{T}/l.txt','w').write(''.join(f"file 'p{i:02d}.mp4'\n" for i in range(len(sh))))
# rotulos: inicio, texto; * = amarillo
C=[(0,'ESTE ES'),(.78,'*NEMESIS'),(1.46,'LO FABRICARON'),(2.2,'PARA UNA'),(2.75,'SOLA COSA'),(3.56,'*MATAR A JILL'),(4.5,'LA PERSIGUE'),(5.14,'POR TODA'),(5.69,'LA CIUDAD'),(6.43,'*¡CON UN|*LANZAMISILES!'),
(7.88,'Y AL FINAL'),(8.68,'LO LOGRA'),(9.38,'LA INFECTA'),(9.95,'*CON UN VIRUS'),(10.75,'Y JILL QUEDA'),(11.55,'*DESMAYADA'),(12.35,'SOLA'),(12.9,'EN UNA CAMA'),(13.72,'¿Y QUÉ HACE'),(14.2,'*NEMESIS?'),
('J','“TE HA ESTADO|*ESPERANDO”'),(14.94,'¡LA TENÍAS|AHÍ,'),(15.8,'*NEMESIS!'),(16.51,'¡DESMAYADA!'),(17.5,'¡DETRÁS DE'),(17.97,'UNA PUERTA!'),(18.8,'*¡ROMPÉS|*PAREDES,'),(19.9,'NEMESIS!'),(20.43,'¡ES TU ÚNICO'),(21.1,'*TRABAJO!'),
(22.0,'PERO NO'),(22.52,'*ESPERÓ AFUERA'),(23.36,'UN MONSTRUO'),(23.88,'CON UN|LANZAMISILES...'),(25.25,'RESPETANDO'),(25.79,'*EL HORARIO|*DE VISITA')]
ts=[CJ if c[0]=='J' else tr(c[0]) if c[0]!=14.94 else CJ+DJ for c in C]+[TOT]
f=lambda x:'%d:%02d:%05.2f'%(x//3600,x//60%60,x%60)
ev=''.join(f"Dialogue: 0,{f(ts[i])},{f(ts[i+1])},D,,0,0,0,,{{\\fscx88\\fscy88\\t(0,90,\\fscx100\\fscy100)}}"+'\\N'.join(('{\\c&H27D7FF&}'+w[1:] if w[0]=='*' else '{\\c&HFFFFFF&}'+w) for w in c[1].split('|'))+'\n' for i,c in enumerate(C))
open(f'{T}/s.ass','w',encoding='utf-8').write("[Script Info]\nPlayResX: 1080\nPlayResY: 1920\nWrapStyle: 0\n[V4+ Styles]\nFormat: Name,Fontname,Fontsize,PrimaryColour,OutlineColour,BackColour,Bold,BorderStyle,Outline,Shadow,Alignment,MarginL,MarginR,MarginV\nStyle: D,Anton,150,&HFFFFFF,&H000000,&H000000,0,1,9,3,5,70,70,0\n[Events]\nFormat: Layer,Start,End,Style,Name,MarginL,MarginR,MarginV,Effect,Text\n"+ev.replace('{\\fscx88','{\\pos(540,1230)\\fscx88'))
subprocess.run(['py','-3.12','-c',"""
import sys,numpy as np;from PIL import Image
a=np.asarray(Image.open(sys.argv[1]).convert('RGB')).astype('f4');r,g,b=a[...,0],a[...,1],a[...,2]
al=np.clip(1-(g-np.maximum(r,b)-40)/90,0,1)*255
im=Image.fromarray(np.dstack([r,np.minimum(g,np.maximum(r,b)+8),b,al]).astype('u1'),'RGBA');im=im.crop(im.getchannel('A').point(lambda v:255*(v>40)).getbbox());k=500/im.height
im.resize((int(im.width*k),500),Image.LANCZOS).save(sys.argv[2])""",D+'/../../Canal/inspector.png',T+'/ins.png'],check=True)
ini=tr(22.52)
fc=(f"[0:v]ass=s.ass:fontsdir=.[a];[1:v]format=rgba[i];[a][i]overlay=x='(W-w)/2':y='1920-h*min(1,max(0,(t-{ini})/.18))':enable='gte(t,{ini})'[v];"
f"[2:a]asplit[v1][v2];[v1]atrim=0:{CJ},asetpts=PTS-STARTPTS[a1];[v2]atrim={CJ},asetpts=PTS-STARTPTS,adelay={int((CJ+DJ)*1000)}:all=1[a2];"
f"[3:a]volume=2.2,afade=t=in:d=0.05,afade=t=out:st={DJ-.1}:d=0.1,adelay={int(CJ*1000)}:all=1[c];"
f"[4:a]volume=.10,volume=0:enable='between(t,{CJ-.2},{CJ+DJ})',afade=t=out:st={TOT-.4}:d=0.4[m];"
f"[a1][a2][c][m]amix=4:normalize=0:duration=longest,loudnorm=I=-13:TP=-1.5:LRA=11,aresample=48000[au]")
base=[FF,'-v','error','-y','-f','concat','-safe','0','-i','l.txt','-loop','1','-framerate','30','-i','ins.png','-i',D+'/voz_b.mp3','-ss',str(s('1:50:07.2')),'-t',str(DJ),'-i',A,'-i',MUS,'-filter_complex',fc]
import shutil;shutil.copy(D+'/anton.ttf',T)
subprocess.run(base+['-map','[v]','-map','[au]','-t',str(round(TOT,2)),'-c:v','libx264','-preset','medium','-crf','20','-maxrate','2300k','-bufsize','3M','-pix_fmt','yuv420p','-c:a','aac','-b:a','160k','-movflags','+faststart',D+'/Short_Nemesis.mp4'],check=True,cwd=T)
print(TOT,os.path.getsize(D+'/Short_Nemesis.mp4')/1e6,'MB')
