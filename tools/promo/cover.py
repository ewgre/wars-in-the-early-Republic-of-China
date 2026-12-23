import sys,subprocess as sp,os
sys.argv=['x','tall']; H0=os.path.dirname(os.path.abspath(__file__)); s=open(H0+'/edit.py',encoding='utf-8').read(); s=s[:s.index('def seg(i)')]
for k,clip,t in(('tall','f_siege',4.83),('wide','f_siege',4.83)):
    sys.argv=['x',k]; __file__=H0+'/edit.py'; exec(s); p=f'{T}/cv.png'; sp.run([FF,'-y','-loglevel','error','-ss',str(t),'-i',find(clip,'.mp4'),'-frames:v','1','-vf',GR,p],check=True); im=Image.open(p).convert('RGBA')
    def go(d):
        if tall: a=font(118); line(d,W/2,H*.68,'如果 GTA 的舞台',a,WHITE,4); a=font(166); line(d,W/2,H*.68+190,'是民國 11 年',a,GOLD,4); g=font(46,700); line(d,W/2,H*.68+285,"GTA, but it's 1922 China",g,WHITE,2)
        else: a=font(120); line(d,W/2,H*.74,'如果 GTA 的舞台',a,WHITE,4); a=font(150); line(d,W/2,H*.74+165,'是民國 11 年',a,GOLD,4)
    Image.alpha_composite(im,shadowed(go)).convert('RGB').save(f'{T}/cover.jpg',quality=93)
