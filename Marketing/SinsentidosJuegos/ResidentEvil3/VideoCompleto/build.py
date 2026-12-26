"""Arma el video completo a partir de guion_N.txt, tomas/ y planos.txt.
Uso: py -3.12 -X utf8 build.py <dir_temporal> <dir_transcripciones> <tomas ej 1a2b3a4b5a6a> [plan|todo]
Las transcripciones son t<toma>.json: lista de (inicio, fin, palabra)."""
import subprocess,os,sys,re,json,wave,unicodedata,difflib
from concurrent.futures import ThreadPoolExecutor
import numpy as np
D=os.path.dirname(os.path.abspath(__file__)).replace('\\','/')
H=os.path.expanduser('~').replace('\\','/')+'/Downloads/'
FF=H+'ffmpeg.exe'; V=H+'ResidentEvil3/re3_video.webm'; A=H+'ResidentEvil3/re3_audio.m4a'
T,TR,TK,MODO=sys.argv[1],sys.argv[2],re.findall('..',sys.argv[3]),(sys.argv[4:]+['todo'])[0]
os.makedirs(T,exist_ok=True); SR=48000; FPS=30
PAUSA,PAUSAJ=.5,.22
def s(x):
    r=0.
    for p in str(x).split(':'): r=r*60+float(p)
    return r
def nz(t): return [w for w in re.sub(r'[^a-z0-9 ]',' ',unicodedata.normalize('NFD',t.lower()).encode('ascii','ignore').decode()).split()]
def leer(src,*a):
    o=f'{T}/_{abs(hash((src,a)))}.wav'
    subprocess.run([FF,'-v','error','-y',*a,'-i',src,'-ac','2','-ar',str(SR),o],check=True)
    w=wave.open(o);b=np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,2)/32768.;w.close();os.remove(o);return b
# --- voz: tiempos de cada palabra del guion
par={};voz={}
for n in range(1,7):
    v=leer(f'{D}/tomas/{TK[n-1]}.mp3');voz[n]=v;m=np.abs(v).mean(1)
    env=np.convolve(m,np.ones(1440)/1440,'same')
    W=[(a,b,x) for a,b,t in json.load(open(f'{TR}/t{TK[n-1]}.json',encoding='utf-8')) for x in nz(t)]
    P=[nz(re.sub(r'\[.*?\]','',p)) for p in open(f'{D}/guion_{n}.txt',encoding='utf-8').read().split('\n\n')]
    G=[w for p in P for w in p]; t0=[None]*len(G);t1=[None]*len(G)
    for a,b,k in difflib.SequenceMatcher(None,G,[w[2] for w in W],autojunk=False).get_matching_blocks():
        for i in range(k): t0[a+i],t1[a+i]=W[b+i][:2]
    ok=[i for i in range(len(G)) if t0[i] is not None]
    print(f'parte {n} toma {TK[n-1]}: {len(ok)}/{len(G)} palabras ubicadas, {len(v)/SR:.1f}s')
    st=np.interp(range(len(G)),ok,[t0[i] for i in ok]);en=np.interp(range(len(G)),ok,[t1[i] for i in ok])
    def valle(i,G=G,v=v,st=st,en=en,env=env):  # punto mas callado antes de la palabra i
        if i==0:return 0.
        if i>=len(G):return len(v)/SR
        a,b=max(0,min(en[i-1],st[i])-.12),st[i]+.12
        q=env[int(a*SR):int(b*SR)];mn=q.min();z=np.where(q<=mn*1.5+2e-4)[0]
        return a+float(np.median(z))/SR
    k=0
    for j,p in enumerate(P,1): par[(n,j)]=(p,k,st,valle);k+=len(p)
# --- planos
E=[];cur=None;usados=[];MUS=[]
for l in open(f'{D}/planos.txt',encoding='utf-8'):
    l=l.rstrip('\n')
    if not l.strip() or l[0]=='#':continue
    if m:=re.match(r'P (\d+)\.(\d+)$',l):
        cur={'k':'P','id':(int(m[1]),int(m[2])),'sh':[]};E.append(cur);usados.append(cur['id'])
    elif l.startswith('J '): _,a,d=l.split();E.append({'k':'J','a':s(a),'d':float(d)})
    elif l.startswith('R '): _,a,b,d=l.split();E.append({'k':'R','a':s(a),'b':s(b),'d':float(d)})
    elif l.startswith('MUS '): MUS.append([tuple(map(int,x.split('.'))) for x in l.split()[1:3]])
    elif l.startswith('PLACA'): E.append({'k':'PLACA','d':float(l.split()[1])}) # _,a,d=l.split();E.append({'k':'PLACA','a':s(a),'d':float(d)})
    elif l.startswith('FIN'): E.append({'k':'FIN','d':float(l.split()[1])})
    elif '>>' in l: a,b=l.split('>>');_,x,d=b.split();cur['sh'].append((nz(a),'J',s(x),float(d)))
    else:
        a,b=l.split('>',1);b,*r=[x.strip() for x in b.split('|')];cur['sh'].append((nz(a),'S',b,r[0] if r else None))
assert usados==list(par),(set(par)^set(usados))
MUSICA=os.path.expanduser('~')+'/Downloads/005. Ruins (UNDERTALE Soundtrack) - Toby Fox [oHZDWwW6iXs].mp3'
MUSVOZ,MUSPLACA=.016,.12 # voz=.1: unos 16 dB por debajo
VF="scale=1920:1080:flags=lanczos,setsar=1,eq=gamma=1.12,fps=30"
FT="drawtext=fontfile='C\\:/Windows/Fonts/bahnschrift.ttf':"
ZO={'ZA':'crop=iw*.5:ih*.5:iw*.04:ih*.1,','ZC':'crop=iw*.56:ih*.56:iw*.22:ih*.24,','Z':'crop=iw*.6:ih*.6:iw*.3:ih*.12,'}
j=[];aud=[];t=0.;idx=[];lap={}
def plano(src,d,lb=None):
    m=re.match(r'(ZA|ZC|Z|F)?(.*)',src);z=m[1];a=s(m[2])
    vf=('trim=end_frame=1,tpad=stop_mode=clone:stop_duration=25,' if z else '')+ZO.get(z,'')+VF
    if lb: vf+=f",{FT}text='{lb}':fontsize=110:fontcolor=white:borderw=7:bordercolor=black:x=90:y=90:enable='lt(t,3.2)'"
    j.append([a,d,vf,None]);aud.append(('g',a,d,t,.10 if not z else .05))
for ei,e in enumerate(E):
    if e['k']=='J':
        idx.append((t,'J'));j.append([e['a'],e['d'],VF,None]);aud.append(('J',e['a'],e['d'],t,1));t+=e['d']
    elif e['k']=='PLACA': # "Inspector Bozz presenta", misma placa que Don Bozz; a = sonido del juego
        G=lambda x,z,y,i:f"drawtext=fontfile='C\\:/Windows/Fonts/georgiab.ttf':text='{x}':fontsize={z}:fontcolor=0xF6E8D0:x=(w-text_w)/2:y={y}:alpha='if(lt(t,{i}),0,min(1,(t-{i})/.4))'"
        idx.append((t,'PLACA'));j.append([None,e['d'],'noise=alls=14:allf=t,vignette=PI/4,'+G('Inspector Bozz',120,'h/2-150',.1)+','+G('presenta',64,'h/2+10',.45),None])
        lap['placa']=(t,t+e['d']);t+=e['d']
    elif e['k']=='R':
        k=(e['b']-e['a'])/e['d'];idx.append((t,'R'))
        j.append([e['a'],e['d'],f"setpts=PTS/{k},"+VF+f",{FT}text='%{{eif\\:floor(t*{k}/60)\\:d}}\\:%{{eif\\:mod(floor(t*{k})\\,60)\\:d\\:2}}':fontsize=170:fontcolor=white:borderw=8:bordercolor=black:x=(w-tw)/2:y=70",None])
        aud.append(('g',s('1:36:49'),e['d'],t,.6));t+=e['d']
    elif e['k']=='FIN': j[-1][1]+=e['d'];t+=e['d']
    else:
        p,k0,st,valle=par[e['id']];n=e['id'][0];idx.append((t,'%d.%d'%e['id']))
        ini=valle(k0);fin=valle(k0+len(p));ult=0;L=[]
        for (w,tp,*r) in e['sh']:
            if not w: L.append((ini,tp,r,k0));continue
            i=next((i for i in range(ult,len(p)-len(w)+1) if p[i:i+len(w)]==w),None)
            assert i is not None,(e['id'],w); ult=i; L.append((max(ini,st[k0+i]-.06),tp,r,k0+i))
        sig=E[ei+1]['k'] if ei+1<len(E) else ''
        cola=PAUSAJ if sig in 'JR' else PAUSA
        vt=ini;lap[e['id']]=[t,t]
        for q,(a,tp,r,wi) in enumerate(L):
            if tp=='J':
                c=valle(wi) if wi>k0 else ini
                if c>vt: aud.append(('v',n,vt,c-vt,t-(c-vt)))
                vt=c;j.append([r[0],r[1],VF,None]);aud.append(('J',r[0],r[1],t,1));t+=r[1];continue
            c0=vt if (q and L[q-1][1]=='J') or q==0 else a
            if q+1<len(L):
                nx=L[q+1]; c1=valle(nx[3]) if nx[1]=='J' else nx[0]; d=c1-c0
            else: d=fin-c0+cola
            if d<.65: print('  corto',e['id'],r[0],round(d,2))
            # voz del tramo se agrega al cerrar cada pedazo continuo
            plano(r[0],d,r[1]);t+=d
            if q+1<len(L) and L[q+1][1]=='J': pass
            elif q+1==len(L): aud.append(('v',n,vt,fin-vt,t-d-(c0-vt)))
        lap[e['id']][1]=t
c=[];x=0.
for a,d,_,_ in j: f0=round(x*FPS);x+=d;c.append(round(x*FPS)-f0)
print('DURACION %d:%05.2f'%divmod(t,60),'planos',len(j),'juego solo %.0fs'%sum(a[2] for a in aud if a[0]=='J'),'plano mas largo %.1f'%max(q[1] for q in j))
json.dump({'idx':idx,'planos':[(q[0],q[1]) for q in j]},open(f'{T}/indice.json','w'))
if MODO=='plan': sys.exit()
def rv(i):
    a,d,vf,_=j[i];o=f'{T}/p{i:03d}.mp4';key=json.dumps([a,c[i],vf]);kf=o+'.txt'
    if os.path.exists(o) and os.path.exists(kf) and open(kf).read()==key:return
    src=130 if 'setpts' in vf else (1 if 'end_frame' in vf else d+1)
    if a is None:
        subprocess.run([FF,'-v','error','-y','-f','lavfi','-i','color=c=0x2b1a0e:s=1920x1080:r=30','-vf',vf,'-frames:v',str(c[i]),'-c:v','libx264','-preset','veryfast','-crf','19','-pix_fmt','yuv420p','-video_track_timescale','15360',o],check=True)
        open(kf,'w').write(key);return
    subprocess.run([FF,'-v','error','-y','-ss',str(a),'-t',str(src),'-i',V,'-an','-vf',vf,'-frames:v',str(c[i]),'-c:v','libx264','-preset','veryfast','-crf','19','-pix_fmt','yuv420p','-threads','2',o],check=True)
    open(kf,'w').write(key)
with ThreadPoolExecutor(6) as p: list(p.map(rv,range(len(j))))
# --- sonido
M=np.zeros((int(t*SR)+SR,2))
def act(b):
    r=np.sqrt((b[:len(b)//2400*2400].reshape(-1,2400,2)**2).mean((1,2)));return np.sqrt((np.sort(r)[-max(1,len(r)*4//10):]**2).mean())
ref={n:act(v) for n,v in voz.items()}; print('nivel voz',{k:round(20*np.log10(v),1) for k,v in ref.items()})
def mete(b,t0,g,f):
    k=min(int(f*SR),len(b)//2);b=b*g;r=np.linspace(0,1,k)[:,None];b[:k]*=r;b[-k:]*=r[::-1];o=int(round(t0*SR));b=b[:len(M)-o];M[o:o+len(b)]+=b
def tr(q): return leer(A,'-ss',str(q[1]),'-t',str(q[2])) if q[0] in 'gJ' else None
# musica de fondo: lineas 'MUS desde hasta' (parrafos); se calla en las escenas del juego con su sonido
env=np.zeros(int(t*100)+101)
for a,b in MUS: env[int(lap[a][0]*100):int((t if b==max(par) else lap[b][1])*100)]=MUSVOZ
for q in aud:
    if q[0]=='J': env[int(q[3]*100):int((q[3]+q[2])*100)]=0
    if q[0]=='g' and q[4]==.6: env[int(q[3]*100):int((q[3]+q[2])*100)]=0
if 'placa' in lap: env[int(lap['placa'][0]*100):int(lap['placa'][1]*100)]=MUSPLACA
fondo=env.copy();n=80;env=np.convolve(np.pad(env,n//2,'edge'),np.hanning(n)/np.hanning(n).sum(),'same')[n//2:-(n//2)]
if MUS:
    m=leer(MUSICA);m=m/act(m);k=np.arange(int(t*SR))
    M[:len(k)]+=m[k%len(m)]*np.interp(k/SR,np.arange(len(env))/100,env)[:,None]
aud=[(*q[:4],q[4]*.5) if q[0]=='g' and q[4]<.2 and fondo[int((q[3]+q[2]/2)*100)]>0 else q for q in aud]
with ThreadPoolExecutor(6) as p: B=list(p.map(tr,aud))
for q,b in zip(aud,B):
    if q[0]=='v': n=q[1];mete(voz[n][int(q[2]*SR):int((q[2]+q[3])*SR)].copy(),q[4],.1/ref[n],.006)
    elif q[0]=='J': g=min(3.,.085/max(act(b),1e-4));mete(b,q[3],g,.08)
    else: mete(b,q[3],q[4],.08)
pk=np.abs(M).max();M=np.tanh(M*1.0/.98)*.98
w=wave.open(f'{T}/mix.wav','wb');w.setnchannels(2);w.setsampwidth(2);w.setframerate(SR);w.writeframes((np.clip(M,-1,1)*32767).astype(np.int16).tobytes());w.close()
open(f'{T}/l.txt','w').write(''.join(f"file 'p{i:03d}.mp4'\n" for i in range(len(j))))
subprocess.run([FF,'-v','error','-y','-f','concat','-safe','0','-i',f'{T}/l.txt','-i',f'{T}/mix.wav','-c:v','copy','-af','loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000','-c:a','aac','-b:a','192k','-t',str(round(t,2)),'-movflags','+faststart',f'{D}/ResidentEvil3_Completo.mp4'],check=True)
print('LISTO')
