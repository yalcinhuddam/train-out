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
def stack(x):
    # Turn the neck, rolled lip and recessed bore as one continuous profile.
    # The neck starts below the boiler skin, including in the end-on pose.
    profile=[(8.6,54),(8.6,68),(8.6,75),(8.6,79.8),(8.65,81.45),(9.0,82.1),
             (10.35,82.8),(11.25,83.6),(11.75,84.6),(11.9,85.4),(11.9,89.2),
             (11.68,90.55),(11.0,91.85),(10.25,92.55),(9.15,93.0),
             (7.3,93.0),(6.5,92.9),(5.95,92.4),(5.5,91.6),
             (5.3,90.5),(5.3,85.2),(5.0,84.6)]
    n=48
    verts=[(r*cos(2*pi*i/n),r*sin(2*pi*i/n),h) for r,h in profile for i in range(n)]
    faces=[]
    for j in range(len(profile)-1):
        for i in range(n):
            a=j*n+i
            b=j*n+(i+1)%n
            faces.append((a,b,b+n,a+n))
    faces.append(tuple(range(len(verts)-n,len(verts))))
    mesh=bpy.data.meshes.new('Turned chimney')
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    bpy.ops.object.select_all(action='DESELECT')
    ob=bpy.data.objects.new('Turned chimney',mesh)
    bpy.context.collection.objects.link(ob)
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    surface(finish('chimney',(x,0,0),'3A393E'),5)

# One locomotive in all directions. The mechanical parts are authored in
# upper crank position. Drive IDs follow the vertex groups in Porcelain.
group('Engine',(0,0,0))
silver='CFD1D4'
gold='FFCA07'
glass='24252D'
across=(pi/2,0,0)
forward=(0,pi/2,0)
def tone(ob,value):
    ob['tone']=value
    return ob
def drive(ob,part):
    ob['drive']=part
    return ob

# Surface IDs are baked into the static part of the engine vertex stream.
def surface(ob,code):
    ob['surface']=code
    return ob

cab=surface(box('cab',(-21.5,0,42),(55.5,61.6,68),paint,6.5),2)
# Cut the reveal before putting the glass inside it. Keep the cutters editable
# but out of the game mesh and the baked ambient occlusion.
def recess(name,loc,dims):
    cutter=box(name,loc,dims,glass,5.2)
    cutter.hide_render=True
    cutter.display_type='WIRE'
    cut=cab.modifiers.new(name,'BOOLEAN')
    cut.operation='DIFFERENCE'
    cut.object=cutter
    cut.solver='EXACT'

recess('back window opening',(-50,0,57.5),(11,39,29.8))
surface(box('rear glass',(-46.8,0,57.5),(3.4,40,31),glass,1.1),3)
for side in (-1,1):
    recess('side window opening',(-21.5,side*30,57.6),(35,10,27.3))
    surface(box('side glass',(-21.5,side*27.4,57.6),(36,3.2,28),glass,1.1),3)
lip=cab.modifiers.new('Window reveal','BEVEL')
lip.width=1.05
lip.segments=3
lip.angle_limit=.68
lip.harden_normals=True
cab.modifiers.new('Window normals','WEIGHTED_NORMAL').keep_sharp=True

# A crowned canopy with a rounded overhanging skirt and a transverse arch.
roof=surface(soft('roof',(-21.8,0,79.8),(57.1,63.8,12.5),paint,.42,.64,segments=56,bands=24),1)
for vertex in roof.data.vertices:
    p=vertex.co
    w=p.y/32.3
    u=p.x/28.85
    top=max(0,p.z/6.5)
    # The lip follows the arch above the rear window even at the two corners.
    p.z-=1.8+3.1*w*w+1.55*u*u-2.8*w**4
    p.z+=2.8*max(0,-p.z/7)-3.4*max(0,-u)**3*w*w
    p.x-=1.15*w*w*(1-.40*u)
    p.y*=1-.16*top*top
    p.x*=1-.19*top*top
    p.x+=.55+.7*top-.75*max(0,-u)**3+.4*max(0,-p.z/7)*u
roof.data.update()
# Continue the canopy into a shallow arch framing the rear glass.
eave=surface(soft('arched eave',(-48.4,0,77.1),(4.2,60.5,7.6),paint,.39,.62,segments=48,bands=16),1)
for vertex in eave.data.vertices:
    p=vertex.co
    w=p.y/30.25
    p.z-=5.0*w*w
    p.x+=3.5*w**6
    p.y*=.965
eave.data.update()
surface(soft('boiler',(21,0,38.2),(55,59,54.4),paint,.95,.46,forward,segments=48,bands=18),4)
surface(tone(disc('boiler collar',(44.5,0,39),26.5,8,paint,3.2,'x'),.89),6)
surface(soft('boiler door',(48,0,39),(49,49,12),paint,1,.72,forward,bands=12),6)
surface(disc('lamp bezel',(53,0,39),10.7,5.4,'24252B',1.9,'x'),6)
surface(soft('lamp lens',(55,0,39),(16,16,5),'4F5156',1,.90,forward,bands=10),6)
stack(25.6)
tone(soft('underframe',(1,0,13),(99,46,14),paint,.35,.50),.64)
tone(soft('buffer beam',(42,0,17),(27,54,26),paint,.55,.62),.92)
tone(disc('socket base',(-48.8,0,32),10,5,paint,1,'x'),.76)
disc('cord socket',(-51,0,32),8,6.2,paint,1.25,'x')

# +X is forward. Two dead centres, one crank phase on each visible side.
rear,front,axle,throw= -24,20,15,-3.4
bore=21.5
pin=axle-throw
link=19
run=math.sqrt(link**2-(bore-pin)**2)
slide=front+run
for side in (-1,1):
    for part,x in enumerate((rear,front),1):
        # Painted mudguards and graphite tyres enclose the moving mechanism.
        if part==2:
            tone(soft('wheel arch',(x,side*25.5,axle+5),(45,45,11),paint,1,.59,across,bands=12),.88)
        drive(soft('tyre',(x,side*27,axle),(38,38,14),'242428',1,.52,across,segments=36,bands=12),part)
        drive(disc('wheel rim',(x,side*33,axle),14,3.8,'2A2A2E',1.65,'y'),part)
        drive(soft('wheel cap',(x,side*34,axle),(20,20,3.1),'28282D',1,.80,across,bands=10),part)
        drive(disc('crank boss',(x,side*37,pin),7.8,4.4,'6E6C6F',1.5,'y'),3)
        drive(soft('silver pin',(x,side*39,pin),(12,12,4.6),'C6C4C3',1,.72,across,segments=24,bands=10),3)
    drive(box('coupling bar',((rear+front)/2,side*36.95,pin),(front-rear,5.1,9.4),'BDBABB',2.22),3)
    # Cylinder supported by the frame, polished rod travels inside the sleeve.
    y=side*34.8
    barrel=side*27
    tone(box('cylinder mount',(45,side*24,19),(9,9,9),paint,2.2),.80)
    soft('cylinder',(48,barrel,bore),(12,12,12),paint,1,.26,forward,bands=10)
    disc('cylinder end',(43,barrel,bore),5.2,2.5,'77777D',1.1,'x')
    soft('cylinder cap',(52.1,barrel,bore),(12,12,5),paint,1,.58,forward,bands=10)
    drive(disc('plunger',(slide+6.1,side*33.5,bore),1.5,12.2,'787880',.55,'x'),4)
    drive(disc('crosshead',(slide,y,bore),2.6,3.4,'6D6B70',.8,'y'),4)
    drive(disc('crosshead pin',(slide,y+side*1.8,bore),1.7,1.1,'999CA3',.42,'y'),4)
    rod=box('connecting rod',((slide+front)/2,y,(pin+bore)/2),(link,2.8,3.6),'756966',1.15)
    rod.rotation_euler.y=-math.atan2(bore-pin,run)
    drive(rod,5)

group('Sleeper',(0,105,0))
box('ceramic tie',(0,0,4.5),(15.6,62,10),'C8BCB5',3.1)
group('Rail',(0,160,0))
soft('steel',(0,0,14),(11,10,100),'B1B0B6',.58,.14,(0,pi/2,0),segments=24,bands=8)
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
left=[(-23.5+22.5*cos(a),25.5*sin(a)-3.5) for a in [pi/2+i*pi/16 for i in range(21)]]
outline=left+[(-5,-20.8),(0,-20.1),(5,-20.8)]+[(-x,y) for x,y in reversed(left)]
solid('warm base',outline,-9,0,'C8B09A',4)
solid('ivory shell',outline,-2,11,'FFF3E6',6.1)
cross=[(-4,-12),(4,-12),(4,-4),(12,-4),(12,4),(4,4),
       (4,12),(-4,12),(-4,4),(-12,4),(-12,-4),(-4,-4)]
solid('D pad',[(x-23,y-3.5) for x,y in cross],9,16,'353A49',2.1)
# The raised key slides into the shell when pressed. No separate dark seat.
soft('action button',(19.5,-4,14.5),(22.6,22.6,16),paint,1,.70,segments=48,bands=20)
soft('cord sleeve',(0,24,1),(19,16,17),paint,.45,.58,segments=24,bands=12)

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
