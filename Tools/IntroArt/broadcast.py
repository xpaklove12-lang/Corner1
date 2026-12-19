"""TV 연설, 빈 방, 창을 두드리는 손, 밖에서 잠긴 문을 320x180 흑백 점 무늬 칸으로 그린다. 실행은 make.py로 한다."""
import camp as d
from camp import *
yy,xx=np.mgrid[0:H,0:W].astype(float)
def capd(x,y,a,b):
    pa=np.stack([x-a[0],y-a[1]]); ba=np.array([b[0]-a[0],b[1]-a[1]],float); h=np.clip((pa[0]*ba[0]+pa[1]*ba[1])/(ba@ba+1e-9),0,1)
    return np.hypot(pa[0]-ba[0]*h,pa[1]-ba[1]*h)
def rbox(x,y,cx,cy,hx,hy,r):
    qx=np.abs(x-cx)-hx+r; qy=np.abs(y-cy)-hy+r
    return np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-r
# ---- broadcast picture, u,v in 0..1 -> brightness
def speech(u,v,f,r):
    x=(u-.5)*200/1.4; y=v*150/1.4+19
    I=.07+.60*np.exp(-(x/50)**4-((y-62)/46)**4)          # a spotlight behind the speaker
    for k in range(4):                                   # four banners, one pattern each
        cx=(-61,-37,37,61)[k]; bx=x-cx-.9*np.sin(y*.05+f*.12+k); m=(np.abs(bx)<10)&(y<100-np.abs(bx)*.5); by=y-52
        pat=[(by>np.abs(bx)*1.5-9)&(by<9),(np.abs(by)<4)|(np.abs(by-13)<2),np.hypot(bx,by)<6.5,np.abs(by-3*np.sin(bx*.6))%12<4][k]
        I=np.where(m,np.where(pat,.62,.20),I); I=np.where((np.abs(np.abs(bx)-10)<.8)&(y<96),.02,I)
    nod=1.3*np.sin(f*.23)+.8*np.sin(f*.61); X=x-1.5*np.sin(f*.09)
    g=ss(0,6,f%66-26)*(1-ss(0,6,f%66-50))                # now and then a hand is raised
    body=np.minimum(rbox(X,y,0,110,33,40,20),np.minimum(capd(X,y,(-25,83),(-35,116))-7,capd(X,y,(25,83),(35,116))-7)); body=np.minimum(body,capd(X,y,(0,60),(0,80))-6)
    a=(27,85); b=(41,104-16*g); c=(40,118-58*g); arm=np.minimum(capd(X,y,a,b)-6.5,capd(X,y,b,c)-5.2)
    if g>.05: body=np.minimum(body,arm)
    I=np.where(body<0,.03,I); I=np.where((body<0)&(body>-1.1)&(y>74),.40,I)
    v_=(np.abs(X)<np.maximum(0,6.5-(y-70)*.34))&(y>67); I=np.where(v_,.95,I); I=np.where((np.abs(X)<1.1)&(y>72),np.where(v_,.03,I),I)
    if g>.3: I=np.where(np.hypot(X-c[0],(y-c[1]+4)*.8)<5,.85,I)
    hx,hy=X-.3*nod,y-48-nod; head=(hx/11.5)**2+(hy/15)**2<1; I=np.where((hx/13)**2+(hy/16.5)**2<1,.02,I); I=np.where(head,.86,I)
    I=np.where(head&(hy<-7.5-.03*hx**2+.12*hx),.02,I)
    # a band of static always runs across the face
    blk=r.random((150,60)); n=blk[np.clip((v*149).astype(int),0,149),np.clip((u*59+r.random()*3).astype(int),0,59)]
    band=(np.abs(hy-1)<8.5)&(np.abs(hx)<17+5*blk[np.clip((v*149).astype(int),0,149),0]); I=np.where(band,.12+.75*n,I)
    pod=(y>110)&(np.abs(x)<40); I=np.where(pod,.16,I); I=np.where(pod&(y<112.5),.9,I)
    for mx in (-15,15): I=np.where(capd(x,y,(mx,111),(mx*.62,99))<.6,.6,I); I=np.where(np.hypot(x-mx*.62,(y-97)*.7)<2.2,.8,I)
    return I
def crt(u,v,f,r,sig):
    """tube look: static, scan lines, rolling bar. sig 0 = only static"""
    v2=v+.006*np.sin(f*1.7)*(r.random()<.25); tear=np.where(np.abs(v-((f*.021)%1.25))<.025,.03,0)
    I=speech(u+tear+.004*(r.random(u.shape[0])[:,None]-.5),v2,f,r); n=r.random(u.shape)
    I=sig*(I+.10*(n-.5))+(1-sig)*n*.95
    bar=np.exp(-((v-((f*.013)%1.4-.2))/.09)**2); I=I*(1+.35*bar)
    return I*np.where((v*150).astype(int)%2==0,1.08,.72)
SX,SY,SHX,SHY=133,88,112,80
def tvframe(f,r):
    dd=rbox(xx,yy,SX,SY,SHX,SHY,26); u=(xx-(SX-SHX))/(2*SHX); v=(yy-(SY-SHY))/(2*SHY)
    cx,cy=u-.5,v-.5; bul=1+.10*(cx*cx+cy*cy); uu,vv=cx*bul+.5,cy*bul+.5
    sig=float(ss(26,38,f)); I=crt(uu,vv,f,r,sig); vig=1-.9*np.clip(np.hypot(cx,cy)*1.25,0,1)**4; I=I*vig
    on=1.
    if f<6: I=I*0; on=0
    elif f<12:                          # a line that opens into a picture
        h=[.006,.01,.03,.12,.4,.8][f-6]; I=np.where(np.abs(cy)<h,np.maximum(I,.9 if f<9 else .5),0); on=.5
    glow=on*(.16+.03*np.sin(f*1.9)+.03*r.random())
    cab=glow*np.exp(-np.maximum(dd,0)/16)*(.8+.5*fbm(xx*.02,yy*.5,3)); cab=np.where((dd>0)&(dd<5),cab*.25,cab)
    cab=np.where((dd>5)&(dd<6.4),glow*2.6,cab)
    px=286
    for ky in (46,88): q=np.hypot(xx-px,yy-ky); cab=np.where(q<15,glow*.55,cab); cab=np.where(np.abs(q-15)<.8,glow*2.6,cab); cab=np.where((capd(xx,yy,(px,ky),(px-8,ky-8 if ky<60 else ky+9))<1.5),glow*4,cab)
    cab=np.where((np.abs(xx-px)<17)&(yy>118)&(yy<158)&((yy.astype(int)%6)<2),glow*1.9,cab)
    cab=np.where((xx<6)|(xx>312)|(yy<3)|(yy>174),0,cab)
    return np.where(dd<0,I,cab)
def shotTV():
    r=np.random.default_rng(21); return [dither(np.clip(tvframe(f,r),0,1)*1.04-.03) for f in range(168)]
def shotRoom():
    d.RX,d.RY,d.RZ1=1.9,2.6,6.2; d.DOORS[:]=[3.1]; r=np.random.default_rng(5); I3=np.eye(3); sc=Scene(); out=[]
    T=V(.35,1.0,.5)
    sc.box(T,(.46,.31,.25),I3,61,.4); sc.box((.35,.655,.55),(.62,.025,.36),I3,62,.6)
    for x in (-.22,.92):
        for z in (.24,.86): sc.cap((x,0,z),(x,.64,z),.026,62,.5)
    sc.cap((.35,1.31,.45),(.02,1.78,.4),.009,63,.9); sc.cap((.35,1.31,.45),(.66,1.82,.4),.009,63,.9)
    sc.cap((.70,1.12,.75),(.70,1.12,.775),.035,64,.9); sc.cap((.70,.96,.75),(.70,.96,.775),.035,64,.9)
    # a chair knocked over, a bunk, scattered paper
    a=.6; M=np.array([[np.cos(a),0,np.sin(a)],[0,1,0],[-np.sin(a),0,np.cos(a)]]); c=V(-.25,0,2.35); P=lambda x,y,z:M.T@V(x,y,z)+c
    sc.box(P(0,.22,0),(.21,.20,.016),M,65,.75); sc.box(P(0,.22,-.46),(.21,.07,.012),M,65,.75)
    for x in (-.19,.19):
        for y in (.04,.40): sc.cap(P(x,y,0),P(x,y,.42),.016,65,.75)
        sc.cap(P(x,.04 if x<0 else .04,0),P(x,.04,-.46),.016,65,.75) if False else sc.cap(P(x,.22,0),P(x,.22,-.46),.016,65,.75)
    sc.box((-1.5,.42,1.5),(.36,.07,.95),I3,66,.8); sc.box((-1.5,1.35,1.5),(.36,.07,.95),I3,66,.8)
    for x in (-1.86,-1.14):
        for z in (.55,2.45): sc.cap((x,0,z),(x,1.75,z),.025,67,.5)
    for k in range(16):
        q=r.random()*3; R_=[[np.cos(q),0,np.sin(q)],[0,1,0],[-np.sin(q),0,np.cos(q)]]; sc.box((-.9+2.2*r.random(),.004,1.1+2.8*r.random()),(.075,.003,.105),R_,70+k,1.)
    L=V(.27,1.0,1.15); Dr=V(1.75,1.6,3.6); cache=None; sp=Sparks(8,31); x0,x1,y0,y1=.35-.40,.35+.24,.77,1.235
    for f in range(48):
        if f%2==0:
            k=float(ss(-6,32,f)); pos=V(.27,1.02,1.75)*(1-k)+V(-.35,1.45,5.5)*k; tgt=V(.27,1.0,.75)*(1-k)+V(.0,.86,.8)*k
            g=gbuf(sc,camera(pos,tgt,40)); s1=lit(sc,g,L,1.5,1.5); s2=lit(sc,g,Dr,.9,2.0); s1=s1+lit(sc,g,V(.35,2.1,1.2),.55,1.6); e=edges(g)
            X,Y,Z=g['x'].T; scr=(np.abs(Z-.75)<.004)&(X>x0)&(X<x1)&(Y>y0)&(Y<y1); u=((X-x0)/(x1-x0)).reshape(H,W); v=((y1-Y)/(y1-y0)).reshape(H,W); scr=scr.reshape(H,W)&(rbox(u,v,.5,.5,.5,.5,.14)<0)
            inscr=(Y>y0-.03)&(Y<y1+.03)&(X>x0-.03)&(X<x1+.03)&(np.abs(Z-.75)<.004); cache=(s1,s2,e,u,v,scr,inscr)
        s1,s2,e,u,v,scr,inscr=cache; fr=np.random.default_rng(900+f)
        I=s1*(.85+.25*fr.random())+s2*beam(np.array([0.]),2*np.pi*(f+14)/TURN,.7)[0]; I=np.where(inscr,.01,I); im=I.reshape(H,W); im=np.where(e,im*.12,im); im=tone(im)
        pic=crt(np.clip(u,0,1),np.clip(v,0,1),168+f,fr,1.); im=np.where(scr,np.clip(pic*1.1,0,1),im); o=dither(im-.012); sp.draw(o,f); out.append(o)
    return out
def shotWindow():
    r=np.random.default_rng(3); out=[]; cx,cy,hx,hy=160,78,74,58
    wall=.16+.22*fbm(xx*.035,yy*.035,5); wall=np.where((np.abs(yy-151)<1)|(np.abs(xx-40)<1)|(np.abs(xx-283)<1),.03,wall)
    for f in range(36):
        fl=flick(f,12); heat=fbm(xx*.022,yy*.030+f*.22,4); up=ss(150,10,yy); I=ss(.22,.80,heat+.35*(1-up))*(.75+.3*fl)+.22
        smoke=ss(.42,.75,fbm(xx*.016+f*.02,yy*.022+f*.07+7,4)); I=I*(1-.55*smoke)
        # the hand: three blows, then it slides down and stays
        t=[(0,1.),(4,0.),(6,0.),(9,1.),(12,0.),(14,0.),(17,.85),(20,0.),(36,0.)]; back=np.interp(f,*zip(*t)); sl=float(ss(22,33,f))
        hx0,hy0=172,76+26*sl; s=1.12-.2*back; rot=-.12-.25*sl; px=(xx-hx0)/s; py=(yy-hy0)/s; X=px*np.cos(rot)-py*np.sin(rot); Y=px*np.sin(rot)+py*np.cos(rot)
        dd=rbox(X,Y,0,6,10.5,11.5,7); curl=1-.25*sl
        for (a,b,w) in (((-8,-2),(-13,-24*curl),3.1),((-3,-4),(-4.5,-31*curl),3.3),((3,-4),(4,-30*curl),3.2),((8,-2),(12,-22*curl),2.8),((9,9),(21,-3),3.4)): dd=np.minimum(dd,capd(X,Y,a,b)-w)
        dd=np.minimum(dd,capd(X,Y,(0,14),(6,60))-7.5); soft=.8+9*back; hand=ss(soft,-soft*.3,dd); I=I*(1-hand*(1-.25*back))
        touch=(np.abs(dd-1.6)<.9)&(back<.1); I=np.where(touch,1,I)
        fr=rbox(xx,yy,cx,cy,hx,hy,1); bars=(np.abs(yy-cy)<2.2)|(np.abs(xx-cx+37)<2.2)|(np.abs(xx-cx-37)<2.2)|(np.abs(xx-cx)<2.2)
        W_=wall*(.35+.9*fl*np.exp(-np.maximum(fr,0)/26)); W_=np.where((fr>0)&(fr<5),.5*fl+.1,W_); W_=np.where((fr>5)&(fr<6.5),0,W_)
        sill=(yy>cy+hy+4)&(yy<cy+hy+11)&(np.abs(xx-cx)<hx+12); W_=np.where(sill,.75*fl,W_)
        im=np.where(fr>0,W_,np.where(bars,.0,I)); out.append(dither(np.clip(im*1.08-.04,0,1)-.012))
    return out
def shotDoor():
    sc=Scene(); L=(.1,2.6,8.7); fixtures(sc,L); rubble(sc,14,3,6,10); I3=np.eye(3); z=7.3
    sc.box((-1.275,1.12,z),(.028,.055,.66),I3,80,.85)
    for s in (-1,1): sc.box((-1.30,1.10,z+s*.55),(.05,.10,.035),I3,81,.45)
    sc.cap((-1.225,1.07,z-.045),(-1.225,1.0,z-.045),.011,82,.9); sc.cap((-1.225,1.07,z+.045),(-1.225,1.0,z+.045),.011,82,.9); sc.cap((-1.225,1.07,z-.045),(-1.225,1.07,z+.045),.011,82,.9)
    sc.box((-1.225,.93,z),(.025,.075,.075),I3,83,1.); sc.cap((-1.199,.935,z),(-1.197,.905,z),.011,84,.0)
    return lightshot(sc,camera((.75,1.38,8.35),(-1.35,1.08,7.22),44),L,24,np.pi*.33,width=.7,glow=(1.2,.8,5.2),seed=1,power=3.2,haze=.3)
