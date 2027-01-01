"""Blender 4.5: build vertex-painted naval instruments in camera space (metres)."""
import bpy, math, os, sys
from mathutils import Vector
from math import sin,cos,pi
out=sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
iron=(.13,.19,.20); dark=(.04,.055,.06); brass=(.75,.51,.22); trim=(.36,.42,.38)
ivory=(.92,.88,.70); wood=(.42,.19,.085); red=(.88,.17,.06); green=(.21,.79,.46)
def point(p):return Vector((-p[0],-p[2],p[1]))
def make(obj,c,bev=0):
    if bev:
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        b=obj.modifiers.new('Rounded edges','BEVEL');b.width=bev;b.segments=2
        bpy.ops.object.modifier_apply(modifier=b.name)
    attr=obj.data.color_attributes.new('Col','BYTE_COLOR','CORNER')
    for v in attr.data:v.color_srgb=(*c,1)
def box(p,size,c,bev=.007):
    bpy.ops.mesh.primitive_cube_add(size=1,location=point(p))
    o=bpy.context.object;o.scale=(size[0],size[2],size[1]);make(o,c,bev)
def rod(a,b,r,c,n=12):
    p,q=point(a),point(b);d=q-p
    bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=d.length,location=(p+q)/2)
    ob=bpy.context.object;ob.rotation_euler=d.to_track_quat('Z','Y').to_euler();make(ob,c)
def ring(x,y,z,r,t,c):
    bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=t,major_segments=48,minor_segments=8,location=point((x,y,z)),rotation=(pi/2,0,0))
    make(bpy.context.object,c)
def gauge(x,y,z,r,angle):
    rod((x,y,z),(x,y,z+.04),r,dark,40);ring(x,y,z,r,.007,brass)
    for i in range(21):
        a=(i-10)*.22
        rod((x+sin(a)*r*.9,y+cos(a)*r*.9,z-.002),(x+sin(a)*r*(.69 if i%5==0 else .8),y+cos(a)*r*(.69 if i%5==0 else .8),z-.002),.002,red if i>17 else ivory,5)
    rod((x,y,z-.006),(x+r*.72*sin(angle),y+r*.72*cos(angle),z-.006),.004,ivory)
    rod((x,y,z-.011),(x,y,z),.012,brass)
def export(name):
    bpy.ops.object.select_all(action='SELECT');bpy.context.view_layer.objects.active=list(bpy.context.scene.objects)[0];bpy.ops.object.join()
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    o=bpy.context.object;o.name=name;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,name+'.fbx'),object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,use_triangles=True,colors_type='SRGB',bake_anim=False)
    bpy.ops.object.delete()
# Brass-rimmed engine gauges, riveted windshield, chart table, engine telegraph.
box((0,-.77,1.08),(3,1,.5),iron);box((0,-.25,1.12),(3,.055,.65),wood)
for k in (-1,1):
    x=k*.72
    box((x,.32,1.36),(.057,1.25,.075),iron)
    for i in range(8):rod((x,-.2+.14*i,1.31),(x,-.2+.14*i,1.34),.009,trim)
    box((k*.39,-.36,.82),(.37,.22,.1),trim)
    gauge(k*.32,-.35,.76,.076,k*.68);gauge(k*.48,-.35,.76,.055,-k*.3)
    for j in range(3):rod((k*(.33+.06*j),-.44,.756),(k*(.33+.06*j),-.44,.77),.013,[green,red,brass][j])
box((0,.78,1.3),(3,.14,.24),iron);box((0,.7,1.27),(3,.022,.14),brass)
box((0,-.43,.86),(.38,.47,.14),iron);gauge(0,-.34,.775,.115,.42)
rod((.64,-.6,.72),(.64,-.20,.76),.016,brass);rod((.57,-.20,.76),(.7,-.20,.76),.027,wood)
export('NavalBridge')
ring(0,0,0,.216,.021,wood);ring(0,0,-.016,.216,.006,brass)
for i in range(8):
    a=i*pi/4;x,y=sin(a),cos(a)
    rod((0,0,0),(.25*x,.25*y,0),.011,brass);rod((.24*x,.24*y,0),(.29*x,.29*y,0),.017,wood)
rod((0,0,-.04),(0,0,.08),.05,brass,32);rod((0,0,-.045),(0,0,-.04),.032,dark)
export('NavalWheel')
for k in (-1,1):
    box((k*.44,-.315,.67),(.49,.31,.27),iron)
    gauge(k*.322,-.23,.52,.059,k*.47)
    rod((k*.23,-.27,.72),(k*.27,-.065,.85),.016,brass)
    rod((k*.27,-.065,.85),(k*.27,-.065,1.23),.044,dark,24)
    ring(k*.27,-.065,.85,.044,.007,brass)
box((0,-.38,.83),(1.5,.18,.4),dark);export('NavalSight')
