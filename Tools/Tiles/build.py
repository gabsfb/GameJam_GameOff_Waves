# Blender 4.3 background script. Pass the output folder after --.
import bpy, math, random, sys, zlib, struct
from pathlib import Path
import numpy as np
from mathutils import Vector, Quaternion
out=Path(sys.argv[-1]).resolve()
out.mkdir(parents=True,exist_ok=True)
def png(name,a):
    def chunk(k,b):
        return struct.pack('>I',len(b))+k+b+struct.pack('>I',zlib.crc32(k+b))
    a=np.uint8(np.clip(a,0,255))
    h,w,c=a.shape
    raw=b''.join(b'\0'+r.tobytes() for r in a)
    (out/(name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(raw))+chunk(b'IEND',b''))

# 16 surface swatches. Relief drives tangent normals and multi-radius cavity occlusion.
palette='303250 424976 9395b2 238280 283443 536574 7f787b e6a347 782f65 894c45 212335 423a5c 32ffe2 f62d98 ffb442 9c5cf9'.split()
rng=np.random.default_rng(40)
side=256
rgb,normal,ao,glow=[np.zeros((1024,1024,3)) for _ in range(4)]
y,x=np.mgrid[:side,:side]
def noise(n):
    return rng.normal(size=(side//n,side//n)).repeat(n,0).repeat(n,1)
for i,col in enumerate(palette):
    base=np.array(list(bytes.fromhex(col)))
    grain=noise(2)*.032+noise(8)*.038+noise(16)*.028
    edge=np.minimum.reduce([x,y,255-x,255-y])
    h=grain*1.7
    lit=1+grain
    if i<4 or i in (8,11):
        # Pixel-stepped mineral cells and tiny bright inclusions.
        u=x//3*3
        v=y//3*3
        distances=np.sort([(u-a)**2+(v-b)**2 for a,b in rng.integers(-18,275,(55,2))],axis=0)
        d=(distances[1]-distances[0])/(np.sqrt(distances[1])+1)
        h+=np.minimum(1,d/6)*.7
        lit+=np.where(d<1.8,-.25,.09*np.sin(np.sqrt(distances[0])*.095))
        lit+=.35*(noise(4)>2.25)
    elif i<12:
        mask=(edge<14)&(edge>9)
        h-=mask*.9
        lit-=mask*.5
        for a,b in [(20,20),(235,20),(20,235),(235,235)]:
            d=np.hypot(x-a,y-b)
            h+=(d<5)*.8-(d<8)*.4
            lit+=(d<5)*.32-(d<8)*.18
        if i==7:lit*=np.where((x+y//2)%82<38,.24,1)
        if i==10:
            slots=(x%27<11)&(edge>23)
            lit-=slots*.65
            h-=slots*1.3
        lit+=((noise(4)>1.25)&(edge<19))*.45
    h+=np.minimum(1,edge/8)
    dy,dx=np.gradient(h)
    n=np.stack([-dx,dy,np.full_like(h,.61)],axis=-1)
    occ=sum(np.maximum(0,np.roll(h,s,axis=ax)-h) for ax in (0,1) for s in (-12,-4,4,12))/8
    region=np.s_[i//4*side:(i//4+1)*side,i%4*side:(i%4+1)*side]
    normal[region]=(n/np.linalg.norm(n,axis=-1,keepdims=True)+1)*127.5
    ao[region]=255*np.clip(1-occ[:,:,None]*.75,.14,1)
    rgb[region]=lit[:,:,None]*base
    if i>=12:glow[region]=rgb[region]
for name,data in zip(['Albedo','Normal','Occlusion','Emission'],[rgb,normal,ao,glow]):png(name,data)

bpy.ops.wm.read_factory_settings(use_empty=True)
def face(v,k):
    start=len(verts)
    verts.extend(v)
    polys.append(tuple(range(start,start+len(v))))
    colors.append(k)

def block(x,y,z,w,d,h,k,b=.035,tilt=0):
    # Chamfered panels with a separate bevel band. Z up, +Y uphill.
    b=min(w*.18,d*.18,h*.26,b)
    a=w/2
    c=d/2
    def ring(inset,t):
        u=a-inset
        v=c-inset
        r=b*.94
        return [(x+i,y+j,z+t+j*tilt) for i,j in
                [(-u+r,-v),(u-r,-v),(u,-v+r),(u,v-r),(u-r,v),(-u+r,v),(-u,v-r),(-u,-v+r)]]
    # Thin details use a simple box rather than sub-pixel chamfers.
    if min(w,d,h)<.24:
        def corners(t):
            return [(x+i,y+j,z+t+j*tilt) for i,j in [(-a,-c),(a,-c),(a,c),(-a,c)]]
        low,high=corners(-h/2),corners(h/2)
        face(low[::-1],k)
        face(high,k)
        for i in range(4):
            face([low[i-1],low[i],high[i],high[i-1]],k)
        return
    bottom=ring(0,-h/2)
    mid=ring(0,h/2-b)
    top=ring(b*.78,h/2)
    face(bottom[::-1],k)
    face(top,k)
    for lo,hi in [(bottom,mid),(mid,top)]:
        for i in range(8):
            j=(i+1)%8
            face([lo[i],lo[j],hi[j],hi[i]],k)

def strand(points,r,k,segments=6):
    # Swept chitin roots, mineral shoots and utility lines
    rings=[]
    for i,p in enumerate(points):
        axis=Vector(points[min(i+1,len(points)-1)])-Vector(points[max(0,i-1)])
        axis.normalize()
        normal=axis.cross(Vector((0,1,0))).normalized()
        ring=[Vector(p)+Quaternion(axis,j*math.tau/segments)@normal*r[i] for j in range(segments)]
        if rings:
            for j in range(segments):
                a=rings[-1]
                face([a[j-1],a[j],ring[j],ring[j-1]],k)
        rings.append(ring)
    face(rings[0][::-1],k)
    face(rings[-1],k)

def around(fn):
    for i in range(4):
        start=len(verts)
        fn()
        q=Quaternion((0,0,1),math.pi*.5*i)
        verts[start:]=[q@Vector(p) for p in verts[start:]]

def export(name):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],polys)
    mesh.update()
    uv=mesh.uv_layers.new()
    for f,k in zip(mesh.polygons,colors):
        ax=max(range(3),key=lambda i:abs(f.normal[i]))
        ids=[i for i in range(3) if i!=ax]
        coords=[mesh.vertices[j].co for j in f.vertices]
        for t,i in enumerate(ids):
            lo=min(p[i] for p in coords)
            span=max(.00001,max(p[i] for p in coords)-lo)
            for j,p in zip(f.loop_indices,coords):
                v=.02+.96*(p[i]-lo)/span
                uv.data[j].uv[t]=(v+k%4)/4 if t==0 else (v+3-k//4)/4
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    # FBX axis conversion maps Blender +Y to Unity -Z. Correct the export only.
    from mathutils import Matrix
    flip=Matrix.Rotation(math.pi,4,'Z')
    mesh.transform(flip)
    mesh.update()
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'MESH'},bake_anim=False,bake_space_transform=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=False)
    mesh.transform(flip.inverted())
    mesh.update()
    obj.select_set(False)

for theme in ('Grotto','Drain','Neon'):
    wild=theme=='Grotto'
    drain=theme=='Drain'
    shell=0 if wild else 4
    light=12 if wild else 14 if drain else 13
    def wall():
        if wild:
            for i in range(5):
                x=i*.78-1.56
                z=-.91+random.uniform(-.13,.13)
                block(x,-1.88,(z-1.5)/2,.776,.21,z+1.5,0,.073)
                block(x,-1.87,(z-.25)/2,.776,.23,-z-.25,1,.065)
                block(x,-1.885,z,.67,.215,.058,15,.01)
        else:
            for x in [-1.76,1.76]:
                block(x,-1.86,-.9,.37,.27,1.2,5,.05)
                block(x,-1.91,-.57,.29,.18,.14,7)
            block(0,-1.875,-1.41,3.95,.24,.17,5)
            block(-.78,-1.846,-.94,1.26,.15,.58,10)
            block(-.78,-1.935,-.57,1.25,.073,.09,light)
            strand([(.1,-1.89,-1.34),(.1,-1.89,-.85),(.28,-1.89,-.68),(1.48,-1.89,-.68)],[.089]*4,9 if drain else 5,8)
            block(.97,-1.91,-1.12,.88,.09,.065,12)
            if drain:
                for i in range(3):
                    x=.35*i-.44
                    strand([(x-.17,-1.87,-.25),(x+.2,-1.92,-.6),(x,-1.93,-.91),(x-.04,-1.95,-1.39)],[.123,.092,.055,.009],8)
    for kind in ('Ground','Path','Platform','Bridge','Ramp','Stairs'):
        random.seed(theme+kind)
        verts,polys,colors=[],[],[]
        stairs=kind=='Stairs'
        ramp=kind=='Ramp'
        ground=kind=='Ground'
        bridge=kind=='Bridge'
        top=(3 if ground else 2) if wild else (10 if ground else 6 if drain else 5)
        if not (stairs or ramp or bridge):
            block(0,0,-.865,3.69,3.69,1.27,shell)
            around(wall)
        if stairs or ramp:
            for i in range(8):
                y=-1.75+.5*i
                z=(i+(.5 if ramp else 1))*1.5/8
                slope=.375 if ramp else 0
                block(0,y,(z-.28)/2,4,.5,z+.28,top,.014 if ramp else .035,slope)
                for x in [-1.78,1.78]:
                    block(x,y,z+.018,.26,.49,.047,shell,.01,slope)
                    if i%2==0:block(x,y,z+.05,.095,.38,.025,light,.006,slope)
        else:
            block(0,0,-.218,4,4,.188,shell)
            n=3 if wild else 2
            for i in range(n):
                for j in range(n):
                    step=4/n
                    block((i+.5)*step-2,(j+.5)*step-2,-.074,step-.009,step-.009,.148,top,.032)
            if kind=='Path':
                for sign in [-1,1]:
                    if wild:
                        for i in range(6):
                            block(sign*1.83,-1.65+i*.66,.025,.29,.61,.08,1,.018)
                            if i%2: block(sign*1.81,-1.65+i*.66,.069,.095,.19,.025,12)
                    else:
                        block(sign*1.91,0,.016,.128,4,.036,10,.009)
                        block(sign*1.91,0,.042,.066,3.83,.018,12 if drain else 13,.004)
            if not wild and not drain and not bridge:
                for sign in [-1,1]:
                    for j in [-1,1]:
                        block(sign*1.25,j*1.51,.021,.48,.23,.043,4)
                        block(sign*1.25,j*1.51,.051,.38,.092,.025,7)
            if bridge:
                for x in [-1.78,1.78]:
                    block(x,0,-.37,.41,4,.26,shell)
                    block(x,0,.058,.21,4,.13,shell)
                    for y in [-1.65,1.65]:
                        block(x,y,.21,.24,.24,.42,shell)
                        block(x,y,.44,.19,.19,.08,light)
            if drain and not bridge:
                for sign in [-1,1]:
                    block(sign*1.44,0,.029,.42,3.69,.063,4)
                    for j in range(11):
                        block(sign*1.44,-1.62+j*.325,.068,.315,.208,.02,10,.004)
                    for j in [-1,0,1]:
                        block(sign*1.69,j*1.53,.076,.062,.35,.027,14)
            if wild and ground:
                for x,y in [(-1.21,-1.21),(1.21,.87),(-.91,1.18)]:
                    for j in range(5):
                        angle=random.uniform(0,6.28)
                        dx,dy=math.cos(angle),math.sin(angle)
                        strand([(x,y,.018),(x+.18*dx,y+.18*dy,.08),(x+.38*dx,y+.38*dy,.18),(x+.57*dx,y+.57*dy,.4)],[.046,.172,.133,.012],3 if j%2 else 8,5)
                    for j in range(7):
                        a=random.uniform(-.4,.4)
                        b=random.uniform(-.31,.31)
                        h=random.uniform(.27,.81)
                        strand([(x,y,0),(x+a*.62,y+b*.62,h*.49),(x+a,y+b,h*.88),(x+a*1.25,y+b,h)],[.042,.128,.084,.006],15 if j%3 else 12,5)
            elif drain and ground:
                for i in range(6):
                    x=random.uniform(-1.12,1.12)
                    phase=random.uniform(0,6.28)
                    points=[(x+.33*math.sin(j*.85+phase),-1.94+j*.388,.06+.069*math.sin(j*.82+phase)) for j in range(11)]
                    strand(points,[.025,.06,.1,.125,.15,.175,.15,.13,.105,.07,.014],8 if i%2 else 11)
                    for j in [3,5,7]:
                        a,b,c=points[j]
                        strand([(a,b,c),(a+.062,b,c+.165),(a+.03,b,c+.24)],[.035,.078,.019],15 if i%2 else 14)
            elif not wild:
                for x in [-1.69,1.69]:
                    for y in [-1.54,1.54]:
                        block(x,y,.009,.24,.64,.025,7 if drain else 10)
                        block(x,y,.028,.066,.51,.02,light)
        export(theme+kind)
        obj=bpy.context.view_layer.objects.active
        obj.location=(('Ground','Path','Platform','Bridge','Ramp','Stairs').index(kind)*5,('Grotto','Drain','Neon').index(theme)*6,0)
# Make the source library self-contained for material editing in Blender.
mat=bpy.data.materials.new('Aquifer')
mat.use_nodes=True
nodes=mat.node_tree.nodes
links=mat.node_tree.links
shader=nodes.get("Principled BSDF")
shader.inputs["Roughness"].default_value=.62
def texture(name,y):
    t=nodes.new('ShaderNodeTexImage')
    t.location=(-900,y)
    t.image=bpy.data.images.load(str(out/(name+'.png')))
    if name in ['Normal','Occlusion']:t.image.colorspace_settings.name='Non-Color'
    t.image.pack()
    return t.outputs['Color']
blend=nodes.new('ShaderNodeMixRGB')
blend.blend_type='MULTIPLY'
blend.inputs[0].default_value=.72
blend.location=(-400,350)
links.new(texture('Albedo',570),blend.inputs[1])
links.new(texture('Occlusion',260),blend.inputs[2])
links.new(blend.outputs[0],shader.inputs['Base Color'])
normalmap=nodes.new('ShaderNodeNormalMap')
normalmap.location=(-380,-40)
normalmap.inputs['Strength'].default_value=.48
links.new(texture('Normal',-70),normalmap.inputs['Color'])
links.new(normalmap.outputs[0],shader.inputs['Normal'])
links.new(texture('Emission',-380),shader.inputs['Emission Color'])
shader.inputs['Emission Strength'].default_value=1.35
for obj in bpy.context.scene.objects:obj.data.materials.append(mat)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out.parent/'Terrain.blend'))

