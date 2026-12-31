# 好友房：房主切到別的分頁／別的視窗，朋友那邊還收不收得到世界的更新。用法：away.py 標籤 [網址根目錄]
import asyncio, sys, re
import cdp
from cdp import *
root = sys.argv[2] if len(sys.argv) > 2 else 'http://localhost:8123/'; tag = sys.argv[1]
_P = subprocess.Popen
def plain(a, **k): return _P([x for x in a if 'disable-renderer-backgrounding' not in x and 'disable-background-timer' not in x], **k)      # 跟一般玩家的瀏覽器一樣，不關掉背景限制
cdp.subprocess.Popen = plain
COUNT = "(()=>{const p=minguoNet.poll;window.N=0;minguoNet.poll=()=>{const r=p();if(r&&r[0]===2)window.N++;return r}})();"
async def start(t, extra=''):
    await asyncio.sleep(2); await t.js("navigator.clipboard&&(navigator.clipboard.writeText=async s=>{window.CP=s});document.execCommand=()=>{const e=document.activeElement;window.CP=e&&e.value;return true};1"); await t.js(COUNT + extra + "document.querySelector('#go').click()")
    for i in range(60):
        await asyncio.sleep(1)
        if await t.js("document.querySelector('#cover').hidden"): return i
    print('載入逾時'); return -1
async def rate(name, seer, away, sec=6):
    a = await seer.js('window.N'); await asyncio.sleep(sec); b = await seer.js('window.N'); s = await away.js("JSON.stringify([document.hidden,document.hasFocus()])")
    r = (b - a) / sec; print(f'{name}：每秒收到 {r:.1f} 筆　離開的人 [隱藏,有焦點]={s}'); return r
async def main():
    a = Tab(9381, 1920, 1080, 1); b = Tab(9382, 1280, 720, 1); ok = True
    try:
        await a.open(root + 'play/?pc'); print('房主載入', await start(a)); await asyncio.sleep(3)
        for y in (525, 537, 497): await a.click(800, y); await asyncio.sleep(1.5)
        m = None
        for _ in range(12):
            await asyncio.sleep(1); m = re.search(r'open:(\w{6})', await a.js('minguoNet.state()') or '')
            if m: break
            if _ in (1, 4, 7) and not await a.js('minguoNet.state()'): await a.click(700, 549)
        print('房號', bool(m)); await a.shot(tag + '_a0')
        if not m: await a.shot(tag + '_noroom'); print('FAIL 沒開成房間'); return
        await b.open(root + 'play/?pc&room=' + m[1]); print('朋友載入', await start(b, "document.querySelector('#nick').value='test';")); await asyncio.sleep(7); await b.shot(tag + '_b0')
        base = await rate('兩人都在', b, a); h0 = await rate('朋友傳給房主', a, b, 3)
        t = (await a('Target.createTarget', url='about:blank'))['targetId']; await a('Target.activateTarget', targetId=t); await asyncio.sleep(1)
        r1 = await rate('房主切到別的分頁', b, a); await asyncio.sleep(6); r2 = await rate('房主離開十幾秒後', b, a, 5); await b.shot(tag + '_b1'); await a('Target.closeTarget', targetId=t); await asyncio.sleep(1)
        w = (await a('Target.createTarget', url='about:blank', newWindow=True, width=500, height=400))['targetId']; await a('Target.activateTarget', targetId=w); await a.js("document.querySelector('#unity').blur();document.querySelector('#unity').dispatchEvent(new FocusEvent('blur'));window.dispatchEvent(new FocusEvent('blur'));1"); await asyncio.sleep(1); r3 = await rate('房主點到別的視窗', b, a, 4); await a('Target.closeTarget', targetId=w); await a.js("window.dispatchEvent(new FocusEvent('focus'));document.querySelector('#unity').focus();1"); await asyncio.sleep(1)
        r4 = await rate('房主回來', b, a, 3)
        t = (await b('Target.createTarget', url='about:blank'))['targetId']; await b('Target.activateTarget', targetId=t); await asyncio.sleep(1); r5 = await rate('朋友切走，房主還收得到', a, b, 5); await b('Target.closeTarget', targetId=t)
        st = [await x.js('minguoNet.state()') for x in (a, b)]; print('連線', st)
        for n, r, z in (('切分頁', r1, base), ('離開一陣子', r2, base), ('點別的視窗', r3, base), ('回來', r4, base), ('朋友切走', r5, h0)):
            good = z > 0 and r > z * .5; ok &= good; print('PASS' if good else 'FAIL', n, f'{r:.1f}/{z:.1f}')
        print('RESULT', 'OK' if ok else 'BAD')
    finally: await b.close() if hasattr(b, 'p') else None; await a.close()
asyncio.run(asyncio.wait_for(main(), 110))
