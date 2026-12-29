import bpy,sys
from mathutils import Vector
from pathlib import Path
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=6
scene.cycles.max_bounces=2
scene.cycles.use_denoising=True
scene.render.resolution_x=1500
scene.render.resolution_y=860
scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Studio')
scene.world.color=(.13,.17,.24)
def aim(o,target):
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(pos,power,color,width):
    bpy.ops.object.light_add(type='AREA',location=pos)
    l=bpy.context.object
    l.data.energy=power
    l.data.color=color
    l.data.shape='DISK'
    l.data.size=width
    aim(l,(7,5,0))
for o in list(scene.objects):
    x,y,z=o.location
    o.location=(int(x/5)%3*5.85+(int(x/5)//3)*18,int(y/6)*7.1,0)
    if 'Bridge' in o.name:o.location.z=-1
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-1.52))
m=bpy.data.materials.new('Slate')
m.diffuse_color=(.015,.027,.049,1)
bpy.context.object.data.materials.append(m)
area((6,-3,20),4700,(.94,.98,1),15)
area((23,-5,16),3400,(1,.83,.73),12)
area((14,24,13),6200,(.35,.71,1),15)
bpy.ops.object.camera_add(location=(23,-36,36))
cam=scene.camera=bpy.context.object
aim(cam,(14.9,7.1,-.15))
cam.data.type='ORTHO'
cam.data.ortho_scale=38
scene.render.filepath=sys.argv[-1]
bpy.ops.render.render(write_still=True)
