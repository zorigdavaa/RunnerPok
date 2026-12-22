import bpy,sys,math
from mathutils import Vector as V, Matrix, Quaternion
R='/Volumes/SSD/UnityProjects/RunnerPok/Assets/Picola/PicoChan/'; OUT=sys.argv[sys.argv.index('--')+1]; RES=int(sys.argv[sys.argv.index('--')+2])
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
bpy.ops.import_scene.fbx(filepath=R+'Models/pico_chan_chr_pico_00.fbx')
def lin(h): return tuple(((int(h[i:i+2],16)/255)/12.92 if int(h[i:i+2],16)/255<=.04045 else ((int(h[i:i+2],16)/255+.055)/1.055)**2.4) for i in(0,2,4))+(1,)
def toon(m,tex=None,col=None,shade=(.62,.55,.72,1),cut=.35,rim=0):
    m.use_nodes=True; n=m.node_tree.nodes; l=m.node_tree.links; n.clear()
    d=n.new('ShaderNodeBsdfDiffuse'); s=n.new('ShaderNodeShaderToRGB'); r=n.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position=cut; r.color_ramp.elements[0].color=shade; r.color_ramp.elements[1].position=cut+.05; r.color_ramp.elements[1].color=(1,1,1,1)
    l.new(d.outputs[0],s.inputs[0]); l.new(s.outputs[0],r.inputs[0]); mx=n.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=1
    l.new(r.outputs[0],mx.inputs[7]); e=n.new('ShaderNodeEmission'); o=n.new('ShaderNodeOutputMaterial'); l.new(mx.outputs[2],e.inputs[0])
    t=None
    if tex: t=n.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(R+'Textures/'+tex,check_existing=True); hs=n.new('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value=1.0 if 'face' in tex or 'body' in tex else 1.4; hs.inputs['Value'].default_value=1.0 if 'face' in tex or 'body' in tex else 1.12; l.new(t.outputs[0],hs.inputs['Color']); l.new(hs.outputs[0],mx.inputs[6])
    else: mx.inputs[6].default_value=col
    l.new(e.outputs[0],o.inputs[0]); return t,e,o
T='pico_chan_chr_pico_00_'
for m in bpy.data.materials:
    k=m.name
    if 'eye_h' in k:
        t,e,o=toon(m,T+'eyeh_c.png',shade=(1,1,1,1)); n=m.node_tree.nodes; l=m.node_tree.links; tr=n.new('ShaderNodeBsdfTransparent'); mi=n.new('ShaderNodeMixShader'); l.new(t.outputs[1],mi.inputs[0]); l.new(tr.outputs[0],mi.inputs[1]); l.new(e.outputs[0],mi.inputs[2]); l.new(mi.outputs[0],o.inputs[0]); m.surface_render_method='BLENDED'
    elif 'eye' in k: toon(m,T+'eye_c.png',shade=(1,1,1,1))
    elif 'face' in k: toon(m,T+'face_c.png',shade=(1,.72,.66,1),cut=.12)
    elif 'hair' in k: toon(m,T+'hair_c.png',shade=(.95,.6,.45,1))
    elif 'lens' in k: toon(m,col=lin('5FE3FF'),shade=(.35,.6,.9,1))
    elif 'body_m' in k: toon(m,T+'body_c.png',shade=(1,.72,.66,1))
    elif 'metal' in k: toon(m,col=lin('D9DCE8'))
    elif 'bag' in k: toon(m,T+'bag_c.png')
    else: toon(m,T+'clothes_c.png')
navy=bpy.data.materials.new('navy'); navy.use_nodes=True; nn=navy.node_tree; nn.nodes.clear(); e=nn.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value=lin('1B1440'); o=nn.nodes.new('ShaderNodeOutputMaterial'); nn.links.new(e.outputs[0],o.inputs[0]); navy.use_backface_culling=True
def outline(ob,w):
    ob.data.materials.append(navy); m=ob.modifiers.new('ol','SOLIDIFY'); m.thickness=w; m.offset=1; m.use_flip_normals=True; m.use_rim=False; m.material_offset=len(ob.data.materials)-1
arm=bpy.data.objects['root']
for ob in list(bpy.data.objects):
    if ob.type=='MESH':
        if ob.name not in('face_base','face_ear','goggle_lens','jacket_fastener','jacket_fastener_top'): outline(ob,.0035/ (ob.matrix_world.to_scale().x or 1))
fb=bpy.data.objects['face_base'].data.shape_keys.key_blocks
for k,v in dict(Fun=float(sys.argv[sys.argv.index('--')+5]),Angry=.55,Joy=0,mouth_E=float(sys.argv[sys.argv.index('--')+3]),mouth_A=float(sys.argv[sys.argv.index('--')+4])).items(): fb[k].value=v
bpy.context.view_layer.update()
def rot(b,axis,deg):
    p=arm.pose.bones[b]; M=arm.matrix_world@p.matrix; h=M.translation.copy(); q=Matrix.Translation(h)@Matrix.Rotation(math.radians(deg),4,V(axis))@Matrix.Translation(-h); p.matrix=arm.matrix_world.inverted()@q@M; bpy.context.view_layer.update()
def aim(b,child,d):
    p=arm.pose.bones[b]; a=arm.matrix_world@p.head; c=arm.matrix_world@arm.pose.bones[child].head; q=(c-a).rotation_difference(V(d)); rot(b,q.axis,math.degrees(q.angle))
rot('Spine01',(0,0,1),-14); rot('Head',(0,0,1),10); rot('Head',(0,1,0),9); rot('Head',(1,0,0),-3)
aim('RightArm','RightForeArm',(-.55,-.45,-.7)); aim('RightForeArm','RightHand',(-.25,-.75,.6))
aim('LeftArm','LeftForeArm',(.45,.35,-.85)); aim('LeftForeArm','LeftHand',(.3,.1,-.9))
for s in('Left','Right'):
    for b in arm.pose.bones:
        if b.name.startswith(s+'Hand') and b.name!=s+'Hand' and 'humb' not in b.name: b.rotation_mode='XYZ'; b.rotation_euler=(math.radians(0),0,math.radians(0))
bpy.context.view_layer.update()
# camera
cd=bpy.data.cameras.new('c'); cam=bpy.data.objects.new('c',cd); sc.collection.objects.link(cam); sc.camera=cam; cd.lens=62
look=V((.035,0,1.205)); cam.location=look+V((.10,-.93,-.10)); cam.rotation_euler=(look-cam.location).to_track_quat('-Z','Y').to_euler(); bpy.context.view_layer.update()
right,up,fw=[(cam.matrix_world.to_3x3()@V(a)) for a in((1,0,0),(0,1,0),(0,0,-1))]
half=lambda d:d*18/62
def at(x,y,d): h=half(d); return cam.location+fw*d+right*x*h+up*y*h
# background: sunburst
bpy.ops.mesh.primitive_plane_add(size=1); bg=bpy.context.object; bg.location=at(0,0,4); bg.rotation_euler=cam.rotation_euler; bg.scale=(half(4)*2.1,)*3
m=bpy.data.materials.new('bg'); m.use_nodes=True; nt=m.node_tree; n=nt.nodes; l=nt.links; n.clear()
tc=n.new('ShaderNodeTexCoord'); mp=n.new('ShaderNodeMapping'); mp.inputs[1].default_value=(-.5,-.47,0); l.new(tc.outputs['UV'],mp.inputs[0]); sp=n.new('ShaderNodeSeparateXYZ'); l.new(mp.outputs[0],sp.inputs[0])
def ma(op,a,b=None):
    x=n.new('ShaderNodeMath'); x.operation=op
    for i,z in enumerate((a,b)):
        if z is None: continue
        if isinstance(z,(int,float)): x.inputs[i].default_value=z
        else: l.new(z,x.inputs[i])
    return x.outputs[0]
an=ma('ARCTAN2',sp.outputs[1],sp.outputs[0]); ray=ma('GREATER_THAN',ma('SINE',ma('MULTIPLY',an,12)),0); ln=n.new('ShaderNodeVectorMath'); ln.operation='LENGTH'; l.new(mp.outputs[0],ln.inputs[0])
cr=n.new('ShaderNodeValToRGB'); c=cr.color_ramp; c.elements[0].color=lin('8DF3FF'); c.elements[1].color=lin('1B3FC4'); c.elements[1].position=.72; q=c.elements.new(.33); q.color=lin('1FA5F5'); l.new(ln.outputs['Value'],cr.inputs[0])
mx=n.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='ADD'; l.new(ma('MULTIPLY',ray,.13),mx.inputs[0]); l.new(cr.outputs[0],mx.inputs[6]); mx.inputs[7].default_value=(.7,1,1,1)
em=n.new('ShaderNodeEmission'); ou=n.new('ShaderNodeOutputMaterial'); l.new(mx.outputs[2],em.inputs[0]); l.new(em.outputs[0],ou.inputs[0]); bg.data.materials.append(m)
# blade, same star as the game's shuriken
def star(k,o,i,turn,skew): 
    p=[]
    for j in range(k): a=turn+2*math.pi*j/k; b=a+math.pi/k+skew; p+=[(math.cos(a)*o,math.sin(a)*o),(math.cos(b)*i,math.sin(b)*i)]
    return p
def flat(name,pts,d,col,sh,bev=0,z=0):
    me=bpy.data.meshes.new(name); N=len(pts); me.from_pydata([(x,y,z+d/2) for x,y in pts]+[(x,y,z-d/2) for x,y in pts],[],[tuple(range(N)),tuple(range(2*N-1,N-1,-1))]+[(i,i+N,(i+1)%N+N,(i+1)%N) for i in range(N)]); ob=bpy.data.objects.new(name,me); sc.collection.objects.link(ob); mt=bpy.data.materials.new(name); toon(mt,col=lin(col),shade=sh,cut=.5 if bev else .2); me.materials.append(mt)
    if bev:
        toon(mt,col=lin('FFFFFF'),shade=(1,1,1,1)); m2=bpy.data.materials.new('edge'); toon(m2,col=lin('86B8FF'),shade=(.55,.7,1,1),cut=.6); me.materials.append(m2); b=ob.modifiers.new('b','BEVEL'); b.width=bev; b.segments=1; b.material=1
    return ob
circ=lambda r:[(math.cos(2*math.pi*i/40)*r,math.sin(2*math.pi*i/40)*r) for i in range(40)]
blade=bpy.data.objects.new('blade',None); sc.collection.objects.link(blade)
parts=[flat('st',star(4,1.25,.42,math.radians(20),-.18),.2,'FFFFFF',(.42,.66,1,1),.16),flat('r',circ(.42),.3,'FF5A4E',(.7,.4,.6,1)),flat('w',circ(.2),.36,'FFF3D6',(.9,.8,.7,1))]
for p in parts: p.parent=blade
outline(parts[0],.075); outline(parts[1],.05)
D=.62; blade.location=at(-.45,-.52,D); blade.scale=(half(D)*.44,)*3; blade.rotation_euler=(cam.matrix_world.to_3x3()@Matrix.Rotation(math.radians(-6),3,'X')@Matrix.Rotation(math.radians(10),3,'Y')).to_euler()
# swoosh behind the blade
def swoosh(r0,r1,a0,a1,col,z):
    N=40; v=[];f=[]
    for i in range(N+1):
        t=i/N; a=math.radians(a0+(a1-a0)*t); w=(r1-r0)*t; v+=[(math.cos(a)*(r1-w),math.sin(a)*(r1-w),z),(math.cos(a)*r1,math.sin(a)*r1,z)]
        if i: k=2*i; f.append((k-2,k-1,k+1,k))
    me=bpy.data.meshes.new('sw'); me.from_pydata(v,[],f); ob=bpy.data.objects.new('sw',me); sc.collection.objects.link(ob); mt=bpy.data.materials.new('sw'); toon(mt,col=lin(col),shade=(1,1,1,1)); me.materials.append(mt); ob.parent=blade
swoosh(1.0,1.62,235,120,'FFFFFF',-.35); swoosh(.86,1.74,245,112,'35E0FF',-.42)
swoosh(1.0,1.5,8,-66,'FFFFFF',-.35); swoosh(.9,1.6,14,-74,'35E0FF',-.42)
sun=bpy.data.lights.new('s','SUN'); sun.energy=3.6; sun.angle=.02; so=bpy.data.objects.new('s',sun); sc.collection.objects.link(so); so.rotation_euler=(-V((-.55,-.75,.8))).to_track_quat('-Z','Y').to_euler()
sc.render.engine='BLENDER_EEVEE'; sc.render.resolution_x=sc.render.resolution_y=RES; sc.render.resolution_percentage=100; sc.view_settings.view_transform='Standard'; sc.eevee.taa_render_samples=32
sc.render.image_settings.file_format='PNG'; sc.render.image_settings.color_mode='RGB'; sc.render.filepath=OUT
LAYER=sys.argv[-1]
if LAYER in('fg','bg'):   # Android adaptive layers: only the middle two thirds are sure to show, so draw wider
    cd.lens=62/1.5*.86; bg.scale=(half(4)*2.1*1.5/.86,)*3
    if LAYER=='fg': bg.hide_render=True; sc.render.film_transparent=True; sc.render.image_settings.color_mode='RGBA'
    else:
        for ob in bpy.data.objects:
            if ob.type=='MESH' and ob!=bg: ob.hide_render=True
bpy.ops.render.render(write_still=True); print('HAND',[round(x,2) for x in arm.matrix_world@arm.pose.bones['RightHand'].head])
