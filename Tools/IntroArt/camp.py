"""수용소 장면(불타는 건물, 복도, 의자에 앉은 사람)을 320x180 흑백 점 무늬 칸으로 그린다. 실행은 make.py로 한다."""
import numpy as np
W,H,FPS=320,180,12
B=np.array([[0]])
for _ in range(3): B=np.block([[4*B,4*B+2],[4*B+3,4*B+1]])
BAYER=np.tile((B+.5)/64,(H//8+1,W//8+1))[:H,:W]
def dither(v): return np.where(v>BAYER,255,0).astype(np.uint8)
rng=np.random.default_rng(7)
LAT=rng.random((64,64))
def tone(I): return np.clip((1-np.exp(-1.9*np.maximum(I,0)))*1.16-.10,0,1)
def noise(x,y):
    xi=np.floor(x).astype(int); yi=np.floor(y).astype(int)
    fx=x-xi; fy=y-yi; fx=fx*fx*(3-2*fx); fy=fy*fy*(3-2*fy)
    a=LAT[yi%64,xi%64];b=LAT[yi%64,(xi+1)%64];c=LAT[(yi+1)%64,xi%64];d=LAT[(yi+1)%64,(xi+1)%64]
    return (a*(1-fx)+b*fx)*(1-fy)+(c*(1-fx)+d*fx)*fy
def fbm(x,y,o=4):
    s=0;a=.5
    for i in range(o): s=s+a*noise(x*2**i+i*17.3,y*2**i+i*9.1); a/=2
    return s/(1-.5**o)
def ss(a,b,x):
    t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
V=lambda *a:np.array(a,float)
def nrm(v): return v/np.linalg.norm(v)

# ---------- 3D primitives ----------
class Scene:
    def __init__(s): s.p=[]
    def cap(s,a,b,r,i,al): s.p.append(('c',V(*a),V(*b),r,i,al))
    def ell(s,c,r,i,al): s.p.append(('e',V(*c),V(*r),0,i,al))
    def box(s,c,h,ax,i,al): s.p.append(('b',V(*c),V(*h),np.array(ax,float),i,al))
def isect(p,ro,rd):
    """ro,rd: (N,3). returns t (inf on miss)"""
    INF=np.inf
    if p[0]=='e':
        c,r=p[1],p[2]; o=(ro-c)/r; d=rd/r
        a=(d*d).sum(1); b=(o*d).sum(1); cc=(o*o).sum(1)-1
        h=b*b-a*cc; t=np.full(len(rd),INF); m=h>0
        t[m]=(-b[m]-np.sqrt(h[m]))/a[m]; t[t<1e-4]=INF; return t
    if p[0]=='c':
        pa,pb,r=p[1],p[2],p[3]; ba=pb-pa; oa=ro-pa
        baba=ba@ba; bard=rd@ba; baoa=oa@ba; rdoa=(rd*oa).sum(1); oaoa=(oa*oa).sum(1)
        a=baba-bard**2; b=baba*rdoa-baoa*bard; c=baba*oaoa-baoa**2-r*r*baba
        h=b*b-a*c; t=np.full(len(rd),INF)
        hh=np.sqrt(np.maximum(h,0)); t0=(-b-hh)/np.where(np.abs(a)<1e-9,1e-9,a); y=baoa+t0*bard
        m=(h>=0)&(y>0)&(y<baba); t[m]=t0[m]
        for q in (pa,pb):
            o=ro-q; b2=(rd*o).sum(1); c2=(o*o).sum(1)-r*r; h2=b2*b2-c2
            t2=np.where(h2>0,-b2-np.sqrt(np.maximum(h2,0)),INF)
            m2=(h>=0)&~m&(h2>0); t[m2]=np.minimum(t[m2],t2[m2])
        t[t<1e-4]=INF; return t
    c,hf,ax=p[1],p[2],p[3]; o=(ro-c)@ax.T; d=rd@ax.T; d=np.where(np.abs(d)<1e-9,1e-9,d)
    n=o/d; k=hf/np.abs(d); tn=(-n-k).max(1); tf=(-n+k).min(1)
    return np.where((tn<tf)&(tn>1e-4),tn,INF)
def normal(p,x):
    if p[0]=='e': n=(x-p[1])/p[2]**2
    elif p[0]=='c':
        ba=p[2]-p[1]; h=np.clip(((x-p[1])@ba)/(ba@ba),0,1); n=x-p[1]-h[:,None]*ba
    else:
        q=((x-p[1])@p[3].T)/p[2]; k=np.abs(q).argmax(1); n=np.zeros_like(q)
        n[np.arange(len(q)),k]=np.sign(q[np.arange(len(q)),k]); n=n@p[3]
    return n/np.linalg.norm(n,axis=1,keepdims=True)

RX,RY,RZ0,RZ1=1.35,2.7,0.0,16.0
DOORS=[1.9,4.6,7.3,10.0,12.7]
def room(ro,rd):
    """inside of the corridor box -> t,pos,normal,albedo,id"""
    d=np.where(np.abs(rd)<1e-9,1e-9,rd)
    lo=V(-RX,0,RZ0); hi=V(RX,RY,RZ1)
    t3=np.where(d>0,(hi-ro)/d,(lo-ro)/d); k=t3.argmin(1); t=t3.min(1)
    x=ro+rd*t[:,None]; n=np.zeros_like(x); r=np.arange(len(x)); n[r,k]=-np.sign(d[r,k])
    al=np.full(len(x),.78); X,Y,Z=x.T
    side=k==0; floor=(k==1)&(d[:,1]<0); ceil=(k==1)&(d[:,1]>0); end=k==2
    u=np.where(side,Z,X); v=np.where(side|end,Y,Z)
    al*=.62+.5*fbm(u*2.1+np.where(side,40*np.sign(X),0),v*2.1)
    # concrete panel seams, stain under the ceiling, dark skirting
    wall=side|end
    seam=wall&((np.abs((u+50)%1.35-.02)<.014)|(np.abs(Y-1.75)<.012))
    al[seam]*=.25
    al[wall]*=(1-.75*ss(1.7,2.7,Y+ .5*(fbm(u*1.6,Y*.8)-.5)))[wall]
    al[wall&(Y<.13)]*=.35
    crack=wall&(np.abs(fbm(u*1.3+9,Y*1.3+4,3)-.5)<.006)&(fbm(u*.9+3,Y*.9+20,2)>.6); al[crack]*=.3
    ident=np.zeros(len(x),int)+np.where(side,np.where(X>0,1,2),np.where(end,3,np.where(floor,4,5)))
    for zc in DOORS:
        for sgn in (1,-1):
            z0=zc+(0 if sgn<0 else .9)
            w=side&(np.sign(X)==sgn)
            dz=np.abs(Z-z0)
            fr=w&(dz<.52)&(Y<2.12); dr=w&(dz<.45)&(Y<2.05)
            al[fr]=.12; al[dr]=.42+.12*fbm(Z[dr]*4,Y[dr]*4)
            al[w&(dz<.17)&(np.abs(Y-1.55)<.07)]=.03
            al[w&(np.abs(Z-z0-.36)<.03)&(np.abs(Y-1.02)<.09)]=1
            al[w&(dz<.33)&(np.abs(Y-.42)<.16)&~((dz<.30)&(np.abs(Y-.42)<.13))]=.1
    al[floor]=(.62*(.55+.8*fbm(X*3,Z*3)))[floor]
    al[floor&((np.abs((Z+.5)%1.2)<.02)|(np.abs((X+5)%.9-.04)<.012))]*=.3
    al[ceil]=.13
    return t,x,n,al,ident
def camera(pos,tgt,vfov):
    f=nrm(V(*tgt)-V(*pos)); r=nrm(np.cross(f,V(0,1,0))); u=np.cross(r,f); s=np.tan(np.radians(vfov)/2)
    py,px=np.mgrid[0:H,0:W]; a=((px+.5)/W*2-1)*s*W/H; b=(1-(py+.5)/H*2)*s
    rd=f+a.ravel()[:,None]*r+b.ravel()[:,None]*u; rd/=np.linalg.norm(rd,axis=1,keepdims=True)
    return np.tile(V(*pos),(W*H,1)),rd
def gbuf(sc,cam):
    ro,rd=cam; t,x,n,al,ident=room(ro,rd)
    for p in sc.p:
        tt=isect(p,ro,rd); m=tt<t
        if m.any():
            t[m]=tt[m]; x[m]=ro[m]+rd[m]*tt[m,None]; n[m]=normal(p,x[m]); al[m]=p[5]; ident[m]=p[4]
    return dict(t=t,x=x,n=n,al=al,id=ident,ro=ro,rd=rd)
def lit(sc,g,L,power,reach,wrap=.15):
    """static part of a point light: lambert * falloff * shadow"""
    d=L-g['x']; r=np.linalg.norm(d,axis=1); l=d/r[:,None]
    lam=np.clip(((g['n']*l).sum(1)+wrap)/(1+wrap),0,1)
    o=g['x']+g['n']*.006; sh=np.ones(len(r)); idx=np.where(lam>0)[0]
    blocked=np.zeros(len(idx),bool)
    for p in sc.p:
        if p[4]==90: continue
        blocked|=isect(p,o[idx],l[idx])<r[idx]
    sh[idx[blocked]]=0
    return power*lam*sh/(1+(r/reach)**2)*g['al']*(.45+.55*ss(.8,2.2,r))
def edges(g):
    i=g['id'].reshape(H,W); t=g['t'].reshape(H,W); e=np.zeros((H,W),bool)
    for ax in (0,1):
        a=np.roll(i,1,ax)!=i; obj=(i>=10)|(np.roll(i,1,ax)>=10); e|=a&obj&(t>np.roll(t,1,ax))
    e[0]=0;e[:,0]=0
    return e
def beamprep(g,L,n=28):
    """air samples so the beam is visible in the smoke"""
    far=np.minimum(g['t'],14); s=(np.arange(n)+.5)/n
    P=g['ro'][:,None]+g['rd'][:,None]*(far[:,None]*s)[...,None]
    d=P-L; az=np.arctan2(d[...,0],d[...,2]); r=np.linalg.norm(d,axis=2)
    dens=ss(.3,2.5,P[...,1])*.8+.2
    return az,dens*(far/n)[:,None]/(1+(r/1.1)**2)
def adiff(a,b): return np.abs((a-b+np.pi)%(2*np.pi)-np.pi)
def beam(az,ang,w): return np.exp(-(adiff(az,ang)/w)**2)
class Sparks:
    def __init__(s,n,seed):
        r=np.random.default_rng(seed); s.x=r.random(n)*W; s.y=r.random(n)*H; s.v=.6+r.random(n)*1.6; s.p=r.random(n)*9
    def draw(s,im,f):
        y=(s.y-s.v*f)%H; x=(s.x+6*np.sin(f*.09+s.p)+f*.3)%W; on=np.sin(f*.7+s.p*5)>-.1
        im[y[on].astype(int),x[on].astype(int)]=255
def flick(f,seed=0): return .55+.75*float(fbm(np.array([f*.31+seed]),np.array([seed+.5]),3)[0])

# ---------- people ----------
def limb(sc,a,b,c,r1,r2,i,al): sc.cap(a,b,r1,i,al); sc.cap(b,c,r2,i,al)
def lying(sc,x,z,head,i,al,arms,legs,s=1,mir=1):
    c,sn=np.cos(head),np.sin(head)
    def P(u,v,h): v=v*mir; return (x+s*(u*sn+v*c),h*s,z+s*(u*c-v*sn))
    sc.cap(P(0,-.05,.11),P(.42,-.07,.12),.105,i,al); sc.cap(P(0,.05,.11),P(.42,.07,.12),.105,i,al)
    sc.cap(P(.46,-.15,.11),P(.46,.15,.11),.075,i,al)
    sc.cap(P(.5,0,.1),P(.64,.02,.1),.05,i,.7); sc.ell(P(.76,.03,.105),(.1*s,.1*s,.1*s),i,.75); sc.ell(P(.80,.035,.125),(.1*s,.095*s,.1*s),i,.1)
    for sg,(e,h) in zip((-1,1),arms):
        sc.cap(P(.46,.17*sg,.1),P(*e),.05,i,al); sc.cap(P(*e),P(*h),.038,i,al); sc.ell(P(*h),(.05*s,.035*s,.05*s),i,.85)
    for sg,(k,ft) in zip((-1,1),legs):
        sc.cap(P(-.02,.09*sg,.1),P(*k),.075,i,al); sc.cap(P(*k),P(*ft),.052,i,al)
        sc.cap(P(*ft),P(ft[0]-.1,ft[1]+.05*sg,.05),.045,i,.12)
REACH=[((.72,-.33,.06),(.98,-.28,.05)),((.2,.38,.06),(-.05,.30,.05))]
OPEN_=[((.42,-.46,.05),(.60,-.68,.05)),((.60,.42,.05),(.86,.50,.05))]
CURL=[((.28,-.28,.08),(.50,-.40,.06)),((.25,.12,.24),(.48,-.22,.10))]
L1=[((-.44,-.13,.08),(-.86,-.12,.06)),((-.36,.28,.10),(-.74,.20,.06))]
L2=[((-.30,-.32,.12),(-.62,-.10,.06)),((-.45,.12,.08),(-.88,.18,.06))]
L3=[((-.12,-.45,.10),(-.48,-.50,.06)),((-.10,-.40,.22),(-.45,-.36,.16))]
def slump(sc,z,sgn,i,al,lean=.0,s=1):
    X=lambda d:sgn*(RX-d)
    sc.cap((X(.22),.12,z),(X(.16),.52,z+lean*.6),.125,i,al); sc.cap((X(.2),.56,z-.15+lean*.7),(X(.2),.56,z+.15+lean*.7),.075,i,al)
    sc.ell((X(.32),.71,z+lean*1.1),(.1,.11,.1),i,.75); sc.ell((X(.29),.76,z+lean*1.1),(.105,.1,.105),i,.1)
    limb(sc,(X(.22),.14,z-.09),(X(.62),.2,z-.16),(X(.98),.06,z-.12),.075,.052,i,al)
    limb(sc,(X(.22),.14,z+.09),(X(.56),.42,z+.14),(X(.72),.06,z+.16),.075,.052,i,al)
    sc.cap((X(.98),.06,z-.12),(X(1.03),.15,z-.13),.045,i,.12); sc.cap((X(.72),.05,z+.16),(X(.84),.05,z+.17),.045,i,.12)
    limb(sc,(X(.2),.55,z-.18+lean*.7),(X(.24),.3,z-.3),(X(.42),.06,z-.34),.05,.038,i,al)
    limb(sc,(X(.2),.55,z+.18+lean*.7),(X(.28),.3,z+.3),(X(.44),.1,z+.25),.05,.038,i,al)
def rubble(sc,n,seed,z0,z1):
    r=np.random.default_rng(seed)
    for k in range(n):
        a=r.random()*3; s=.02+.05*r.random(); R=[[np.cos(a),0,np.sin(a)],[0,1,0],[-np.sin(a),0,np.cos(a)]]
        x=(r.random()*2-1)*RX*.97; x=np.sign(x)*RX*abs(x/RX)**.5
        sc.box((x,s*.5,z0+(z1-z0)*r.random()),(s,s*.6,s*.8),R,10,.5)
def fixtures(sc,L):
    I=np.eye(3)
    sc.cap((-1.1,2.5,0),(-1.1,2.5,16),.05,11,.35); sc.cap((-.93,2.56,0),(-.93,2.56,16),.03,11,.3)
    sc.cap((L[0],2.7,L[2]),(L[0],L[1]+.02,L[2]),.085,90,.2)
def crowd(sc):
    lying(sc,.55,11.5,1.2,33,.78,CURL,L1,mir=-1); lying(sc,-.75,11.7,-.35,34,.85,OPEN_,L3); lying(sc,-.2,12.5,1.75,35,.7,REACH,L2)
    slump(sc,10.6,1,36,.72,.12); lying(sc,.1,9.3,-1.0,37,.8,REACH,L3)
    lying(sc,-.35,10.4,2.6,20,.80,REACH,L1); lying(sc,.62,9.5,.5,21,.62,OPEN_,L2); slump(sc,8.6,-1,22,.75,.12)
    lying(sc,.15,8.0,1.9,23,.85,CURL,L3,mir=-1); slump(sc,7.3,1,24,.8,-.15); lying(sc,-.55,6.9,-.4,25,.6,REACH,L2,mir=-1)
    lying(sc,.45,6.1,2.9,26,.8,OPEN_,L1); slump(sc,5.5,-1,27,.65,-.1); lying(sc,-.1,5.1,1.3,28,.82,CURL,L2)
    lying(sc,.75,4.2,.1,29,.7,REACH,L3); lying(sc,-.75,3.9,3.3,30,.85,OPEN_,L1,mir=-1); slump(sc,3.1,1,31,.78,.1)
    lying(sc,-.62,2.55,-1.25,32,.7,CURL,L1)
def ik(a,b,l1,l2,pole):
    d=b-a; D=min(np.linalg.norm(d),l1+l2-1e-3); u=nrm(d); x=(l1*l1-l2*l2+D*D)/(2*D); h=np.sqrt(max(l1*l1-x*x,0))
    q=nrm(pole-(pole@u)*u); return a+u*x+q*h
def bez(P,t):
    P=[V(*p) for p in P]
    while len(P)>1: P=[a*(1-t)+b*t for a,b in zip(P,P[1:])]
    return P[0]
def seated(sc,k,tremble=0.):
    n=len(sc.p); seated0(sc,k,tremble); a=YAW; M=np.array([[np.cos(a),0,np.sin(a)],[0,1,0],[-np.sin(a),0,np.cos(a)]]); c=V(0,0,1.25)
    for j in range(n,len(sc.p)):
        q=list(sc.p[j]); q[1]=M@(q[1]-c)+c
        if q[0]=='c': q[2]=M@(q[2]-c)+c
        if q[0]=='b': q[3]=q[3]@M.T
        sc.p[j]=tuple(q)
YAW=np.radians(36)
def seated0(sc,k,tremble=0.):
    """k 0: gun hangs by the chair, 1: gun at the temple"""
    i,al=50,.16; I=np.eye(3); ch=51
    for x in (-.21,.21):
        sc.cap((x,0,1.02),(x,.98 if 1 else 0,.95),.017,ch,.07); sc.cap((x,0,1.45),(x,.46,1.45),.017,ch,.07)
    sc.box((0,.46,1.23),(.23,.018,.23),I,ch,.07); sc.box((0,.86,.96),(.21,.075,.014),I,ch,.07)
    for x in (-.06,.06): sc.cap((x,.60,1.2),(x*1.25,1.0,1.36),.125,i,al)
    sc.cap((-.1,.56,1.2),(.1,.56,1.2),.11,i,al); sc.cap((-.16,1.07,1.38),(.16,1.07,1.38),.08,i,al)
    hd=V(0,1.19,1.60); sc.cap((0,1.09,1.4),hd,.056,i,al); sc.ell(hd,(.092,.112,.118),i,al); sc.ell(hd+V(0,.04,-.01),(.104,.1,.115),i,al)
    for s in (-1,1):
        limb(sc,(s*.1,.55,1.22),(s*.19,.53,1.66),(s*.2,.08,1.6),.085,.06,i,al); sc.cap((s*.2,.045,1.58),(s*.23,.045,1.78),.045,i,al)
    sh=V(.2,1.06,1.4); hn=V(.17,.64,1.66); el=ik(sh,hn,.29,.27,V(1,-.2,-.3)); limb(sc,sh,el,hn,.056,.044,i,al); sc.ell(hn,(.05,.04,.06),i,al)
    sh=V(-.2,1.06,1.4); hn=bez([(-.37,.53,1.46),(-.52,.66,1.74),(-.52,1.08,1.70),(-.385,1.2,1.60)],k)+V(0,tremble,0)
    el=ik(sh,hn,.29,.27,V(-1,-1.5,-.1)); sc.cap(sh,el,.056,i,al); sc.cap(el,hn,.044,53,al); sc.ell(hn,(.047,.05,.05),53,al)
    a=np.radians(-90+90*ss(.35,1,k)); d=V(np.cos(a),np.sin(a),0); dn=V(d[1],-d[0],0); f=V(0,0,1); ax=[d,dn,f]
    g=hn-dn*.045
    sc.box(g+d*.085,(.135,.029,.02),ax,52,.05); sc.box(g+dn*.06-d*.005,(.026,.066,.017),ax,52,.05)
    sc.cap(g+d*.035+dn*.045,g+d*.075+dn*.03,.006,52,.05)

# ---------- shots ----------
TURN=24
def lightshot(sc,cam,L,nframes,start,width=.5,power=2.6,reach=2.6,glow=None,gp=.35,haze=.55,seed=1,spark=14,gains=None,silhouette=False):
    L=V(*L); g=gbuf(sc,cam); s0=lit(sc,g,L,power,reach); az=np.arctan2(*(g['x']-L)[:,[0,2]].T); bz,bd=beamprep(g,L)
    gl=lit(sc,g,V(*glow),gp,1.8) if glow else np.zeros(W*H)
    e=edges(g); fog=np.exp(-g['t']*.035); sp=Sparks(spark,seed); out=[]
    for f in range(nframes):
        a=start+2*np.pi*f/TURN
        I=(s0*(beam(az,a,width)+.015))*fog+gl*flick(f,seed)
        I=I+haze*(bd*beam(bz,a,width*.55)).sum(1)*.55
        im=I.reshape(H,W)
        im=np.where(e,im*(.15 if not silhouette else 1),im)
        o=dither(tone(im)-.012); sp.draw(o,f); out.append(o)
    return out
def shotB1():
    sc=Scene(); L=(0,2.6,8.2); fixtures(sc,L); rubble(sc,16,3,6,11)
    return lightshot(sc,camera((1.0,1.4,11.3),(-1.2,1.0,8.1),56),L,24,np.pi*.95,width=.7,glow=(1.2,.8,5.2),seed=1)
def shotB2():
    sc=Scene(); L=(.45,2.6,10.3); fixtures(sc,L); rubble(sc,18,4,6,10.6)
    lying(sc,-.45,8.75,.95,20,.95,REACH,L1)
    return lightshot(sc,camera((.55,.95,11.1),(-.12,.16,9.0),38),L,24,np.pi*.1,width=.7,glow=(-1.2,.8,6.2),seed=2,power=3.2)
def shotB3():
    sc=Scene(); L=(0,2.62,9.6); fixtures(sc,L); rubble(sc,50,5,2,12); crowd(sc)
    return lightshot(sc,camera((.1,2.3,14.2),(-.02,.2,8.1),40),L,60,np.pi*.1,width=.8,glow=(1.2,.9,4.6),gp=.5,seed=3,power=4.2,reach=4.2,haze=.4)
def shotC():
    sc=Scene(); L=(.0,2.6,.75); fixtures(sc,L); rubble(sc,40,6,.3,6)
    lying(sc,-.62,3.3,2.2,30,.8,OPEN_,L1); lying(sc,.72,3.9,-.5,29,.75,REACH,L2); slump(sc,2.5,1,31,.8,.1); slump(sc,4.4,-1,27,.75,-.1); lying(sc,.05,5.1,1.45,28,.8,CURL,L3)
    seated(sc,0)
    return lightshot(sc,camera((.1,1.5,7.2),(0,.86,1.2),24),L,72,np.pi*.55,width=.9,glow=(-.25,1.5,.4),gp=.42,seed=4,power=3.4,reach=3.2,haze=.22)
def shotD():
    L=V(.0,2.6,.6); cam=camera((.1,1.12,4.4),(0.02,.93,1.3),26); out=[]; cache={}; sp=Sparks(10,9)
    for f in range(84):
        k=float(ss(16,56,f)); q=round(k*26)/26; tr=0 if f<60 else [0,.004][(f//3)%2]; key=(q,tr)
        if key not in cache:
            sc=Scene(); fixtures(sc,L); seated(sc,q,tr); g=gbuf(sc,cam)
            cache={key:(g,lit(sc,g,L,3.2,2.8),lit(sc,g,V(-.55,1.3,.75),1.15,2.2),np.arctan2(*(g['x']-L)[:,[0,2]].T),beamprep(g,L))}
        g,s0,gl,az,(bz,bd)=cache[key]
        a=np.pi*1.55+2*np.pi*(f+60)/TURN
        dim=1-ss(72,82,f)
        I=s0*(beam(az,a,.8)+.02)+gl*flick(f+60,4)*dim+.14*(bd*beam(bz,a,.45)).sum(1)
        o=dither(tone(I.reshape(H,W))-.012)
        ids=g['id'].reshape(H,W); gun=np.zeros((H,W),bool); arm=gun.copy()
        for ax in (0,1):
            for d in (1,-1):
                q=np.roll(ids,d,ax); gun|=(ids!=52)&(q==52)
        yy,xx=np.mgrid[0:H,0:W]; on=f<80
        o[gun&on]=255
        sp.draw(o,f+60)
        out.append(o)
    return out

# ---------- outside ----------
def shotA():
    n=84; yy,xx=np.mgrid[0:H,0:W].astype(float); GY=146
    r=np.random.default_rng(11); bx0,bx1,by0=78,252,66; sx=282
    face=(xx>=bx0)&(xx<bx1)&(yy>=by0)&(yy<GY)
    side=(xx>=bx1)&(xx<sx)&(yy>=by0+(xx-bx1)*.28)&(yy<GY-(xx-bx1)*.10)
    stair=(xx>=112)&(xx<134)&(yy>=50)&(yy<by0); bld=face|side|stair
    conc=.5+.6*fbm(xx*.07,yy*.07); conc*=np.where(((yy-by0)%20<1)|((xx-bx0)%19<1),.35,1)
    wins=[]
    for row in range(4):
        for col in range(9):
            x=bx0+5+col*19; y=by0+6+row*20
            wins.append((x,y,11,9,r.random()*9, r.random()<(.62,.5,.36,.2)[row]))
    wm=np.zeros((H,W),bool); src=np.zeros((H,W)); gl=np.zeros((H,W))
    for x,y,w,h,p,on in wins:
        wm[y:y+h,x:x+w]=True
        if on:
            src[y+2:y+h,x:x+w]=1; gl+=np.exp(-(((xx-x-4)/11)**2+((yy-y+3)/13)**2))*.4
    heat=np.zeros((H,W)); roof=(yy>=by0-1)&(yy<by0+1)&(((xx>158)&(xx<200))|((xx>228)&(xx<244)))
    def step(f):
        nonlocal heat
        c=np.zeros((H,W)); sh=r.integers(-1,2,(H,W)); col=np.clip(xx.astype(int)+sh,0,W-1)
        up=np.roll(heat,-1,0); up[-1]=0; c=up[yy.astype(int),col]*.6+up*.4-r.random((H,W))*.13
        s=fbm(xx*.16,yy*.12+f*.35,3); c=np.maximum(c,np.where(src>0,ss(.30,.66,s)*1.0,0)); c=np.maximum(c,np.where(roof,ss(.3,.6,fbm(xx*.17,yy*0+f*.3,3))*1.5,0))
        heat=np.clip(c,0,1.4)
    for f in range(60):
        step(f*.4)
    sparks=[(r.random()*170+80,r.random()*120+10,r.random()*1.5+.8,r.random()*9) for _ in range(46)]
    out=[]
    for f in range(n):
        for s in range(2): step(24+f+.5*s)
        fl=flick(f,8)
        # smoke plume leaning right, lit from below
        lean=xx-(by0-yy)*.45-170; h=np.clip((by0+6-yy)/100,0,1.4); wdt=62+h*70
        tx=(xx-(by0-yy)*.45)*.028; ty=yy*.036+f*.075; sm=fbm(tx+1.2*fbm(tx*1.3,ty*1.1+3,3),ty,5)
        pl=np.exp(-(lean/wdt)**4)*(yy<by0+4); 
        I=pl*(ss(.40,.72,sm)*ss(-3,16,by0-yy)*(.7*np.exp(-h*1.9)*(.6+.5*fl)+.15))
        stars=0
        I=np.where(yy>GY,0,I)
        B_=conc*(.16+gl*(.3+.45*fl))*np.where(side,.45,1)*np.where(stair,.9,1); I=np.where(bld,B_,I)
        I=np.where(side&(np.abs((yy-by0-(xx-bx1)*.2)%20-10)<4)&((xx-bx1)%10>4),.0,I)
        I=np.where(wm,.02,I)
        hh=np.where(heat>.14,ss(.1,.95,heat),0); I=np.where(hh>0,np.maximum(I*(1-hh),hh),I)
        gd=np.exp(-((yy-GY)/15)**2)*np.exp(-((xx-170)/110)**2)*(.35+.45*fl)*(.3+1.1*fbm(xx*.05,yy*.4,3)); I=np.where(yy>=GY,gd,I)
        o=dither(np.clip(I,0,1)-.012)
        for x,y,v,p in sparks:
            X=int((x+(f*v*.55)+5*np.sin(f*.12+p))%W); Y=int((y-f*v)%140)
            if Y<by0+25 and np.sin(f*.6+p*4)>-.2: o[Y,X]=255
        # foreground: fence and watchtower as black shapes
        blk=np.zeros((H,W),bool)
        for x in range(6,W,38): blk[132:168,x:x+2]=True; blk[128:132,x-2:x]=True
        for y in (134,141,149): blk[y,:]=True
        blk[((xx+yy)%9==0)&(yy>134)&(yy<150)&((xx-yy)%3==0)]=True
        blk[162:,:]=True; blk|=(yy>158+3*fbm(xx*.08,yy*0,3))
        xx=xx-46; tw=(xx>=26)&(xx<54)&(yy>=72)&(yy<88); blk|=tw; blk|=(yy>=62)&(yy<66)&(xx>=22)&(xx<58); blk|=(yy>=66)&(yy<72)&(((xx>=27)&(xx<29))|((xx>=51)&(xx<53))|((xx>=39)&(xx<41)))
        for a,b in ((28,24),(51,55)): blk|=(yy>=88)&(yy<162)&(np.abs(xx-(a+(b-a)*(yy-88)/74))<1.2)
        blk|=(yy>=88)&(yy<160)&((np.abs((xx-26)-((yy-88)%26)*1.05)<.7)|(np.abs((54-xx)-((yy-88)%26)*1.05)<.7))&(xx>=26)&(xx<54)
        o[blk]=0; xx=xx+46
        out.append(o)
    return out
