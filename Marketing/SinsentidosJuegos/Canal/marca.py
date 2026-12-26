# logo cuadrado y banner del canal a partir de logo_b.png
import os;from PIL import Image,ImageDraw,ImageFont,ImageFilter;import numpy as np
os.chdir(os.path.dirname(os.path.abspath(__file__)))
L=Image.open('logo_b.png').convert('RGB');cx=638;q=L.crop((cx-360,0,cx+360,720));bg=L.getpixel((20,20))
# aire alrededor para el recorte redondo de YouTube
g=np.asarray(q).astype('f4');lado=880;y,x=np.mgrid[0:lado,0:lado];r=np.hypot(x-lado/2,y-lado*.45)/(lado*.5)
f=np.array(bg)[None,None]*1.+np.clip(1-r,0,1)[...,None]*np.array([90,40,8]);F=Image.fromarray(np.clip(f,0,255).astype('u1'))
m=Image.new('L',(720,720),0);ImageDraw.Draw(m).rectangle((26,-90,694,760),fill=255);m=m.filter(ImageFilter.GaussianBlur(14))
F.paste(q,(80,lado-720),m);F=F.resize((800,800),Image.LANCZOS);F.save('Logo_InspectorBozz.png')
W,H=2560,1440;y,x=np.mgrid[0:H,0:W];r=np.hypot((x-W/2)/1500,(y-H/2)/620)
b=np.array([14,8,5])[None,None]+np.clip(1-r,0,1)[...,None]**1.2*np.array([74,38,14]);B=Image.fromarray((b+np.random.default_rng(1).normal(0,1.5,(H,W,1))).clip(0,255).astype('u1'))
k=370;s=F.resize((k*2,k*2),Image.LANCZOS);c=Image.new('L',(k*2,k*2),0);ImageDraw.Draw(c).ellipse((4,4,k*2-4,k*2-4),fill=255);s=s.resize((k,k),Image.LANCZOS);c=c.resize((k,k),Image.LANCZOS)
x0=560;y0=H//2-k//2;d=ImageDraw.Draw(B);d.ellipse((x0-7,y0-7,x0+k+7,y0+k+7),fill=(232,160,70));B.paste(s,(x0,y0),c)
G='C:/Windows/Fonts/georgiab.ttf';tx=x0+k+60
d.text((tx,H//2-118),'INSPECTOR BOZZ',font=ImageFont.truetype(G,106),fill=(246,232,208))
d.line((tx,H//2+22,tx+985,H//2+22),fill=(232,160,70),width=4)
d.text((tx,H//2+44),'Los videojuegos, completamente en serio.',font=ImageFont.truetype('C:/Windows/Fonts/georgiai.ttf',48),fill=(232,184,120))
print('fin del texto',tx+d.textlength('INSPECTOR BOZZ',font=ImageFont.truetype(G,106)),'zona segura 507-2053')
B.save('Banner_InspectorBozz.png')
