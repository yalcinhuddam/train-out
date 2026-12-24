"""Export the active TrainOut.blend without replacing it or running the generator.
Use the Blender Scripting workspace or pass the .blend file before -P on the command line.
"""
import bpy, pathlib, struct, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
if not bpy.data.filepath:
    raise RuntimeError("Open the saved TrainOut.blend file first")
root=pathlib.Path(bpy.data.filepath).parent.parent
paint="00BDFC"
parts={}
# Portal shells are projected from the two UV islands in Unity. Keep the old
# sculpted studies editable in Blender without loading them on every level.
for key in ["Engine","Sleeper","Rail","Gamepad","Heart","Gear"]+["Digit"+str(i) for i in range(11)]:
    group=bpy.data.objects[key]
    items=[]
    for ob in group.children:
        if ob.type!="MESH" or ob.hide_render: continue
        mat=ob.active_material
        if not mat: raise ValueError("Missing material: "+ob.name)
        rgb=mat.name[:6].upper()
        if rgb!=paint:
            rgb=bytes(max(0,min(255,round(v**(1/2.2)*255))) for v in mat.diffuse_color[:3]).hex().upper()
        items.append((ob,rgb))
    if not items: raise RuntimeError("Empty group: "+key)
    parts[key]=items
bpy.context.view_layer.update()
# Store evaluated positions, split normals, paint mask and indexed triangles.
def xyz(v): return (v.x,v.z,v.y)
deps=bpy.context.evaluated_depsgraph_get()
def occluders(items):
    coords,faces=[],[]
    for ob,_ in items:
        ev=ob.evaluated_get(deps)
        m=ev.to_mesh()
        offset=len(coords)
        coords.extend(ob.matrix_local@v.co for v in m.vertices)
        faces.extend(tuple(offset+i for i in p.vertices) for p in m.polygons)
        ev.to_mesh_clear()
    return BVHTree.FromPolygons(coords,faces)
rays=[]
for i in range(48):
    z=(i+.5)/24-1
    r=math.sqrt(1-z*z)
    rays.append(Vector((math.cos(i*2.39996)*r,math.sin(i*2.39996)*r,z)))
def visibility(tree,pos,normal):
    base=pos+normal*.12
    total=0
    for v in rays:
        weight=v.dot(normal)
        if weight<=0: continue
        dist=tree.ray_cast(base,v,19)[3]
        if dist is not None: total+=weight*(1-dist/19)**2
    return max(.51,1-.62*total/12)
target=root/'Assets/TrainOut/Art/Toys.bytes'
partial=target.with_suffix('.tmp')
with partial.open('wb') as f:
    f.write(struct.pack('<4si',b'TOY2',len(parts)))
    for key,items in parts.items():
        verts,indices={},[]
        # A moving key casts a triangular stain if baked into the broad
        # ivory face. Keep contact shading on the key, not its old footprint.
        if key=="Gamepad":
            tree=occluders([(ob,c) for ob,c in items if 'action button' not in ob.name])
        else:
            tree=occluders(items) if key=="Engine" else None
        for ob,c in items:
            ev=ob.evaluated_get(deps)
            m=ev.to_mesh()
            m.calc_loop_triangles()
            mat=ob.matrix_local
            mask=255 if c==paint else 0
            colour=bytes.fromhex('FFFFFF' if c==paint else c)+bytes([mask])
            matrix=mat.to_3x3().inverted_safe().transposed()
            normals=[xyz((matrix@n.vector).normalized()) for n in m.corner_normals]
            colors=[colour]*len(m.vertices)
            if tree:
                for idx,v in enumerate(m.vertices):
                    ao=visibility(tree,mat@v.co,(matrix@v.normal).normalized())
                    if 'chimney' in ob.name: ao=.96+.04*ao
                    if 'boiler' in ob.name: ao=.45+.55*ao
                    if 'glass' in ob.name: ao=.90
                    if 'honey lamp' in ob.name: ao=1
                    if key=="Engine":
                        # Moving parts should not carry a baked crank shadow.
                        if ob.get("drive") or "cylinder" in ob.name: ao=.92+.08*ao
                        else: ao=.12+.88*ao
                        ao*=ob.get("tone",1.0)
                    colors[idx]=bytes(round(a*ao) for a in colour[:3])+colour[3:]
            pos=[xyz((mat@v.co)*.01) for v in m.vertices]
            # The low three bits drive the crank. Static finishes occupy the upper five.
            engine_tag=bytes([ob.get('drive',0) | (ob.get('surface',0)<<3)])
            for t in m.loop_triangles:
                for li in reversed(t.loops):
                    k=struct.pack('<6f',*pos[m.loops[li].vertex_index],*normals[li])+colors[m.loops[li].vertex_index]
                    if key=="Engine": k+=engine_tag
                    indices.append(verts.setdefault(k,len(verts)))
            ev.to_mesh_clear()
        print(key,len(verts),len(indices)//3)
        f.write(struct.pack('<B',len(key))+key.encode()+struct.pack('<ii',len(verts),len(indices)))
        f.writelines(verts)
        f.write(struct.pack('<%dH'%len(indices),*indices))

partial.replace(target)
