"""Render one actual submodel from a local .blend/.glb without saving over it.

Examples:
  blender -b --python render_object_check.py -- --asset output/room.blend --prefix RecordConsole --output console.png
  blender -b --python render_object_check.py -- --asset output/chair.glb --all --output chair.png --azimuth 30
  blender -b --python render_object_check.py -- --asset output/room.blend --collection HearthVariants --list
"""
import argparse
import json
import math
from pathlib import Path
import sys
import bpy
from mathutils import Vector

HOME = Path(__file__).resolve().parent
RENDERABLE = {'MESH', 'CURVE', 'SURFACE', 'FONT', 'META', 'VOLUME', 'GREASEPENCIL'}

def arguments():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--asset',type=Path,help='Source .blend or .glb. Otherwise use current scene.')
    p.add_argument('--prefix',action='append',default=[],help='Exact starting sequence (case-insensitive); selects matching objects and descendants.')
    p.add_argument('--collection',action='append',default=[],help='Exact collection name, including descendant collections.')
    p.add_argument('--all',action='store_true',help='Render all art in this asset.')
    p.add_argument('--list',action='store_true',help='Print top-level names, collections and matched bounds; do not render.')
    p.add_argument('--output',type=Path,default=Path('object.png'),help='Basename relative to output/model-checks, or explicit local path.')
    p.add_argument('--azimuth',type=float,default=28.,help='Degrees from front -Y toward +X; 180 is +Y.')
    p.add_argument('--elevation',type=float,default=20.,help='Degrees above horizontal.')
    p.add_argument('--width',type=int,default=1000)
    p.add_argument('--height',type=int,default=1000)
    p.add_argument('--samples',type=int,default=30)
    p.add_argument('--denoise',action='store_true',help='Use optional OpenImageDenoise when the Blender build supports it.')
    p.add_argument('--transparent',action='store_true',help='Exclude the ground and render a transparent background.')
    p.add_argument('--no-report',action='store_true',help='Write the PNG/JPEG without a bounds report.')
    a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    if not (160<=a.width<=3072 and 160<=a.height<=3072 and 1<=a.samples<=256 and -20<=a.elevation<=80):
        p.error('Use dimensions 160..3072, samples 1..256, elevation -20..80.')
    if not (a.prefix or a.collection or a.all or a.list):
        p.error('A prefix, collection name, or explicit --all is required.')
    return a

def read_asset(path):
    if path is None:
        return
    path=path.expanduser().resolve(strict=True)
    suffix=path.suffix.lower()
    if suffix=='.blend':
        bpy.ops.wm.open_mainfile(filepath=str(path),load_ui=False)
    elif suffix=='.glb':
        bpy.ops.object.select_all(action='SELECT')
        bpy.ops.object.delete(use_global=False)
        bpy.ops.import_scene.gltf(filepath=str(path))
    else:
        raise ValueError('Expected .blend or .glb asset')

def select_models(a,scene):
    candidates=set()
    for prefix in a.prefix:
        matching=[o for o in scene.objects if o.name.casefold().startswith(prefix.casefold())]
        if not matching:
            raise ValueError(f'No object starts with {prefix!r}')
        for o in matching:candidates.add(o);candidates.update(o.children_recursive)
    for name in a.collection:
        c=bpy.data.collections.get(name)
        if c is None:raise ValueError(f'No collection named {name!r}')
        candidates.update(c.all_objects)
    if a.all:candidates.update(scene.objects)
    return list(sorted((o for o in candidates if o.name in scene.objects and o.type in RENDERABLE),key=lambda o:o.name))

def render_positions(targets):
    bpy.context.view_layer.update()
    deps=bpy.context.evaluated_depsgraph_get()
    res=[]
    for o in targets:
        q=o.evaluated_get(deps)
        corners=[q.matrix_world @ Vector(c) for c in q.bound_box]
        if corners and all(all(math.isfinite(x) for x in c) for c in corners):res.extend(corners)
    if not res:raise ValueError('Selection has no valid geometry bounds')
    return res

def fixture(scene,a,points):
    lo=Vector(tuple(min(v[i] for v in points) for i in range(3)))
    hi=Vector(tuple(max(v[i] for v in points) for i in range(3)))
    center=(lo+hi)*.5
    scale=max(.04,max(hi-lo))
    scene.render.engine='CYCLES'
    scene.cycles.device='CPU'
    scene.cycles.samples=a.samples
    scene.cycles.use_denoising=a.denoise
    scene.cycles.max_bounces=5
    scene.render.resolution_x=a.width
    scene.render.resolution_y=a.height
    scene.render.resolution_percentage=100
    scene.render.pixel_aspect_x=scene.render.pixel_aspect_y=1
    scene.render.film_transparent=a.transparent
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.view_settings.exposure=0.
    scene.view_settings.gamma=1.
    world=bpy.data.worlds.new('Model check · neutral studio')
    world.use_nodes=True
    bg=world.node_tree.nodes.get('Background')
    bg.inputs['Color'].default_value=(.42,.45,.52,1)
    bg.inputs['Strength'].default_value=.27
    scene.world=world
    az,el=map(math.radians,(a.azimuth,a.elevation))
    eye=Vector((math.sin(az)*math.cos(el),-math.cos(az)*math.cos(el),math.sin(el)))
    cd=bpy.data.cameras.new('Model check · measured 3/4')
    cam=bpy.data.objects.new(cd.name,cd)
    scene.collection.objects.link(cam);scene.camera=cam
    cam.location=center+eye*scale*3.1
    cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
    cd.type='ORTHO'
    cd.ortho_scale=1
    cd.clip_start=max(.001,scale*.003)
    cd.clip_end=max(20.,scale*30.)
    bpy.context.view_layer.update()
    inv=cam.matrix_world.inverted()
    viewpoints=[inv@q for q in points]
    xmin,xmax=min(q.x for q in viewpoints),max(q.x for q in viewpoints)
    ymin,ymax=min(q.y for q in viewpoints),max(q.y for q in viewpoints)
    cframe=cd.view_frame(scene=scene)
    nativew=max(q.x for q in cframe)-min(q.x for q in cframe)
    nativeh=max(q.y for q in cframe)-min(q.y for q in cframe)
    localcenter=Vector(((xmin+xmax)*.5,(ymin+ymax)*.5,0))
    cam.location+=cam.rotation_euler.to_matrix()@localcenter
    cd.ortho_scale=1.19*max((xmax-xmin)/nativew,(ymax-ymin)/nativeh,.035)
    def light(name,offset,relative_power,size,color):
        ld=bpy.data.lights.new(name,type='AREA')
        ld.energy=relative_power*scale*scale
        ld.shape='DISK';ld.size=size*scale;ld.color=color
        o=bpy.data.objects.new(name,ld);scene.collection.objects.link(o)
        o.location=center+Vector(offset)*scale
        o.rotation_euler=(center-o.location).to_track_quat('-Z','Y').to_euler()
    light('Model check · large warm key',(1.0,-1.7,1.9),630,1.5,(1.0,.90,.76))
    light('Model check · restrained fill',(-1.3,-.4,.85),255,1.45,(.83,.91,1.0))
    light('Model check · high rim',(-.25,1.65,1.8),460,1.35,(1.0,.92,.79))
    if not a.transparent:
        bpy.ops.mesh.primitive_plane_add(size=scale*24,location=(center.x,center.y,lo.z-scale*.004))
        ground=bpy.context.object;ground.name='Model check · cyclorama'
        m=bpy.data.materials.new('Model check · matte graphite backdrop')
        m.use_nodes=True
        p=m.node_tree.nodes.get('Principled BSDF')
        p.inputs['Base Color'].default_value=(.115,.103,.096,1)
        p.inputs['Roughness'].default_value=.88
        ground.data.materials.append(m)
    return lo,hi,cam

def main():
    a=arguments()
    read_asset(a.asset)
    scene=bpy.context.scene
    targets=select_models(a,scene)
    if a.list:
        report={'roots':[o.name for o in scene.objects if not o.parent],
                'collections':sorted(c.name for c in bpy.data.collections),
                'matched':len(targets)}
        if targets:
            q=render_positions(targets)
            report['bounds_m']=[[min(o[i] for o in q) for i in range(3)],[max(o[i] for o in q) for i in range(3)]]
        print(json.dumps(report,ensure_ascii=False))
        return
    if not targets:raise ValueError('No matching renderable models')
    points=render_positions(targets)
    target_set=set(targets)
    for o in scene.objects:
        o.hide_render=o not in target_set
    for o in targets:
        for c in o.users_collection:c.hide_render=False
    lo,hi,cam=fixture(scene,a,points)
    output=a.output
    if not output.is_absolute() and output.parent==Path('.'):
        output=HOME/'output'/'model-checks'/output
    output=output.resolve()
    if output.suffix.lower() not in ('.png','.jpg','.jpeg'):
        raise ValueError('Output must be PNG or JPEG')
    if a.transparent and output.suffix.lower()!='.png':
        raise ValueError('Transparent output requires PNG')
    output.parent.mkdir(parents=True,exist_ok=True)
    im=scene.render.image_settings
    im.file_format='PNG' if output.suffix.lower()=='.png' else 'JPEG'
    im.color_mode='RGBA' if a.transparent else 'RGB'
    im.quality=93
    scene.render.filepath=str(output)
    bpy.ops.render.render(write_still=True)
    if not output.is_file() or output.stat().st_size==0:
        raise RuntimeError('No inspection image written')
    if not a.no_report:
        side={'sources':str(a.asset) if a.asset else bpy.data.filepath,
              'prefix':a.prefix,'collection':a.collection,'count':len(targets),
              'bounds_m':[list(lo),list(hi)],'camera':list(cam.location),
              'view_deg':[a.azimuth,a.elevation],'resolution':[a.width,a.height]}
        output.with_suffix('.json').write_text(json.dumps(side,indent=2,ensure_ascii=False)+'\n')
    print(f'MODEL_CHECK_OK: {len(targets)} original objects -> {output}',flush=True)

if __name__=='__main__':
    main()
