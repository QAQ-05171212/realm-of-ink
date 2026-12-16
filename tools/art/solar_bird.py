"""Blender 4.5 LTS. Run with blender -b --factory-startup --python tools/art/solar_bird.py."""
from math import cos, sin, pi, radians
from pathlib import Path
import json
import bpy
from mathutils import Vector, Matrix

root = Path(__file__).resolve().parents[2]
out = root / 'artifacts' / 'foundry'
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
palette = dict(gold='cc8c39', bronze='286660', glow='ffb232', ion='37f3ec', jade='112d34', red='95291c')
materials = {}
for name, color in palette.items():
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = tuple((int(color[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    mat.metallic = .68
    mat.roughness = .3
    materials[name] = mat

def mesh(name, coat, verts, faces, smooth=0):
    data = bpy.data.meshes.new(name)
    data.from_pydata(verts, [], faces)
    data.update()
    assert not data.validate()
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.data.materials.append(materials[coat])
    if smooth:
        mod = obj.modifiers.new('Polish', 'SUBSURF')
        mod.levels = smooth
        mod.render_levels = smooth
    return obj

def loft(name, coat, spine, widths, thickness, smooth=1):
    # Octagonal sections follow the profile in the bird's frontal plane.
    verts,faces=[],[]
    for i,(x,z,y) in enumerate(spine):
        a,b=spine[max(i-1,0)],spine[min(i+1,len(spine)-1)]
        tangent=Vector((b[0]-a[0],b[1]-a[1])).normalized()
        for j in range(8):
            c,s=cos(j*pi/4)*widths[i],sin(j*pi/4)*thickness[i]
            verts.append((x+c*tangent.y,y+s,z-c*tangent.x))
            if i:
                h=(i-1)*8+j
                k=(i-1)*8+(j+1)%8
                faces.append((h,k,k+8,h+8))
    faces += [tuple(reversed(range(8))),tuple(range(len(verts)-8,len(verts)))]
    return mesh(name,coat,verts,faces,smooth)

def filament(name, coat, pts, size):
    data=bpy.data.curves.new(name,'CURVE')
    data.dimensions='3D'
    data.bevel_depth=size
    data.bevel_resolution=0
    data.resolution_u=4
    data.use_fill_caps=True
    spline=data.splines.new('BEZIER')
    spline.bezier_points.add(len(pts)-1)
    for node,(x,z,y) in zip(spline.bezier_points,pts):
        node.co=x,y,z
        node.handle_left_type=node.handle_right_type='AUTO'
    obj=bpy.data.objects.new(name,data)
    scene.collection.objects.link(obj)
    data.materials.append(materials[coat])

loft('Breast','bronze',[(0,-.83,0),(0,-.32,0),(0,0,-.01),(0,.24,0),(.09,.46,0),(.04,.63,0),(-.08,.72,0),(-.2,.66,0)],
     [.02,.19,.31,.27,.09,.14,.16,.025],[.015,.15,.26,.19,.11,.12,.106,.016],2)
loft('Beak','gold',[(-.11,.68,0),(-.22,.66,0),(-.36,.6,0),(-.39,.54,0)],[.07,.084,.043,.002],[.07,.069,.026,.002])
for i in range(4):
    filament('Plume','gold' if i%2==0 else 'glow',[(0,.74,.02),(.23,.83-i*.06,.01),(.42+i*.035,.99-i*.12,.04),(.58+i*.04,1.16-i*.12,0)],.018-i*.002)
for side in (-1,1):
    filament('Eye','ion',[(-.139,.699,.101*side),(-.086,.711,.127*side),(-.034,.738,.121*side)],.014)
    for layer in range(2):
        for i in range(12-layer*3):
            u=i/(11-layer*3)
            att=1-layer*.37
            length=(1.97-.97*u**1.45)*att
            height=(1.38-2.52*u)*att
            x0=.16+.47*(1-u)
            y0=.18+.26*(1-u)
            pts=[]
            for j in range(8):
                t=j/7
                x=side*(x0+t*length+.095*sin(t*pi))
                z=y0+height*t-.36*sin(t*pi)+.042*t*t
                y=.11*u-.17*layer+.09*sin(pi*t)+.07*t*t
                pts.append((x,z,y))
            w=[.04,.08,.142,.16,.135,.084,.038,.002]
            loft('Flight feather','gold' if i%4==0 else ('bronze' if layer==0 else 'jade'),pts,
                 [a*att for a in w],[a*.4*att for a in w],0)
            filament('Quill','glow' if i%3==0 else 'gold',[(x,z,y-.049*att) for x,z,y in pts[1::2]],.011*att)
    filament('Leading edge','gold',[(0,.08,-.18),(.41*side,.52,-.13),(.76*side,.69,-.1),(1.33*side,.74,-.12),(2.05*side,1.24,-.04)],.043)
    for j in range(4):
        pts=[]
        for i in range(8):
            t=i/7
            pts.append((side*(.025+t*(.21+j*.31)+.14*sin(t*pi*2)), -.18-t*(1.98-.26*j),.18*t))
        loft('Streamer','gold' if j%2 else 'bronze',pts,[.02,.063,.054,.034,.044,.103,.086,.002],[.022]*8)
        filament('Tail vein','ion' if j==1 else 'glow',[(x,z,y-.026) for x,z,y in pts[::2]],.009)
    for j in range(5):
        x=side*(.14+.022*j)
        filament('Chest filigree','gold',[(0,-.34+j*.104,-.22),(x,-.21+j*.1,-.183),(x,.02+j*.08,-.14)],.017)
loft('Heart','glow',[(0,-.25,-.26),(0,.03,-.26),(0,.24,-.26)],[.008,.108,.005],[.006,.056,.008])
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=str(out/'GoldenCrow.blend'))
graph=bpy.context.evaluated_depsgraph_get()
packed={}
for obj in scene.objects:
    ob=obj.evaluated_get(graph)
    data=ob.to_mesh()
    data.calc_loop_triangles()
    batch=packed.setdefault(obj.data.materials[0].name,{'xyz':[],'tri':[]})
    base=len(batch['xyz'])//3
    for v in data.vertices:
        x,y,z=ob.matrix_world@v.co
        batch['xyz'].extend(round(k,5) for k in (x,z,y))
    for tri in data.loop_triangles:
        batch['tri'].extend(base+i for i in reversed(tri.vertices))
    ob.to_mesh_clear()
print('Golden Crow',len(scene.objects),'objects',sum(len(v['tri'])//3 for v in packed.values()),'triangles')
(root/'site/art/solar-bird.json').write_text(json.dumps(packed,separators=(',',':'))+'\n',encoding='utf-8')
