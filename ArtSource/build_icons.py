"""Item, shop and menu icons, rendered from the same kit as the models. Run:
Blender -b --factory-startup -P ArtSource/build_icons.py -- <output folder>
Also exports ItemDrone.fbx, the companion worn by the head item."""
import sys, os, math
HERE=os.path.dirname(os.path.abspath(__file__)); __file__=os.path.join(HERE,"build_models.py")
exec(open(__file__).read().split("# ---------- obstacles that replace")[0])
DST=sys.argv[sys.argv.index("--")+1]
X90=(D(90),0,0)
def star(n,o,i,turn=math.pi/2,skew=0):
    p=[]
    for k in range(n): a=turn+2*math.pi*k/n; b=a+math.pi/n+skew; p+=[(math.cos(a)*o,math.sin(a)*o),(math.cos(b)*i,math.sin(b)*i)]
    return p
def disc(m,c,r,d,y=0,n=20,x=0,z=0): m.cyl(c,r,r,d,at=(x,y,z),rot=X90,n=n)
def heart(k): return [(16*math.sin(t)**3*k,(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))*k+k*1.6) for t in [2*math.pi*i/28 for i in range(28)]]
def Shuriken():
    m=M("Shuriken"); m.poly("steel",star(4,1.2,.42,D(20),-.18),.22,bevel=.05); disc(m,"coral",.36,.36); disc(m,"cream",.17,.42); return m
def ShurikenFire():
    m=M("ShurikenFire"); m.poly("coral",star(6,1.25,.62,D(10),-.42),.16,bevel=.03); m.poly("orange",star(6,.98,.5,D(4),-.35),.26,bevel=.03); m.poly("gold",star(4,.78,.32,D(20),-.18),.36,bevel=.04); disc(m,"cream",.17,.44); return m
def ShurikenBounce():
    m=M("ShurikenBounce"); m.poly("teal",star(3,1.3,.5,D(90),-.5),.24,bevel=.05); disc(m,"navy",.62,.3); disc(m,"sky",.44,.38); disc(m,"white",.18,.44); return m
def ShurikenSeeker():
    m=M("ShurikenSeeker"); m.poly("purple",star(4,1.25,.6,D(45),0),.2,bevel=.05); disc(m,"white",.6,.3); disc(m,"coral",.42,.36); disc(m,"white",.24,.42); disc(m,"black",.12,.46); return m
def ThunderBall():
    m=M("ThunderBall"); m.ball("navy",.92,sub=3,smooth=True)
    for i in range(10): a=2*math.pi*i/10; m.cyl("gold",.17,0,.36,at=(math.cos(a)*1.02,0,math.sin(a)*1.02),rot=(0,D(90)-a,0),n=6)
    m.poly("gold",[(.12,.62),(-.36,-.08),(-.04,-.08),(-.14,-.62),(.38,.12),(.06,.12),(.28,.62)],.2,at=(0,-.86,0),bevel=.03); return m
def Drone():
    m=M("ItemDrone"); m.ball("teal",.7,(0,0,0),(1,1,.9),sub=3,smooth=True); m.cyl("cream",.74,.74,.16,at=(0,0,-.02),n=18); disc(m,"navy",.4,.3,-.6,18); disc(m,"glow",.24,.36,-.62,16)
    m.cyl("steel_dark",.13,.13,.55,at=(0,-.62,-.42),rot=X90,n=10); m.cyl("wood_dark",.05,.05,.4,at=(0,0,.8),n=6); m.box("coral",(1.5,.2,.07),(0,0,1.0),bevel=.02); m.ball("gold",.12,(0,0,1.04),sub=1)
    for s in(-1,1): m.box("coral",(.34,.36,.12),(s*.84,.1,0),rot=(0,D(s*20),0),bevel=.03)
    return m
def Vest():
    m=M("Vest"); m.poly("teal",[(-.8,-1),(.8,-1),(.9,.2),(1.15,.75),(.55,1.05),(.3,.55),(-.3,.55),(-.55,1.05),(-1.15,.75),(-.9,.2)],.42,bevel=.08); m.box("cream",(.12,.5,1.5),(0,0,-.24),bevel=.02); m.box("wood",(1.72,.5,.2),(0,0,-.62),bevel=.03); m.box("gold",(.32,.56,.28),(0,0,-.62),bevel=.03)
    for s in(-1,1): m.box("navy",(.44,.52,.4),(s*.48,0,-.08),bevel=.05)
    return m
def Plate():
    m=M("Plate"); m.poly("steel",[(-.6,-1),(.6,-1),(.95,-.1),(1.0,.7),(.5,.95),(.28,.65),(-.28,.65),(-.5,.95),(-1.0,.7),(-.95,-.1)],.5,bevel=.1); m.poly("gold",[(0,.42),(.34,.05),(0,-.45),(-.34,.05)],.62,bevel=.04); m.box("steel_dark",(1.35,.58,.16),(0,0,-.72),bevel=.03)
    for s in(-1,1): m.ball("coral",.4,(s*1.02,0,.72),(1,.8,.8),sub=2)
    return m
def boot(m,x,c,trim,y=0):
    m.box(c,(.62,.66,1.0),(x-.12,y,.3),bevel=.12); m.box(c,(1.05,.66,.5),(x+.14,y,-.38),bevel=.16); m.box(trim,(.72,.76,.24),(x-.12,y,.82),bevel=.06); m.box("wood_dark",(1.12,.7,.18),(x+.14,y,-.68),bevel=.04)
def Boots(): m=M("Boots"); boot(m,-.42,"coral","cream",.35); boot(m,.28,"coral","cream",-.45); return m
def SpringBoots():
    m=M("SpringBoots"); boot(m,0,"purple","gold")
    for i in range(3): m.cyl("steel",.42,.42,.1,at=(.12,0,-.86-i*.2),rot=(0,D(9 if i%2 else -9),0),n=14)
    m.box("gold",(1.0,.6,.14),(.12,0,-1.45),bevel=.03); return m
def Charm():
    m=M("Charm")
    for i in range(13): a=D(20+i*140/12); m.ball("steel",.12,(math.cos(a)*.95,0,math.sin(a)*1.05+.1),sub=1)
    disc(m,"gold_dark",.78,.2,z=-.35,n=24); disc(m,"gold",.66,.28,z=-.35,n=24); m.poly("cream",star(5,.44,.19),.38,at=(0,0,-.35),bevel=.02); return m
def Locket():
    m=M("Locket")
    for i in range(13): a=D(20+i*140/12); m.ball("gold",.11,(math.cos(a)*.95,0,math.sin(a)*1.05+.1),sub=1)
    m.poly("gold",heart(.056),.26,at=(0,0,-.3),bevel=.05); m.poly("pink",heart(.041),.4,at=(0,0,-.3),bevel=.04); return m
def coins(m,x,y,z,n,r=.5):
    for i in range(n): m.cyl("gold" if i%2 else "gold_dark",r,r,.17,at=(x+(i%3-1)*.03,y,z+i*.18),n=18)
def CoinSmall(): m=M("CoinSmall"); coins(m,-.4,0,-.6,4); coins(m,.55,-.35,-.6,2); m.cyl("gold",.62,.62,.16,at=(.35,-.6,.25),rot=(D(80),0,D(12)),n=22); m.poly("gold_dark",star(5,.36,.16),.24,at=(.35,-.6,.25),rot=(D(-10),0,D(12))); return m
def CoinBag():
    m=M("CoinBag"); m.ball("wood",1.0,(0,0,-.2),(1,.8,.95),sub=3,smooth=True); m.cyl("wood",.4,.62,.5,at=(0,0,.85),n=12); m.cyl("coral",.46,.46,.16,at=(0,0,.66),n=12); disc(m,"gold",.46,.3,-.72,20,z=-.15); m.poly("gold_dark",star(5,.28,.12),.4,at=(0,-.72,-.15)); coins(m,-1.05,-.35,-1.0,3,.42); coins(m,1.0,-.4,-1.0,2,.42); return m
def CoinChest():
    m=M("CoinChest"); m.box("wood",(2.4,1.4,1.0),(0,0,-.55),bevel=.08); m.box("wood",(2.4,1.4,.55),(0,.75,.75),rot=(D(-62),0,0),bevel=.12)
    for x in(-.95,.95): m.box("gold",(.24,1.48,1.06),(x,0,-.55),bevel=.03); m.box("gold",(.24,1.46,.6),(x,.75,.75),rot=(D(-62),0,0),bevel=.03)
    m.box("gold",(.5,.2,.5),(0,-.74,-.3),bevel=.05)
    for i,(x,y) in enumerate(((-.7,-.2),(-.25,.1),(.25,-.25),(.7,.05),(0,.2),(-.5,.25),(.5,.3))): m.cyl("gold" if i%2 else "gold_dark",.4,.4,.14,at=(x,y,.05+.07*i),rot=(D(18*(i%3-1)),D(22*(i%2)-8),0),n=16)
    return m
def Crate():
    m=M("Crate"); m.box("purple",(2.0,1.6,1.3),(0,0,-.35),bevel=.08); m.box("purple",(2.2,1.8,.4),(0,0,.5),bevel=.08); m.box("gold",(.4,1.86,1.9),(0,0,-.12),bevel=.03); m.box("gold",(2.24,1.84,.12),(0,0,.32),bevel=.02)
    for s in(-1,1): m.ball("gold",.42,(s*.42,-.1,1.0),(1,.6,.62),sub=2,rot=(0,D(s*-24),0))
    m.poly("cream",star(5,.42,.18),.2,at=(0,-.96,-.3),bevel=.02); return m
def NoAds():
    m=M("NoAds"); m.box("navy",(1.9,.3,1.3),(0,.2,.05),bevel=.12); m.box("sky",(1.6,.36,1.0),(0,.18,.05),bevel=.06); m.poly("white",[(-.25,.34),(.38,.0),(-.25,-.34)],.5,at=(0,.12,.05),bevel=.03)
    n=30; pts=[(math.cos(2*math.pi*i/n),math.sin(2*math.pi*i/n)) for i in range(n)]
    for i in range(n): a=2*math.pi*i/n; m.box("coral",(.26,.24,.27),(math.cos(a)*1.12,-.2,math.sin(a)*1.12),rot=(0,-a,0),bevel=0)
    m.box("coral",(2.2,.22,.26),(0,-.2,0),rot=(0,D(45),0),bevel=0); return m
def Heart(): m=M("Heart"); m.poly("coral",heart(.068),.5,bevel=.12); m.ball("white",.17,(-.52,-.24,.52),(1.2,.5,.8),sub=2); return m
def Sword():
    m=M("Sword"); r=(0,D(38),0); q=lambda x,z:(x*math.cos(r[1])+z*math.sin(r[1]),0,-x*math.sin(r[1])+z*math.cos(r[1])); m.box("steel",(.42,.2,1.6),q(0,.45),rot=r,bevel=.08); m.box("white",(.12,.26,1.5),q(0,.45),rot=r,bevel=0); m.cyl("steel",.29,0,.4,at=q(0,1.42),rot=r,n=4); m.box("gold",(1.1,.34,.24),q(0,-.42),rot=r,bevel=.06); m.box("wood",(.24,.26,.6),q(0,-.8),rot=r,bevel=.04); m.ball("coral",.2,q(0,-1.16),sub=2); return m
def Bolt(): m=M("Bolt"); m.poly("gold",[(.2,1.2),(-.72,-.12),(-.08,-.12),(-.3,-1.2),(.74,.24),(.12,.24),(.56,1.2)],.42,bevel=.08); return m
def Shield(): m=M("Shield"); s=[(-.95,.85),(0,1.1),(.95,.85),(.88,-.2),(.5,-.8),(0,-1.2),(-.5,-.8),(-.88,-.2)]; m.poly("steel",s,.36,bevel=.08); m.poly("teal",[(x*.76,z*.76) for x,z in s],.5,bevel=.05); m.poly("cream",star(5,.42,.18),.62,bevel=.02); return m
def CoinStar(): m=M("CoinStar"); disc(m,"gold_dark",1.1,.26,n=28); disc(m,"gold",.94,.36,n=28); m.poly("gold_dark",star(5,.62,.27),.46,bevel=.03); return m
def Clock(): m=M("Clock"); disc(m,"purple",1.1,.34,n=28); disc(m,"cream",.86,.44,n=28); m.box("navy",(.14,.56,.62),(0,0,.24),bevel=.02); m.box("coral",(.5,.56,.14),(.2,0,0),bevel=.02); disc(m,"navy",.13,.6); m.box("purple",(.36,.3,.26),(0,0,1.18),bevel=.05); return m
def ArrowUp(): m=M("ArrowUp"); m.poly("leaf",[(0,1.15),(1.05,.05),(.45,.05),(.45,-1.05),(-.45,-1.05),(-.45,.05),(-1.05,.05)],.42,bevel=.1); return m
def ShopBag():
    m=M("ShopBag"); m.box("coral",(1.7,.9,1.7),(0,0,-.35),bevel=.12,taper=.88)
    for i in range(9): a=D(180*i/8); m.ball("cream",.12,(math.cos(a)*.42,-.1,.5+math.sin(a)*.62),sub=1)
    m.poly("gold",star(5,.5,.22),1.0,at=(0,-.05,-.4),bevel=.03); return m
def Home():
    m=M("Home"); m.box("cream",(1.5,1.0,1.1),(0,0,-.45),bevel=.05); m.poly("coral",[(-1.15,.0),(0,1.1),(1.15,.0)],1.2,bevel=.08); m.box("wood",(.46,1.06,.72),(0,0,-.64),bevel=.04); m.ball("gold",.06,(.13,-.56,-.62),sub=1); return m
S={f.__name__:f for f in(Shuriken,ShurikenFire,ShurikenBounce,ShurikenSeeker,ThunderBall,Drone,Vest,Plate,Boots,SpringBoots,Charm,Locket,CoinSmall,CoinBag,CoinChest,Crate,NoAds,Heart,Sword,Bolt,Shield,CoinStar,Clock,ArrowUp,ShopBag,Home)}
sc=bpy.context.scene; sc.render.engine=[e for e in("BLENDER_EEVEE_NEXT","BLENDER_EEVEE") if e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items.keys()][0]
sc.render.film_transparent=True; sc.render.resolution_x=sc.render.resolution_y=240; sc.view_settings.view_transform='Standard'
w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes["Background"].inputs[0].default_value=(.78,.84,1,1); w.node_tree.nodes["Background"].inputs[1].default_value=.75
def sun(e,rot,c): l=bpy.data.lights.new("s",'SUN'); l.energy=e; l.color=c; l.angle=.3; o=bpy.data.objects.new("s",l); o.rotation_euler=[D(x) for x in rot]; sc.collection.objects.link(o)
sun(3.0,(48,-22,-18),(1,.96,.86)); sun(.8,(70,30,50),(.8,.86,1))
cam=bpy.data.cameras.new("c"); cam.type='ORTHO'; co=bpy.data.objects.new("c",cam); sc.collection.objects.link(co); sc.camera=co
co.rotation_euler=(D(76),0,D(16)); R=co.rotation_euler.to_matrix()
for n,f in S.items():
    o=f().finish(); o.hide_render=False; vs=[R.transposed()@v.co for v in o.data.vertices]; lo=[min(v[i] for v in vs) for i in range(3)]; hi=[max(v[i] for v in vs) for i in range(3)]
    c=R@Vector(((lo[0]+hi[0])/2,(lo[1]+hi[1])/2,hi[2]+6)); co.location=c; cam.ortho_scale=max(hi[0]-lo[0],hi[1]-lo[1])*1.04
    sc.render.filepath=os.path.join(DST,n+".png"); bpy.ops.render.render(write_still=True); o.hide_render=True
    if n=="Drone":
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,"ItemDrone.fbx"),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
