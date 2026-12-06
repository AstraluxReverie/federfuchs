#!/usr/bin/env python3
"""Offline spatial audit of the native Unity reference candidate, not runtime QA.

Uses serialized GLB transforms + MakeReferenceRoom's actual collision proxies
and RoomSeatInteraction's camera anchors. Conservative XZ traversal uses a
radius .22m AND .03m extra allowance; Unity PhysX timing isn't exercised.
Run defaults for current proxies, CLEARANCE_EXTRA=0 for nominal radius,
and CANDIDATE=1 THROW_SOLID=1 for the mesh-fitted split including drape.
Only the script's in-memory proxies are changed by these flags.
"""
from pathlib import Path
import os, re, json, struct, itertools
import numpy as np
from scipy.ndimage import label

ROOT=Path(__file__).resolve().parents[1]/'Unity'/'Assets'/'Federfuchs'
num=r'([-+]?(?:[0-9]+(?:[.][0-9]*)?|[.][0-9]+))f?'
b=(ROOT/'Editor'/'MakeReferenceRoom.cs').read_text()
s=(ROOT/'Runtime'/'RoomSeatInteraction.cs').read_text()
def numvalues(snippet):
    return tuple(map(float,re.findall(num,snippet)))
boxes={}
for name, box in re.findall(r'Collider\("([^"]+)",([^\n;]+?)\);',b):
    x0,x1,z0,z1,h,*y=numvalues(box)
    base=y[0] if y else 0
    boxes[name]=(x0,x1,z0,z1,base,base+h)
spawn=numvalues(re.search(r'rig\.transform\.position=P\(([^)]*)\)',b)[1])
eye_height=numvalues(re.search(r'eyes\.transform\.localPosition=Vector3\.up\*([^;]+);',b)[1])[0]
radius=numvalues(re.search(r'chara\.radius=([^;]+);',b)[1])[0]
eyes=np.array([numvalues(t) for t in re.findall(r'new\(([^)]*)\)',re.search(r'Eyes=\{([^}]+)\}',s)[1])])

def pdist(point, box):
    x,z,y=point
    a,b,c,d,e,f=box
    return np.linalg.norm([max(a-x,0,x-b),max(c-z,0,z-d),max(e-y,0,y-f)])
def intersect(a,b,box,pad):
    # Segment vs padded AABB is conservative for an actual swept sphere.
    bounds=np.array(box).reshape(3,2)+[-pad,pad]
    lo,hi=0.,1.
    for p,q,(mn,mx) in zip(a,b,bounds):
        if abs(q-p)<1e-10:
            if p<mn or p>mx: return False
        else:
            c,d=sorted(((mn-p)/(q-p),(mx-p)/(q-p)))
            lo,hi=max(lo,c),min(hi,d)
            if lo>hi:return False
    return True
def native_ground():
    step=float(os.environ.get('CLEARANCE_STEP','.01')); xs=np.arange(-3.35,3.35,step); zs=np.arange(0,6.41,step)
    x,z=np.meshgrid(xs,zs,indexing='ij')
    valid=np.ones(x.shape,dtype=bool); extra=float(os.environ.get('CLEARANCE_EXTRA','.03'))
    for name,(a,b,c,d,e,f) in boxes.items():
        if f<=0:continue
        valid&=np.hypot(np.maximum(np.maximum(a-x,x-b),0),np.maximum(np.maximum(c-z,z-d),0))>radius+extra
    regions,_=label(valid)
    sid=regions[np.argmin(abs(xs-spawn[0])),np.argmin(abs(zs-spawn[1]))]
    assert sid!=0, 'spawn inside inflated object'
    return np.column_stack((x[regions==sid],z[regions==sid]))
corrected=os.environ.get('CANDIDATE')=='1'
include_throw=os.environ.get('THROW_SOLID')=='1'
if corrected:
    # Fit the sofa to hard upholstery. The draped textile is optional geometry.
    boxes['sofa']=(-2.17,-1.087,1.31,3.78,0,1.05)
    if include_throw:
        boxes['draped blanket']=(-2.02,-.775,1.24,1.975,0,.91)
        # Match the leading extent of the hard table at -.252m.
        boxes['table']=(-.258,.80,1.74,3.36,0,.51)
reachable=native_ground()
def best_seat(eye, aspect):
    t=np.tan(np.deg2rad(74/2)) # largest permitted zoom setting
    r=max(.078,.045*np.sqrt(1+t*t*(1+aspect*aspect))+.007)
    stat=[name for name,box in boxes.items() if pdist(eye,box)<=r]
    if stat:return r,stat,None
    for x,z in sorted(reachable[np.linalg.norm(reachable-eye[:2],axis=1)<=1.35],key=lambda p:np.linalg.norm(p-eye[:2])):
        if not any(intersect((x,z,eye_height),eye,box,r) for box in boxes.values()):
            return r,[],(round(float(x),3),round(float(z),3))
    return r,['all tested routes blocked by conservative camera sweep'],None
def matrix(n):
    if 'matrix' in n:return np.array(n['matrix']).reshape(4,4).T
    x,y,z,w=n.get('rotation',(0,0,0,1))
    out=np.eye(4)
    out[:3,:3]=np.array([
        [1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],
        [2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],
        [2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])@np.diag(n.get('scale',(1,1,1)))
    out[:3,3]=n.get('translation',(0,0,0))
    return out
def asset_boxes():
    with (ROOT/'Art'/'reference-interactive-room.glb').open('rb') as f:
        h=f.read(20)
        assert h[:4]==b'glTF'
        model=json.loads(f.read(struct.unpack_from('<I',h,12)[0]))
    nodes=model['nodes']
    transforms={}
    def walk(i,parent):
        transforms[i]=parent@matrix(nodes[i])
        for child in nodes[i].get('children',[]):walk(child,transforms[i])
    for i in model['scenes'][model.get('scene',0)]['nodes']:walk(i,np.eye(4))
    by_name={n.get('name'):i for i,n in enumerate(nodes)}
    o,r,d=(transforms[by_name[k]][:3,3] for k in ('FF_SPACE_ORIGIN','FF_SPACE_RIGHT','FF_SPACE_DEPTH'))
    axes=np.stack((r-o,d-o,np.cross(r-o,d-o)))
    assert np.allclose(axes@axes.T,np.eye(3))
    def corners(i,n):
        if 'mesh' in n:
            mesh=model['meshes'][n['mesh']]
            for prim in mesh['primitives']:
                a=model['accessors'][prim['attributes']['POSITION']]
                # Transform bounding corners (can overestimate rotating geometry).
                p=np.array(list(itertools.product(*zip(a['min'],a['max']))))
                yield ((p@transforms[i][:3,:3].T+transforms[i][:3,3])-o)@axes.T
        for c in n.get('children',[]):yield from corners(c,nodes[c])
    return nodes, by_name, corners

print(f'Walkable component at spawn: {len(reachable)} sampled cells; body radius={radius:.3f}m + {float(os.environ.get("CLEARANCE_EXTRA",".03")):.3f}m allowance; candidate={corrected}, throw-solid={include_throw}')
for aspect in [390/844,844/390]:
    for name,eye in zip(('sofa','window','chair','pouf'),eyes,strict=True):
        r,blocked,witness=best_seat(eye,aspect)
        print(f'seat {name} aspect {aspect:.3f} camera r={r:.3f} witness {witness} blockers={blocked}')
nodes,by_name,corners=asset_boxes()
for key in ('RecordCabinetDoor_L','RecordCabinetDoor_R','Hollow hand-glazed ceramic mug','FF_SofaLamp gedrehter Standfuß','Sofa · tiefer stoffbezogener Sockel','Sofa · eingezogene kreisförmige Polsterrolle','Burgunderwolldecke über naher Armlehne','Forged end fascia stud'):
    i=by_name[key]; vertices=np.concatenate(list(corners(i,nodes[i])))
    print(key,'XZ+height extrema:',vertices.min(0).round(3),vertices.max(0).round(3))
