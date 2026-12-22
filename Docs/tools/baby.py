# Builds the baby of night 1: mesh from signed distance fields, rig, clips. Blender (bpy). Made for the project, no third-party data.
import bpy, sys, math, numpy as np
from mathutils import Vector as V, Matrix as M
from skimage.measure import marching_cubes
OUT=sys.argv[sys.argv.index('--')+1] if '--' in sys.argv else '/mnt/user-data/outputs/baby'
RENDER='render' in sys.argv
# ---------- sdf ----------
def ell(p,c,r):
    q=(p-np.array(c))/np.array(r); k=np.linalg.norm(q,axis=-1); g=np.linalg.norm(q/np.array(r),axis=-1)
    return k*(k-1)/np.maximum(g,1e-6)
def cap(p,a,b,ra,rb=None):
    rb=ra if rb is None else rb; a=np.array(a,float); b=np.array(b,float); ab=b-a
    t=np.clip(((p-a)@ab)/(ab@ab),0,1); return np.linalg.norm(p-a-t[...,None]*ab,axis=-1)-(ra+(rb-ra)*t)
def su(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b*(1-h)+a*h-k*h*(1-h)
def si(a,b,k): return -su(-a,-b,k)
def mesh(name,f,lo,hi,h,mat):
    ax=[np.arange(l,u,h) for l,u in zip(lo,hi)]; p=np.stack(np.meshgrid(*ax,indexing='ij'),-1)
    v,fa,_,_=marching_cubes(f(p),0,spacing=(h,)*3); v=v+np.array(lo)
    me=bpy.data.meshes.new(name); me.from_pydata(v.tolist(),[],fa[:,::-1].tolist()); me.update()
    o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o); me.materials.append(mat)
    m=o.modifiers.new('s','SMOOTH'); m.factor=.5; m.iterations=4
    bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier='s')
    import bmesh
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); vol=bm.calc_volume(signed=True)
    if vol<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    bm.to_mesh(me); bm.free(); return o
def decimate(o,n):
    m=o.modifiers.new('d','DECIMATE'); m.ratio=min(1,n/len(o.data.polygons)); bpy.context.view_layer.objects.active=o; bpy.ops.object.modifier_apply(modifier='d')
    for p in o.data.polygons: p.use_smooth=True
SIDE=(1,-1)
def torso(p):
    d=ell(p,(0,.005,.268),(.082,.074,.07)); d=su(d,ell(p,(0,-.018,.335),(.084,.076,.078)),.04); d=su(d,ell(p,(0,0,.408),(.082,.062,.062)),.04); return d
def arm(p,s):
    d=cap(p,(s*.07,0,.438),(s*.165,0,.44),.037,.031); d=su(d,cap(p,(s*.17,0,.44),(s*.24,0,.44),.034,.021),.012); return d
def leg(p,s):
    d=cap(p,(s*.048,.002,.25),(s*.055,-.004,.14),.06,.042); d=su(d,cap(p,(s*.055,.002,.115),(s*.055,.006,.045),.041,.026),.012)
    d=su(d,cap(p,(s*.055,.012,.022),(s*.055,-.042,.017),.022,.02),.015)
    for i in range(5): d=su(d,ell(p,(s*(.055+(i-1.6)*.0098),-.062+.0035*i,.013),(.0075,.011,.0085) if i else (.011,.013,.011)),.006)
    return d
def hand(p,s):
    d=ell(p,(s*.262,0,.44),(.026,.022,.013))
    for i in range(4): d=su(d,cap(p,(s*.275,-.016+i*.0108,.44),(s*(.301-(.004 if i in(0,3) else 0)),-.02+i*.0133,.437),.0072,.006),.005)
    return su(d,cap(p,(s*.25,-.012,.437),(s*.27,-.037,.435),.0085,.007),.006)
DZ=.018
def head(p):
    p=p+np.array((0,0,DZ))
    d=ell(p,(0,.012,.628),(.114,.128,.117))
    for s in SIDE: d=su(d,ell(p,(s*.05,-.062,.575),(.052,.05,.045)),.04)
    d=su(d,ell(p,(0,-.066,.548),(.036,.036,.028)),.03)
    for s in SIDE: d=su(d,ell(p,(s*.114,.012,.605),(.012,.024,.031)),.008)
    d=su(d,cap(p,(0,-.117,.594),(0,-.119,.590),.0135,.0135),.012)
    for s in SIDE: d=-su(-d,ell(p,(s*.044,-.128,.618),(.024,.016,.02)),.012)  # eye sockets
    return d
def skin(p):
    d=torso(p)
    for s in SIDE: d=su(d,arm(p,s),.025); d=su(d,leg(p,s),.02); d=su(d,hand(p,s),.01)
    d=su(d,cap(p,(0,.006,.44),(0,.004,.52),.042,.04),.03); return su(d,head(p),.018)
def shirt(p):
    d=torso(p)
    for s in SIDE: d=su(d,cap(p,(s*.05,0,.436),(s*.17,0,.438),.045,.044),.03)
    d=d-.009; x=np.abs(p[...,0])
    lim=np.maximum(np.maximum(.292-p[...,2],x-.138),p[...,2]-(.462-.25*np.maximum(0,.05-x)))
    return si(d,lim,.008)
def diaper(p):
    d=ell(p,(0,.012,.262),(.099,.096,.07))
    for s in SIDE: d=su(d,cap(p,(s*.05,.006,.25),(s*.056,.0,.218),.066,.058),.03)
    d=su(d,ell(p,(0,.058,.25),(.075,.058,.07)),.04); d=su(d,ell(p,(0,.01,.205),(.05,.07,.03)),.03)
    return si(d,p[...,2]-.312,.01)
def hair(p):
    p=p+np.array((0,0,DZ))
    d=ell(p,(0,.012,.628),(.114,.128,.117))-.008
    ang=np.arctan2(p[...,0],-p[...,1]); edge=.006*np.sin(ang*11)+.004*np.sin(ang*23+1)
    pl=-( (p[...,2]-.66)*.80 + (p[...,1]+.03)*.62 )+edge          # above a slanted line: forehead to nape
    d=si(d,pl,.006)
    for a in (0,1,2): d=su(d,cap(p,(.012*(a-1),-.02+.02*a,.745),(.03*(a-1)+.012,-.055+.02*a,.775-.004*a),.013,.003),.012)
    return d
def rgb(n,c,r=.8):
    m=bpy.data.materials.new(n); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; m.diffuse_color=(*c,1); return m

bpy.ops.wm.read_factory_settings(use_empty=True)
mSkin=rgb('Baby_Skin',(.80,.52,.40)); mShirt=rgb('Baby_Shirt',(.72,.55,.20)); mDia=rgb('Baby_Diaper',(.86,.85,.80)); mHair=rgb('Baby_Hair',(.16,.085,.045))
mWhite=rgb('Baby_EyeWhite',(.9,.9,.88),.3); mEye=rgb('Baby_Eye',(.03,.018,.012),.2); mMouth=rgb('Baby_Mouth',(.45,.13,.12))
lo,hi=(-.32,-.17,-.01),(.32,.17,.77)
parts=[mesh('Baby_Body',skin,lo,hi,.0038,mSkin),mesh('Baby_ShirtMesh',shirt,(-.17,-.13,.27),(.17,.12,.49),.004,mShirt),mesh('Baby_DiaperMesh',diaper,(-.14,-.12,.13),(.14,.14,.33),.004,mDia),mesh('Baby_HairMesh',hair,(-.15,-.17,.48),(.15,.18,.8),.004,mHair)]
for o,n in zip(parts,(11000,2200,1800,2600)): decimate(o,n)
def ball(name,c,r,mat,seg=16):
    c=(c[0],c[1],c[2]-DZ)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=seg//2,location=c); o=bpy.context.object; o.name=name; o.scale=r; bpy.ops.object.transform_apply(location=True,scale=True); bpy.ops.object.shade_smooth(); o.data.materials.append(mat); return o
face=[]
for s in SIDE:
    face+= [ball('EyeW',(s*.044,-.103,.617),(.0205,.013,.0185),mWhite),ball('Eye',(s*.043,-.1135,.616),(.0125,.0055,.0135),mEye),ball('Glint',(s*.043+.005,-.1185,.6215),(.003,.0014,.003),mWhite,8),
            ball('Brow',(s*.046,-.112,.65),(.016,.004,.0032),mHair,10)]
bv=np.array([x.co[:] for x in parts[0].data.vertices]); sel=bv[(np.abs(bv[:,0])<.01)&(np.abs(bv[:,2]-(.560-DZ))<.006)]
face.append(ball('Mouth',(0,sel[:,1].min()+.0015,.560),(.0165,.005,.0065),mMouth))
import bmesh
bm=bmesh.new(); bm.from_mesh(parts[0].data); bm.verts.ensure_lookup_table(); hid=(shirt(bv)<-.005)|(diaper(bv)<-.006)
for _ in range(3):
    bad={v.index for v in bm.verts if not hid[v.index]}; hid=np.array([hid[v.index] and not any(e.other_vert(v).index in bad for e in v.link_edges) for v in bm.verts])
bmesh.ops.delete(bm,geom=[bm.verts[i] for i in np.nonzero(hid)[0]],context='VERTS'); bm.to_mesh(parts[0].data); bm.free()
# ---------- rig ----------
J=dict(Hips=((0,.004,.262),(0,.004,.31)),Abdomen=((0,.004,.31),(0,.002,.355)),Torso=((0,.002,.355),(0,0,.405)),Chest=((0,0,.405),(0,.002,.455)),Neck=((0,.004,.46),(0,.004,.498)),Head=((0,.004,.498),(0,.004,.725)))
P=dict(Hips=None,Abdomen='Hips',Torso='Abdomen',Chest='Torso',Neck='Chest',Head='Neck')
for S,s in (('L',1),('R',-1)):
    J['Shoulder.'+S]=((s*.02,0,.436),(s*.082,0,.44)); P['Shoulder.'+S]='Chest'
    J['UpperArm.'+S]=((s*.082,0,.44),(s*.165,0,.44)); P['UpperArm.'+S]='Shoulder.'+S
    J['LowerArm.'+S]=((s*.165,0,.44),(s*.24,0,.44)); P['LowerArm.'+S]='UpperArm.'+S
    J['Hand.'+S]=((s*.24,0,.44),(s*.29,0,.44)); P['Hand.'+S]='LowerArm.'+S
    J['UpperLeg.'+S]=((s*.052,0,.25),(s*.055,0,.138)); P['UpperLeg.'+S]='Hips'
    J['LowerLeg.'+S]=((s*.055,0,.138),(s*.055,.006,.036)); P['LowerLeg.'+S]='UpperLeg.'+S
    J['Foot.'+S]=((s*.055,.006,.036),(s*.055,-.045,.014)); P['Foot.'+S]='LowerLeg.'+S
arm_d=bpy.data.armatures.new('BabyArmature'); A=bpy.data.objects.new('BabyArmature',arm_d); bpy.context.collection.objects.link(A)
bpy.context.view_layer.objects.active=A; bpy.ops.object.mode_set(mode='EDIT')
for n,(h,t) in J.items():
    b=arm_d.edit_bones.new(n); b.head=h; b.tail=t; b.roll=0
    if P[n]: b.parent=arm_d.edit_bones[P[n]]
bpy.ops.object.mode_set(mode='OBJECT')
RAD={'Hips':.09,'Abdomen':.085,'Torso':.085,'Chest':.08,'Neck':.045,'Head':.12,'Shoulder':.05,'UpperArm':.034,'LowerArm':.03,'Hand':.02,'UpperLeg':.055,'LowerLeg':.036,'Foot':.022}
def weights(o,only=None):
    v=np.array([x.co[:] for x in o.data.vertices]); names=[n for n in J if only is None or n in only]; W=[]
    for n in names:
        a,b=J[n]; d=np.maximum(cap(v,a,b,0),.002)/RAD[n.split('.')[0]]; w=d**-7.
        if n[-2:]=='.L': w*=np.clip((v[:,0]+.012)/.024,0,1)
        if n[-2:]=='.R': w*=np.clip((.012-v[:,0])/.024,0,1)
        if n.startswith(('UpperArm','LowerArm','Hand')): w*=np.clip((np.abs(v[:,0])-.055)/.04,0,1)
        if n=='Head': w*=np.clip((v[:,2]-.472)/.036,0,1)**2*50
        elif n!='Neck': w*=np.clip((.545-v[:,2])/.05,0,1)
        else: w*=np.clip((.545-v[:,2])/.03,0,1)
        if n.startswith(('UpperLeg','LowerLeg','Foot')): w*=np.clip((.31-v[:,2])/.06,0,1)
        W.append(w)
    W=np.array(W); top=np.argsort(-W,0)[:4]; K=np.zeros_like(W); np.put_along_axis(K,top,np.take_along_axis(W,top,0),0); K/=np.maximum(K.sum(0),1e-9)
    for n,w in zip(names,K):
        g=o.vertex_groups.new(name=n)
        for i in np.nonzero(w>.01)[0]: g.add([int(i)],float(w[i]),'REPLACE')
weights(parts[0]); weights(parts[1],[n for n in J if n in('Hips','Abdomen','Torso','Chest') or n.startswith(('Shoulder','UpperArm'))]); weights(parts[2],['Hips','Abdomen','UpperLeg.L','UpperLeg.R']); weights(parts[3],['Head'])
for o in face: weights(o,['Head'])
bpy.ops.object.select_all(action='DESELECT')
for o in face+[parts[3]]: o.select_set(True)
bpy.context.view_layer.objects.active=parts[3]; bpy.ops.object.join(); parts[3].name='Baby_Face'
for o in parts:
    o.parent=A; m=o.modifiers.new('Armature','ARMATURE'); m.object=A
# ---------- posing ----------
def fr(d,s):
    d=V(d).normalized(); s=V(s); s=(s-d*s.dot(d)).normalized(); c=d.cross(s); return M((d,s,c)).transposed()
def rx(a): return M.Rotation(math.radians(a),3,'X')
def ry(a): return M.Rotation(math.radians(a),3,'Y')
def rz(a): return M.Rotation(math.radians(a),3,'Z')
REST={n:fr(V(t)-V(h),(0,-1,0) if not n.startswith(('Shoulder','UpperArm','LowerArm','Hand','Foot')) else ((0,0,1) if n.startswith('Foot') else (0,0,-1) if n.startswith('Hand') else (0,1,0))) for n,(h,t) in J.items()}
order=list(J)
class Pose:
    def __init__(s): s.R={}; s.pos={}; s.X=M.Identity(3); s.O=V((0,0,0))
    def head(s,n):
        p=P[n]
        if p is None: return s.pos[n]
        return s.pos[p]+s.R[p]@(V(J[n][0])-V(J[p][0]))
    def rot(s,n,R): s.R[n]=R; s.pos[n]=s.pos.get(n) if P[n] is None else s.head(n)
    def aim(s,n,d,sec): s.rot(n,fr(d,sec)@REST[n].transposed())
    def end(s,n): return s.pos[n]+s.R[n]@(V(J[n][1])-V(J[n][0]))
def L(n): return (V(J[n][1])-V(J[n][0])).length
def two(a,t,l1,l2,pole):
    d=t-a; r=min(d.length,(l1+l2)*.998); d.normalize(); x=(l1*l1-l2*l2+r*r)/(2*r); h=math.sqrt(max(0,l1*l1-x*x)); pole=(pole-d*pole.dot(d)).normalized(); return a+d*x+pole*h, a+d*r
def crawl(ph,amp=1,breath=0,look=0):
    p=Pose(); w=2*math.pi*ph; c2=math.cos(2*w)
    p.pos['Hips']=V((.010*math.sin(w)*amp,.095,.158+.004*c2*amp+breath*.002)); yaw=9*math.cos(w)*amp; roll=6*math.sin(w)*amp
    p.rot('Hips',rz(yaw)@ry(roll)@rx(84)); p.rot('Abdomen',rz(yaw*.4)@ry(roll*.4)@rx(80-breath)); p.rot('Torso',rz(-yaw*.3)@ry(-roll*.3)@rx(74-breath)); p.rot('Chest',rz(-yaw*.8)@ry(-roll*.6)@rx(70))
    p.rot('Neck',rz(-yaw*.3+look*.4)@rx(36)); p.rot('Head',rz(look-yaw*.2)@ry(3*math.sin(w)*amp)@rx(2+2*c2*amp))
    duty=.58
    def gait(q):
        q%=1
        if q<duty: return -.5+q/duty, 0
        u=(q-duty)/(1-duty); return .5-(u*u*(3-2*u)), math.sin(math.pi*u)
    for S,s,o in (('L',1,0),('R',-1,.5)):
        # knee: stance moves backward (+Y)
        f,lift=gait(ph+o+.25); hip=p.head('UpperLeg.'+S); l=L('UpperLeg.'+S)
        ky=hip.y+f*.125*amp+.0; kz=.043+.022*lift*amp; dz=hip.z-kz; dy=ky-hip.y; dx=math.sqrt(max(0,l*l-dz*dz-dy*dy)); 
        knee=hip+V((s*min(dx,.05),dy,-dz)); p.aim('UpperLeg.'+S,knee-hip,(s*.15,-1,0))
        d=V((-s*.10,1,.0-.10+.06*lift*amp)); p.aim('LowerLeg.'+S,d,(0,-.1,-1)); p.aim('Foot.'+S,(s*.05,1,-.22+.2*lift*amp),(0,-.2,-1))
        f,lift=gait(ph+o+.25+.5+.04); p.aim('Shoulder.'+S,p.R['Chest']@V((s,-.10-.12*f*amp*-1,-.06)),p.R['Chest']@V((0,1,0)))
        sh=p.head('UpperArm.'+S); t=V((s*.088,sh.y-.022+f*.125*amp,.021+.03*lift*amp)); el,wr=two(sh,t,L('UpperArm.'+S),L('LowerArm.'+S),V((s*.45,1,.1)))
        p.aim('UpperArm.'+S,el-sh,(s*.45,1,.1)); p.aim('LowerArm.'+S,wr-el,(s*.45,1,.1)); p.aim('Hand.'+S,(-s*.12,-1,-.06-.45*lift*amp),(0,0,-1))
    return p
def sit(t,k=1):   # crying: sits, both hands on the head, rocks
    p=Pose(); a=math.sin(t*2*math.pi); p.pos['Hips']=V((0,.10,.098)); lean=10+5*a
    p.rot('Hips',rx(lean*.4-6)); p.rot('Abdomen',rx(lean*.7)); p.rot('Torso',rx(lean)); p.rot('Chest',rx(lean+3)); p.rot('Neck',rx(lean+8)); p.rot('Head',rz(4*a)@rx(lean+13))
    hc=p.pos['Head']+p.R['Head']@V((0,-.02,.055))
    for S,s in (('L',1),('R',-1)):
        p.aim('UpperLeg.'+S,(s*.55,-1,.05),(s*.2,0,1)); p.aim('LowerLeg.'+S,(-s*.35,-1,-.30),(s*.2,-.2,1)); p.aim('Foot.'+S,(s*.35,-.45,1),(0,1,.3))
        p.aim('Shoulder.'+S,p.R['Chest']@V((s,-.1,.45)),p.R['Chest']@V((0,1,0)))
        sh=p.head('UpperArm.'+S); t2=hc+p.R['Head']@V((s*.112,-.01,-.012)); el,wr=two(sh,t2,L('UpperArm.'+S),L('LowerArm.'+S),V((s,-.35,-.3)))
        p.aim('UpperArm.'+S,el-sh,(s,-.3,-.5)); p.aim('LowerArm.'+S,wr-el,(s,-.3,-.5)); p.aim('Hand.'+S,p.R['Head']@V((-s*.25,.25,1)),p.R['Head']@V((-s,0,0)))
    return p
def mix(a,b,k):
    p=Pose(); p.pos['Hips']=a.pos['Hips'].lerp(b.pos['Hips'],k)
    for n in order: p.rot(n,a.R[n].to_quaternion().slerp(b.R[n].to_quaternion(),k).to_matrix())
    return p
def rolled(p,ang,pos):  # rigid turn about the forward axis
    q=Pose(); X=ry(ang); q.pos['Hips']=pos
    for n in order: q.rot(n,X@p.R[n])
    return q
def fallen():
    p=Pose(); p.pos['Hips']=V((0,.095,.1)); p.rot('Hips',rx(80)); p.rot('Abdomen',rx(92)); p.rot('Torso',rx(100)); p.rot('Chest',rx(106)); p.rot('Neck',rx(100)); p.rot('Head',rx(92))
    for S,s in (('L',1),('R',-1)):
        p.aim('UpperLeg.'+S,(s*.12,-.75,-1),(0,-1,.6)); p.aim('LowerLeg.'+S,(0,1,-.5),(0,-.5,-1)); p.aim('Foot.'+S,(0,.8,-.8),(0,-.6,-1))
        p.aim('Shoulder.'+S,p.R['Chest']@V((s,-.3,.1)),p.R['Chest']@V((0,1,0))); p.aim('UpperArm.'+S,(s*.2,-.35,-1),(0,1,0)); p.aim('LowerArm.'+S,(-s*.1,-1,-.35),(0,.4,-1)); p.aim('Hand.'+S,(0,-1,-.4),(-s,0,0))
    return rolled(p,-88,V((-.03,.095,.082)))
FALL=fallen(); IDLE=crawl(.13,0)
def fall(t): k=min(1,t/.62); k=k*k*(3-2*k); return mix(IDLE,FALL,k)
def apply(p,frame=None):
    for n in order:
        b=A.pose.bones[n]; b.rotation_mode='QUATERNION'; rest=b.bone.matrix_local
        Rw=p.R[n]@rest.to_3x3(); mat=M.Translation(p.pos[n])@Rw.to_4x4()
        if b.parent: base=p.par_m[b.parent.name]@(b.parent.bone.matrix_local.inverted()@rest)
        else: base=rest
        b.matrix_basis=base.inverted()@mat; p.par_m[n]=mat
        if frame is not None:
            b.keyframe_insert('rotation_quaternion',frame=frame)
            if P[n] is None: b.keyframe_insert('location',frame=frame)
Pose.par_m=None
def setp(p,frame=None): p.par_m={}; apply(p,frame); bpy.context.view_layer.update()
CLIPS={'BabyCrawl':(24,lambda i:crawl(i/24)),'BabyIdle':(96,lambda i:crawl(.13,0,math.sin(i/96*4*math.pi),14*math.sin(i/96*2*math.pi))),'BabyCry':(24,lambda i:sit(i/24)),'BabyFall':(26,lambda i:fall(i/30))}
def lows():
    bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); r={}
    for o in parts[:3]:
        e=o.evaluated_get(dg); me=e.to_mesh(); v=np.array([x.co[:] for x in me.vertices]); r[o.name]=v; e.to_mesh_clear()
    return r
def ground(f):
    def g(i):
        p=f(i); setp(p); z=min(x[:,2].min() for x in lows().values()); q=Pose(); q.pos['Hips']=p.pos['Hips']-V((0,0,z)); [q.rot(n,p.R[n]) for n in order]; return q
    return g
CLIPS['BabyCry']=(24,ground(CLIPS['BabyCry'][1])); CLIPS['BabyFall']=(26,ground(CLIPS['BabyFall'][1]))
gi={}
v0=np.array([x.co[:] for x in parts[0].data.vertices])
for S,s in (('L',1),('R',-1)):
    gi['hand'+S]=np.nonzero(s*v0[:,0]>.235)[0]; gi['knee'+S]=np.nonzero((s*v0[:,0]>0)&(np.abs(v0[:,2]-.14)<.035)&(np.abs(v0[:,0])<.12))[0]; gi['foot'+S]=np.nonzero((s*v0[:,0]>0)&(v0[:,2]<.05))[0]
for n,(N,f) in CLIPS.items():
    out=[]
    for i in range(0,N+1,max(1,N//8)):
        setp(f(i)); v=lows(); b=v['Baby_Body']; out.append(' '.join(f'{k}{b[ix,2].min()*100:.1f}' for k,ix in gi.items())+f" all{min(x[:,2].min() for x in v.values())*100:.1f}")
    print('LOW',n,' | '.join(out))
print('TRIS',[ (o.name,len(o.data.polygons)) for o in parts])
if RENDER:
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=12; sc.cycles.use_denoising=False; sc.render.resolution_x=300; sc.render.resolution_y=300
    w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.5,.52,.55,1); w.node_tree.nodes['Background'].inputs[1].default_value=.6
    l=bpy.data.objects.new('l',bpy.data.lights.new('l','SUN')); l.data.energy=3; l.rotation_euler=(math.radians(40),0,math.radians(-30)); bpy.context.collection.objects.link(l)
    bpy.ops.mesh.primitive_plane_add(size=6); g=bpy.context.object; g.data.materials.append(rgb('g',(.2,.25,.12)))
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); bpy.context.collection.objects.link(cam); sc.camera=cam; cam.data.lens=50
    def shot(name,yaw,pitch,dist,tgt):
        R=rz(yaw)@rx(-pitch); cam.location=V(tgt)+R@V((0,-dist,0)); cam.rotation_euler=(V(tgt)-cam.location).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=f'/tmp/baby/{name}.png'; bpy.ops.render.render(write_still=True)
    from PIL import Image
    sh=[]
    def S(p,yaw,pitch,dist,t=(0,0,.17)):
        setp(p); n=f'{len(sh):02d}'; shot(n,yaw,pitch,dist,t); sh.append(n)
    T=Pose(); T.pos['Hips']=V(J['Hips'][0]); [T.rot(n,M.Identity(3)) for n in order]
    S(T,0,5,1.6,(0,0,.38)); S(T,-60,5,1.6,(0,0,.38)); S(T,0,3,.62,(0,0,.62)); S(crawl(0),-90,8,1.25); S(crawl(.25),-90,8,1.25)
    S(crawl(.1),180,18,1.4); S(crawl(.6),-150,20,1.4); S(crawl(.1),-30,8,1.25); S(CLIPS['BabyCry'][1](5),-25,8,1.25,(0,0,.25)); S(CLIPS['BabyFall'][1](26),-110,25,1.3,(0,0,.1))
    im=Image.new('RGB',(1500,600))
    for i,n in enumerate(sh): im.paste(Image.open(f'/tmp/baby/{n}.png').convert('RGB'),((i%5)*300,(i//5)*300))
    im.save('/tmp/baby/sheet.png'); bpy.data.objects.remove(g); bpy.data.objects.remove(cam); bpy.data.objects.remove(l)
else:
    sc=bpy.context.scene; sc.render.fps=30
    T=Pose(); T.pos['Hips']=V(J['Hips'][0]); [T.rot(n,M.Identity(3)) for n in order]
    def exp(name,types,anim):
        bpy.ops.object.select_all(action='DESELECT'); A.select_set(True)
        if 'MESH' in types: [o.select_set(True) for o in parts]
        bpy.ops.export_scene.fbx(filepath=f'{OUT}/{name}.fbx',use_selection=True,object_types=types,add_leaf_bones=False,bake_anim=anim,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0,mesh_smooth_type='FACE',apply_scale_options='FBX_SCALE_ALL')
    # model in T-pose (the avatar), and one file with all the clips on the same skeleton
    setp(T); exp('Baby',{'ARMATURE','MESH'},False)
    A.animation_data_create()
    for n,(N,f) in CLIPS.items():
        act=bpy.data.actions.new(n); act.use_fake_user=True; A.animation_data.action=act
        for i in range(N+1): setp(f(i),i)
        act.use_frame_range=True; act.frame_start=0; act.frame_end=N
    sc.frame_start=0; sc.frame_end=96; exp('BabyClips',{'ARMATURE','MESH'},True)  # with the mesh: without it Unity reads the clip 100 times too big
