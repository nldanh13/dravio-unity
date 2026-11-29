"""Approximate before/after renders (numpy software rasterizer, NOT Unity captures)."""
import json,struct,io,sys,numpy as np
from PIL import Image
ROOT=sys.argv[1]; OUT=sys.argv[2]

def glb(path):
    f=open(path,'rb').read(); cl,_=struct.unpack('<II',f[12:20]); j=json.loads(f[20:20+cl])
    off=20+cl; bl,_=struct.unpack('<II',f[off:off+8]); bin_=f[off+8:off+8+bl]
    def view(i): v=j['bufferViews'][i]; o=v.get('byteOffset',0); return bin_[o:o+v['byteLength']]
    def acc(i):
        a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; o=v.get('byteOffset',0)+a.get('byteOffset',0)
        n={'SCALAR':1,'VEC2':2,'VEC3':3}[a['type']]; dt={5126:np.float32,5125:np.uint32,5123:np.uint16}[a['componentType']]
        return np.frombuffer(bin_,dt,a['count']*n,o).reshape(a['count'],n) if n>1 else np.frombuffer(bin_,dt,a['count'],o)
    p=j['meshes'][0]['primitives'][0]; at=p['attributes']
    imgs=[np.asarray(Image.open(io.BytesIO(view(im['bufferView']))).convert('RGB'),np.float32)/255 for im in j['images']]
    return acc(at['POSITION']).astype(np.float64),acc(at['NORMAL']).astype(np.float64),acc(at['TEXCOORD_0']).astype(np.float64),acc(p['indices']).reshape(-1,3),imgs

def obj(path):
    v=[];vt=[];vn=[];F=[]
    for l in open(path):
        s=l.split()
        if not s:continue
        if s[0]=='v':v.append([float(x) for x in s[1:4]])
        elif s[0]=='vt':vt.append([float(x) for x in s[1:3]])
        elif s[0]=='vn':vn.append([float(x) for x in s[1:4]])
        elif s[0]=='f':F.append([[int(x)-1 if x else 0 for x in c.split('/')] for c in s[1:4]])
    F=np.array(F);v=np.array(v);vt=np.array(vt);vn=np.array(vn)
    P=v[F[:,:,0]].reshape(-1,3);UV=vt[F[:,:,1]].reshape(-1,2);N=vn[F[:,:,2]].reshape(-1,3)
    return P,N,UV,np.arange(len(P)).reshape(-1,3)

def srgb2lin(c):return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def lin2srgb(c):c=np.clip(c,0,1);return np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)
def sample(img,uv):
    h,w,_=img.shape;x=np.clip((uv[...,0]%1)*(w-1),0,w-1).astype(int);y=np.clip((1-uv[...,1]%1)*(h-1),0,h-1).astype(int);return img[y,x]

class Cam:
    def __init__(s,eye,target,fov,W,H):
        s.e=np.array(eye,float);f=np.array(target,float)-s.e;f/=np.linalg.norm(f)
        r=np.cross(f,[0,1,0]);r/=np.linalg.norm(r);u=np.cross(r,f);s.f,s.r,s.u=f,r,u
        s.t=np.tan(np.radians(fov)/2);s.W,s.H=W,H
    def proj(s,P):
        d=P-s.e;z=d@s.f;x=(d@s.r)/(z*s.t);y=(d@s.u)/(z*s.t)
        return np.stack([(x*s.H/s.W*.5+.5)*s.W,(.5-y*.5)*s.H,z],-1)
    def ray(s):
        ys,xs=np.mgrid[0:s.H,0:s.W]+.5;x=(xs/s.W-.5)*2*s.W/s.H*s.t;y=(.5-ys/s.H)*2*s.t
        d=s.f+x[...,None]*s.r+y[...,None]*s.u;return d/np.linalg.norm(d,axis=-1,keepdims=True)

def raster(cam,P,N,UV,I,zb,gb,mid):
    """G-buffer raster: zb depth, gb[...] = (world pos, normal, uv, material id)."""
    S=cam.proj(P);W,H=cam.W,cam.H
    for t in I:
        a,b,c=S[t];
        if min(a[2],b[2],c[2])<.05:continue
        x0=int(max(0,np.floor(min(a[0],b[0],c[0]))));x1=int(min(W-1,np.ceil(max(a[0],b[0],c[0]))))
        y0=int(max(0,np.floor(min(a[1],b[1],c[1]))));y1=int(min(H-1,np.ceil(max(a[1],b[1],c[1]))))
        if x1<x0 or y1<y0:continue
        ys,xs=np.mgrid[y0:y1+1,x0:x1+1]+.5
        den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
        if abs(den)<1e-9:continue
        w0=((b[1]-c[1])*(xs-c[0])+(c[0]-b[0])*(ys-c[1]))/den;w1=((c[1]-a[1])*(xs-c[0])+(a[0]-c[0])*(ys-c[1]))/den;w2=1-w0-w1
        m=(w0>=0)&(w1>=0)&(w2>=0)
        if not m.any():continue
        iz=w0/a[2]+w1/b[2]+w2/c[2];z=1/iz
        sub=zb[y0:y1+1,x0:x1+1];m&=z<sub
        if not m.any():continue
        q0,q1,q2=w0/a[2]*z,w1/b[2]*z,w2/c[2]*z
        sub[m]=z[m]
        for key,arr in (('p',P),('n',N),('uv',UV)):
            g=gb[key][y0:y1+1,x0:x1+1];v=q0[...,None]*arr[t[0]]+q1[...,None]*arr[t[1]]+q2[...,None]*arr[t[2]];g[m]=v[m]
        gb['id'][y0:y1+1,x0:x1+1][m]=mid

def gbuf(cam):
    H,W=cam.H,cam.W
    return np.full((H,W),np.inf),{'p':np.zeros((H,W,3)),'n':np.zeros((H,W,3)),'uv':np.zeros((H,W,2)),'id':np.full((H,W),-1)}

L=np.array([-.45,.78,-.43]);L/=np.linalg.norm(L);LCOL=np.array([1.0,.95,.86])*1.15
SKY=np.array([.50,.58,.72]);GROUND=np.array([.30,.28,.22])
def sh(n):return GROUND+(SKY-GROUND)*(n[...,1:2]*.5+.5)
def vn(x):return x/np.maximum(np.linalg.norm(x,axis=-1,keepdims=True),1e-9)

def shade_before(alb,n,v,rough,metal):
    """URP-ish PBR: Lambert + GGX + environment reflection (what a glTF material does)."""
    ndl=np.clip((n*L).sum(-1,keepdims=True),0,1);h=vn(L+v);ndh=np.clip((n*h).sum(-1,keepdims=True),0,1)
    ndv=np.clip((n*v).sum(-1,keepdims=True),1e-3,1);a=np.maximum(rough**2,.02)
    D=a**2/(np.pi*(ndh**2*(a**2-1)+1)**2);F0=.04*(1-metal)+alb*metal;F=F0+(1-F0)*(1-ndv)**5
    spec=D*F/(4*ndv*np.maximum(ndl,1e-3)+1e-4)*ndl*.5
    diff=alb*(1-metal)*(ndl*LCOL+sh(n))
    env=F*(1-rough)*SKY*1.4
    return diff+spec*LCOL+env

def shade_after(alb,n,v,p,ao=1.0):
    """Dravio stylized surface v12: soft ramp, warm violet shade floor 0.52, grain, no specular."""
    tint=np.array([.72,.70,.90]);tint=tint+( np.array([.80,.76,.96])-tint)*.45
    ndl=(n*L).sum(-1,keepdims=True);ramp=np.clip((ndl-(.05-.48))/(.96),0,1);ramp=ramp*ramp*(3-2*ramp)
    amb=np.maximum(sh(n),[.24,.26,.30])*ao
    lit=LCOL*(ramp*.68+np.clip((ndl+.35)/1.35,0,1)*.16)+amb*(tint+(1-tint)*ramp)
    lit=np.maximum(lit,.52*(tint+(1-tint)*ramp)*ao)
    g=grain(p,n);rim=(1-np.clip((n*v).sum(-1,keepdims=True),0,1))**3*.04
    return alb*g*lit+np.array([1,.92,.74])*(.35+.65*alb)*rim

def vnoise(q):
    i=np.floor(q);f=q-i;u=f*f*(3-2*f)
    def h(p):
        p=(p*np.array([123.34,456.21]))%1;d=(p*(p+45.32)).sum(-1,keepdims=True);p=p+d;return (p[...,0]*p[...,1])%1
    a=h(i);b=h(i+[1,0]);c=h(i+[0,1]);d=h(i+[1,1])
    return (a+(b-a)*u[...,0])+((c+(d-c)*u[...,0])-(a+(b-a)*u[...,0]))*u[...,1]
def grain(p,n):
    w=np.abs(n);w=w/np.maximum(w.sum(-1,keepdims=True),1e-3)
    A,B,C=p[...,[2,1]],p[...,[0,2]],p[...,[0,1]]
    co=vnoise(A*3.1)*w[...,0]+vnoise(B*3.1+7.7)*w[...,1]+vnoise(C*3.1+3.3)*w[...,2]
    fi=vnoise(A*9.7+1.9)*w[...,0]+vnoise(B*9.7+5.1)*w[...,1]+vnoise(C*9.7+8.4)*w[...,2]
    return (1+.065*((co*.65+fi*.35)*2-1))[...,None]

def grade(c,old):
    lum=lambda x:(x*[.2126,.7152,.0722]).sum(-1,keepdims=True)
    if old:c=c*2**.15;sat,con=1.14,1.10;sh_,hi=np.array([.94,.96,1.04]),np.array([1.03,1.01,.96])
    else:c=c*2**-.05;sat,con=1.04,1.10;sh_,hi=np.array([.95,.96,1.03]),np.array([1.03,1.01,.96])
    l=lum(c);ws=1-np.clip(l/.3,0,1);wh=np.clip((l-.55)/.45,0,1)
    c=c*(1+(sh_-1)*ws)*(1+(hi-1)*wh)
    c=.18*(c/.18)**con
    l=lum(c);c=l+(c-l)*sat
    c=c*(1+c/6.0)/(1+c)  # mild filmic shoulder (same for both)
    return lin2srgb(c)

def bloom(c,thr=1.08,k=.5):
    hi=np.maximum(c-thr,0);img=Image.fromarray((np.clip(hi/4,0,1)*255).astype(np.uint8))
    from PIL import ImageFilter
    b=np.asarray(img.filter(ImageFilter.GaussianBlur(14)),np.float32)/255*4
    return c+b*k

def cherry(old,W=760,H=760):
    P,N,UV,I,imgs=glb(ROOT+'/Assets/Dravio/Art/CherrySource/SM_Tree_CherryBlossom.glb')
    cam=Cam([.62,.50,1.05],[0,.50,0],34,W,H)
    zb,gb=gbuf(cam);raster(cam,P,N,UV,I,zb,gb,0)
    m=gb['id']>=0;n=vn(gb['n']);v=vn(cam.e-gb['p'])
    alb=srgb2lin(sample(imgs[0],gb['uv']));rm=sample(imgs[1],gb['uv'])
    bg=np.array([.62,.74,.86])*np.ones((H,W,3))
    col=shade_before(alb,n,v,rm[...,1:2],rm[...,2:3]) if old else shade_after(alb,n,v,gb['p']*6.0)
    out=np.where(m[...,None],col,bg)
    if old: out=bloom(out)
    else: out=bloom(out)
    return grade(out,old)

def pond(old,W=900,H=600):
    clump=obj(ROOT+'/Assets/Dravio/Art/TerrainBeautyPass/SM_Foliage_EdgeClump.obj')
    ctex=srgb2lin(np.asarray(Image.open(ROOT+'/Assets/Dravio/Art/TerrainBeautyPass/SM_Foliage_EdgeClump_BaseColor.jpg').convert('RGB'),np.float32)/255)
    cam=Cam([0,3.2,6.4],[0,-.2,0],42,W,H);zb,gb=gbuf(cam)
    # bowl bed (sand + stones), ground ring around
    R,Z=36,24;rs=np.linspace(0,1.6,R);an=np.linspace(0,2*np.pi,Z+1)
    rr,aa=np.meshgrid(rs,an,indexing='ij');ex,ez=3.0,2.0
    x=np.cos(aa)*rr*ex/1.0;z=np.sin(aa)*rr*ez/1.0;y=np.where(rr<1,-.9*(1-rr**2)-.04,-.04+0*(rr))
    P=np.stack([x,y,z],-1).reshape(-1,3);UVg=np.stack([x,z],-1).reshape(-1,2)
    Iq=[];idx=lambda i,j:i*(Z+1)+j
    for i in range(R-1):
        for j in range(Z):Iq+= [[idx(i,j),idx(i+1,j),idx(i+1,j+1)],[idx(i,j),idx(i+1,j+1),idx(i,j+1)]]
    Iq=np.array(Iq)
    Nn=np.zeros_like(P)
    for t in Iq:fn=np.cross(P[t[1]]-P[t[0]],P[t[2]]-P[t[0]]);Nn[t]+=fn
    Nn=vn(Nn);Nn*=np.sign(Nn[:,1:2]+1e-9)
    raster(cam,P,Nn,UVg,Iq,zb,gb,0)
    # rim objects
    ring=[(np.cos(a)*ex*1.02,np.sin(a)*ez*1.02) for a in np.linspace(0,2*np.pi,15)[:-1]]
    if old:
        # sphere primitives (Rim_N + PondPebble_N)
        th,ph=np.meshgrid(np.linspace(0,np.pi,14),np.linspace(0,2*np.pi,25),indexing='ij')
        sp=np.stack([np.sin(th)*np.cos(ph),np.cos(th),np.sin(th)*np.sin(ph)],-1).reshape(-1,3)
        Is=[];
        for i in range(13):
            for j in range(24):a=i*25+j;Is+=[[a,a+25,a+26],[a,a+26,a+1]]
        Is=np.array(Is)
        for k,(px,pz) in enumerate(ring):
            big=[1.45,.85,.62][k%3]*.42;s=np.array([big*1.1,big*.8,big*.95])
            raster(cam,sp*s+[px,.05,pz],sp,np.zeros((len(sp),2)),Is,zb,gb,1)
    else:
        P2,N2,U2,I2=clump
        for k,(px,pz) in enumerate(ring):
            if k%2:continue
            s=.95+.15*(k%3);c,sn=np.cos(k*2.4),np.sin(k*2.4)
            Rm=np.array([[c,0,sn],[0,1,0],[-sn,0,c]])
            raster(cam,(P2@Rm.T)*[s*1.2,s*.66,s*1.2]+[px*1.04,-.05,pz*1.04],N2@Rm.T,U2,I2,zb,gb,2)
    n=vn(gb['n']);v=vn(cam.e-gb['p']);p=gb['p']
    # bed albedo: sand with stone patches
    sand=np.array([.62,.52,.36]);stone=np.array([.40,.40,.37]);grass=np.array([.30,.48,.20])
    nz=vnoise(gb['uv']*2.2)[...,None];pat=np.clip((nz-.45)*4,0,1)
    rr2=np.sqrt((p[...,0]/ex)**2+(p[...,2]/ez)**2)[...,None]
    bedA=sand+(stone-sand)*pat;bedA=np.where(rr2>1.03,grass,bedA)
    stoneMat=np.array([.42,.52,.40])
    alb=np.where((gb['id']==1)[...,None],stoneMat,np.where((gb['id']==2)[...,None],sample(ctex,gb['uv']),bedA))
    if old:
        col=shade_before(alb,n,v,np.where((gb['id']==1)[...,None],.35,.8),0.0)
    else:
        # contact SSAO approximation at the rim
        ao=1-.30*np.exp(-((rr2-1.0)/.08)**2)
        col=shade_after(alb,n,v,p,ao)
    bg=np.array([.62,.74,.86])*np.ones((H,W,3));col=np.where((gb['id']>=0)[...,None],col,bg)
    # analytic water plane y=0 inside ellipse
    d=cam.ray();t=-cam.e[1]/d[...,1];hit=cam.e+d*t[...,None]
    inside=((hit[...,0]/ex)**2+(hit[...,2]/ez)**2<1)&(t>0)&(t<zb)
    depth=np.where(np.isfinite(zb),zb-t,5)  # view distance through water
    band=.5+.25*(np.sin(hit[...,0]*1.2+hit[...,2]*.64)+np.sin(hit[...,2]*1.5-hit[...,0]*.52))
    base=np.array([.18,.55,.58])*(.72+.41*band)[...,None]
    deep=np.array([.012,.14,.25])+(np.array([.035,.32,.38])-[.012,.14,.25])*band[...,None]
    wc=base+(deep-base)*(np.clip(depth/5,0,1)*.62)[...,None]
    wcol=wc*np.maximum(LCOL*.84+SKY*.6,[.52,.55,.58])
    sm=lambda e0,e1,x:np.clip((x-e0)/(e1-e0),0,1)**2*(3-2*np.clip((x-e0)/(e1-e0),0,1))
    shore=1-sm(.05,.42,depth);wcol=wcol+([.74,.92,.88]-wcol)*(shore*.22)[...,None]
    alpha=(.68+.32*np.clip(depth/2,0,1)) if old else (.55+.37*sm(0,1.6,depth))
    col=np.where(inside[...,None],col*(1-alpha[...,None])+wcol*alpha[...,None],col)
    return grade(bloom(col),old)

def label(a,text):
    from PIL import ImageDraw
    im=Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8));d=ImageDraw.Draw(im)
    d.rectangle([0,0,im.width,30],fill=(20,20,28));d.text((10,8),text,fill=(240,240,240));return im
def pair(a,b,name,ta,tb):
    A,B=label(a,ta),label(b,tb);im=Image.new('RGB',(A.width+B.width+8,A.height),(20,20,28));im.paste(A,(0,0));im.paste(B,(A.width+8,0));im.save(OUT+'/'+name)

pair(cherry(True),cherry(False),'cherry_before_after.png','TRUOC: glTF PBR (metal/rough tex), bloom, sat 14, exp +0.15','SAU v12: matte stylized, bong tim am >=0.52, grain 6.5%, sat 4, exp -0.05')
pair(pond(True),pond(False),'lotus_pond_before_after.png','TRUOC: da cau tron, nuoc alpha 0.68-1.0','SAU v12: SM_Foliage_EdgeClump, nuoc alpha 0.55 (bo) - 0.92 (sau), SSAO tiep xuc')
print('ok')
