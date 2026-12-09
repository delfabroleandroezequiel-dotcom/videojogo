# Miniatura: misma fórmula que la de Artemisa (Malenia del trailer → flecha verde → sprite del juego con contorno blanco, sin texto).
# La mitad izquierda, la línea y la flecha se reutilizan de Miniatura_Malenia2D.jpg; la derecha es la cueva del video + el hongo.
from PIL import Image, ImageFilter, ImageEnhance, ImageDraw
import numpy as np
old=Image.open(r"../../Malenia2D/Miniatura_Malenia2D.jpg").convert("RGB"); W,H=old.size
a=np.asarray(old).astype(int)
# línea blanca divisoria (medida en la miniatura vieja: borde izquierdo 687 px en y=60, 629 px en y=480, 8 px de ancho)
lx=np.round(695.3-0.138*np.arange(H)+4).astype(int)  # +4 = borde derecho
# fondo derecho: cueva del video
cave=Image.open("fondo_a.png").convert("RGB").crop((0,0,1020,1080))
cave=cave.resize((680,720),Image.LANCZOS).filter(ImageFilter.GaussianBlur(1.5))
cave=ImageEnhance.Brightness(cave).enhance(0.75)
right=Image.new("RGB",(W,H)); right.paste(cave,(W-680,0))
# halo rojo como el aura del hongo en el juego
glow=Image.new("L",(W,H),0); d=ImageDraw.Draw(glow); cx,cy=960,400
for r in range(330,0,-6): d.ellipse((cx-r,cy-r,cx+r,cy+r),fill=int(200*(1-r/330)**0.8))
glow=glow.filter(ImageFilter.GaussianBlur(25))
right=Image.composite(Image.new("RGB",(W,H),(235,30,40)),right,glow.point(lambda v:int(v*0.85)))
# hongo: idle 1, pixel perfect
sp=Image.open(r"../../../../assets/external/Chars/Mushroom Monster/Frames/Mushroom_Idle_Frames/mushroom_idle_160x160_1.png").convert("RGBA")
sp=sp.crop(sp.getbbox()); k=max(1,round(470/sp.height)); sp=sp.resize((sp.width*k,sp.height*k),Image.NEAREST)
al=sp.split()[3].point(lambda v:255 if v>40 else 0)
pad=24; big=Image.new("L",(sp.width+2*pad,sp.height+2*pad),0); big.paste(al,(pad,pad))
outline=big.filter(ImageFilter.MaxFilter(2*12+1))
shadow=outline.filter(ImageFilter.GaussianBlur(10))
x0=cx-big.width//2; y0=cy-big.height//2+30
right.paste((0,0,0),(x0+8,y0+10),shadow.point(lambda v:int(v*0.6)))
right.paste((255,255,255),(x0,y0),outline)
right.paste(sp,(x0+pad,y0+pad),sp)
# unir: derecha de la línea (dejando la línea de 8 px)
m=np.zeros((H,W),np.uint8)
for y in range(H): m[y,lx[y]-4:]=255
out=Image.composite(right,old,Image.fromarray(m))
# se redibuja la línea blanca (8 px) encima de la unión
ImageDraw.Draw(out).line([(int(lx[0])-4,0),(int(lx[-1])-4,H-1)],fill=(255,255,255),width=11)
# devolver la flecha encima
o=np.asarray(out).copy(); box=(470,470,720,700)
sub=a[box[1]:box[3],box[0]:box[2]]
green=(sub[...,1]>170)&(sub[...,0]<140)&(sub[...,2]<150)
gm=Image.fromarray((green*255).astype(np.uint8)).filter(ImageFilter.MaxFilter(15))
arrow=np.asarray(gm)>0
white=(sub>215).all(axis=2)
keep=green|(white&arrow)
o[box[1]:box[3],box[0]:box[2]][keep]=sub[keep]
Image.fromarray(o.astype(np.uint8)).save("../Miniatura_MaleniaHongo.jpg",quality=92)
print("ok",k,sp.size)
