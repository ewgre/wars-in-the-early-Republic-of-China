# 測 Y8 版：用假的 Y8 程式模擬廣告，檢查外部連結、廣告時停住與靜音、切走靜音、存檔換網址還在。用法：y8test.py 資料夾(要有 cdp.py)
import asyncio, sys, json, os, functools, threading, http.server
sys.path.insert(0, sys.argv[1]); from cdp import *
ROOT = r'C:\ting\2成品\民國亂世\廣告平台'
class H(http.server.SimpleHTTPRequestHandler):
    def __init__(s, *a, **k): super().__init__(*a, directory=ROOT, **k)
    def translate_path(s, p): p = p.split('?')[0]; return super().translate_path('/Y8版/' + p.split('/', 2)[2] if p.startswith(('/a/', '/b/')) else p)      # 兩個網址，同一份檔案
    def log_message(s, *a): pass
srv = http.server.ThreadingHTTPServer(('127.0.0.1', 8124), H); threading.Thread(target=srv.serve_forever, daemon=True).start()
MOCK = """window.LOG=[];window.OPENED=[];window.open=u=>{OPENED.push(u);return null};window.TICKS=0;
window.y8={sdk(){return{init(a,b){LOG.push('init '+JSON.stringify([a,b]))},getPlatformLocale:()=>Promise.resolve('ja'),showAd(o){LOG.push('ad '+o.type+' '+o.name);window.AD=o;return new Promise((ok,no)=>{if(window.NOFILL){o.adBreakDone({breakStatus:'other'});ok();return}if(window.BLOCK){no(Error('blocked'));return}o.beforeAd();setTimeout(()=>{o.afterAd();o.adBreakDone({breakStatus:'viewed'});LOG.push('ad end');ok()},window.LONG||2500)})}}},emitReadyEvent(){setTimeout(()=>dispatchEvent(new Event('y8sdk.ready')),50)}};
(()=>{const A=window.AudioContext;window.CTX=[];window.AudioContext=class extends A{constructor(...a){super(...a);CTX.push(this)}}})();"""
ok = True
def check(n, v, more=''):
    global ok; ok &= bool(v); print('PASS' if v else 'FAIL', n, more)
async def go(t, url):
    await t.open('about:blank'); await t('Network.enable'); await t('Network.setBlockedURLs', urls=['*cdn.y8.com*']); await t('Page.addScriptToEvaluateOnNewDocument', source=MOCK); await t('Page.navigate', url=url); await asyncio.sleep(2)
    await t.js("window.CountTick=(()=>{const r=window.requestAnimationFrame;return r})();1")
async def play(t):
    await t.js("document.querySelector('#go').click()")
    for i in range(50):
        await asyncio.sleep(1)
        if await t.js("document.querySelector('#cover').hidden"): return i + 1
    return -1
async def main():
    t = Tab(9391, 1280, 720, 1); base = 'http://localhost:8124'
    y = open(ROOT + r'\Y8版\y8.js', encoding='utf8').read(); fake = y.replace("APP='',GAME=''", "APP='app1',GAME='game1'")
    if fake == y: print('（已填真的編號）')
    H.do_GET0 = H.do_GET
    def get(s):
        if s.path.split('?')[0].endswith('/y8.js'): b = fake.encode(); s.send_response(200); s.send_header('Content-Type', 'text/javascript'); s.send_header('Content-Length', str(len(b))); s.end_headers(); s.wfile.write(b)
        else: H.do_GET0(s)
    H.do_GET = get
    try:
        await go(t, base + '/a/index.html?pc'); check('沒有外部連結', await t.js("[...document.querySelectorAll('a[href]')].length") == 0); check('Y8 初始化', 'init' in (await t.js('LOG.join()') or ''), await t.js('LOG.join()')); check('跟著平台語言', await t.js('langId') == 'ja', await t.js('langId'))
        await t.shot('y8_cover'); n = await play(t); check('載入', n > 0, f'{n} 秒'); check('按開始出現廣告', 'ad start start-game' in await t.js('LOG.join()')); await asyncio.sleep(4); check('廣告結束後放開', await t.js('!window.minguoHold'))
        print('.. shot', flush=True); await asyncio.wait_for(t.shot('y8_title'), 15); print('.. click', flush=True); st = lambda: t.js("(window.PEAK?PEAK():9)+' '+CTX.map(c=>c.state).join()")
        await asyncio.sleep(1); await t('Runtime.evaluate', expression='for(const c of CTX){c.resume();const o=c.createOscillator();o.connect(c.destination);o.start();const an=window.AN=c.createAnalyser();c.destination.connect(an);window.PEAK=()=>{const d=new Float32Array(an.fftSize);an.getFloatTimeDomainData(d);return Math.max(...d)>.01?1:0}}1', userGesture=True); await asyncio.sleep(.5); a0 = await st(); check('測試前真的有聲音在跑', a0 == '1 running', a0); await t.js("window.LONG=4000;minguoBreak('restart');1"); await asyncio.sleep(1); a1 = await st(); c0 = await t.js("(()=>{window.F=0;const g=document.querySelector('canvas').getContext('webgl2');const c=g.drawElements.bind(g);g.drawElements=(...a)=>{F++;c(...a)};const d=g.clear.bind(g);g.clear=(...a)=>{F++;d(...a)};return 1})()"); await asyncio.sleep(1.5); f1 = await t.js('F'); check('看廣告時單人停住', f1 == 0, f'畫 {f1} 次'); check('看廣告時靜音', a1 == '0 running', f'{a0} → {a1}')
        await asyncio.sleep(3); f2 = await t.js('F'); await asyncio.sleep(1); check('廣告後繼續跑', await t.js('F') > f2); check('廣告後恢復聲音', await st() == a0, await st())
        await t.js("window.NOFILL=1;minguoBreak('wake');1"); await asyncio.sleep(.5); check('沒廣告時照常', await t.js('!window.minguoHold')); await t.js("window.NOFILL=0;window.BLOCK=1;minguoBreak('wake');1"); await asyncio.sleep(.5); check('被擋廣告時照常', await t.js('!window.minguoHold'))
        await t.js("dispatchEvent(new Event('blur'));1"); await asyncio.sleep(.5); b1 = await st(); await t.js("dispatchEvent(new Event('focus'));1"); await asyncio.sleep(.5); check('切走靜音、回來恢復', b1 == '0 running' and await st() == a0, f'{b1} → {await st()}')
        check('沒有跳出視窗', await t.js('OPENED.length') == 0)
        dirs = "new Promise(r=>{const q=indexedDB.open('/idbfs');q.onsuccess=()=>{const d=q.result;if(!d.objectStoreNames.contains('FILE_DATA')){r('none');return}const k=d.transaction('FILE_DATA').objectStore('FILE_DATA').getAllKeys();k.onsuccess=()=>r(k.result.join())}})"
        await asyncio.sleep(1); k = await t.js(dirs) or ''; check('存檔放在固定資料夾', '/idbfs/minguo' in k, k[:160])
    finally: await t.close(); srv.shutdown()
    print('RESULT', 'OK' if ok else 'BAD')
asyncio.run(asyncio.wait_for(main(), 100))
