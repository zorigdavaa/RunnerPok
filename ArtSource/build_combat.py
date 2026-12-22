"""Enemy shots, webs, roots and skill icons, made with the same kit as the other models. Run:
Blender -b --factory-startup -P ArtSource/build_combat.py -- <icon folder>"""
import os,sys
HERE=os.path.dirname(os.path.abspath(__file__))
src=open(os.path.join(HERE,"build_icons.py")).read()
__file__=os.path.join(HERE,"build_icons.py")
exec(src.split("def Shuriken():")[0])
exec("def Shuriken():"+src.split("def Shuriken():")[1].split("\nS={")[0])
def ring(m,c,r,w,d,y=0,n=20,z=0):
    for i in range(n): a=2*math.pi*i/n; m.box(c,(w,d,2*math.pi*r/n*1.15),(math.cos(a)*r,y,math.sin(a)*r+z),rot=(0,-a,0),bevel=0)
# ---- models: front is -Y (Unity +Z after export is handled by the importer axes) ----
def ShotFeather():
    m=M("ShotFeather"); m.poly("navy",[(0,.75),(.2,.3),(.17,-.35),(0,-.6),(-.17,-.35),(-.2,.3)],.07,rot=(D(90),0,0),bevel=.01); m.box("coral",(.06,1.35,.1),(0,0,0),bevel=0); return m
def ShotSeed():
    m=M("ShotSeed"); m.ball("leaf",.42,(0,0,0),(1,1,1.15),sub=2,smooth=True)
    for i in range(8): a=2*math.pi*i/8; m.cyl("gold",.09,0,.24,at=(math.cos(a)*.46,math.sin(a)*.46,.05),rot=(0,D(90),a),n=5)
    m.cyl("leaf_dark",.2,.02,.35,at=(0,0,.55),n=6); return m
def ShotWeb():
    m=M("ShotWeb"); m.ball("white",.4,(0,0,0),sub=2)
    for r in((0,0,0),(D(90),0,0),(0,D(90),0)): m.cyl("steel",.43,.43,.06,rot=r,n=14)
    return m
def WebPatch():
    m=M("WebPatch")
    for i in range(8): a=2*math.pi*i/8; m.box("white",(1.8,.07,.05),(math.cos(a)*.9,math.sin(a)*.9,.05),rot=(0,0,a),bevel=0)
    for r in(.5,1.0,1.5):
        for i in range(8): a=2*math.pi*(i+.5)/8; m.box("white",(.06,r*.8,.05),(math.cos(a)*r*.92,math.sin(a)*r*.92,.05),rot=(0,0,a),bevel=0)
    return m
def ShotOrb():
    m=M("ShotOrb"); m.ball("purple",.36,sub=2,smooth=True)
    for i in range(3): a=2*math.pi*i/3; m.ball("pink",.13,(math.cos(a)*.44,0,math.sin(a)*.44),sub=1)
    return m
def ShotFire():
    m=M("ShotFire"); m.ball("orange",.4,sub=1); m.ball("gold",.27,(0,-.24,0),sub=1)
    for i in range(5): a=2*math.pi*i/5; m.cyl("coral",.17,0,.6,at=(math.cos(a)*.22,.42,math.sin(a)*.22),rot=(D(-90),0,0),n=5)
    return m
def ShotSonic():
    m=M("ShotSonic")
    for k,(r,c) in enumerate(((.62,"purple"),(.4,"pink"))):
        for i in range(7): a=D(20+140*i/6); m.box(c,(.3*r+.08,.14,.14),(math.cos(a)*r,-math.sin(a)*r+.35,0),rot=(0,0,-a+D(90)),bevel=0)
    return m
def RootSpike():
    m=M("RootSpike"); m.cyl("bark",.42,0,2.2,at=(0,0,1.1),rot=(D(8),0,0),n=6,jit=.05)
    for i in range(4): a=D(45+90*i); m.cyl("moss",.24,0,1.2,at=(math.cos(a)*.55,math.sin(a)*.55,.5),rot=(D(-22)*math.sin(a),D(22)*math.cos(a),0),n=5)
    return m
def StarModel(): m=M("FallingStar"); m.poly("gold",star(5,.95,.42),.4,bevel=.08); m.poly("cream",star(5,.5,.22),.5,bevel=.03); return m
def GuardBlade(): m=M("GuardBlade"); m.poly("sky",star(3,.85,.3,D(90),-.5),.16,rot=(D(90),0,0),bevel=.03); m.cyl("navy",.24,.24,.24,n=12); m.cyl("white",.12,.12,.3,n=10); return m
# ---- skill icons ----
def SkRapid():
    m=M("SkRapid")
    for k,x in enumerate((-.75,0,.75)): m.poly(("gold_dark","orange","gold")[k],[(x-.45,.8),(x+.1,.8),(x+.6,0),(x+.1,-.8),(x-.45,-.8),(x+.05,0)],.35,bevel=.05)
    return m
def SkTriple():
    m=M("SkTriple")
    for x,z,y in((0,.45,-.2),(-.72,-.45,.1),(.72,-.45,.1)): m.poly("steel",star(4,.72,.26,D(20),-.18),.2,at=(x,y,z),bevel=.03); disc(m,"coral",.22,.34,y,14,x=x,z=z)
    return m
def SkHeavy(): m=M("SkHeavy"); m.poly("steel_dark",star(4,1.3,.62,D(20),-.18),.34,bevel=.07); disc(m,"gold",.5,.5); m.poly("navy",[(0,.3),(.28,0),(.1,0),(.1,-.28),(-.1,-.28),(-.1,0),(-.28,0)],.62); return m
def SkEye(): m=M("SkEye"); m.poly("white",[(math.cos(a)*1.25,math.sin(a)*.72) for a in[2*math.pi*i/20 for i in range(20)]],.24,bevel=.06); disc(m,"coral",.56,.38); disc(m,"black",.3,.46); disc(m,"white",.11,.54,x=.16,z=.18); ring(m,"gold",1.3,.12,.16,y=.1,n=26); return m
def SkPierce():
    m=M("SkPierce"); r=(0,D(45),0); m.box("steel",(2.4,.2,.2),(-.1,0,-.1),rot=(0,D(-45),0)); m.poly("coral",[(1.2,1.2),(.2,.95),(.95,.2)],.3,bevel=.04)
    for k in(-.35,.35): m.box("wood",(.24,.5,1.3),(k,0,k),rot=(0,D(45),0),bevel=.04)
    return m
def SkBurn(): m=M("SkBurn"); f=[(0,1.3),(.5,.6),(.62,.75),(.9,-.1),(.6,-.9),(0,-1.15),(-.6,-.9),(-.9,-.1),(-.55,.5),(-.35,.3)]; m.poly("coral",f,.3,bevel=.06); m.poly("orange",[(x*.7,z*.7-.25) for x,z in f],.4,bevel=.04); m.poly("gold",[(x*.4,z*.42-.5) for x,z in f],.5,bevel=.03); return m
def SkFrost():
    m=M("SkFrost")
    for i in range(6):
        a=D(60*i+30); m.box("sky",(1.15,.24,.17),(math.cos(a)*.6,0,math.sin(a)*.6),rot=(0,-a,0),bevel=.02)
        for s in(-1,1): b=a+s*D(45); m.box("white",(.42,.22,.13),(math.cos(a)*.78+math.cos(b)*.2,0,math.sin(a)*.78+math.sin(b)*.2),rot=(0,-b,0),bevel=.02)
    disc(m,"white",.24,.34); return m
def SkDrain(): m=M("SkDrain"); m.poly("coral",heart(.066),.4,bevel=.1); m.box("white",(.26,.56,.9),(0,0,.12),bevel=.03); m.box("white",(.9,.56,.26),(0,0,.12),bevel=.03); return m
def SkBlades(): 
    m=M("SkBlades"); m.ball("orange",.36,sub=2,smooth=True); ring(m,"navy",1.0,.07,.08,n=26)
    for i in range(3): a=D(90+120*i); m.poly("sky",star(3,.5,.18,a,-.5),.24,at=(math.cos(a),-.1,math.sin(a)),bevel=.03)
    return m
def SkStar():
    m=M("SkStar"); m.poly("gold",star(5,.85,.38,D(75)),.4,at=(-.35,0,-.4),bevel=.06)
    for x,z,l in((.35,.65,1.1),(.72,.2,.8),(-.1,.85,.7)): m.box("coral",(.16,.2,l),(x,.1,z),rot=(0,D(45),0),bevel=.03)
    return m
def SkBlast(): m=M("SkBlast"); m.poly("coral",star(9,1.3,.8),.2,bevel=.03); m.poly("gold",star(9,.95,.55,D(100)),.32,bevel=.03); disc(m,"white",.36,.44); return m
def SkWind():
    m=M("SkWind"); m.poly("gold",heart(.05),.3,at=(0,-.1,-.1),bevel=.06)
    for s in(-1,1):
        for i in range(3): m.poly("white",[(0,.14),(s*(1.25-i*.25),.42),(s*(1.1-i*.22),.05),(0,-.16)][::s],.16,at=(s*.35,.1,.42-i*.3),bevel=.03)
    return m
def SkVital(): m=M("SkVital"); m.poly("coral",heart(.066),.4,bevel=.1); m.poly("white",[(0,.62),(.5,.12),(.2,.12),(.2,-.42),(-.2,-.42),(-.2,.12),(-.5,.12)],.56,at=(0,0,.05),bevel=.02); return m
def SkWave():
    m=M("SkWave")
    for k,(r,c) in enumerate(((1.2,"purple"),(.8,"sky"),(.4,"white"))):
        for i in range(13): a=D(15+150*i/12); m.box(c,(.2,.24,2.62*r/12*1.1),(math.cos(a)*r,0,math.sin(a)*r-.5),rot=(0,-a,0),bevel=0)
    return m
MODELS=(ShotFeather,ShotSeed,ShotWeb,WebPatch,ShotOrb,ShotFire,ShotSonic,RootSpike,StarModel,GuardBlade)
for f in MODELS:
    m=f(); name=m.name; o=m.finish(); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,name+".fbx"),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP'); o.hide_render=True
ICONS="SkRapid,SkTriple,SkHeavy,SkEye,SkPierce,SkBurn,SkFrost,SkDrain,SkBlades,SkStar,SkBlast,SkWind,SkVital,SkWave"
exec("\nS={f.__name__:f for f in(%s)}\n"%ICONS+src.split("\nS={")[1].split("\n",1)[1])
