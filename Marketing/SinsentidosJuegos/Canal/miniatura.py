# miniatura: Nemesis grande a la izquierda, inspector a la derecha, texto corto
import sys;from PIL import Image,ImageDraw,ImageFont,ImageEnhance,ImageFilter
import numpy as np
S,ins,out=sys.argv[1:4]
def verde(p):
    a=np.asarray(Image.open(p).convert('RGB')).astype('f4');r,g,b=a[...,0],a[...,1],a[...,2]
    ex=g-np.maximum(r,b);al=np.clip(1-(ex-40)/90,0,1);g2=np.minimum(g,np.maximum(r,b)+8)
    im=Image.fromarray(np.dstack([r,g2,b,al*255]).astype('u1'),'RGBA');return im.crop(im.getchannel('A').point(lambda v:255 if v>40 else 0).getbbox())
n=Image.open(S+'/th/06.png').convert('RGB');w,h=n.size
n=n.transpose(Image.FLIP_LEFT_RIGHT).resize((1440,810),Image.LANCZOS)
q=Image.new('RGB',(1280,720),(8,8,14));ox=345-int(.47*1440);q.paste(n,(ox,-22))
sm=q.filter(ImageFilter.GaussianBlur(40));mk=Image.new('L',(1280,720),0);ImageDraw.Draw(mk).rectangle((1440+ox-60,0,1280,720),fill=255);q.paste(sm,(0,0),mk.filter(ImageFilter.GaussianBlur(30)));n=q
a=np.asarray(n).astype('f4')/255;a=np.clip(a**.62*1.12,0,1)
x=np.linspace(0,1,1280)[None,:,None];y=np.linspace(0,1,720)[:,None,None]
gl=np.exp(-(((x-.86)/.3)**2+((y-.55)/.6)**2));a=a*(1-.75*gl)+np.array([.75,.12,.05])*.75*gl
b=Image.fromarray((np.clip(a,0,1)*255).astype('u1'));b=ImageEnhance.Color(b).enhance(1.25).convert('RGBA')
c=verde(ins);k=590/c.height;c=c.resize((int(c.width*k),590),Image.LANCZOS)
m=c.getchannel('A');bo=Image.new('RGBA',b.size);bo.paste((255,244,225,255),(1330-c.width,720-c.height),m)
o=bo.getchannel('A').filter(ImageFilter.MaxFilter(13)).filter(ImageFilter.GaussianBlur(1));lay=Image.new('RGBA',b.size,(255,244,225,255));lay.putalpha(o)
b.alpha_composite(lay);b.alpha_composite(c.crop((0,0,min(c.width,c.width-50),c.height)),(1330-c.width,720-c.height))
d=ImageDraw.Draw(b);f=ImageFont.truetype('C:/Windows/Fonts/impact.ttf',128)
d.text((30,575),sys.argv[4],font=f,fill=(255,214,40),stroke_width=12,stroke_fill='black')
b.convert('RGB').save(out,quality=93)
