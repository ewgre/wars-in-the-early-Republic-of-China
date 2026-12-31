# 在真的瀏覽器跑 shine 測試並拍照。用法：shineweb.py 資料夾(要有 cdp.py) pc|phone 埠號
import asyncio, sys, time
sys.path.insert(0, sys.argv[1]); from cdp import *
Q, PORT = sys.argv[2], int(sys.argv[3]); size = (844, 390) if Q == 'phone' else (1280, 720)
HOOK = "window.LG=[];for(const k of['log','warn','error']){const f=console[k];console[k]=(...a)=>{LG.push(...a.join(' ').split('\\n'));f(...a)}}"
async def main():
    t = Tab(PORT, *size, 1); await t.open('about:blank'); await t('Page.addScriptToEvaluateOnNewDocument', source=HOOK); await t('Page.navigate', url=f'http://localhost:8123/play/?{Q}&autotest=shine'); n = 0; t0 = time.time()
    try:
        while time.time() - t0 < 100:
            l = await t.js(f'(window.LG||[]).slice({n})') or []; n += len(l)
            for x in l:
                if x.startswith('SHOT '): await t.shot(f'shine_{Q}_{x[5:].strip()}')
                elif any(k in x for k in ('PERF', 'PASS', 'FAIL', 'RESULT', 'Exception', 'rror:', 'hader error')): print(x[:220], flush=True)
            if any('RESULT part=' in x for x in l): break
            await asyncio.sleep(.15)
    finally: await t.close()
asyncio.run(main())
