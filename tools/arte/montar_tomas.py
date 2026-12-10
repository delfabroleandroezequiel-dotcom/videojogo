import sys,glob,os
from PIL import Image
d=sys.argv[1]; out=sys.argv[2]; cols=int(sys.argv[3]) if len(sys.argv)>3 else 4; w=int(sys.argv[4]) if len(sys.argv)>4 else 480
fs=sorted(glob.glob(os.path.join(d,"toma_*.png")))
ims=[Image.open(f).convert("RGB") for f in fs]
h=int(w*ims[0].height/ims[0].width)
rows=(len(ims)+cols-1)//cols
o=Image.new("RGB",(cols*w,rows*h))
for i,im in enumerate(ims): o.paste(im.resize((w,h),Image.LANCZOS),((i%cols)*w,(i//cols)*h))
o.save(out)
