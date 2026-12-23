"""Blender 5.2: blender -b -t 4 -P Blender/create_models.py
Editable, non-destructive toy kit. X is forward, Z is up. Units: 100 per Unity metre.
The small mesh bundle uses vertex colours, alpha is the player paint mask.
"""
import bpy, math, mathutils, struct, pathlib
from math import pi, sin, cos
from mathutils import Matrix
root = pathlib.Path(__file__).resolve().parent.parent
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.scale_length=.01
scene.render.engine='CYCLES'
scene.cycles.samples=24
scene.view_settings.view_transform='Standard'
parts={}
paint='00BDFC'
def group(name, origin):
    global current
    current=name
    parts[name]=[]
    holder=bpy.data.objects.new(name,None)
    scene.collection.objects.link(holder)
    holder.location=origin
    holder.empty_display_size=8

def finish(name,loc,c,b=0,rot=(0,0,0),smooth=True):
    ob=bpy.context.object
    ob.name=current+' '+name
    ob.location=loc
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    ob.rotation_euler=rot
    ob.parent=bpy.data.objects[current]
    if smooth:
        for p in ob.data.polygons: p.use_smooth=True
    if b:
        mod=ob.modifiers.new('Soft edge','BEVEL')
        mod.width=b
        mod.segments=5 if b>=6 else 3
        mod.harden_normals=True
        w=ob.modifiers.new('Face normals','WEIGHTED_NORMAL')
        w.keep_sharp=True
    mat=bpy.data.materials.get(c)
    if not mat:
        mat=bpy.data.materials.new(c)
        rgb=bytes.fromhex(c)
        mat.diffuse_color=tuple((a/255)**2.2 for a in rgb)+(1,)
    ob.data.materials.append(mat)
    parts[current].append((ob,c))
    return ob

def box(name,loc,dims,c,b):
    bpy.ops.mesh.primitive_cube_add(size=1)
    bpy.context.object.dimensions=dims
    return finish(name,loc,c,b)

def disc(name,loc,r,depth,c,b=1,axis='z'):
    bpy.ops.mesh.primitive_cylinder_add(vertices=32,radius=r,depth=depth)
    return finish(name,loc,c,b,{'z':(0,0,0),'x':(0,pi/2,0),'y':(pi/2,0,0)}[axis])

def oval(name,loc,scale,c):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=14,radius=1)
    bpy.context.object.scale=scale
    return finish(name,loc,c)
    
# Continuously curved profiles make both the silhouettes and the enamel reflections round.
def soft(name,loc,dims,c,roundness=.42,cap=.52,rot=(0,0,0),segments=32,bands=14):
    def sp(x,p):
        return math.copysign(abs(x)**p,x)
    verts=[(0,0,-dims[2]/2)]
    faces=[]
    for i in range(1,bands):
        v=pi*(i/bands-.5)
        radius=sp(cos(v),cap)
        for j in range(segments):
            a=j*2*pi/segments
            verts.append((dims[0]*radius*sp(cos(a),roundness)*.5,
                          dims[1]*radius*sp(sin(a),roundness)*.5,
                          dims[2]*sp(sin(v),cap)*.5))
    last=len(verts)
    verts.append((0,0,dims[2]/2))
    for j in range(segments):
        a=1+j
        b=1+(j+1)%segments
        faces.append((0,b,a))
        for k in range(bands-2):
            faces.append((a,b,b+segments,a+segments))
            a+=segments
            b+=segments
        faces.append((a,b,last))
    m=bpy.data.meshes.new(name)
    m.from_pydata(verts,[],faces)
    m.update()
    bpy.ops.object.select_all(action='DESELECT')
    ob=bpy.data.objects.new(name,m)
    bpy.context.collection.objects.link(ob)
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    return finish(name,loc,c,rot=rot)
def stack(x,base):
    soft('chimney',(x,0,base+8),(22,22,26),paint,1,.32)
    bpy.ops.mesh.primitive_torus_add(major_radius=9.5,minor_radius=2.7,major_segments=32,minor_segments=10)
    finish('rolled lip',(x,0,base+21),paint)
    disc('chimney well',(x,0,base+20.5),7.4,1,paint,.3)
# One locomotive in all directions. The mechanical parts are authored in
# bottom crank position. Drive IDs follow the vertex groups in Porcelain.
group('Engine',(0,0,0))
silver='CFD1D4'
gold='FFCA07'
glass='162F4D'
across=(pi/2,0,0)
forward=(0,pi/2,0)
def tone(ob,value):
    ob['tone']=value
    return ob
def drive(ob,part):
    ob['drive']=part
    return ob

soft('cab',(-20,0,44.5),(56,54,74),paint,.31,.34,segments=40,bands=16)
soft('roof',(-20,0,82.5),(62,60,22.5),paint,.59,.74,segments=48,bands=20)
soft('boiler',(22,0,39),(52,52,55),paint,1,.27,forward,segments=48,bands=18)
tone(disc('boiler collar',(47,0,39),26.6,7,paint,2.45,'x'),.83)
disc('boiler door',(50.4,0,39),21.9,3.0,paint,1.32,'x')
disc('lamp bezel',(52.7,0,39),9.6,3.2,'DDDCDD',1.4,'x')
soft('honey lamp',(54.1,0,39),(15.9,15.9,6.6),gold,1,.90,forward,bands=10)
stack(27,61)
tone(soft('underframe',(1,0,10),(95,43,10),paint,.27,.38),.65)
tone(soft('bumper',(51,0,9.2),(13,53,11),paint,.45,.55),.68)
soft('rear window rim',(-47.1,0,56),(23,36,3),'102039',.32,.5,forward,bands=8)
soft('rear glass',(-48.15,0,56),(20.5,33,2.2),glass,.32,.53,forward,bands=8)
tone(disc('socket base',(-48.1,0,32),7,3,paint,1,'x'),.76)
disc('cord socket',(-51,0,32),5.65,5.6,paint,1.25,'x')

# +X is forward. Two dead centres, one crank phase on each visible side.
rear,front,axle,throw= -24,20,15,4.7
bore=21.5
pin=axle-throw
link=19
run=math.sqrt(link**2-(bore-pin)**2)
slide=front+run
for side in (-1,1):
    soft('window rim',(-20,side*26.85,56.5),(39,26.5,3.2),'102039',.31,.53,across,bands=8)
    soft('glass',(-20,side*28.05,56.5),(36,23.4,2.6),glass,.29,.55,across,bands=8)
    for part,x in enumerate((rear,front),1):
        drive(soft('tyre',(x,side*24.5,axle),(37,37,14),'252632',1,.59,across,segments=36,bands=12),part)
        drive(tone(disc('enamel rim',(x,side*31,axle),12.85,2.7,paint,1.1,'y'),.83),part)
        drive(soft('wheel cap',(x,side*32.1,axle),(21.8,21.8,3.4),paint,1,.80,across,bands=10),part)
        drive(disc('crank boss',(x,side*35.45,pin),4.1,3.4,silver,1,'y'),3)
        drive(soft('brass pin',(x,side*37.35,pin),(5.85,5.85,2.6),gold,1,.72,across,segments=20,bands=8),3)
    drive(box('coupling bar',((rear+front)/2,side*35.35,pin),(front-rear,3.1,5.15),silver,1.25),3)
    # Cylinder supported by the frame, polished rod travels inside the sleeve.
    y=side*35.4
    barrel=side*30
    tone(box('cylinder mount',(49,side*24,19),(10,10,9),paint,2.2),.80)
    soft('cylinder',(50,barrel,bore),(13,13,11.8),paint,1,.26,forward,bands=10)
    disc('cylinder end',(44.9,barrel,bore),6.6,3.0,silver,1.1,'x')
    soft('cylinder cap',(55.1,barrel,bore),(13.4,13.4,5.5),silver,1,.58,forward,bands=10)
    drive(disc('plunger',(slide+6.1,side*33.5,bore),1.75,12.2,silver,.55,'x'),4)
    drive(disc('crosshead',(slide,y,bore),3.25,3.4,silver,.8,'y'),4)
    drive(disc('crosshead pin',(slide,y+side*1.8,bore),1.7,1.1,'999CA3',.42,'y'),4)
    rod=box('connecting rod',((slide+front)/2,y,(pin+bore)/2),(link,2.8,4.45),silver,1.15)
    rod.rotation_euler.y=-math.atan2(bore-pin,run)
    drive(rod,5)

group('Sleeper',(0,105,0))
box('ceramic tie',(0,0,4.5),(16,80,10),'C7BBB2',4.5)
group('Rail',(0,160,0))
soft('steel',(0,0,14),(11.5,13,100),'B1B0B6',.66,.14,(0,pi/2,0),segments=20,bands=8)
# Retro controller. The rounded lobes share a shallow notch at the thumb side.
def solid(name,loop,z0,z1,c,bevel):
    n=len(loop)
    verts=[(x,y,z) for z in (z0,z1) for x,y in loop]
    faces=[tuple(reversed(range(n))),tuple(range(n,n*2))]
    faces.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    bpy.ops.object.select_all(action='DESELECT')
    ob=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(ob)
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    return finish(name,(0,0,0),c,bevel)

group('Gamepad',(145,5,0))
left=[(-24+22*cos(a),22*sin(a)) for a in [pi/2+i*pi/16 for i in range(21)]]
outline=left+[(-5,-13.1),(0,-12.6),(5,-13.1)]+[(-x,y) for x,y in reversed(left)]
solid('coloured base',outline,-8,0,paint,3)
solid('ivory shell',outline,-1,10,'FFF8F0',4.8)
cross=[(-4,-12),(4,-12),(4,-4),(12,-4),(12,4),(4,4),
       (4,12),(-4,12),(-4,4),(-12,4),(-12,-4),(-4,-4)]
solid('D pad',[(x-23,y) for x,y in cross],9,16,'353A49',2.1)
for i,(x,y) in enumerate([(14,-5),(29,5)]):
    disc('button seat',(x,y,10),8.4,1.5,'BAAFA5',.7)
    soft('action button',(x,y,12),(15.5,15.5,12),paint,1,.84,segments=20,bands=8)
soft('cord sleeve',(0,23,1),(21,17,13),paint,.78,.65,segments=20,bands=8)

# The running rails point along +X. Three courses rise into a brick arch.
group('Tunnel',(245,275,0))
lip=-68
spring_x=-12
spring_z=81
inner,outer=68,92
arch_rotation=mathutils.Quaternion((1,1,1),2*pi/3).to_euler()
for side in (-1,1):
    for i,colour in enumerate(('C94622','D95124','E75B24')):
        block=box('springer',((lip+spring_x)/2,side*(inner+outer)/2,(i+.5)*spring_z/3),
                  (spring_x-lip,outer-inner,spring_z/3),colour,3.6)
        block['jamb_side']=side

def arch_points(r,a,b,n):
    return [(r*cos(t),spring_z+r*sin(t)) for t in
            (a+(b-a)*i/n for i in range(n+1))]

wedges=11
for i in range(wedges):
    a,b=pi*i/wedges,pi*(i+1)/wedges
    profile=arch_points(outer,a,b,2)+arch_points(inner,b,a,2)
    colour=('E95922','F36929','F8722D','FC7C30','F9752A','FF8538')[min(i,wedges-1-i)]
    tile=solid('terracotta',profile,lip,spring_x+1,colour,3.1)
    tile.rotation_euler=arch_rotation

# A broad hemisphere, with the widest course at ground level.
radius=155
base_lat=0
cut_lat=64
centre_x=32
cut=(centre_x-spring_x)/radius
side_shift=54
height=208
def dome_tile(start,end,low,high,colour):
    verts,faces=[],[]
    columns=6
    rows=4
    for skin in (1,.84):
        grid=[]
        for j in range(rows+1):
            lat=math.radians(low+(high-low)*j/rows)
            extent=pi if low>=cut_lat else math.acos(-min(.76,cut/cos(lat)))
            ring=[]
            for k in range(columns+1):
                lon=extent*(2*(start+(end-start)*k/columns)-1)
                r=skin*cos(lat)
                ring.append(len(verts))
                verts.append((centre_x+radius*r*cos(lon),105*r*sin(lon),height*skin*sin(lat)))
            grid.append(ring)
        for a,b in zip(grid,grid[1:]):
            for k in range(columns):
                face=[a[k],a[k+1],b[k+1],b[k]]
                faces.append(face if skin==1 else face[::-1])
        border=grid[0]+[r[-1] for r in grid[1:]]
        border+=grid[-1][-2::-1]
        border+=[r[0] for r in grid[-2:0:-1]]
        if skin==1:
            outer=border
        else:
            for i in range(len(border)):
                faces.append((outer[i],outer[i-1],border[i-1],border[i]))
    mesh=bpy.data.meshes.new('Domed brick')
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    bpy.ops.object.select_all(action='DESELECT')
    ob=bpy.data.objects.new('Domed brick',mesh)
    bpy.context.collection.objects.link(ob)
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    brick=finish('dome',(0,0,0),colour,4)
    if low<36 and (start==0 or end==1):
        brick['jamb_side']=-1 if start==0 else 1
    edge=brick.modifiers['Soft edge']
    edge.limit_method='ANGLE'
    edge.angle_limit=math.radians(36)
    edge.segments=2

for low,high,blocks,colors in [
    (base_lat,11,9,('C8421F','CF4821','CA4621')),
    (11,23,8,('DF4F20','E65021','DA4B1F')),
    (23,36,9,('EE5F22','EA5A23')),
    (36,49,8,('F86E27','F96D26')),
    (49,cut_lat,7,('FF792B','FC782C')),
    (cut_lat,77,10,('FF8738','FC8235'))]:
    for k in range(blocks):
        dome_tile(k/blocks,(k+1)/blocks,low,high,colors[min(k,blocks-k-1)%len(colors)])
soft('dome crown',(centre_x,0,height-10),(74,51,20),'FF873B',1,1,segments=32,bands=10)

# Recess the dark arch behind the running rails. Keep the side walls open at the lip.
for side in (-1,1):
    wall=box('jamb',((lip+6)/2,side*(inner+1),spring_z/2),(4-lip,3,spring_z),'482821',1)
    wall['jamb_side']=side
vault=arch_points(inner+2,0,pi,2*wedges)+arch_points(inner-2,pi,0,2*wedges)
lining=solid('vault',vault,lip+2,7,'38211B',0)
lining.rotation_euler=arch_rotation
cap=[(-inner-2,0),(inner+2,0)]+arch_points(inner+2,0,pi,2*wedges)
for name,x in [('depth',0),('rear shade',7)]:
    back=solid(name,cap,x,x+3,'2F1C16',1)
    back.rotation_euler=arch_rotation
box('sill',((lip+4)/2,0,2),(4-lip,2*inner+2,4),'38231B',1)
# Rake the front of the side portals so the opening can still be seen
# in orthographic profile. Leave the bore axis parallel to the train.
bpy.context.view_layer.update()
for name,side,origin in [('TunnelLeft',1,(-100,275,0)),('TunnelRight',-1,(-475,275,0))]:
    group(name,origin)
    for source,material in parts['Tunnel']:
        obj=source.copy()
        obj.data=source.data.copy()
        scene.collection.objects.link(obj)
        obj.parent=bpy.data.objects[name]
        obj.name=source.name.replace('Tunnel',name,1)
        if source.get('jamb_side',0)*side<0:
            obj["behind_rails"]=True
        local=source.matrix_local
        inverse=local.inverted()
        for vertex in obj.data.vertices:
            v=local@vertex.co
            # Only rake the entrance. Keep the hemisphere circular in profile.
            # Ease the apparent slope across the opening at the fixed camera tilt.
            # The sole stays on the ground and the rear crown remains level.
            if 'dome' not in source.name:
                v.z+=side*.12*v.y*min(1,max(0,v.z/spring_z))
            if 'dome' in source.name:
                # Wrap the high courses over the back of the arch, tapering
                # the opening as the courses approach the top of the vault.
                if 'crown' not in source.name and v.x<centre_x:
                    rise=max(0,min(1,(v.z-122)/61,(200-v.z)/17))
                    shoulder=max(0,min(1,side*v.y/43))
                    overhang=(centre_x-v.x)*rise*rise
                    v.x-=overhang*.55*shoulder
                    v.z-=overhang*.14*(1-shoulder)
                v.x+=side_shift
            elif 'springer' in source.name or 'terracotta' in source.name:
                t=min(1,max(0,(v.x-lip)/(spring_x-lip)))
                v.x+=side*.94*v.y*(1-t)+(side_shift+4)*t
                v.z-=t*8*max(0,(v.z-spring_z)/outer)**2
            elif 'rear shade' not in source.name and 'depth' not in source.name:
                v.x+=side*.94*v.y*max(0,v.x/lip)
            vertex.co=inverse@v
        obj.data.update()
        parts[name].append((obj,material))
# The HUD uses bevelled vector outlines so it scales without importing system fonts into the game.
def glyph(contours):
    c=bpy.data.curves.new('Icon outline','CURVE')
    c.dimensions='2D'
    c.fill_mode='BOTH'
    c.extrude=.35
    c.bevel_depth=.5
    c.bevel_resolution=2
    for loop in contours:
        sp=c.splines.new('POLY')
        sp.points.add(len(loop)-1)
        for point,(x,y) in zip(sp.points,loop): point.co=(x,y,0,1)
        sp.use_cyclic_u=True
    obj=bpy.data.objects.new('Icon',c)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.convert(target='MESH')
    finish('face',(0,0,0),paint)
group('Heart',(220,0,0))
glyph([[(1.59*16*sin(a)**3,1.39*(13*cos(a)-5*cos(2*a)-2*cos(3*a)-cos(4*a))+3)
        for a in [i*2*pi/96 for i in range(96)]]])
group('Gear',(220,92,0))
def ring(n,fn):
    return [(cos(a)*fn(a),sin(a)*fn(a)) for a in [i*2*pi/n for i in range(n)]]
glyph([ring(144,lambda a:26+3.5*math.tanh(1.65*cos(8*a))),ring(48,lambda a:12)[::-1]])
font=bpy.data.fonts.load('/System/Library/Fonts/Supplemental/Arial Rounded Bold.ttf')
for i,ch in enumerate('0123456789:'):
    group('Digit'+str(i),(i*37-100,-120,0))
    bpy.ops.object.text_add()
    ob=bpy.context.object
    ob.data.font=font
    ob.data.body=ch
    ob.data.size=50
    ob.data.bevel_depth=.62
    ob.data.extrude=.25
    ob.data.bevel_resolution=2
    ob.data.resolution_u=5
    bpy.ops.object.convert(target='MESH')
    center=sum((mathutils.Vector(b) for b in ob.bound_box),mathutils.Vector())/8
    for v in ob.data.vertices: v.co-=center
    finish('embossed',(0,0,0),paint)
scene.world=bpy.data.worlds.new("Studio")
scene.world.color=(.75,.75,.75)
bpy.ops.object.light_add(type='SUN',location=(0,-300,400),rotation=(.56,-.55,0))
bpy.context.object.data.energy=2.2
bpy.ops.object.camera_add(location=(190,-460,490))
cam=scene.camera=bpy.context.object
cam.rotation_euler=(mathutils.Vector((15,30,5))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=530
cam.data.clip_end=3000
for ar in bpy.context.screen.areas:
    if ar.type=='VIEW_3D':
        ar.spaces.active.region_3d.view_perspective='CAMERA'
        ar.spaces.active.overlay.show_overlays=False
bpy.ops.object.select_all(action='DESELECT')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Blender'/'TrainOut.blend'))
# Use the same exporter when the kit is edited by hand.
exec(compile((root/'Blender'/'export_models.py').read_text(),'export_models.py','exec'))
