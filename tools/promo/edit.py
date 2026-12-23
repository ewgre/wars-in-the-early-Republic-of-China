import sys,os,glob,subprocess as sp,numpy as np,csv
from concurrent.futures import ThreadPoolExecutor
from PIL import Image,ImageDraw,ImageFont,ImageFilter
HERE=os.path.dirname(os.path.abspath(__file__)); kind=sys.argv[1]; tall=kind=='tall'; W,H=(1080,1920) if tall else (1920,1080); SRC=os.path.join(HERE,'..','film_'+kind); T=os.path.join(HERE,kind); os.makedirs(T,exist_ok=True); FF=r'C:\ffmpeg\bin\ffmpeg.exe'; BAR=2.4; FPS=60; SR=48000
# 小節數, 鏡頭, 起點, 中文, 英文, 樣式
SEG=[(1,'a_charge',.7,'如果 GTA 的舞台','What if GTA was set…','hook'),(1,'f_siege',4.42,'是民國 11 年？','in 1922 China?','hook'),
(1,'b_city',.15,'走進百年前的城','Walk into a city from 100 years ago',''),(1,'b_city',4.7,'一整張中國地圖，任你走','An open map of old China',''),
(1,'d_car',1.5,'開車上路','Drive',''),(1,'c_ride',.9,'騎馬帶兵','Ride with your men',''),(1,'h_sea',1.2,'揚帆出海','Sail the coast',''),(1,'e_wall',2.9,'萬里長城','The Great Wall',''),(1,'j_play',2.6,'從一個人、一把槍開始','Start with one man and one rifle',''),
(1,'i_hero',.3,'到一支軍隊','End up with an army',''),
(1,'a_charge',2.2,'上百人的會戰','Battles with hundreds of soldiers','big'),(1,'a_charge',5.2,'','',''),(1,'f_siege',2.2,'攻城','Storm the walls','big'),(1,'f_siege',4.6,'','',''),(1,'g_tank',4.0,'硬扛戰車','Face the tanks','big'),
(3,'i_hero',0,'','','end')]
F=r'C:\Windows\Fonts\NotoSerifTC-VF.ttf'
def font(s,w=900): f=ImageFont.truetype(F,s); f.set_variation_by_axes([w]); return f
def width(f,t,sp): return sum(f.getlength(c)+sp for c in t)-sp
def line(d,cx,y,t,f,fill,sp): 
    x=cx-width(f,t,sp)/2
    for c in t: d.text((x,y),c,font=f,fill=fill,anchor='ls'); x+=f.getlength(c)+sp
def shadowed(draw):
    a=Image.new('RGBA',(W,H)); draw(ImageDraw.Draw(a)); al=a.split()[3]; s=Image.new('RGBA',(W,H)); 
    for r,k in((26,1.25),(9,1.0),(3,.9)): b=al.filter(ImageFilter.GaussianBlur(r)).point(lambda v:min(255,int(v*k))); s=Image.alpha_composite(s,Image.merge('RGBA',(*[Image.new('L',(W,H),8)]*3,b)))
    return Image.alpha_composite(s,a)
def fit(t,s,mx,sp=0,w=900):
    while width(font(s,w),t,sp)>mx: s-=2
    return font(s,w)
WHITE=(250,244,230,255); RED=(196,34,30,255); GOLD=(255,214,120,255)
def cap(zh,en,st):
    base={'':H*.76,'hook':H*.30,'big':H*.76}[st] if tall else {'':H*.86,'hook':H*.80,'big':H*.86}[st]; size={'':92,'hook':124,'big':150}[st] if tall else {'':76,'hook':116,'big':120}[st]
    def go(d):
        f=fit(zh,size,W*.86,6); line(d,W/2,base,zh,f,WHITE,6); g=fit(en,int(size*.40) if st else 42,W*.84,2,700); line(d,W/2,base+f.size*.30+g.size*.95,en,g,WHITE,2)
        if not st: w=54; d.rectangle((W/2-w,base-f.size*1.12,W/2+w,base-f.size*1.12+6),fill=RED)
    return shadowed(go)
def end1():
    s=230 if tall else 190; y=H*.27 if tall else H*.285
    def go(d): f=font(s); line(d,W/2,y,'民國亂世',f,WHITE,10); g=font(40 if tall else 38,700); line(d,W/2,y+92,'WARLORDS OF THE REPUBLIC',g,WHITE,6)
    im=shadowed(go); d=ImageDraw.Draw(im); f=font(s); x=W/2+width(f,'民國亂世',10)/2; q=74; cx=min(W-q-14,x+6) if not tall else W-108; yy=y+34 if tall else y-60
    d.rounded_rectangle((cx,yy,cx+q,yy+q*1.9),9,fill=RED); g=font(56); d.text((cx+q/2,yy+q*.52),'試',font=g,fill=WHITE,anchor='mm'); d.text((cx+q/2,yy+q*1.36),'玩',font=g,fill=WHITE,anchor='mm'); return im
def end2():
    y=H*.80 if tall else H*.83
    def go(d): f=fit('免費，打開瀏覽器就能玩',80 if tall else 70,W*.88,3); line(d,W/2,y,'免費，打開瀏覽器就能玩',f,WHITE,3); g=font(44 if tall else 40,700); line(d,W/2,y+74,'Free. Plays in your browser.',g,WHITE,2); line(d,W/2,y+146,'連結在貼文裡　Link in post',font(38,800),GOLD,2)
    return shadowed(go)
def find(n,x): return glob.glob(os.path.join(SRC,'**',n+x),recursive=True)[0]
GR="eq=contrast=1.10:saturation=1.02:gamma=1.13:brightness=0.012,colorbalance=rs=-.03:bs=.05:rm=.045:gm=-.02:bm=-.05:rh=.05:bh=-.05,hue=s=1:h=0,selectivecolor=greens=.12 .14 .22 .10:yellows=.02 .06 .02 .02,unsharp=5:5:.45,vignette=PI/7.5"
def seg(i):
    n,clip,ss,zh,en,st=SEG[i]; d=n*BAR; fr=round(d*FPS); o=f'{T}/s{i:02}.mp4'; cmd=[FF,'-y','-loglevel','error','-ss',str(ss),'-t',str(d+.2),'-i',find(clip,'.mp4')]; fc=f"[0:v]setpts=PTS-STARTPTS,tpad=stop_mode=clone:stop_duration=2,{GR}"
    hard=i in(0,1,10,12,13,14); fc+=(",fade=t=in:st=0:d=0.13:color=white" if hard and i else ",fade=t=in:st=0:d=0.10" if i==15 else "")+(",fade=t=out:st=6.4:d=0.75" if st=='end' else ",fade=t=out:st=1.9:d=0.5" if i==9 else "")+"[v]"; caps=[]
    if zh: caps=[(cap(zh,en,st),.0 if st=='hook' else .12,d-.02)]
    if st=='end': caps=[(end1(),.05,6.4),(end2(),1.75,6.4)]
    last='v'
    for k,(im,a,b) in enumerate(caps):
        p=f'{T}/c{i:02}_{k}.png'; im.save(p); cmd+=['-loop','1','-framerate','60','-t',str(d),'-i',p]; fi='' if st=='hook' and i==0 else f",fade=t=in:st={a}:d=0.16:alpha=1"; fo=f",fade=t=out:st={b}:d=0.7:alpha=1" if st=='end' else f",fade=t=out:st={d-.16}:d=0.14:alpha=1"
        fc+=f";[{k+1}:v]format=rgba{fi}{fo}[c{k}];[{last}][c{k}]overlay=0:'22*pow(max(0,1-(t-{a})/.35),3)':shortest=0:format=auto[o{k}]"; last=f'o{k}'
    cmd+=['-filter_complex',fc+f";[{last}]format=yuv420p[z]",'-map','[z]','-frames:v',str(fr),'-r','60','-an','-c:v','libx264','-preset','fast','-crf','14','-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709',o]; sp.run(cmd,check=True); return o
with ThreadPoolExecutor(3) as ex: only=[int(x) for x in sys.argv[2].split(',')] if len(sys.argv)>2 and sys.argv[2] else range(len(SEG)); list(ex.map(seg,only)); outs=[f'{T}/s{i:02}.mp4' for i in range(len(SEG))]
open(f'{T}/l.txt','w').write(''.join(f"file '{os.path.abspath(o)}'\n".replace('\\','/') for o in outs))
# ---- 音效：照遊戲記下的時間重新合成
src=open(f'{HERE}/music.py',encoding='utf-8').read(); exec(src[:src.index('b=lambda')]); rng=np.random.default_rng(5)
def noise(n): return rng.standard_normal(n)
def boom():
    t=tt(2.4); x=np.sin(2*np.pi*np.cumsum(34+70*np.exp(-t*16))/SR)*np.exp(-t*2.6)+flt(noise(len(t)),[40,480])*np.exp(-t*2.4)*1.9+flt(noise(len(t)),[500,5200],'band')*np.exp(-t*13)*1.1+flt(noise(len(t)),[250,1500],'band')*np.exp(-t*2.2)*.25; return np.tanh(x*1.6)*.8
def flt(x,f,t=None,o=2): t=t or('band' if np.ndim(f) else 'low'); return sosfilt(butter(o,np.array(f)/(SR/2),t,output='sos'),x)
def rifle(): t=tt(.9); return np.tanh((flt(noise(len(t)),[300,7000])*np.exp(-t*60)*3.2+flt(noise(len(t)),[90,900])*np.exp(-t*20)*1.6+flt(noise(len(t)),[300,1700])*np.exp(-t*5)*.18))*.7
def hoof(): t=tt(.13); return (flt(noise(len(t)),[70,420])*np.exp(-t*42)*2.4+np.sin(2*np.pi*95*t)*np.exp(-t*50)*.5)
def swing(): t=tt(.22); return flt(noise(len(t)),[900,4200])*np.sin(np.pi*t/.22)**2*.35
def clang(): t=tt(.8); return sum(np.sin(2*np.pi*f*t)*np.exp(-t*k) for f,k in((1730,9),(2810,12),(4120,16),(5330,20)))*.16
def hit(): t=tt(.16); return flt(noise(len(t)),[100,900])*np.exp(-t*38)
bank={'boom':[boom() for _ in range(5)],'rifle':[rifle() for _ in range(8)],'pistol':[rifle() for _ in range(3)],'hoof':[hoof() for _ in range(9)],'swing':[swing() for _ in range(5)],'clang':[clang() for _ in range(2)],'hit':[hit() for _ in range(5)]}; vol={'boom':1.25,'rifle':.42,'pistol':.3,'hoof':.10,'swing':.14,'clang':.22,'hit':.10}; gap={'boom':.05,'rifle':.045,'pistol':.05,'hoof':.028,'swing':.09,'clang':.2,'hit':.1}
def loop(x,d,f=.12): n=int(d*SR); x=np.resize(x,n); k=int(f*SR); e=np.ones(n); e[:k]=np.linspace(0,1,k); e[-k:]=np.linspace(1,0,k); return x*e
def engine(d,f0=31): t=tt(d); w=2*np.pi*np.cumsum(f0*(1+.05*np.sin(t*1.7)+.10*t/d))/SR; return np.tanh((sum(np.sin(w*k+k*k)/k**.7 for k in range(1,14))*(.6+.4*np.abs(np.sin(w/2)))+flt(noise(len(t)),[200,1200])*.35)*.6)*.3
def wind(d): t=tt(d); return flt(noise(len(t)),[180,900])*(.6+.4*np.sin(t*2.1))*.22
def sea(d): t=tt(d); return (flt(noise(len(t)),[90,700])+flt(noise(len(t)),[1200,5000])*.25*(1+np.sin(t*3.1)))*.24
def crowd(d): t=tt(d); y=sum(flt(saw(hz(m)*(1+.02*np.sin(t*rng.uniform(4,8)+k)+.05*np.sin(t*rng.uniform(.8,2))),t),[500,1900]) for k,m in enumerate(rng.uniform(44,60,12))); return y*.05
t0=0; count={}
for i,(n,clip,ss,zh,en,st) in enumerate(SEG):
    d=n*BAR; last={}
    for r in csv.reader(open(find(clip,'.csv'))):
        if len(r)<4 or r[1] not in bank or st=='end': continue
        t,nm,v,di=float(r[0])-ss,r[1],float(r[2]),float(r[3])
        if t<-.02 or t>d-.03 or t-last.get(nm,-9)<gap[nm]: continue
        last[nm]=t; g=vol[nm]*min(1.1,(9/max(6,di))**.75)*rng.uniform(.8,1.1); count[nm]=count.get(nm,0)+1; put(bank[nm][rng.integers(len(bank[nm]))],t0+t,g*(1.3 if clip=='f_siege' and nm=='boom' else 1),rng.uniform(-.7,.7),.3)
    amb={'d_car':(engine(d),1.0),'g_tank':(engine(d,22),1.3),'h_sea':(sea(d),1.0),'e_wall':(wind(d),1.2),'b_city':(wind(d),.35),'a_charge':(crowd(d),1.5),'f_siege':(crowd(d),1.4)}.get(clip)
    if clip=='c_ride':
        for k in range(int(d/.36)):
            for j,o in enumerate((0,.09,.19)): put(bank['hoof'][(k+j)%9],t0+k*.36+o,.55,-.1,.15)
    if amb: put(loop(amb[0],d),t0,amb[1]*.5,0,.1)
    if i and not (i in(11,13)): put(whoosh(.32),t0-.3,.30 if i<9 else .42,rng.uniform(-.5,.5),.2)
    t0+=d
print('SFX',count); ir_t=tt(1.8); ir=np.stack([flt(noise(len(ir_t)),[150,5000])*np.exp(-ir_t*3.4) for _ in(0,1)]); ir/=np.sqrt((ir**2).sum(1,keepdims=True)); fx=dry+np.stack([fftconvolve(wet[c],ir[c])[:N] for c in(0,1)])
rate,mu=wavfile.read(f'{HERE}/music.wav'); mu=mu.T/32768; L=int(BARS*BAR*SR); fx=np.tanh(fx[:,:L]*.72); env=np.abs(fx).max(0); k=int(.12*SR); env=fftconvolve(env,np.ones(k)/k,'same'); mix=mu[:,:L]*(1-.42*np.clip(env*2.2,0,1))+fx*.85; mix[:,-int(.5*SR):]*=np.linspace(1,0,int(.5*SR)); mix=np.tanh(mix*.95); wavfile.write(f'{T}/mix.wav',SR,(mix.T*.95*32767).astype(np.int16))
out=f'{T}/final.mp4'; sp.run([FF,'-y','-loglevel','error','-f','concat','-safe','0','-i',f'{T}/l.txt','-i',f'{T}/mix.wav','-af','loudnorm=I=-14:TP=-1.2:LRA=9,aresample=48000','-c:v','libx264','-preset','veryfast' if '-draft' in sys.argv else 'medium','-crf','19','-maxrate','15M','-bufsize','30M','-profile:v','high','-pix_fmt','yuv420p','-color_primaries','bt709','-color_trc','bt709','-colorspace','bt709','-c:a','aac','-b:a','256k','-shortest','-movflags','+faststart',out],check=True); print(out,os.path.getsize(out)//1000000,'MB')
sp.run([FF,'-y','-loglevel','error','-ss','0.6','-i',out,'-vf','fps=1/1.2,scale=%d:-2,tile=9x4'%(214 if tall else 320),'-frames:v','1',f'{T}/sheet.jpg'])
