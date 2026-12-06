"""A new deterministic woven medallion and floral border, no reference pixels."""
from PIL import Image,ImageDraw,ImageFilter
from pathlib import Path
import math,random
N=1024
random.seed(47)
im=Image.new('RGB',(N,1024),(63,21,30)); p=im.load()
for y in range(1024):
 for x in range(N):
  n=random.randint(-8,8)+(2 if y%3==0 else -2)
  p[x,y]=(max(0,63+n),max(0,21+n),max(0,30+n))
d=ImageDraw.Draw(im)
w,h=im.size
wine=(96,37,48); cream=(180,141,100); brown=(127,86,57); shadow=(38,28,33); moss=(119,103,63)
for inset,col,l in [(9,cream,2),(15,shadow,5),(21,cream,2),(30,wine,13),(37,cream,2),(46,brown,9),(59,shadow,16),(70,cream,1),(82,shadow,23),(95,cream,3),(105,wine,7),(114,moss,2)]:
 d.rectangle((inset,inset,w-inset,h-inset),outline=col,width=l)
def bloom(x,y,s,col,phase=0):
 pts=[]
 for j in range(96):
  a=j*2*math.pi/96;r=s*(.55+.45*math.cos(6*(a+phase))**2)
  pts.append((x+r*math.cos(a),y+r*math.sin(a)))
 d.line(pts+[pts[0]],fill=col,width=2)
 d.ellipse((x-s*.19,y-s*.19,x+s*.19,y+s*.19),fill=cream)
for x in range(127,w-124,28):
 for y in [81,h-81]:
  bloom(x,y,9,brown)
for y in range(127,h-124,28):
 for x in [81,w-81]:
  bloom(x,y,9,brown)
for y in range(145,h-135,39):
 for x in range(145 if (y//39)%2 else 158,w-130,39):
  d.arc((x-17,y-18,x+16,y+18),30,310,moss,1)
  bloom(x,y,random.uniform(6,11),brown if random.random()>.25 else cream,.2)
for span,col,line in [(255,shadow,12),(252,cream,4),(235,moss,2),(219,wine,38),(190,brown,5),(168,cream,2),(147,shadow,36),(118,brown,3),(95,wine,39),(66,cream,4),(42,moss,2)]:
 pts=[]
 for i in range(361):
  a=i*math.pi/180
  r=span*(.82+.13*math.cos(8*a)+.035*math.cos(16*a))
  pts.append((w/2+r*math.cos(a),h/2+r*math.sin(a)*1.17))
 d.line(pts,fill=col,width=line)
bloom(w/2,h/2,36,cream)
noise=Image.effect_noise(im.size,22).convert('RGB')
im=Image.blend(im,noise,.085).filter(ImageFilter.GaussianBlur(.26))
im.save(Path(__file__).parent/'output/rug.png')
