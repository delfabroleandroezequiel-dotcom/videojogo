"""Cambia la espada del protagonista por otra arma SIN redibujar el cuerpo.

En cada cuadro ORIGINAL del pack encuentra la hoja por sus colores exactos, la quita y dibuja un arma
unica sobre la misma linea. Los cuadros con estela de golpe quedan como estan (avisa cuales).
Uso (desde la raiz):  python tools/arte/forjar_arma.py hacha|espadon carpeta_salida hoja1.png [hoja2.png ...]
"""
import sys,os,re; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np, limpiar_pixellab as L
from PIL import Image,ImageDraw
B='assets/external/Chars/MainCharacter(FullPack)/'
t=open('resources/sprites/MainCharPalette.tres').read()
g=lambda k:(np.array([float(v) for v in re.search(k+r' = PackedColorArray\(([^)]*)',t)[1].split(',')]).reshape(-1,4)[:,:3]*255).round().astype(int)
s,d=g('source_colors'),g('target_colors')
def tin(c):
    r=c.copy()
    for a,b in zip(s,d): r[(abs(c[...,:3].astype(int)-a).max(-1)<=2)&(c[...,3]>0),:3]=b
    return r
mo=L.modelo(); H=B+'Hacha_PixelLab/'
from collections import deque
HOJA=[(250,255,255),(199,212,225),(146,143,184)]; GUARDA=[(90,105,136),(58,68,102)]
def es(c,cs): return np.any([(abs(c[...,:3].astype(int)-k).max(-1)<=2) for k in cs],0)&(c[...,3]>0)
def comps(m):
    v=np.zeros_like(m); out=[]
    for y,x in zip(*np.where(m)):
        if v[y,x]: continue
        q=deque([(y,x)]); v[y,x]=1; l=[]
        while q:
            a,b=q.popleft(); l.append((a,b))
            for i in range(-1,2):
                for j in range(-1,2):
                    r,s_=a+i,b+j
                    if 0<=r<128 and 0<=s_<192 and m[r,s_] and not v[r,s_]: v[r,s_]=1; q.append((r,s_))
        out.append(np.array(l))
    return out
def hacha(u,v,L):
    # u a lo largo del mango (0 = mano), v a lo ancho; devuelve color o None
    M,MO,MC=(110,70,42),(66,40,28),(150,100,60); A,AC,AO,F=(122,130,144),(176,186,200),(62,68,82),(226,234,242)
    e=u-(L-3)              # centro de la cabeza
    fin=9.5-(e/6.)**2*3    # filo curvo
    if -2<=v<=fin:
        lim=2.6 if v<2 else 2.6+(v-2)**1.25*.27
        if abs(e)<=lim:
            if v>fin-1.3: return F
            if abs(e)>lim-1 or v<-1: return AO
            return AC if e<-.3 else A
    if -4.5<=v<-2 and abs(e)<=1.6: return AO
    if -11<=u<=L+1 and abs(v)<=1.5: return MO if v>.5 else (MC if v<-.5 and int(u)%7<5 else M)
    return None
TOPE=[99]  # largo maximo que entra en el cuadro
def espadon(u,v,L):
    # Usa los colores exactos de la hoja original: asi el fuego y demas elementos tambien la tinen.
    B,C,D=HOJA; G,GO=GUARDA; W=min(L*1.55,55,TOPE[0]); m=3.4
    if u>W-9: m=3.4*max(0,W-u)/9          # punta
    if 2.5<u<=W and abs(v)<=m:
        if u<W-11 and abs(v)<=.5: return D  # canal central
        return G if v>m-1 else (B if v<-m+1.6 else C)
    if 0<=u<=2.5 and abs(v)<=7: return GO if abs(v)>6 or u>1.6 else G
    if -13<=u<0 and abs(v)<=1.2: return (66,40,28) if int(-u)%3 else (110,70,42)
    if -16<=u<-13 and abs(v)<=1.8: return G
    return None
ARMAS={'hacha':hacha,'espadon':espadon}
# Ajustes por cuadro. inv: la mano esta en la otra punta. oculta: la mano no se ve, se calcula desde la punta.
# detras: el arma va por detras del cuerpo. forzar: no es estela aunque sea gruesa. largo: largo real de la hoja.
# como: usar la linea de otro cuadro (+dx,dy). dejar: no tocar.
AJ={}
def aj(n,cs,**k):
    for c in cs: AJ.setdefault((n,c),{}).update(k)
aj('AirAttack_3',[4],inv=1)
aj('Attack2',[1],inv=1,oculta=1,detras=1,sinmango=1); aj('Attack2',[2],oculta=1,detras=1,sinmango=1)
aj('Attack4',[0,1],inv=1,oculta=1,detras=1,sinmango=1); aj('Attack4',[4],forzar=1)
aj('MainChar_RunAttack',[5,6,7],inv=1,oculta=1,detras=1,sinmango=1)
aj('Air_DownAttack_Start',[1],forzar=1)
aj('MainChar_SideClimb_Attack',[5],forzar=1)
aj('MainChar_ExecuteDirect',[15],forzar=1,largo=33)
aj('Block_Block',[0,2,3,4,5],largo=30); aj('Block_Block',[1],dejar=1)
aj('idle_sheathed',range(10),detras=1); aj('SwordOffBack',[0],detras=1); aj('SwordOnBack',[9,10,11],detras=1)
aj('LedgeGrab_Climb',[0,1],oculta=1,detras=1); aj('LedgeGrab_Climb',[15],detras=1); aj('LedgeGrab_Contact',[0,3,4,5],oculta=1,detras=1)
aj('MainChar - Swimming(SlowSwim)',[3,4,5],dejar=1)
aj('TreparCostado_PixelLab',[4,5,6,7],inv=1); aj('TreparCostado_PixelLab',[2],como=(1,0,0))
aj('Desenvainar_PixelLab',[1],como=(0,0,0),detras=1); aj('Desenvainar_PixelLab',[0,2],detras=1); aj('Desenvainar_PixelLab',[5,6],forzar=1)
aj('MainChar_Buff_StrengthBuff',[8],dejar=1); aj('MainChar_Buff_StrengthBuff',[9],largo=34)
aj('LedgeGrab_Contact',[1,2],como=(0,0,0),detras=1); aj('LedgeGrab_Climb',[14],como=(15,0,0),detras=1)
SEP='MainChar_Buff_SeppukuCritBuff'  # la hoja sale roja por la espalda
aj(SEP,[4,10,18],rojo=1,forzar=1,oculta=1,detras=1,sinmango=1); aj(SEP,list(range(5,10))+list(range(11,18)),como=(10,0,0),rojo=1,detras=1,sinmango=1)
aj('Death',[20],como=(19,0,0))
AIRE=('Air_','MainChar_SideClimb','LadderClimb','LedgeGrab','TreparCostado','MainChar - RopeSwing','MainChar - Swimming')
ESTELA={'espadon':1.4}  # cuanto crece la estela del golpe respecto de la mano
ROJO={(250,255,255):(165,48,48),(199,212,225):(165,48,48),(146,143,184):(96,44,44),(90,105,136):(117,36,56)}
SUELA=96 # fila del piso en las hojas del pack
ULT=[]
def estela(c,b,k,en_piso):
    # agranda la estela desde el punto donde nace (el pixel mas cercano a la guarda o al cuerpo)
    l=max(comps(b),key=len); g=np.argwhere(es(c,GUARDA)); cu=np.argwhere((c[...,3]>0)&~b)
    ref=g if len(g)>=4 else cu
    dd=np.array([np.sort(((ref-p)**2).sum(1))[:3].mean() for p in l]); piv=l[dd<=np.sort(dd)[min(5,len(dd)-1)]].mean(0)
    # que la estela agrandada no se corte recta contra el borde del cuadro
    esq=np.array([l.min(0),l.max(0)])
    while k>1.02 and ((piv+(esq-piv)*k).min()<2 or (piv+(esq-piv)*k)[1,0]>125 or (piv+(esq-piv)*k)[1,1]>189): k-=.02
    r=c.copy(); suya=np.zeros(b.shape,bool); suya[l[:,0],l[:,1]]=1; r[suya]=0
    for y in range(128):
        for x in range(192):
            if r[y,x,3]>0 or (en_piso and y>=SUELA): continue
            Y,X=np.round(piv+(np.array([y,x])-piv)/k).astype(int)
            if 0<=Y<128 and 0<=X<192 and suya[Y,X]: r[y,x]=c[Y,X]
    # huecos que la estela vieja dejaba sobre el cuerpo: se rellenan con lo que hay a los costados
    cuerpo=(c[...,3]>0)&~suya
    for y,x in l:
        if r[y,x,3]>0: continue
        for e in ((0,1),(1,0)):
            v=[next(((q,y+e[0]*q*g_,x+e[1]*q*g_) for q in range(1,7) if 0<=y+e[0]*q*g_<128 and 0<=x+e[1]*q*g_<192 and cuerpo[y+e[0]*q*g_,x+e[1]*q*g_]),None) for g_ in (-1,1)]
            if all(v): q=min(v); r[y,x]=c[q[1],q[2]]; break
    return r
def forjar(c,en_piso=True,arma=hacha,j={},otra=None,crece=0):
    j=dict(j); invertir=j.get("inv",0)
    b=es(c,[(165,48,48),(117,36,56)] if j.get("rojo") else HOJA); cs=[x for x in comps(b) if len(x)>=12]
    if j.get('dejar'): return None,'dejar'
    if not cs and otra is None: return None,'sin hoja'
    if otra is not None: return pintar(c,np.zeros((0,2),int),*otra,en_piso,arma,j)
    todas=0; l=max(cs,key=len); p=l[:,::-1]+.0; ce=p.mean(0); w,V=np.linalg.eigh(np.cov((p-ce).T)); d=V[:,1]; esp=4*w[0]**.5
    if esp>6.5 and not j.get('forzar'): return (estela(c,b,crece,en_piso) if crece else None),f'estela (grosor {esp:.1f})'
    # el pelo o un brazo pueden partir la hoja: sumar los tramos alineados y volver a medir la linea
    resto=[x for x in comps(b) if x is not l]
    for tol in (3.5,5.)+((9.,) if np.ptp((p-ce)@d)<15 else ()):
        nn=np.array([-d[1],d[0]])
        suma=[x for x in resto if abs((x[:,::-1]-ce)@nn).max()<=tol and abs((x[:,::-1]-ce)@d).min()<45]
        if not suma: continue
        resto=[x for x in resto if not any(x is y for y in suma)]
        l=np.concatenate([l]+suma); p=l[:,::-1]+.0; ce=p.mean(0); d=np.linalg.eigh(np.cov((p-ce).T))[1][:,1]
    g=np.argwhere(es(c,GUARDA))[:,::-1]; t=(p-ce)@d
    ext=[ce+d*t.min(),ce+d*t.max()]
    k=[np.sort(np.linalg.norm(g-x,axis=1))[:4].mean() if len(g) else 99 for x in ext]
    ma,pu=(ext if (k[0]<k[1])!=invertir else ext[::-1]); d=(pu-ma)/np.linalg.norm(pu-ma); L_=np.linalg.norm(pu-ma)
    if j.get('oculta'): L_=34.; ma=pu-L_*d
    return pintar(c,l,ma,d,max(L_,j.get('largo',0)),en_piso,arma,j)
def pintar(c,l,ma,d,L_,en_piso,arma,j):
    # arma acostada en el piso: subirla para que se vea entera y no solo el filo de arriba
    bajo=max(ma[1],(ma+d*L_)[1])
    if en_piso and arma is espadon and abs(d[1])<.2 and bajo>SUELA-4: ma=ma-np.array([0,bajo-(SUELA-4)])
    ULT[:]=[ma,d,L_]; TOPE[0]=99
    while TOPE[0]>L_ and not (1<=(ma+d*min(L_*1.55,55,TOPE[0]))[0]<=190 and 1<=(ma+d*min(L_*1.55,55,TOPE[0]))[1]<=126): TOPE[0]=min(TOPE[0],56)-1
    r=c.copy(); m,mask=mo.indices(c); hoy=np.zeros(mask.shape,bool); hoy[l[:,0],l[:,1]]=1
    # quitar la hoja: cada pixel toma lo que hay cruzando el filo a ambos lados; si un lado es aire, queda aire
    n=np.array([-d[1],d[0]])
    for y,x in l:
        lados=[]
        for sg in (-1,1):
            for q in range(1,8):
                X,Y=np.round(np.array([x,y])+n*sg*q).astype(int)
                if not(0<=X<192 and 0<=Y<128): break
                if not hoy[Y,X]: lados.append((q,c[Y,X].copy())); break
        cu=[q for q in lados if q[1][3]>0]
        r[y,x]=min(cu,key=lambda q:q[0])[1] if len(cu)==2 else 0
    N=n if n[1]>0 or abs(n[1])<.2 else -n
    capa=np.zeros_like(c)
    # tramos de la linea donde el dibujo original tapaba la hoja (pelo, brazo): ahi el arma va por detras
    us=((l[:,::-1]-ma)@d).round().astype(int); vistos=set(us)|set(us+1)|set(us-1)
    for y in range(128):
        for x in range(192):
            z=np.array([x,y])-ma; col=arma(z@d,z@N,L_)
            if col:
                if en_piso and y>=SUELA: continue   # apoyada en el pasto, no hundida
                # detras de la mano y de lo que tapaba a la espada: solo pinta desde la mano hacia afuera
                if z@d<0 and c[y,x,3]>0: continue
                if j.get('detras') and r[y,x,3]>0 and not hoy[y,x]: continue
                if z@d>L_+2 and c[y,x,3]>0 and not hoy[y,x]: continue  # lo que excede a la espada va por detras
                if len(l) and 0<=z@d<=L_ and round(z@d) not in vistos and c[y,x,3]>0 and not hoy[y,x]: continue
                if j.get('sinmango') and z@d<3: continue
                if j.get('rojo'): col=ROJO.get(col,col)
                capa[y,x]=(*col,255)
    q=capa[...,3]>0; r[q]=capa[q]
    return r,f'largo {L_:.0f} angulo {np.degrees(np.arctan2(d[1],d[0])):.0f}'

if __name__=='__main__':
    arma=ARMAS[sys.argv[1]]; sal=sys.argv[2]; os.makedirs(sal,exist_ok=True)
    for f in sys.argv[3:]:
        fs=[]; lin={}; n=os.path.basename(f)[:-4]
        cs=L.cuadros(f); fs=[None]*len(cs)
        for i in sorted(range(len(cs)),key=lambda i:'como' in AJ.get((n,i),{})):
            c=cs[i]
            j=AJ.get((n,i),{}); otra=None
            if 'como' in j: q,dx,dy=j['como']; otra=(lin[q][0]+np.array([dx,dy]),*lin[q][1:])
            ULT.clear(); r,i_=forjar(c,not n.startswith(AIRE) or 'Landing' in n or 'GetUp' in n,arma,j,otra,ESTELA.get(sys.argv[1],0)) if c[...,3].any() else (c,'vacio')
            if ULT: lin[i]=tuple(ULT)
            print(n,i,i_); fs[i]=r if r is not None else c
        Image.fromarray(np.concatenate(fs,1)).save(os.path.join(sal,n+'_'+sys.argv[1].capitalize()+'.png'))
