from PIL import Image, ImageOps, ImageDraw, ImageFilter, ImageEnhance
import math
W,H=1280,720
out=Image.new("RGB",(W,H))
# left: the plaque, black & white
p=Image.open("placa.png").convert("RGB").crop((222,118,762,466))
g=ImageOps.grayscale(p)
g=ImageEnhance.Contrast(g).enhance(1.15)
s=640/g.width; g=g.resize((640,round(g.height*s)),Image.LANCZOS)
wall=g.getpixel((20,20))
left=Image.new("L",(640,H),wall); left.paste(g,(0,(H-g.height)//2+40))
left=left.filter(ImageFilter.UnsharpMask(2,80,2))
out.paste(Image.merge("RGB",(left,left,left)),(0,0))
# right: "Do it for her", colour
e=Image.open("ella.png").convert("RGB").crop((44,0,364,360)).resize((640,720),Image.LANCZOS)
e=ImageEnhance.Color(e).enhance(1.25).filter(ImageFilter.UnsharpMask(2,90,2))
out.paste(e,(640,0))
# green arc arrow, like the Plankton thumbnail
d=ImageDraw.Draw(out)
cx,cy,r=640,215,235
pts=[(cx+r*math.cos(math.radians(a)),cy-r*0.45*math.sin(math.radians(a))) for a in range(150,38,-2)]
d.line(pts,fill=(0,0,0),width=38,joint="curve")
d.line(pts,fill=(60,205,90),width=24,joint="curve")
tip=(cx+r*math.cos(math.radians(22)),cy-r*0.45*math.sin(math.radians(22)))
base=pts[-1]; ang=math.atan2(tip[1]-base[1],tip[0]-base[0])
def tri(sz):
    return [(tip[0]+math.cos(ang)*sz*0.35,tip[1]+math.sin(ang)*sz*0.35),
            (base[0]+math.cos(ang+math.pi/2)*sz*0.6-math.cos(ang)*sz*0.2,base[1]+math.sin(ang+math.pi/2)*sz*0.6-math.sin(ang)*sz*0.2),
            (base[0]-math.cos(ang+math.pi/2)*sz*0.6-math.cos(ang)*sz*0.2,base[1]-math.sin(ang+math.pi/2)*sz*0.6-math.sin(ang)*sz*0.2)]
d.polygon(tri(120),fill=(0,0,0)); d.polygon(tri(88),fill=(60,205,90))
out.save("Miniatura_Homero.png")
