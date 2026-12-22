"""Sky Ruins model kit. Run:
Blender -b --factory-startup -P ArtSource/build_models.py
Z-up here; exported so Unity gets Y-up. All meshes share one palette texture."""
import bpy, bmesh, math, random, os, sys
from mathutils import Vector, Matrix, noise
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT=os.path.join(ROOT,"Assets/SkyRuins/Models")
PAL=["stone_light","stone_mid","stone_dark","brick","wood","wood_dark","leaf","leaf_dark",
"grass","coral","coral_dark","cream","gold","gold_dark","steel","steel_dark",
"navy","teal","pink","white","glow","rock","rock_dark","black",
"purple","beach","coral_light","bark","sky","orange","moss","shell"]
HEX="E9D3A6 CFAE7E 9A7B5C B9855F C17A45 8A5230 6CC04A 3E9A4C 8FD14F F0563D B8372E FFF1D6 FFC72E E8940F B9C4D0 5C6A7C 2F3F63 2BB5A8 FF8FA3 FFFFFF FFE9A0 9C948C 6E6864 2A2B33 7B5BD6 F3DFAE FF7A5C 7A5136 8FD8F5 FF9A3C 9DB35A F7C9A9".split()
rnd=random.Random(7)

class M:
    def __init__(s,name): s.name=name; s.bm=bmesh.new(); s.lay=s.bm.faces.layers.int.new("c"); s.pts=[]
    def _tag(s,faces,c,smooth=False):
        for f in faces: f[s.lay]=PAL.index(c); f.smooth=smooth
    def _add(s,verts,c,mat,bevel=0,smooth=False,seg=1):
        bmesh.ops.transform(s.bm,matrix=mat,verts=verts)
        faces=list({f for v in verts for f in v.link_faces})
        s._tag(faces,c,smooth)
        if bevel>0:
            edges=list({e for f in faces for e in f.edges if len(e.link_faces)==2 and e.calc_face_angle(0)>0.6})
            r=bmesh.ops.bevel(s.bm,geom=edges,offset=bevel,segments=seg,affect='EDGES',profile=.5,clamp_overlap=True)
            s._tag(r['faces'],c,smooth)
    def box(s,c,size,at=(0,0,0),rot=(0,0,0),bevel=.06,taper=1,jit=0):
        r=bmesh.ops.create_cube(s.bm,size=1)
        for v in r['verts']:
            k=taper if v.co.z>0 else 1
            v.co=Vector((v.co.x*size[0]*k,v.co.y*size[1]*k,v.co.z*size[2]))
            if jit: v.co+=Vector([rnd.uniform(-jit,jit) for _ in range(3)])
        s._add(r['verts'],c,mt(at,rot),bevel)
    def cyl(s,c,r1,r2,h,at=(0,0,0),rot=(0,0,0),n=12,bevel=0,smooth=False,jit=0):
        r=bmesh.ops.create_cone(s.bm,cap_ends=True,cap_tris=False,segments=n,radius1=r1,radius2=max(r2,.0001),depth=h)
        if r2<=0: pass
        if jit:
            for v in r['verts']: v.co+=Vector((rnd.uniform(-jit,jit),rnd.uniform(-jit,jit),rnd.uniform(-jit,jit)*.4))
        s._add(r['verts'],c,mt(at,rot),bevel,smooth)
        if smooth:
            for v in r['verts']:
                if v.is_valid:
                    for f in v.link_faces:
                        if len(f.verts)>4: f.smooth=False
    def ball(s,c,r,at=(0,0,0),scale=(1,1,1),sub=2,jit=0,smooth=False,rot=(0,0,0)):
        b=bmesh.ops.create_icosphere(s.bm,subdivisions=sub,radius=r)
        for v in b['verts']:
            if jit: v.co*=1+jit*noise.noise(v.co*1.7/r+Vector((rnd.random()*0,at[0],at[1])))
            v.co=Vector((v.co.x*scale[0],v.co.y*scale[1],v.co.z*scale[2]))
        s._add(b['verts'],c,mt(at,rot),0,smooth)
    def poly(s,c,pts,depth,at=(0,0,0),rot=(0,0,0),bevel=0):
        """extrude 2D pts (x,z) by depth along y"""
        a=[s.bm.verts.new((p[0],-depth/2,p[1])) for p in pts]; b=[s.bm.verts.new((p[0],depth/2,p[1])) for p in pts]
        n=len(pts); fs=[s.bm.faces.new(a),s.bm.faces.new(b[::-1])]
        for i in range(n): fs.append(s.bm.faces.new((a[i],b[i],b[(i+1)%n],a[(i+1)%n])))
        bmesh.ops.recalc_face_normals(s.bm,faces=fs)
        s._add(a+b,c,mt(at,rot),bevel)
    def lathe(s,c,prof,n=16,at=(0,0,0),rot=(0,0,0),smooth=False,scale=(1,1,1)):
        rings=[]
        for r,z in prof: rings.append([s.bm.verts.new((r*math.cos(2*math.pi*i/n)*scale[0],r*math.sin(2*math.pi*i/n)*scale[1],z)) for i in range(n)])
        fs=[]
        for a,b in zip(rings,rings[1:]):
            for i in range(n): fs.append(s.bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])))
        fs.append(s.bm.faces.new(rings[0][::-1])); fs.append(s.bm.faces.new(rings[-1]))
        bmesh.ops.recalc_face_normals(s.bm,faces=fs)
        s._add([v for r in rings for v in r],c,mt(at,rot),0,smooth)
    def finish(s,pre=None,fit=None):
        bm=s.bm
        bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4])
        zs=[v.co.z for v in bm.verts]; lo,hi=min(zs),max(zs)
        uv=bm.loops.layers.uv.new("UVMap")
        for f in bm.faces:
            i=f[s.lay]; cx,cy=i%8,i//8
            for l in f.loops:
                t=(l.vert.co.z-lo)/max(hi-lo,.001)
                l[uv].uv=((cx+.5)/8,1-(cy+1)/4+(.08+.84*t)/4)
        if pre: bmesh.ops.transform(bm,matrix=pre,verts=bm.verts)
        if fit: # normalise: list of (axis, lo, hi)
            for ax,a,b in fit:
                vs=[v.co[ax] for v in bm.verts]; l0,h0=min(vs),max(vs)
                for v in bm.verts: v.co[ax]=a+(v.co[ax]-l0)/(h0-l0)*(b-a)
        me=bpy.data.meshes.new(s.name); bm.normal_update(); bm.to_mesh(me); bm.free()
        ob=bpy.data.objects.new(s.name,me); bpy.context.collection.objects.link(ob)
        me.materials.append(MAT); ob["tris"]=sum(len(p.vertices)-2 for p in me.polygons)
        BUILT.append(ob); return ob
def mt(at,rot): return Matrix.Translation(at)@Matrix.Rotation(rot[2],4,'Z')@Matrix.Rotation(rot[1],4,'Y')@Matrix.Rotation(rot[0],4,'X')
BUILT=[]
bpy.ops.wm.read_factory_settings(use_empty=True)
MAT=bpy.data.materials.new("SkyRuins")
def D(a): return math.radians(a)

def palette():
    W,H=256,128; img=bpy.data.images.new("SkyRuins_Palette",W,H); px=[0]*(W*H*4)
    for y in range(H):
        for x in range(W):
            cx,cy=x*8//W,y*4//H; i=(3-cy)*8+cx; t=(y%(H//4))/(H//4-1)
            c=[int(HEX[i][k:k+2],16)/255 for k in (0,2,4)]
            sh=.80+.26*t                         # darker feet, lit tops
            cool=(1-t)*.05
            c=[min(1,c[0]*(sh-cool)),min(1,c[1]*sh),min(1,c[2]*(sh+cool*1.6))]
            o=(y*W+x)*4; px[o:o+4]=[*c,1]
    img.pixels=px; img.filepath_raw=os.path.join(ROOT,"Assets/SkyRuins/Textures/SkyRuins_Palette.png"); img.file_format='PNG'; img.save()
    n=MAT; n.use_nodes=True; t=n.node_tree.nodes.new("ShaderNodeTexImage"); t.image=img
    n.node_tree.links.new(t.outputs[0],n.node_tree.nodes["Principled BSDF"].inputs["Base Color"]); n.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value=.9
palette()

# ---------- obstacles that replace old meshes: authored at real size, then fitted to the old mesh's local bounds
def totem():
    m=M("SpikeTotem")
    m.cyl("wood",1.02,1.02,3.7,n=14,bevel=.0,smooth=True)
    for z in (-1.98,1.98): m.cyl("coral",1.12,1.0 if z>0 else 1.12,.22,at=(0,0,z),n=14)
    for z in (-1.35,0,1.35): m.cyl("coral_dark",1.1,1.1,.26,at=(0,0,z),n=14)
    for k,z in enumerate((-1.75,-.68,.68,1.72)):
        for i in range(7):
            a=2*math.pi*(i+.5*(k%2))/7
            m.cyl("cream",.2,.0,.5,at=(math.cos(a)*1.2,math.sin(a)*1.2,z*.98),rot=(0,D(90),a),n=6)
    # Unity local: long axis Z -> blender Y
    return m.finish(Matrix.Rotation(D(90),4,'X'),[(0,-.722,.722),(1,-1.0425,1.0425),(2,-.722,.722)])
totem()
def roller():
    m=M("SpikeRoller"); 
    m.cyl("stone_mid",1.32,1.32,3.7,n=18,smooth=True)
    for z in (-1.88,1.88):
        m.cyl("coral",1.42,1.42,.24,at=(0,0,z),n=18)
        m.cyl("gold",.45,.45,.3,at=(0,0,z*1.015),n=8)
    for z in (-.95,.0,.95): m.cyl("stone_dark",1.36,1.36,.12,at=(0,0,z),n=18)
    for k,z in enumerate((-1.42,-.48,.48,1.42)):
        for i in range(8):
            a=2*math.pi*(i+.5*(k%2))/8
            m.cyl("cream",.17,0,.32,at=(math.cos(a)*1.42,math.sin(a)*1.42,z),rot=(0,D(90),a),n=5)
    # built-in cylinder: r .5, long axis Y in Unity (= Z here), half height 1
    return m.finish(None,[(0,-.5,.5),(1,-.5,.5),(2,-1,1)])
roller()
def saw():
    m=M("SawBlade"); n=14; pts=[]
    for i in range(n):
        a=2*math.pi*i/n; pts+=[(math.cos(a)*.78,math.sin(a)*.78),(math.cos(a+.10)*1.0,math.sin(a+.10)*1.0),(math.cos(a+.2)*.8,math.sin(a+.2)*.8)]
    m.poly("steel",pts,.10); 
    m.cyl("coral",.52,.46,.2,at=(0,.07,0),rot=(D(-90),0,0),n=16); m.cyl("coral",.52,.46,.2,at=(0,-.07,0),rot=(D(90),0,0),n=16)
    for i in range(5):
        a=2*math.pi*i/5
        for y in(-.16,.16): m.cyl("cream",.07,.07,.06,at=(math.cos(a)*.33,y,math.sin(a)*.33),rot=(D(90),0,0),n=6)
    m.cyl("gold",.16,.16,.44,rot=(D(90),0,0),n=8)
    return m.finish(Matrix.Rotation(D(90),4,'X'),[(0,-.6145,.6145),(1,-.6145,.6145),(2,-.0965,.0965)])
saw()
def rail():
    m=M("SawRail")
    m.box("stone_dark",(18,.5,.14),(0,0,-.18),bevel=.04)
    for s in(-1,1): m.box("steel_dark",(17.6,.13,.28),(0,s*.15,.02),bevel=.03)
    for i in range(9): m.box("coral" if i%2 else "cream",(1.0,.52,.1),(-8+i*2,0,-.2),bevel=.02)
    for s in(-1,1): m.box("coral",(.5,.5,.46),(s*8.75,0,.0),bevel=.07)
    return m.finish(None,[(0,-.5,.5),(1,-.5,.5),(2,-.5,.5)])
rail()
def barrier():
    m=M("Barricade")
    for s in(-1,1):
        m.box("stone_mid",(.62,.85,1.18),(s*2.12,0,.59),bevel=.09,taper=.86); m.box("stone_light",(.72,.8,.16),(s*2.12,0,1.13),bevel=.05,taper=.8)
    m.box("wood_dark",(3.9,.3,.24),(0,0,.16),bevel=.05)
    m.box("wood",(3.9,.34,.66),(0,0,.66),bevel=.07)
    for i in range(6):
        x=-1.5+i*.6
        for y in(-.18,.18): m.poly("coral" if i%2 else "cream",[(x-.36,.36),(x+.0,.36),(x+.3,.96),(x-.06,.96)],.04,at=(0,y,0))
    for x in(-1.1,0,1.1): m.cyl("cream",.13,0,.3,at=(x,0,1.1),n=6)
    return m.finish(None,[(0,-1.403,1.403),(1,-.4245,.4245),(2,-.5595,.6595)])
barrier()
def coin():
    m=M("RunnerCoin")
    m.lathe("gold",[(.40,-.055),(.47,-.10),(.5,-.06),(.5,.06),(.47,.10),(.40,.055)],n=20)
    pts=[]
    for i in range(10):
        a=math.pi/2+i*math.pi/5; r=.28 if i%2==0 else .125; pts.append((math.cos(a)*r,math.sin(a)*r))
    m.poly("gold_dark",pts,.19,rot=(D(90),0,0))
    m.lathe("gold_dark",[(.36,-.062),(.33,-.07),(.33,.07),(.36,.062)],n=20)
    return m.finish(None,[(0,-.5,.5),(1,-.5,.5),(2,-1,1)])
coin()

# ---------- new obstacles
def pend_frame():
    m=M("PendulumFrame")
    for s in(-1,1):
        m.box("stone_dark",(1.5,1.9,.7),(s*8.6,0,.35),bevel=.1); m.box("stone_mid",(1.0,1.1,7.4),(s*8.6,0,4.2),bevel=.1,taper=.85)
        m.box("stone_light",(1.35,1.4,.45),(s*8.6,0,7.9),bevel=.08); m.box("coral",(1.08,1.18,.5),(s*8.6,0,3.4),bevel=.05)
        m.box("wood",(.35,.35,2.6),(s*7.5,0,7.15),rot=(0,D(s*42),0),bevel=.05)
    m.box("wood",(18.6,.8,.7),(0,0,8.35),bevel=.09); m.box("wood_dark",(18.9,.55,.3),(0,0,8.85),bevel=.06)
    m.cyl("steel_dark",.5,.5,1.2,at=(0,0,8.2),rot=(D(90),0,0),n=12)
    return m.finish()
pend_frame()
def pend_blade(): # origin = pivot
    m=M("PendulumBlade")
    m.cyl("wood_dark",.16,.16,5.4,at=(0,0,-2.7),n=8); 
    for z in(-1.4,-3.0): m.cyl("gold",.23,.23,.22,at=(0,0,z),n=8)
    m.cyl("coral",.42,.42,.62,at=(0,0,-5.5),rot=(D(90),0,0),n=12)
    pts=[(-.34,-5.3)]
    for i in range(11):
        a=D(200+i*14); pts.append((math.cos(a)*2.0,-5.55+math.sin(a)*2.0))
    pts+=[(.34,-5.3),(.2,-5.0),(-.2,-5.0)]
    m.poly("steel",pts,.26,bevel=.06)
    e=[]
    for i in range(11): a=D(200+i*14); e.append((math.cos(a)*2.12,-5.55+math.sin(a)*2.12))
    for i in reversed(range(11)): a=D(200+i*14); e.append((math.cos(a)*1.78,-5.55+math.sin(a)*1.78))
    m.poly("coral_light",e,.3)
    return m.finish()
pend_blade()
def sweep_base():
    m=M("SweeperBase"); m.cyl("stone_dark",1.25,1.15,.35,at=(0,0,.17),n=12); m.cyl("stone_mid",.85,.7,1.3,at=(0,0,.95),n=12); m.cyl("gold",.92,.92,.16,at=(0,0,.45),n=12)
    return m.finish()
sweep_base()
def sweep_arm(): # origin on ground, arm height .75
    m=M("SweeperArm"); m.cyl("coral",.78,.78,.5,at=(0,0,.85),n=12); m.cyl("coral",.6,.2,.5,at=(0,0,1.75),n=12); m.ball("gold",.24,(0,0,2.1),sub=2,smooth=True)
    m.cyl("wood",.24,.24,11.6,at=(0,0,.75),rot=(0,D(90),0),n=10,smooth=True)
    for s in(-1,1):
        for x in(1.7,2.9,4.1,5.2):
            m.cyl("coral" if x in(1.7,4.1) else "cream",.29,.29,.42,at=(s*x,0,.75),rot=(0,D(90),0),n=10)
        m.ball("steel_dark",.46,(s*6.0,0,.75),sub=2,smooth=True)
        for r in[(0,0,0),(D(90),0,0),(D(180),0,0),(D(270),0,0)]:
            v=Matrix.Rotation(r[0],4,'X')@Vector((0,0,.58)); m.cyl("cream",.13,0,.34,at=(s*6.0,v.y,.75+v.z),rot=r,n=5)
    return m.finish()
sweep_arm()

# ---------- roadside kit
def lantern():
    m=M("LanternPost"); m.box("stone_dark",(.95,.95,.4),(0,0,.2),bevel=.07); m.box("stone_mid",(.6,.6,2.0),(0,0,1.3),bevel=.07,taper=.8)
    m.box("stone_light",(.85,.85,.2),(0,0,2.38),bevel=.05); 
    for a in(-1,1):
        for b in(-1,1): m.box("wood_dark",(.09,.09,.7),(a*.29,b*.29,2.82),bevel=0)
    m.box("glow",(.42,.42,.56),(0,0,2.8),bevel=.06); m.cyl("teal",.66,.1,.5,at=(0,0,3.42),rot=(0,0,D(45)),n=4); m.ball("gold",.12,(0,0,3.72),sub=1)
    return m.finish()
lantern()
def planter():
    m=M("Planter"); m.box("stone_mid",(1.0,2.6,.55),(0,0,.28),bevel=.08); m.box("stone_light",(1.12,2.72,.16),(0,0,.56),bevel=.05)
    for y,r in((-.8,.48),(-.05,.62),(.75,.5)): m.ball("leaf",r,(rnd.uniform(-.06,.06),y,.62+r*.55),(1,1,.9),sub=2,jit=.35)
    for i in range(9): m.ball(["pink","cream","gold"][i%3],.11,(rnd.uniform(-.36,.36),-1.1+i*.27,1.12+rnd.uniform(-.06,.2)),sub=1)
    return m.finish()
planter()
def banner(name="BannerPost",a="teal",b="gold"):
    m=M(name); m.box("stone_dark",(.8,.8,.35),(0,0,.17),bevel=.06); m.cyl("wood",.13,.1,5.6,at=(0,0,2.9),n=8); m.ball("gold",.2,(0,0,5.8),sub=2,smooth=True)
    m.cyl("wood_dark",.07,.07,1.7,at=(.72,0,5.2),rot=(0,D(90),0),n=6)
    m.poly(a,[(.1,5.15),(1.5,5.15),(1.5,2.9),(.8,3.35),(.1,2.9)],.07); m.poly(b,[(.1,4.75),(1.5,4.75),(1.5,4.5),(.1,4.5)],.09)
    m.poly("cream",[(.8,4.3),(1.08,3.95),(.8,3.6),(.52,3.95)],.1)
    return m.finish()
banner()
def arch(name="RuinArch",a="teal",leaf="leaf",top="gold"):
    m=M(name)
    for s in(-1,1):
        m.box("stone_dark",(3.2,3.0,9.4),(s*11.2,0,-4.1),bevel=.14); 
        for i in range(5): m.box("stone_mid" if i%2 else "stone_light",(2.2,2.1,2.0),(s*11.2,0,1.5+i*2.0),bevel=.13,jit=.05)
        m.box("stone_light",(2.9,2.7,.6),(s*11.2,0,11.6),bevel=.1); m.box(a,(2.3,2.2,.7),(s*11.2,0,9.0),bevel=.06)
        for k in range(3): m.ball(leaf,.75,(s*(10.4+k*.7),-1.1,11.9-k*.5),(1,.6,.8),sub=2,jit=.4)
    for i in range(11):
        t=D(8+i*16.4); x,z=math.cos(t)*10.9,11.9+math.sin(t)*2.9
        m.box("stone_light" if i%2 else "stone_mid",(3.0,1.9,1.5),(x,0,z),rot=(0,math.atan2(math.cos(t)*2.9,-math.sin(t)*10.9)*-1,0),bevel=.1)
    m.box(top,(1.8,2.3,2.1),(0,0,14.9),bevel=.14,taper=1.15); m.poly(a,[(0,.62),(.5,0),(0,-.62),(-.5,0)],2.5,at=(0,0,14.95))
    return m.finish()
arch()
def finish_gate():
    m=M("FinishGate")
    for s in(-1,1):
        m.box("stone_dark",(2.6,2.6,9.2),(s*10.6,0,-3.9),bevel=.14); m.cyl("coral",.75,.65,10,at=(s*10.4,0,5.3),n=12)
        for z in(1.6,4.2,6.8,9.4): m.cyl("cream",.84,.84,.75,at=(s*10.4,0,z),n=12)
        m.ball("gold",.95,(s*10.4,0,11.0),sub=2,smooth=True)
    m.box("coral",(20,.6,2.4),(0,0,9.2),bevel=.1)
    for i in range(18):
        for j in range(2): m.box("cream" if (i+j)%2 else "black",(1.02,.72,.8),(-8.7+i*1.02,0,8.75+j*.8),bevel=0)
    pts=[]
    for i in range(10):
        a=math.pi/2+i*math.pi/5; r=1.5 if i%2==0 else .68; pts.append((math.cos(a)*r,math.sin(a)*r))
    m.poly("gold",pts,.9,at=(0,0,11.4),bevel=.08)
    return m.finish()
finish_gate()
def pier():
    m=M("RoadPier"); m.box("stone_mid",(13.5,2.4,1.0),(0,0,-2.7),bevel=.12)
    for s in(-1,1): m.box("stone_mid",(3.0,2.0,6),(s*4.8,0,-6.0),bevel=.14,taper=.9); m.box("stone_dark",(3.8,2.8,1.4),(s*4.8,0,-7.0),bevel=.16); m.ball("moss",1.0,(s*5.9,-.8,-6.1),(1,.7,.5),sub=2,jit=.4)
    return m.finish()
pier()

def rockbase(m,r,h,c="rock",top="grass",n=11,seed=0):
    rr=random.Random(seed); prof=[(1.0,0),(1.05,.12),(.86,.32),(.9,.5),(.78,.7),(.84,.86),(.74,1)]
    off=[rr.uniform(.82,1.18) for _ in range(n)]; rings=[]
    for k,(q,z) in enumerate(prof): rings.append([m.bm.verts.new((r*q*off[i]*rr.uniform(.93,1.07)*math.cos(2*math.pi*i/n),r*q*off[i]*rr.uniform(.93,1.07)*math.sin(2*math.pi*i/n),z*h+(rr.uniform(-.04,.04)*h if 0<k<6 else 0))) for i in range(n)])
    for k,(a,b) in enumerate(zip(rings,rings[1:])):
        fs=[m.bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for i in range(n)]; m._tag(fs,"beach" if k==0 else ("rock_dark" if k%2 else c))
    # overhanging grass cap
    g0=[m.bm.verts.new((v.co.x*1.10,v.co.y*1.10,h-.05*h*rr.uniform(.6,2.2))) for v in rings[-1]]; g1=[m.bm.verts.new((v.co.x*1.04,v.co.y*1.04,h+.25)) for v in rings[-1]]; ct=m.bm.verts.new((0,0,h+.6))
    m._tag([m.bm.faces.new((g0[i],g0[(i+1)%n],g1[(i+1)%n],g1[i])) for i in range(n)],"leaf"); m._tag([m.bm.faces.new((g1[i],g1[(i+1)%n],ct)) for i in range(n)],top)
def palm(m,at,h=6,lean=.18,seed=0):
    rr=random.Random(seed); ang=rr.uniform(0,6.28); p=Vector(at); d=Vector((math.cos(ang)*lean,math.sin(ang)*lean,1))
    for i in range(6):
        q=p+Vector((d.x*(1+i*.35),d.y*(1+i*.35),1))*(h/6); mid=(p+q)/2; ax=(q-p)
        m.cyl("bark" if i%2 else "wood",.32-.025*i,.25-.02*i,ax.length*1.05,at=mid,rot=(0,math.acos(ax.normalized().z),math.atan2(ax.y,ax.x)),n=7); p=q
    for i in range(8):
        a=2*math.pi*i/8+rr.uniform(-.2,.2); L=h*.48; c="leaf" if i%2 else "leaf_dark"; prev=None; w=[.12,.62,.55,.05]; prof=[(0,0),(.35,.28),(.72,.12),(1.0,-.42)]
        for (t,z),ww in zip(prof,w):
            base=p+Vector((math.cos(a)*t*L,math.sin(a)*t*L,z*L*.7)); sd=Vector((-math.sin(a),math.cos(a),0))*ww
            cur=[m.bm.verts.new(base-sd-Vector((0,0,.16))),m.bm.verts.new(base+Vector((0,0,.06))),m.bm.verts.new(base+sd-Vector((0,0,.16)))]
            if prev:
                fs=[]
                for k in(0,1): 
                    fs.append(m.bm.faces.new((prev[k],prev[k+1],cur[k+1],cur[k])))
                m._tag(fs,c)
                back=[]
                v2=[m.bm.verts.new(v.co-Vector((0,0,.03))) for v in prev+cur]
                for k in(0,1): back.append(m.bm.faces.new((v2[k],v2[3+k],v2[4+k],v2[k+1])))
                m._tag(back,"leaf_dark")
            prev=cur
    for i in range(3): m.ball("bark",.24,(p.x+math.cos(i*2.1)*.32,p.y+math.sin(i*2.1)*.32,p.z-.2),sub=1)
def pine(m,at,h=5,c=("leaf_dark","leaf")):
    x,y,z=at; m.cyl("bark",.28,.22,h*.35,at=(x,y,z+h*.15),n=7)
    for i in range(4): m.cyl(c[i%2],h*(.32-.06*i),h*(.10-.025*i),h*.27,at=(x,y,z+h*(.36+.185*i)),rot=(0,0,i*.4),n=9)
def tree(m,at,h=5,c="pink",seed=1):
    rr=random.Random(seed); x,y,z=at; m.cyl("bark",.36,.22,h*.6,at=(x,y,z+h*.28),rot=(D(4),D(5),0),n=7)
    for i in range(6): a=i*1.05; r=h*rr.uniform(.2,.27); m.ball(c if i%3 else "cream" if c=="pink" else c,r,(x+math.cos(a)*h*.22*(i>0),y+math.sin(a)*h*.22*(i>0),z+h*rr.uniform(.62,.86)+(h*.12 if i==0 else 0)),(1,1,.82),sub=2,jit=.25)
def column(m,at,h,broken=True):
    x,y,z=at; m.box("stone_mid",(1.5,1.5,.45),(x,y,z+.22),bevel=.08); m.cyl("stone_light",.55,.48,h,at=(x,y,z+.4+h/2),n=10)
    if broken: m.cyl("stone_light",.5,.3,.5,at=(x+.08,y,z+.6+h),rot=(D(16),D(12),0),n=10)
    else: m.box("stone_mid",(1.4,1.4,.4),(x,y,z+h+.55),bevel=.07)
def islands():
    m=M("IslandPalms"); rockbase(m,7,6,seed=3); palm(m,(1.2,.5,6.2),8,seed=2); palm(m,(-2.2,-1.4,6.1),6.2,seed=9); m.ball("rock",1.1,(3.2,-2.4,6.3),(1,1,.7),sub=1,jit=.4); m.ball("leaf",.9,(-3,2.2,6.4),sub=2,jit=.4); m.finish()
    m=M("IslandRuins"); rockbase(m,8,8,seed=11); column(m,(-3,-2,8.2),4.5); column(m,(2.6,-2.4,8.2),5.5,False); column(m,(3,2.6,8.2),2.2); m.box("stone_mid",(1.0,3.6,.7),(.3,2.6,8.7),rot=(D(3),D(7),D(64)),bevel=.1); tree(m,(-1.6,2.4,8.2),5,"leaf",4); m.finish()
    m=M("IslandBlossom"); rockbase(m,6,11,seed=21); tree(m,(0,.3,11.2),7,"pink",5); m.ball("leaf",1.0,(2.6,-1.6,11.4),sub=2,jit=.4); m.ball("rock",.9,(-2.8,-1.2,11.3),sub=1,jit=.4); m.finish()
    m=M("IslandPines"); rockbase(m,9,4.5,seed=31); pine(m,(-2.8,0,4.7),7.5); pine(m,(1.4,2.4,4.7),9.5); pine(m,(3.6,-2,4.7),6); pine(m,(-.2,-3.6,4.6),5); m.finish()
    m=M("SeaRock"); m.ball("rock",3,(0,0,.6),(1,.8,1.3),sub=2,jit=.55); m.ball("rock_dark",2,(3,1.0,.0),(1,1,.9),sub=2,jit=.5); m.ball("moss",1.5,(-.2,.1,3.6),(1.1,.9,.35),sub=2,jit=.3); m.finish()
islands()
def boat():
    m=M("SailBoat"); n=10; rings=[]
    for t,w,z in[(-3,.9,1.1),(-2.2,1.3,.9),(0,1.5,.8),(1.8,1.05,.95),(3.3,.05,1.5)]:
        rings.append([m.bm.verts.new((sx*w*k,t,zz)) for sx,k,zz in[(-1,1,z),(-1,.62,-.2),(1,.62,-.2),(1,1,z)]])
    fs=[]
    for a,b in zip(rings,rings[1:]):
        for i in range(3): fs.append(m.bm.faces.new((a[i],a[i+1],b[i+1],b[i])))
        fs.append(m.bm.faces.new((a[3],a[0],b[0],b[3])))
    fs.append(m.bm.faces.new(rings[0])); fs.append(m.bm.faces.new(rings[-1][::-1])); bmesh.ops.recalc_face_normals(m.bm,faces=fs); m._tag(fs,"coral")
    m.box("cream",(2.5,.9,.16),(0,-2.2,1.0),bevel=.03); m.cyl("wood",.11,.08,7,at=(0,.4,4.1),n=7); m.poly("cream",[(.25,1.8),(3.0,1.9),(.25,7.2)],.08,at=(0,.4,0),rot=(0,0,D(-90))); m.poly("gold",[(.2,2.2),(1.9,2.2),(.2,6.2)],.08,at=(0,.4,0),rot=(0,0,D(90))); m.poly("coral",[(0,7.3),(.9,7.55),(0,7.8)],.05,at=(0,.4,0)); m.finish()
boat()
def cloud():
    m=M("Cloud")
    for x,z,r in[(-6,0,2.6),(-3,1.2,3.6),(.6,2.2,4.4),(4.2,.9,3.4),(7,0,2.3),(1.6,-.2,3.2)]: m.ball("white",r,(x,rnd.uniform(-.8,.8),z),(1.1,.8,.8),sub=3,smooth=True)
    for v in m.bm.verts:
        if v.co.z<-.6: v.co.z=-.6+(v.co.z+.6)*.12
    m.finish()
cloud()

# ---------- power-ups: icon about 1.2 m tall, centred on the origin, facing the runner (-Y here)
def halo(m,c): 
    n=28; k=6; R=.92; r=.06; rings=[]
    for i in range(n):
        a=2*math.pi*i/n; rings.append([m.bm.verts.new((math.cos(a)*(R+r*math.cos(2*math.pi*j/k)),r*math.sin(2*math.pi*j/k),math.sin(a)*(R+r*math.cos(2*math.pi*j/k)))) for j in range(k)])
    fs=[m.bm.faces.new((rings[i][j],rings[i][(j+1)%k],rings[(i+1)%n][(j+1)%k],rings[(i+1)%n][j])) for i in range(n) for j in range(k)]
    bmesh.ops.recalc_face_normals(m.bm,faces=fs); m._tag(fs,c,True)
def power_magnet():
    m=M("PowerMagnet"); n=12; o,i=.56,.26
    pts=[(math.cos(math.pi+math.pi*k/n)*o,math.sin(math.pi+math.pi*k/n)*o-.08) for k in range(n+1)]+[(math.cos(2*math.pi-math.pi*k/n)*i,math.sin(2*math.pi-math.pi*k/n)*i-.08) for k in range(n+1)]
    m.poly("purple",pts,.3,bevel=.03)
    for x in(-.41,.41):
        m.box("purple",(.3,.3,.26),(x,0,.04),bevel=.02); m.box("cream",(.32,.32,.24),(x,0,.29),bevel=.03)
    halo(m,"white"); m.finish()
power_magnet()
def power_dash():
    m=M("PowerDash"); m.poly("sky",[(.10,.66),(-.38,-.06),(-.04,-.06),(-.14,-.66),(.40,.12),(.06,.12),(.30,.66)],.28,bevel=.03); halo(m,"white"); m.finish()
power_dash()
def power_heart():
    m=M("PowerHeart"); pts=[]
    for k in range(28):
        t=2*math.pi*k/28; pts.append((16*math.sin(t)**3*.036,(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))*.036+.06))
    m.poly("pink",pts,.3,bevel=.05); halo(m,"white"); m.finish()
power_heart()
def debris():
    m=M("DebrisChunk"); m.box("wood",(.5,.22,.26),bevel=.03,jit=.05); m.finish()
debris()

# ---------- levels 1-3: hazards
def topple_column(): # origin = hinge at the foot, stands up; falls toward +X in game
    m=M("ToppleColumn"); m.box("stone_mid",(1.5,1.5,.5),(0,0,.25),bevel=.08)
    for i in range(5):
        z=.5+i*2.15; m.cyl("stone_light" if i%2 else "cream",.62,.6,2.1,at=(0,0,z+1.05),n=12)
        m.cyl("pink" if i in(1,3) else "stone_mid",.68,.68,.2,at=(0,0,z+2.12),n=12)
    m.box("stone_mid",(1.6,1.6,.45),(0,0,11.7),bevel=.1); m.box("gold",(1.25,1.25,.3),(0,0,12.05),bevel=.06)
    for a,z in((.4,2.2),(2.5,4.4),(4.4,7.0),(1.2,9.2)): m.ball("leaf",.38,(math.cos(a)*.55,math.sin(a)*.55,z),(1,1,1.5),sub=1,jit=.3)
    return m.finish()
topple_column()
def topple_plinth():
    m=M("ToppleBase"); m.box("stone_dark",(2.3,2.3,.4),(0,0,.0),bevel=.1); 
    for i in range(5): a=i*1.3; m.ball("rock",.32,(math.cos(a)*1.25,math.sin(a)*1.25,.12),(1,1,.7),sub=1,jit=.3)
    return m.finish()
topple_plinth()
def stomp_frame():
    m=M("StomperFrame")
    for s in(-1,1):
        m.box("stone_dark",(1.6,2.8,.7),(s*8.8,0,.35),bevel=.1); m.box("stone_mid",(1.0,1.7,8.4),(s*8.8,0,4.6),bevel=.12,taper=.88)
        m.box("orange",(1.14,1.75,.5),(s*8.8,0,3.0),bevel=.05); m.box("orange",(1.1,1.7,.5),(s*8.8,0,6.2),bevel=.05)
        for k in range(3): m.ball("leaf",.55,(s*(8.6+k*.3),-.7,9.9-k*.35),(1.1,.7,.7),sub=2,jit=.4)
    m.box("stone_light",(19.4,2.3,1.1),(0,0,9.2),bevel=.14); m.box("wood",(18.2,2.5,.35),(0,0,8.5),bevel=.06)
    for x in(-5.8,0,5.8):
        m.box("wood_dark",(1.5,1.7,.6),(x,0,8.2),bevel=.06); m.poly("gold",[(0,.42),(.42,0),(0,-.42),(-.42,0)],2.5,at=(x,0,9.2))
    return m.finish()
stomp_frame()
def stomp_block(): # origin = underside; a stone face looking at the runner (-Y)
    m=M("StomperBlock"); m.box("stone_mid",(4.0,2.4,3.0),(0,0,1.75),bevel=.2); m.box("stone_dark",(4.3,2.7,.5),(0,0,.25),bevel=.1); m.box("stone_light",(3.6,2.2,.5),(0,0,3.35),bevel=.12)
    for x in(-1,1):
        m.box("stone_dark",(1.05,.3,.75),(x*.95,-1.2,2.15),bevel=.08); m.box("glow",(.55,.3,.34),(x*.95,-1.3,2.1),bevel=.05)
        m.box("orange",(1.3,.42,.3),(x*.98,-1.25,2.72),rot=(0,D(x*-14),0),bevel=.05); m.box("orange",(.35,2.5,.5),(x*2.0,0,1.8),bevel=.05)
    m.box("stone_light",(.6,.5,.9),(0,-1.3,1.6),bevel=.12); m.box("stone_dark",(2.5,.3,.55),(0,-1.2,.82),bevel=.06)
    for i in range(5): m.poly("cream",[(-.2,.24),(.2,.24),(0,-.2)],.2,at=(-1+i*.5,-1.32,.86))
    m.cyl("steel_dark",.32,.32,6.0,at=(0,0,6.4),n=10); m.cyl("gold",.55,.55,.35,at=(0,0,3.75),n=12)
    return m.finish()
stomp_block()
def stomp_plate():
    m=M("StomperPlate"); m.box("stone_dark",(4.7,3.1,.10),(0,0,.0),bevel=.03); m.box("orange",(4.3,2.7,.12),(0,0,.01),bevel=.02); m.box("stone_mid",(3.8,2.2,.14),(0,0,.015),bevel=.02)
    for x,y in((-1,-.5),(1,.5),(-1,.5),(1,-.5)): m.box("stone_dark",(.9,.18,.16),(x,y,.01),rot=(0,0,D(35*x*y*4)),bevel=0)
    return m.finish()
stomp_plate()
def fire_vent():
    m=M("FireVent"); m.cyl("stone_dark",1.75,1.6,.24,at=(0,0,.06),n=10); m.cyl("steel_dark",1.3,1.25,.2,at=(0,0,.14),n=10); m.cyl("coral_light",1.05,1.05,.06,at=(0,0,.25),n=10)
    for i in range(3): m.box("black",(2.2,.16,.08),(0,-.5+i*.5,.29),bevel=0)
    for i in range(5): a=i*2*math.pi/5; m.box("gold",(.34,.34,.3),(math.cos(a)*1.55,math.sin(a)*1.55,.17),rot=(0,0,a),bevel=.05)
    return m.finish()
fire_vent()
def flame(): # origin on the vent; 3.6 high
    m=M("Flame")
    def tongue(c,r,h,at,tw):
        prof=[(.55,0),(.95,.16),(1.0,.3),(.72,.52),(.42,.74),(.16,.9),(.01,1)]; n=9; rings=[]
        for q,z in prof: rings.append([m.bm.verts.new((at[0]+math.cos(2*math.pi*i/n+z*tw)*r*q+math.sin(z*5+tw)*.14*r*3*z,at[1]+math.sin(2*math.pi*i/n+z*tw)*r*q,at[2]+z*h)) for i in range(n)])
        fs=[m.bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for a,b in zip(rings,rings[1:]) for i in range(n)]+[m.bm.faces.new(rings[0][::-1])]
        m._tag(fs,c)
    tongue("coral",1.05,3.6,(0,.1,0),1.4)
    for x,y,h in((-.75,.0,2.3),(.78,.1,2.6),(.1,.6,2.4)): tongue("orange",.6,h,(x,y,0),-1.3+x)
    for x,y,h in((-.3,-.6,2.1),(.4,-.55,1.6),(0,-.75,1.2)): tongue("gold" if x else "glow",.5,h,(x,y,0),1.1)
    return m.finish()
flame()

# ---------- levels 1-3: scenery
def windmill():
    m=M("IslandWindmill"); rockbase(m,8,7,seed=41); m.cyl("cream",2.1,1.45,6.2,at=(0,.4,10.2),n=10); m.cyl("coral",2.05,.1,2.2,at=(0,.4,14.4),n=10); m.cyl("stone_mid",2.3,2.2,.6,at=(0,.4,7.5),n=10)
    m.box("wood_dark",(.9,.3,1.7),(0,-1.55,8.2),bevel=.05); m.box("glow",(.6,.25,.6),(0,-1.35,11.2),bevel=.04); tree(m,(-4,1.2,7.2),4.6,"pink",6); tree(m,(3.9,2.0,7.2),3.8,"pink",9)
    for i in range(8): a=i*.8; m.ball(["pink","cream","gold"][i%3],.22,(math.cos(a)*4.2,math.sin(a)*4.2-.4,7.55),sub=1)
    m.finish()
    m=M("WindmillSails"); m.cyl("gold",.4,.4,.7,rot=(D(90),0,0),n=8) # origin = hub, spins about Y here
    for i in range(4):
        a=D(45+90*i); c,s2=math.cos(a),math.sin(a); m.box("wood",(.2,.2,4.4),(s2*2.2,0,c*2.2),rot=(0,a,0),bevel=0); m.box("white",(1.1,.1,3.1),(s2*2.7+c*.55,0,c*2.7-s2*.55),rot=(0,a,0),bevel=.02); m.box("coral",(1.1,.12,.35),(s2*4.0+c*.55,0,c*4.0-s2*.55),rot=(0,a,0),bevel=.02)
    m.finish()
windmill()
def temple():
    m=M("IslandTemple"); rockbase(m,10,4.5,seed=51)
    for i in range(4): w=9-i*2.0; m.box("stone_light" if i%2 else "stone_mid",(w,w,1.6),(0,0,5.4+i*1.6),bevel=.16); m.box("moss",(w*.5,.3,.5),(w*.2-i*.6,-w/2,6.1+i*1.6),bevel=.1)
    m.box("stone_dark",(2.0,5.4,.5),(0,-3.6,7.4),rot=(D(41),0,0),bevel=.06); m.box("stone_mid",(2.8,2.8,1.9),(0,0,12.3),bevel=.12); m.box("orange",(3.5,3.5,.5),(0,0,13.4),bevel=.1); m.box("glow",(1.0,.3,1.1),(0,-1.4,12.2),bevel=.05)
    palm(m,(5.6,-2.4,4.6),7,seed=5); palm(m,(-5.8,1.4,4.6),8,seed=8); m.ball("leaf",1.1,(-5,-3.6,5),sub=2,jit=.4); m.finish()
temple()
def crystal(m,c,at,h,r,rot): 
    x=mt(at,rot)
    m.cyl(c,r,r*.85,h*.7,at=x@Vector((0,0,h*.35)),rot=rot,n=6); m.cyl(c,r*.85,0,h*.3,at=x@Vector((0,0,h*.85)),rot=rot,n=6)
def crystals():
    m=M("IslandCrystal"); rockbase(m,8,6.5,"rock_dark","leaf_dark",seed=61); pine(m,(4.2,1.8,6.7),6,("navy","leaf_dark")); m.ball("rock",1.3,(-3.4,2.0,6.8),(1,1,.7),sub=1,jit=.4); m.finish()
    m=M("CrystalCluster")
    for c,at,h,r,rot in(("sky",(0,0,0),7.5,1.0,(D(4),D(-5),0)),("purple",(1.6,.3,0),5,.8,(0,D(20),0)),("purple",(-1.7,.1,0),4.4,.75,(0,D(-24),0)),("teal",(.3,-1.5,0),3.4,.6,(D(24),D(6),0)),("sky",(-.4,1.6,0),4.0,.7,(D(-22),0,0))): crystal(m,c,at,h,r,rot)
    m.finish()
    m=M("CrystalLampPost"); m.box("stone_dark",(.95,.95,.4),(0,0,.2),bevel=.07); m.box("stone_mid",(.55,.55,1.9),(0,0,1.25),bevel=.07,taper=.8); m.box("purple",(.9,.9,.2),(0,0,2.28),bevel=.05)
    for i in range(4): a=D(45+90*i); m.box("gold",(.1,.1,.7),(math.cos(a)*.42,math.sin(a)*.42,2.65),bevel=0)
    m.finish()
    m=M("CrystalLampGem"); crystal(m,"sky",(0,0,2.35),1.5,.34,(0,0,0)); crystal(m,"purple",(.24,0,2.35),.8,.2,(0,D(22),0)); crystal(m,"purple",(-.24,0,2.35),.8,.2,(0,D(-22),0)); m.finish()
crystals()
def tiki():
    m=M("TikiTorch"); m.box("stone_dark",(.8,.8,.3),(0,0,.15),bevel=.06); m.cyl("wood",.3,.36,2.3,at=(0,0,1.4),n=8)
    m.box("wood_dark",(.5,.14,.2),(0,-.34,1.9),bevel=.02); m.box("orange",(.7,.72,.16),(0,0,2.45),bevel=.03); m.box("cream",(.3,.12,.12),(0,-.34,1.45),bevel=0); m.cyl("wood_dark",.36,.56,.5,at=(0,0,2.8),n=8)
    m.cyl("glow",.36,.0,1.0,at=(0,0,3.45),n=7); m.ball("glow",.36,(0,0,3.1),sub=1); return m.finish()
tiki()
def planters():
    m=M("PlanterBlossom"); m.box("stone_mid",(1.0,2.6,.55),(0,0,.28),bevel=.08); m.box("stone_light",(1.12,2.72,.16),(0,0,.56),bevel=.05); tree(m,(0,0,.5),2.7,"pink",12); m.finish()
    m=M("PlanterTropic"); m.box("stone_mid",(1.0,2.6,.55),(0,0,.28),bevel=.08); m.box("orange",(1.12,2.72,.16),(0,0,.56),bevel=.05); palm(m,(0,.2,.5),3.2,.08,seed=4); m.ball("leaf",.45,(0,-.8,.8),sub=2,jit=.35); m.ball("coral",.16,(.1,-1.0,1.2),sub=1); m.ball("gold",.16,(-.15,-.6,1.25),sub=1); m.finish()
    m=M("PlanterNight"); m.box("stone_dark",(1.0,2.6,.55),(0,0,.28),bevel=.08); m.box("purple",(1.12,2.72,.16),(0,0,.56),bevel=.05); pine(m,(0,0,.45),2.4,("navy","leaf_dark")); m.finish()
planters()
banner("BannerBlossom","pink","cream"); banner("BannerTropic","orange","cream"); banner("BannerNight","purple","gold")
arch("ArchBlossom","coral","pink"); arch("ArchTropic","orange","leaf"); arch("ArchNight","purple","navy","sky")

for o in BUILT:
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,o.name+".fbx"),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE',use_mesh_modifiers=True,add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    print("BUILT",o.name,"tris",o["tris"],[round(d,2) for d in o.dimensions])
x=0
for o in BUILT:
    o.location.x=x+o.dimensions.x/2; x+=o.dimensions.x+3
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT,"ArtSource/SkyRuins.blend"))
