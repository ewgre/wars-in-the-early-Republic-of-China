# 玩法介紹長片（橫式）：python long.py <鏡頭資料夾;資料夾…> <配樂資料夾> <輸出資料夾> [只重做第幾段,…]。章節、字幕、配樂都在 long.json。
import sys,os,glob,csv,json,subprocess as sp,numpy as np
from concurrent.futures import ThreadPoolExecutor
from scipy.io import wavfile
from scipy.signal import fftconvolve as conv
HERE=os.path.dirname(os.path.abspath(__file__)); SRCS=sys.argv[1].split(';'); MUS,OUT=[os.path.abspath(x) for x in sys.argv[2:4]]; ONLY=[int(x) for x in sys.argv[4].split(',')] if len(sys.argv)>4 else None; sys.argv=['edit','wide']
s=open(f'{HERE}/edit.py',encoding='utf-8').read(); exec(s[:s.index('# 小節數')].replace("SRC=os.path.join","_S=os.path.join").replace("os.makedirs(T,exist_ok=True);","")); exec(s[s.index("\nF=r'C:"):s.index("def cap(")]); exec([l for l in s.split('\n') if l.startswith('GR=')][0]); snd=s[s.index("src=open("):s.index("t0=0; count={}")]
d0=open(f'{HERE}/daily.py',encoding='utf-8').read(); exec(d0[d0.index('def sfx(ns):'):d0.index('# 介面畫面')])
J=json.load(open(os.environ.get('LONG_JSON') or f'{HERE}/long.json',encoding='utf-8')); T=os.path.join(OUT,'_tmp'); os.makedirs(T,exist_ok=True); CH=J['chapters']; SEG=[(c,k,x) for c in CH for k,x in enumerate(c['segs'])]
def find(n,x):
    r=[p for q in SRCS for p in glob.glob(os.path.join(q,'**',n+x),recursive=True)]; assert r,'缺鏡頭 '+n; return max(r,key=os.path.getmtime)
def cap(zh,en):
    def go(d): y=H*.865; f=fit(zh,80,W*.86,4); line(d,W/2,y,zh,f,WHITE,4); e=font(38,700); line(d,W/2,y+62,en,e,WHITE,1); d.rectangle((W/2-50,y-f.size*1.12,W/2+50,y-f.size*1.12+6),fill=RED)
    return shadowed(go)
def head(zh,en):
    def go(d): f=font(58); d.rectangle((70,66,80,166),fill=RED); d.text((104,120),zh,font=f,fill=GOLD,anchor='ls'); d.text((106,162),en,font=font(30,700),fill=WHITE,anchor='ls')
    return shadowed(go)
def title():
    def go(d): line(d,W/2,H*.50,'民國亂世',font(210),WHITE,12); line(d,W/2,H*.50+92,'WARLORDS OF THE REPUBLIC',font(40,700),WHITE,6); line(d,W/2,H*.50+190,J.get('sub','民國初年開放世界　玩法介紹'),font(50,800),GOLD,3)
    return shadowed(go)
def endc():
    def go(d): line(d,W/2,H*.27,'民國亂世',font(190),WHITE,10); J.get('next') and line(d,W/2,H*.27+96,J['next'],font(50,800),GOLD,3); line(d,W/2,H*.80,'免費，打開瀏覽器就能玩',font(70),WHITE,3); line(d,W/2,H*.80+66,'Free. Plays in your browser.',font(38,700),WHITE,1); line(d,W/2,H*.80+134,'影片為電腦版畫面，網頁版玩法相同、畫質較簡單',font(32,700),GOLD,1)
    return shadowed(go)
ZOOM=dict.fromkeys(('11u_porter','8u_works','8u_talks','4u_buy','4u_breed'),'crop=iw*.66:ih*.66:iw*.17:ih*.17,')
ZOOM['6u_trade']='crop=iw*.56:ih*.56:iw*.10:ih*.17,'
ZOOM['7u_party']='crop=iw*.64:ih*.64:iw*.10:0,'; ZOOM['7u_board']='crop=iw*.76:ih*.76:iw*.12:ih*.24,'
def seg(i):
    c,k,(n,clip,ss,zh,en)=SEG[i]; d=n*BAR; o=f'{T}/s{i:02}.mp4'
    if ONLY and i not in ONLY: return o
    ui='u_' in clip or clip.startswith('co_'); last=zh=='END'
    cmd=[FF,'-y','-loglevel','error','-ss',str(ss),'-t',str(d+.2),'-i',find(clip,'.mp4')]; fc=f"[0:v]setpts=PTS-STARTPTS,{ZOOM.get(clip,str())}scale=1920:1080:flags=lanczos,tpad=stop_mode=clone:stop_duration=3{'' if ui else ','+GR}"+(',fade=t=in:st=0:d=0.12:color=white' if k and c.get('hard') else ',fade=t=in:st=0:d=0.25' if i and k==0 else '')+(f',fade=t=out:st={d-.8}:d=0.8' if last else '')+'[v]'; ims=[]
    if zh=='TITLE': ims=[(title(),.25,d-.4)]
    elif last: ims=[(endc(),.3,d-.8)]
    elif zh: ims=[(cap(zh,en),.12,d-.16)]
    if k==0 and c.get('en'): ims.append((head(c['name'],c['en']),.1,d-.16))
    cur='v'
    for q,(im,a,z) in enumerate(ims):
        p=f'{T}/c{i:02}_{q}.png'; im.save(p); cmd+=['-loop','1','-framerate','60','-t',str(d),'-i',p]; fc+=f";[{q+1}:v]format=rgba,fade=t=in:st={a}:d=0.2:alpha=1,fade=t=out:st={z}:d=0.15:alpha=1[c{q}];[{cur}][c{q}]overlay=0:0:format=auto[o{q}]"; cur=f'o{q}'
    sp.run(cmd+['-filter_complex',fc+f';[{cur}]format=yuv420p[z]','-map','[z]','-frames:v',str(round(d*60)),'-r','60','-an','-c:v','libx264','-preset','veryfast','-crf','14','-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709',o],check=True); return o
miss=[x[1] for _,_,x in SEG if not any(glob.glob(os.path.join(q,'**',x[1]+'.mp4'),recursive=True) for q in SRCS)]
if miss: print('缺鏡頭',miss); sys.exit(1)
with ThreadPoolExecutor(3) as ex: outs=list(ex.map(seg,range(len(SEG))))
open(f'{T}/l.txt','w').write(''.join(f"file '{o}'\n".replace('\\','/') for o in outs)); total=sum(x[2][0] for x in SEG)*BAR; N=int((total+1.5)*SR)
# 配樂：每章換一首，換歌時疊 0.3 秒
mu=np.zeros((2,N)); bl=int(BAR*SR); pos=0
for ci,c in enumerate(CH):
    nm=J['music'][c['music']]; raw=wavfile.read(os.path.join(MUS,('music' if nm=='@old' else nm)+'.wav'))[1].T/32768; want=sum(x[0] for x in c['segs']); k=0; end=ci==len(CH)-1; part=np.zeros((2,int(want*bl)+int(.35*SR))); p=0; x=480
    while want>1e-6: q=min(1,want); n=int(bl*q); st=c['bars'][k%len(c['bars'])]*bl; a=raw[:,st:st+n+(x if q<1 or True else 0)].copy(); a[:,:x]*=np.linspace(0,1,x); a[:,-x:]*=np.linspace(1,0,x); m=min(a.shape[1],part.shape[1]-p); part[:,p:p+m]+=a[:,:m]; p+=n; k+=1; want-=q
    f=int(.12*SR); part[:,:f]*=np.linspace(0,1,f); r=np.sqrt((part[:,:p]**2).mean()); part*=.15/max(r,1e-6)*(1 if c.get('hard') or end else .85); m=min(part.shape[1],N-pos); mu[:,pos:pos+m]+=part[:,:m]; pos+=p
ns={'HERE':HERE,'np':np,'__name__':'x'}; exec(snd,ns); sfx(ns); ns['N']=N; ns['dry']=np.zeros((2,N)); ns['wet']=np.zeros((2,N)); put,bank,vol,gap,rng=[ns[q] for q in('put','bank','vol','gap','rng')]; t0=0; marks=[]
for i,(c,k,(n,clip,ss,zh,en)) in enumerate(SEG):
    d=n*BAR; lastt={}
    if k==0: marks.append((t0,c['name']))
    for r in csv.reader(open(find(clip,'.csv'))) if zh!='END' else []:
        if len(r)<4 or r[1] not in bank: continue
        t,nm,di=float(r[0])-ss,r[1],float(r[3])
        if t<-.02 or t>d-.03 or t-lastt.get(nm,-9)<gap[nm]: continue
        lastt[nm]=t; put(bank[nm][rng.integers(len(bank[nm]))],t0+t,vol[nm]*min(1.1,(9/max(6,di))**.75)*rng.uniform(.8,1.1),rng.uniform(-.7,.7),.3)
    a=J['amb'].get(clip)
    if a: fn=ns[a[0]]; put(ns['loop'](fn(d,22) if a[0]=='engine' and len(a)>2 else fn(d),d),t0,a[1]*.5,0,.1)
    t0+=d
it=ns['tt'](1.8); ir=np.stack([ns['flt'](ns['noise'](len(it)),[150,5000])*np.exp(-it*3.4) for _ in(0,1)]); ir/=np.sqrt((ir**2).sum(1,keepdims=True)); fx=ns['dry']+np.stack([conv(ns['wet'][c],ir[c])[:N] for c in(0,1)]); L=int(total*SR); fx=np.tanh(fx[:,:L]*.72); en=np.abs(fx).max(0); k=int(.12*SR); en=conv(en,np.ones(k)/k,'same'); mix=mu[:,:L]*(1-.42*np.clip(en*2.2,0,1))+fx*.8; mix[:,-int(.8*SR):]*=np.linspace(1,0,int(.8*SR)); wavfile.write(f'{T}/mix.wav',SR,(np.tanh(mix*.95).T*.95*32767).astype(np.int16))
out=os.path.join(OUT,J.get('out','民國亂世_玩法介紹_橫式')+'.mp4'); sp.run([FF,'-y','-loglevel','error','-f','concat','-safe','0','-i',f'{T}/l.txt','-i',f'{T}/mix.wav','-af','loudnorm=I=-14:TP=-1.2:LRA=9,aresample=48000','-c:v','libx264','-preset','fast','-crf','19','-maxrate','14M','-bufsize','28M','-profile:v','high','-pix_fmt','yuv420p','-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709','-c:a','aac','-b:a','256k','-shortest','-movflags','+faststart',out],check=True)
print(round(total,1),'秒',os.path.getsize(out)//1000000,'MB'); open(f'{T}/chapters.txt','w',encoding='utf-8').write('\n'.join(f'{int(a)//60}:{int(a)%60:02} {n}' for a,n in marks)); print(open(f'{T}/chapters.txt',encoding='utf-8').read())
