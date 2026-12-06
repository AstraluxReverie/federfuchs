"""Validate the static collision proposal; not a Unity or device test."""
from pathlib import Path
import math,json
from collections import deque
d=json.loads(Path(__file__).with_name('footprints.json').read_text())
obs=d['obstacles']
r=.22; unit=.04
x0,x1,y0,y1=d['bounds']
def free(i,j):
 x,y=i*unit,j*unit
 if not (x0+r<=x<=x1-r and y0+r<=y<=y1-r):return False
 for a,b,c,e in obs.values():
  dx=max(a-x,0,x-b);dy=max(c-y,0,y-e)
  if math.hypot(dx,dy)<r:return False
 return True
def sample(x,y):return round(x/unit),round(y/unit)
start=sample(*d['eye_spawn'][:2]);assert free(*start)
q=deque([start]);seen={start}
while q:
 i,j=q.popleft()
 for a in [(i+1,j),(i-1,j),(i,j+1),(i,j-1)]:
  if a not in seen and free(*a):seen.add(a);q.append(a)
for name,pt in {'window':(-.94,5.12),'fire':(2.06,4.40),'record':(1.81,2.01),'front of sofa':(-.52,2.55),'rear shelves':(-2.51,4.28),'behind sofa':(-2.52,2.45)}.items():
 assert sample(*pt) in seen,(name,pt)
# User asked for actual aisle behind sofa. 30 cm cannot support a 44 cm body.
clearance=obs['Sofa'][0]-obs['Bookshelves'][1]
assert clearance>.70
print(f'{len(seen)} reachable cells; five landmarks verified; behind-sofa gap {clearance:.2f}m verified for the collision proxy')
