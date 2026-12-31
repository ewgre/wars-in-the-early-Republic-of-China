# 在瀏覽器裡錄 Y8 要的影片與截圖。用法：reelweb.py 資料夾(要有 cdp.py) 輸出資料夾 寬 高 [video] [埠號]
import asyncio, sys, time, base64, os
sys.path.insert(0, sys.argv[1]); from cdp import *
OUT, W, H = sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); VIDEO = 'video' in sys.argv; PORT = int(sys.argv[-1]) if sys.argv[-1].isdigit() and len(sys.argv) > 5 else 9395
HOOK = """window.LG=[];Object.defineProperty(document,'pointerLockElement',{get:()=>document.querySelector('canvas')});{const f=console.log;console.log=(...a)=>{const s=a.join(' ');LG.push(...s.split('\\n'));f(...a);
if(s.startsWith('REEL start')&&%s){const c=document.querySelector('canvas');window.CH=[];window.REC=new MediaRecorder(c.captureStream(60),{mimeType:'video/webm;codecs=vp9',videoBitsPerSecond:22e6});REC.ondataavailable=e=>CH.push(e.data);REC.start(500)}
if(s.startsWith('REEL stop')&&window.REC){REC.onstop=async()=>{const b=new Uint8Array(await new Blob(CH).arrayBuffer());window.VID=b;LG.push('VIDEO '+b.length)};REC.stop()}}}""" % ('true' if VIDEO else 'false')
async def main():
    os.makedirs(OUT, exist_ok=True); t = Tab(PORT, W, H, 1); await t.open('about:blank'); await t('Page.addScriptToEvaluateOnNewDocument', source=HOOK); await t('Page.navigate', url='http://localhost:8123/play/?pc&lang=en&autotest=reel'); n = 0; t0 = time.time()
    try:
        while time.time() - t0 < 105:
            l = await t.js(f'(window.LG||[]).slice({n})') or []; n += len(l)
            for x in l:
                if x.startswith('SHOT '):
                    r = await t('Page.captureScreenshot', format='png'); open(rf'{OUT}\{x[5:].strip()}_{W}x{H}.png', 'wb').write(base64.b64decode(r['data'])); print(x, flush=True)
                elif x.startswith('VIDEO '):
                    size = int(x[6:]); step = 6_000_000
                    with open(rf'{OUT}\reel.webm', 'wb') as f:
                        for a in range(0, size, step): f.write(base64.b64decode(await t.js(f"(()=>{{let s='';const b=VID.subarray({a},{a + step});for(let i=0;i<b.length;i+=32768)s+=String.fromCharCode(...b.subarray(i,i+32768));return btoa(s)}})()")))
                    print(x, flush=True)
                elif any(k in x for k in ('REEL', 'FAIL', 'RESULT', 'Exception', 'CRASH')): print(x[:200], flush=True)
            if any('RESULT part=' in x for x in l): break
            await asyncio.sleep(.1)
    finally: await t.close()
asyncio.run(main())
