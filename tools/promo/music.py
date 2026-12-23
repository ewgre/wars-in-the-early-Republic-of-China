import numpy as np, sys
from scipy.signal import butter, sosfilt, fftconvolve
from scipy.io import wavfile
SR=48000; B=.6; BAR=2.4; BARS=18; N=int((BARS*BAR+1.2)*SR); rng=np.random.default_rng(11)
def flt(x,f,t='low',o=2): return sosfilt(butter(o,np.array(f)/(SR/2),t,output='sos'),x)
def tt(d): return np.arange(int(d*SR))/SR
def hz(m): return 440*2**((m-69)/12)
dry=np.zeros((2,N)); wet=np.zeros((2,N))
def put(x,t,g=1,pan=0,rv=.25):
    i=int(t*SR)
    if i<0 or i>=N: return
    x=x[:N-i]; L=np.cos((pan+1)*np.pi/4)*1.2; R=np.sin((pan+1)*np.pi/4)*1.2
    for c,k in((0,L),(1,R)): dry[c,i:i+len(x)]+=x*g*k; wet[c,i:i+len(x)]+=x*g*k*rv
# ---- 樂器
def drum(f=52,d=1.3,click=.5):
    t=tt(d); ph=2*np.pi*np.cumsum(f*(1+1.7*np.exp(-t*34)))/SR; x=np.sin(ph)*np.exp(-t*4.6)+.45*np.sin(ph*1.59)*np.exp(-t*9)
    return np.tanh(1.7*(x+click*flt(rng.standard_normal(len(t)),[180,2600],'band')*np.exp(-t*55)*2.2))*.8
def stick():
    t=tt(.12); return flt(rng.standard_normal(len(t)),[1400,5200],'band')*np.exp(-t*70)*1.6
def gong(d=6):
    t=tt(d); x=0
    for k,(r,a) in enumerate([(1,1),(1.47,.7),(2.09,.6),(2.56,.5),(3.21,.42),(3.93,.3),(4.77,.25),(6.1,.18)]): x=x+a*np.sin(2*np.pi*88*r*t*(1-.004*np.exp(-t*3))+k)*np.exp(-t*(.55+.22*k))*(1-np.exp(-t*(60/(1+k*1.4))))
    return x*.32
def pluck(m,d=1.8,bend=0):
    f=hz(m); n=int(d*SR); p=SR/f; L=int(p); buf=flt(rng.uniform(-1,1,L+400),min(7500,f*11))[-L:]; buf-=np.convolve(np.r_[buf,buf],np.ones(5)/5,'same')[:L]*.35; out=np.empty(n); fr=p-L; b=buf.copy(); i=0; dec=.9965 if f<400 else .994
    while i<n:
        k=min(L,n-i); out[i:i+k]=b[:k]; b=dec*(.5*b+.5*np.r_[b[-1],b[:-1]])*1.0; i+=L
    if 1:
        t=np.arange(n)/SR; w=np.cumsum((L+.5)/p*2**(bend*np.clip((t-.09)/.12,0,1)/12)); w=np.clip(w,0,n-2); out=np.interp(w,np.arange(n),out)
    t=np.arange(n)/SR; return out/np.max(abs(out))*np.minimum(1,(d-t)/.08)
def saw(f,t): 
    ph=np.cumsum(f)/SR if np.ndim(f) else f*t
    x=np.zeros(len(t)); top=int(min(26,9000/np.max(f)))
    for k in range(1,top+1): x+=np.sin(2*np.pi*k*ph)/k
    return x*.6
def brass(m,d):
    t=tt(d); f=hz(m); x=sum(saw(f*(1+e),t) for e in(-.004,.0,.0045)); a=np.minimum(1,t/.09)*np.minimum(1,(d-t)/.18); lo=flt(x,650); hi=flt(x,2300); s=np.exp(-t*1.6); return (lo*(1-s*.55)+hi*s*.55)*a*.3
def bow(notes):   # [(midi,start,dur)] 二胡：滑音＋揉弦
    T=notes[-1][1]+notes[-1][2]+.25; t=tt(T); m=np.zeros(len(t)); a=np.zeros(len(t))
    for q,s,d in notes: i=int(s*SR); m[i:]=q; a[i:int((s+d)*SR)]=1; a[i:i+900]*=.55
    k=int(.055*SR); m=np.convolve(np.r_[np.full(k,m[0]),m],np.ones(k)/k,'valid')[:len(t)]; k2=int(.05*SR); a=np.convolve(a,np.ones(k2)/k2,'same'); since=np.zeros(len(t))
    for q,s,d in notes: i=int(s*SR); since[i:]=t[:len(t)-i]
    vib=.33*np.clip((since-.16)/.3,0,1)*np.sin(2*np.pi*5.7*t); x=saw(hz(m+vib),t); y=.5*flt(x,[330,900],'band')+.9*flt(x,[1050,1900],'band')+.35*flt(x,[2600,3900],'band')+.12*x; y+=.05*flt(rng.standard_normal(len(t)),[1500,5000],'band'); return y*a*.42
def choir(ms,d):
    t=tt(d); y=0
    for m in ms:
        for e in(-.006,.005): y=y+saw(hz(m)*(1+e+.003*np.sin(2*np.pi*4.6*t+e*900)),t)
    y=.9*flt(y,[420,860],'band')+.4*flt(y,[1000,1500],'band'); return y*np.minimum(1,t/.35)*np.minimum(1,(d-t)/.5)*.16
def whoosh(d,up=True):
    t=tt(d); n=rng.standard_normal(len(t)); y=np.zeros(len(t)); e=(t/d)**2.4 if up else np.exp(-t*3.4)
    for lo,hi,c in((200,700,0),(700,2200,.35),(2200,7000,.7)): y+=flt(n,[lo,hi],'band')*np.clip((t/d-c)/(1-c),0,1)**.7 if up else flt(n,[lo,hi],'band')*(1-c)
    return y*e*.5
b=lambda bar,beat=0:(bar*4+beat)*B
D=38
# ---- 前奏（0–1）：重鼓＋鑼
put(gong(),0,.75,0,.5); 
for q in(0,1): 
    for bt,g in((0,1),(1.5,.55),(2,.85),(3,.6),(3.5,.75)): put(drum(47 if bt in(0,2) else 60),b(q,bt),g,rng.uniform(-.3,.3),.35)
put(brass(D,2.3)+brass(D+7,2.3)*.6,0,.9); put(brass(D,1.7)+brass(D+7,1.7)*.6,b(1),.9); put(brass(D-2,.6)+brass(D+5,.6)*.6,b(1,3),.9)
for i in range(16): put(pluck(74+[0,0,3,0][i%4],.35),b(1,2)+i*B/8,.12+.02*i,.35,.4)
# ---- 探索（2–8）：古箏主奏
root=[38,38,34,36,38,34,36]; mel=[[(74,0,1),(77,1,.5),(79,1.5,.5),(81,2,1.5),(79,3.5,.5)],[(77,0,1),(74,1,.5),(72,1.5,.5),(74,2,2)],[(77,0,.75),(79,.75,.75),(81,1.5,.5),(84,2,1.5),(81,3.5,.5)],[(79,0,1),(77,1,.5),(79,1.5,.5),(81,2,2)],[(86,0,1),(84,1,.5),(81,1.5,.5),(79,2,1),(81,3,1)],[(77,0,.75),(79,.75,.75),(81,1.5,.5),(84,2,2)],[(81,0,.5),(79,.5,.5),(77,1,.5),(79,1.5,.5),(76,2,1),(79,3,1)]]
for k in range(7):
    q=2+k; r=root[k]; put(brass(r,2.35),b(q),.42,0,.3); arp=[0,7,12,15 if r==38 else 16,19,15 if r==38 else 16,12,7]
    for i in range(8): put(pluck(r+24+arp[i],1.3),b(q,i*.5),.26,-.45,.35)
    for m,s,d in mel[k]: put(pluck(m,1.9,2 if d>=1.5 else 0),b(q,s),.5,.25,.45); 
    if k>=3: put(bow([(m-0,s*B,d*B*.97) for m,s,d in mel[k]]),b(q),.30+.03*k,.1,.5)
    for bt,g in((0,.9),(1.5,.45),(2,.65),(2.75,.35),(3.5,.5)): put(drum(50 if bt==0 else 64),b(q,bt),g*(.62+.05*k),rng.uniform(-.4,.4),.3)
    for i in range(16): put(stick(),b(q,i*.25),(.16 if i%4 else .3)*(.5+.08*k),.5 if i%2 else -.5,.2)
# ---- 收（9）：靜下來，再吸一口氣
put(drum(44,1.8),b(9),1,0,.6); put(gong(4),b(9),.35,0,.6); put(whoosh(1.75),b(9)+.62,.95,0,.3)
for i in range(10): put(drum(70-i*1.5,.6),b(9,2.4)+i*B*.145,.14+.07*i,(-1)**i*.4,.3)
# ---- 大戰（10–14）
rr=[38,34,36,33,34]; lead=[[(74,0,.5),(74,.5,.5),(77,1,.5),(79,1.5,.5),(81,2,1.5),(84,3.5,.5)],[(82,0,1),(81,1,.5),(79,1.5,.5),(77,2,1),(79,3,1)],[(79,0,.5),(79,.5,.5),(81,1,.5),(84,1.5,.5),(86,2,2)],[(85,0,1),(81,1,1),(79,2,.5),(81,2.5,.5),(85,3,1)],[(86,0,.5),(84,.5,.5),(82,1,1),(81,2,.5),(79,2.5,.5),(82,3,1)]]
for k in range(5):
    q=10+k; r=rr[k]; third={38:15,34:16,36:16,33:16}[r]
    if k in(0,2): put(gong(4),b(q),.5,0,.5)
    for bt,d in((0,.8),(.75,.4),(1.5,.8),(2.5,.4),(3,.9)): put(brass(r,d*B+.12)+.7*brass(r+7,d*B+.12)+.55*brass(r+12,d*B+.12)+.4*brass(r+third+12,d*B+.12),b(q,bt),.62,0,.3)
    put(choir([r+24,r+31,r+24+third],2.45),b(q),1.0,0,.6); put(bow([(m,s*B,d*B*.97) for m,s,d in lead[k]]),b(q),.72,.12,.5)
    for m,s,d in lead[k]: put(pluck(m,1.4),b(q,s),.42,-.3,.4)
    for i in range(16): put(drum(48 if i%8==0 else 62 if i%4==0 else 80,.7 if i%4 else 1.2),b(q,i*.25),[1.05,.3,.36,.6][i%4]*(1 if i%8 else 1.1),0 if i%8==0 else rng.uniform(-.6,.6),.25); put(stick(),b(q,i*.25),.3 if i%2 else .45,(-1)**i*.6,.2)
# ---- 片尾（15–17）
put(gong(7),b(15),.9,0,.6); put(drum(42,2),b(15),1.2,0,.6); put(brass(38,4.2)+.7*brass(45,4.2)+.5*brass(50,4.2)+.35*brass(53,4.2),b(15),.75,0,.5); put(choir([62,65,69],4.6),b(15),1.1,0,.6)
put(bow([(81,0,1.1),(84,1.2,.5),(86,1.8,1.7),(84,3.6,.5),(81,4.2,.55),(79,4.8,.55),(81,5.4,1.3)]),b(15,.5),.62,.1,.6)
for i,m in enumerate([50,57,62,65,69,74,77,81,86]): put(pluck(m,2.6),b(17,1)+i*.045,.4,-.5+i*.12,.6)
put(drum(42,2),b(17,1),.9,0,.6)
ir_t=tt(2.6); ir=np.stack([flt(rng.standard_normal(len(ir_t)),[180,6500],'band')*np.exp(-ir_t*2.5) for _ in(0,1)]); ir/=np.sqrt((ir**2).sum(1,keepdims=True))
y=dry+np.stack([fftconvolve(wet[c],ir[c])[:N] for c in(0,1)])*.95
y=np.stack([flt(c,28,'high') for c in y]); y/=np.percentile(abs(y),99.9); y=np.tanh(y*1.05)*.86
wavfile.write(sys.argv[1],SR,(y.T*32767).astype(np.int16)); print('len',N/SR); 
for q in range(BARS): s=y[:,int(q*BAR*SR):int((q+1)*BAR*SR)]; print(q,round(20*np.log10(np.sqrt((s**2).mean())),1),end=' | ')
