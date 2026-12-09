from PIL import Image, ImageOps, ImageDraw, ImageFilter, ImageEnhance
import math
W,H=1280,720
out=Image.new("RGB",(W,H))
# izquierda: el padre ejemplar en la mesa, blanco y negro (4x9, ScsV0IP2FYk ~0:40)
a=Image.open("cuadros/cena_40.png").convert("RGB")
a=a.crop((240,0,880,720))
g=ImageEnhance.Contrast(ImageOps.grayscale(a)).enhance(1.25).filter(ImageFilter.UnsharpMask(2,80,2))
out.paste(Image.merge("RGB",(g,g,g)),(0,0))
# derecha: la mascara caida, Arthur en el piso de la cocina, color (~3:50)
b=Image.open("cuadros/cena_230.png").convert("RGB").crop((320,0,960,720))
b=ImageEnhance.Color(b).enhance(1.2)
b=ImageEnhance.Contrast(b).enhance(1.15).filter(ImageFilter.UnsharpMask(2,90,2))
out.paste(b,(640,0))
d=ImageDraw.Draw(out)
d.line([(640,0),(640,H)],fill=(0,0,0),width=6)
# flecha roja en arco (como el Lalo de Alanseries)
cx,cy,r=640,215,235
pts=[(cx+r*math.cos(math.radians(t)),cy-r*0.45*math.sin(math.radians(t))) for t in range(150,38,-2)]
d.line(pts,fill=(0,0,0),width=38,joint="curve")
d.line(pts,fill=(225,30,30),width=24,joint="curve")
tip=(cx+r*math.cos(math.radians(22)),cy-r*0.45*math.sin(math.radians(22)))
base=pts[-1]; ang=math.atan2(tip[1]-base[1],tip[0]-base[0])
def tri(sz):
    return [(tip[0]+math.cos(ang)*sz*0.35,tip[1]+math.sin(ang)*sz*0.35),
            (base[0]+math.cos(ang+math.pi/2)*sz*0.6-math.cos(ang)*sz*0.2,base[1]+math.sin(ang+math.pi/2)*sz*0.6-math.sin(ang)*sz*0.2),
            (base[0]-math.cos(ang+math.pi/2)*sz*0.6-math.cos(ang)*sz*0.2,base[1]-math.sin(ang+math.pi/2)*sz*0.6-math.sin(ang)*sz*0.2)]
d.polygon(tri(120),fill=(0,0,0)); d.polygon(tri(88),fill=(225,30,30))
out.save("Miniatura_Trinity_A.png")
out.resize((320,180),Image.LANCZOS).save("cuadros/preview_160.png")
