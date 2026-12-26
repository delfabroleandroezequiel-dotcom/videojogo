import sys
from rembg import remove,new_session
from PIL import Image
s=new_session(sys.argv[1])
for t in sys.argv[2:]:
    remove(Image.open(f"cuadros/c{t}.png").convert("RGB"),session=s,post_process_mask=True).save(f"recortes/hank_{t}.png")
