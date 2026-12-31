# 每日實機短片：python daily.py <拍好的資料夾> <music.wav 或放好幾首配樂的資料夾> <輸出資料夾> [集數,…]。片名、字幕、鏡頭順序都在 EP。
import sys,os,glob,csv,json,subprocess as sp,numpy as np
from concurrent.futures import ThreadPoolExecutor
HERE=os.path.dirname(os.path.abspath(__file__)); SRC,MUSIC,OUT=[os.path.abspath(x) for x in sys.argv[1:4]]; pick=[int(x) for x in sys.argv[4].split(',')] if len(sys.argv)>4 else range(1,11)
s=open(f'{HERE}/edit.py',encoding='utf-8').read(); sys.argv=['edit','tall']; g=globals()
exec(s[:s.index("\nF=r'C:")].split("SEG=[")[0].replace("SRC=os.path.join","_S=os.path.join").replace("os.makedirs(T,exist_ok=True);","")); exec(s[s.index("\nF=r'C:"):s.index("def cap(")]); GR=[l for l in s.split('\n') if l.startswith('GR=')][0]; exec(GR)
snd=s[s.index("src=open("):s.index("t0=0; count={}")]
SERIES='每天發布一點實機影片，直到上架 Steam'
# 和遊戲同一套真實錄音（CC0，見 docs/素材來源.md）
def sfx(ns):
    D=os.path.join(os.path.dirname(os.path.dirname(HERE)),'MinguoRider','Assets','Resources','Sfx',''); SR_=ns['SR']
    def ogg(n): a=np.frombuffer(sp.run([FF,'-loglevel','error','-i',D+n,'-f','f32le','-ac','1','-ar',str(SR_),'-'],capture_output=True,check=True).stdout,'<f4').astype(float); return a/max(1e-4,np.abs(a).max())*.8
    def raw(n,k=1): a=np.frombuffer(open(D+n+'.bytes','rb').read(),'<i2')/32768; m=int(len(a)*SR_/22050/k); return np.interp(np.linspace(0,len(a)-1,m),np.arange(len(a)),a)
    for k,n in dict(boom=3,rifle=3,pistol=3,hoof=4,swing=3,clang=3,hit=3).items(): ns['bank'][k]=[ogg(f'{k}{i}.ogg') for i in range(n)]
    lv=lambda a,v: a/max(1e-6,np.sqrt((a**2).mean()))*v
    def crowd(d):
        n=int(d*SR_); y=lv(np.resize(raw('war'),n),.05); s=lv(ogg('shout0.ogg'),.045); q=np.zeros(n); i=0
        while i<n: m=min(len(s),n-i); q[i:i+m]+=s[:m]; i+=int(len(s)*.8)
        return y+q
    ns['crowd']=crowd; ns['engine']=lambda d,f0=31: lv(np.resize(raw('engine',f0/31),int(d*SR_)),.09)
# 介面畫面只留選單那一塊：(寬, 左邊起點)，占整個畫面的比例
CROP={'4u_buy':(.52,.24),'4u_breed':(.52,.24),'5u_wanted':(.62,.19),'6u_trade':(.53,.105,.62,.17),'7u_party':(.37,.13,.46,.07),'7u_board':(.45,.138,.68,.18),'8u_talks':(.52,.24),'8u_works':(.52,.24),'0u_map':(.70,.15),'0u_face':(.86,.14)}
# 小節數（一小節 2.4 秒）, 鏡頭, 從第幾秒開始, 字幕, 英文
EP=json.load(open(f'{HERE}/daily.json',encoding='utf-8'))
def tag(no):
    def go(d): t=f'{SERIES}　Day {no}'; f=fit(t,38,W*.86,1,800); w=width(f,t,1); d.rounded_rectangle((W/2-w/2-26,150,W/2+w/2+26,222),8,fill=(150,24,22,225)); line(d,W/2,200,t,f,WHITE,1)
    im=Image.new('RGBA',(W,H)); go(ImageDraw.Draw(im)); return im
def cap(zh,en,hook):
    y=H*(.30 if hook else .775)
    def go(d):
        f=fit(zh,128 if hook else 86,W*.88,4); line(d,W/2,y,zh,f,WHITE,4); e=fit(en,50 if hook else 40,W*.86,1,700); line(d,W/2,y+f.size*.30+e.size*1.05,en,e,WHITE,1)
        if not hook: d.rectangle((W/2-54,y-f.size*1.15,W/2+54,y-f.size*1.15+6),fill=RED)
    return shadowed(go)
def end(no,nxt):
    def go(d):
        line(d,W/2,H*.27,'民國亂世',font(220),WHITE,10); line(d,W/2,H*.27+92,'WARLORDS OF THE REPUBLIC',font(40,700),WHITE,5)
        line(d,W/2,H*.76,nxt,fit(nxt,66,W*.88,2),GOLD,2); t='網頁版現在就能免費玩'; line(d,W/2,H*.76+92,t,fit(t,60,W*.88,2),WHITE,2); line(d,W/2,H*.76+152,'Free to play in your browser',font(38,700),WHITE,1)
    return shadowed(go)
def find(n,x):
    r=glob.glob(os.path.join(SRC,'**',n+x),recursive=True); assert r,'缺鏡頭 '+n; return max(r,key=os.path.getmtime)
def make(e):
    no=e['no']; T=os.path.join(OUT,'_tmp',str(no)); os.makedirs(T,exist_ok=True); segs=e['segs']; tag(no).save(f'{T}/tag.png'); outs=[]
    def one(i):
        bars,clip,ss,zh,en=segs[i]; last=i==len(segs)-1; d=bars*BAR; fr=round(d*60); o=f'{T}/s{i:02}.mp4'; ui=clip[1]=='u'; caps=[]
        cmd=[FF,'-y','-loglevel','error','-ss',str(ss),'-t',str(d+.2),'-i',find(clip,'.mp4')]
        fc=f"[0:v]setpts=PTS-STARTPTS,tpad=stop_mode=clone:stop_duration=3,split[a][b];[a]crop=ih*0.5625:ih,scale=270:480,boxblur=14:2,scale=1080:1920,eq=brightness=-.16[bg];[b]crop={(lambda c:'iw*%s:ih*%s:iw*%s:ih*%s'%(c[0],c[2],c[1],c[3]))((tuple(CROP.get(clip,(1,0)))+(1,0))[:4])},scale=1080:-2:flags=lanczos,unsharp=5:5:.4[fg];[bg][fg]overlay=0:(H-h)/2" if ui else f"[0:v]setpts=PTS-STARTPTS,tpad=stop_mode=clone:stop_duration=3,{GR}"
        fc+=(',fade=t=in:st=0:d=0.12:color=white' if i and e.get('hard') else '')+(f',fade=t=out:st={d-.7}:d=0.7' if last else '')+'[v]'
        if zh: caps.append((cap(zh,en,i==0),0 if i==0 else .1,d-.02))
        if last: caps=[(end(no,e['next']),.15,d+1)]
        cmd+=['-loop','1','-framerate','60','-t',str(d),'-i',f'{T}/tag.png']; fc+=';[v][1:v]overlay=0:0:format=auto[o]'; cur='o'
        for k,(im,a,b) in enumerate(caps):
            p=f'{T}/c{i:02}_{k}.png'; im.save(p); cmd+=['-loop','1','-framerate','60','-t',str(d),'-i',p]; fi='' if i==0 else f',fade=t=in:st={a}:d=0.18:alpha=1'; fc+=f";[{k+2}:v]format=rgba{fi}[c{k}];[{cur}][c{k}]overlay=0:0:format=auto[o{k}]"; cur=f'o{k}'
        sp.run(cmd+['-filter_complex',fc+f';[{cur}]format=yuv420p[z]','-map','[z]','-frames:v',str(fr),'-r','60','-an','-c:v','libx264','-preset','veryfast','-crf','14',o],check=True); return o
    with ThreadPoolExecutor(3) as ex: outs=list(ex.map(one,range(len(segs))))
    open(f'{T}/l.txt','w').write(''.join(f"file '{o}'\n".replace('\\','/') for o in outs)); total=sum(x[0] for x in segs)*BAR
    # 配樂：從整首曲子挑小節重排，每集換調
    rate,mu=wavfile_read(os.path.join(MUSIC,e.get('music','music')+'.wav') if os.path.isdir(MUSIC) else MUSIC); mu=mu.T/32768; bl=int(BAR*SR); want=round(total/BAR*2)/2; bars=[]; body=e['bars']; k=0
    tail=[15,16,17]; need=want-3; 
    while need>0: bars.append((body[k%len(body)],min(1,need))); k+=1; need-=1
    bars+=[(b,1) for b in tail]; m=np.zeros((2,int(total*SR)+SR*2)); p=0; x=480
    for b,q in bars: n=int(bl*q); a=mu[:,b*bl:b*bl+n+x].copy(); a[:,:x]*=np.linspace(0,1,x); a[:,-x:]*=np.linspace(1,0,x); m[:,p:p+a.shape[1]]+=a[:,:m.shape[1]-p]; p+=n
    w0=f'{T}/m0.wav'; wavfile_write(w0,SR,(m.T*32767).clip(-32767,32767).astype(np.int16)); sp.run([FF,'-y','-loglevel','error','-i',w0,'-af',f"rubberband=pitch={2**(e['key']/12):.5f}",'-ar',str(SR),f'{T}/m1.wav'],check=True); mu=wavfile_read(f'{T}/m1.wav')[1].T/32768
    ns={'HERE':HERE,'np':np,'__name__':'x'}; exec(snd,ns); sfx(ns); ns['N']=N=int((total+1.2)*SR); ns['dry']=np.zeros((2,N)); ns['wet']=np.zeros((2,N)); put,bank,vol,gap,rng=ns['put'],ns['bank'],ns['vol'],ns['gap'],ns['rng']; t0=0
    for i,(b,clip,ss,zh,en) in enumerate(segs):
        d=b*BAR; last={}
        for r in csv.reader(open(find(clip,'.csv'))):
            if len(r)<4 or r[1] not in bank: continue
            t,nm,di=float(r[0])-ss,r[1],float(r[3])
            if t<-.02 or t>d-.03 or t-last.get(nm,-9)<gap[nm]: continue
            last[nm]=t; put(bank[nm][rng.integers(len(bank[nm]))],t0+t,vol[nm]*min(1.1,(9/max(6,di))**.75)*rng.uniform(.8,1.1),rng.uniform(-.7,.7),.3)
        amb=e.get('amb',{}).get(clip)
        if amb:
            fn=ns[amb[0]]; put(ns['loop'](fn(d,22) if amb[0]=='engine' and len(amb)>2 else fn(d),d),t0,amb[1]*.5,0,.1)
        t0+=d
    wet,dry=ns['wet'],ns['dry']; it=ns['tt'](1.8); ir=np.stack([ns['flt'](ns['noise'](len(it)),[150,5000])*np.exp(-it*3.4) for _ in(0,1)]); ir/=np.sqrt((ir**2).sum(1,keepdims=True)); from scipy.signal import fftconvolve as fc2
    fx=dry+np.stack([fc2(wet[c],ir[c])[:N] for c in(0,1)]); L=min(int(total*SR),mu.shape[1],N); fx=np.tanh(fx[:,:L]*.72); en=np.abs(fx).max(0); k=int(.12*SR); en=fc2(en,np.ones(k)/k,'same'); mix=mu[:,:L]*(1-.42*np.clip(en*2.2,0,1))+fx*.85; mix[:,-int(.6*SR):]*=np.linspace(1,0,int(.6*SR)); wavfile_write(f'{T}/mix.wav',SR,(np.tanh(mix*.95).T*.95*32767).astype(np.int16))
    out=os.path.join(OUT,f"第{no:02}天_{e['name']}.mp4"); sp.run([FF,'-y','-loglevel','error','-f','concat','-safe','0','-i',f'{T}/l.txt','-i',f'{T}/mix.wav','-af','loudnorm=I=-14:TP=-1.2:LRA=9,aresample=48000','-c:v','libx264','-preset','medium','-crf','18','-maxrate','18M','-bufsize','36M','-profile:v','high','-pix_fmt','yuv420p','-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709','-c:a','aac','-b:a','256k','-shortest','-movflags','+faststart',out],check=True)
    sp.run([FF,'-y','-loglevel','error','-ss','0.8','-i',out,'-vf','fps=1/2.4,scale=214:-2,tile=8x2','-frames:v','1',f'{OUT}/_tmp/sheet{no:02}.jpg']); print(no,e['name'],round(total,1),'秒',os.path.getsize(out)//1000000,'MB',flush=True)
from scipy.io import wavfile
wavfile_read,wavfile_write=wavfile.read,wavfile.write
for e in EP:
    if e['no'] in pick: make(e)