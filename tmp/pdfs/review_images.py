from pathlib import Path
from PIL import Image, ImageOps, ImageDraw
from pypdf import PdfReader
out=Path('tmp/pdfs')
paths=sorted((Path.home()/'Pictures'/'Screenshots').glob('*.png'),key=lambda p:p.stat().st_mtime,reverse=True)[:24]
def sheet(items,name):
 for start in range(0,len(items),30):
  batch=items[start:start+30]
  grid=Image.new('RGB',(960,((len(batch)+3)//4)*155),'white')
  draw=ImageDraw.Draw(grid)
  for i,(title,path) in enumerate(batch):
   with Image.open(path) as im:
    im.thumbnail((230,130))
    x=i%4*240
    y=i//4*155
    grid.paste(im,(x,y))
    draw.text((x,y+130),title,fill='black')
  grid.save(out/f'{name}-{start}.jpg')
sheet([(str(i)+' '+p.stem[-14:],p) for i,p in enumerate(paths)],'shots')
(out/'shots.txt').write_text('\n'.join(str(p) for p in paths),encoding='utf8')
items=[]
for short,path in [('orig',Path.home()/'Desktop'/'기획서.pdf'),('plan',Path.home()/'Desktop'/'학교'/'XR'/'프로젝트'/'수정_추가할부분.pdf')]:
 for i,page in enumerate(PdfReader(path).pages,1):
  for j,im in enumerate(page.images,1):
   if im.image.width<120 or im.image.height<90: continue
   dst=out/f'{short}-{i}-{j}.png'
   im.image.save(dst)
   items.append((dst.stem,dst))
sheet(items,'assets')
