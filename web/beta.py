# 測試者專用下載頁：把 Windows 版壓成 zip、切段、AES-GCM 加密，放進網站的 beta 資料夾。
# 網站儲存庫是公開的，所以檔案一定要加密；鑰匙只放在給測試者的連結（# 後面，瀏覽器不會送出去），存在本機的 KEY 檔，不進版本庫。
# 用法：python beta.py 遊戲資料夾 網站資料夾 鑰匙檔 [new]    最後加 new 會換一把新鑰匙，舊連結立刻失效。
import sys, os, io, glob, json, time, base64, zipfile, datetime
from cryptography.hazmat.primitives.ciphers.aead import AESGCM
game, site, keyfile = sys.argv[1:4]; here = os.path.dirname(os.path.abspath(__file__)); out = os.path.join(site, 'beta'); os.makedirs(out, exist_ok=True)
if len(sys.argv) > 4 or not os.path.exists(keyfile): open(keyfile, 'w').write(base64.urlsafe_b64encode(os.urandom(16)).decode().rstrip('='))
key = open(keyfile).read().strip(); aes = AESGCM(base64.urlsafe_b64decode(key + '==')); SKIP = ('MinguoRider_BackUpThisFolder_ButDontShipItWithYourGame', 'MinguoRider_BurstDebugInformation_DoNotShip')
tmp = keyfile + '.zip'
with zipfile.ZipFile(tmp, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for d, ds, fs in os.walk(game):
        if d == game: ds[:] = [x for x in ds if x not in SKIP and not x.startswith('test')]
        for f in fs:
            if f.endswith(('.log', '.pdb')) or d == game and f.endswith(('.txt', '.png', '.jpg')): continue
            p = os.path.join(d, f); z.write(p, 'MinguoRider/' + os.path.relpath(p, game).replace('\\', '/'))
for f in glob.glob(out + '/*'): os.remove(f)
stamp = time.strftime('%Y%m%d%H%M'); files = []; total = 0; size = os.path.getsize(tmp)
with open(tmp, 'rb') as s:
    while True:
        b = s.read(48 * 1024 * 1024)
        if not b: break
        iv = os.urandom(12); c = iv + aes.encrypt(iv, b, None); n = f'{stamp}_{len(files):02}.bin'; open(os.path.join(out, n), 'wb').write(c); files.append(dict(url=n, size=len(c))); total += len(c)
h = open(os.path.join(here, 'beta.html'), encoding='utf-8').read()
for a, b in (('__FILES__', json.dumps(files)), ('__SIZE__', str(total)), ('__MB__', str(round(size / 1048576))), ('__DATE__', datetime.date.today().isoformat())): h = h.replace(a, b)
open(os.path.join(out, 'index.html'), 'w', encoding='utf-8', newline='\n').write(h); print(len(files), '段', round(size / 1048576), 'MB')
