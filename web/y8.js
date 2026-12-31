// Y8 專用：接上 Y8 的程式、廣告、靜音。編號在 Y8 後台「SDK Initialization」，由 y8.ps1 填入；沒有編號時遊戲照玩，只是沒有廣告。
(()=>{
const APP='__APP__',GAME='__GAME__';
window.minguoPortal='y8';
let sdk=null,busy=false,last=0;
// 遊戲的聲音都先經過一個音量鈕，切走或看廣告時轉到零。不能用 suspend：遊戲會一直等音效系統，整頁凍住
const knobs=new Set();window.minguoVol=()=>[...knobs].map(g=>g.gain.value);
for(const n of['AudioContext','webkitAudioContext']){const A=window[n];if(!A)continue;window[n]=class extends A{get destination(){const d=super.destination;if(!this.knob){const g=this.knob=this.createGain();g.connect(d);Object.defineProperty(g,'maxChannelCount',{get:()=>d.maxChannelCount});knobs.add(g);hush()}return this.knob}}}
let away=false;const hush=()=>{const off=window.minguoHold||away||document.hidden;for(const g of knobs)g.gain.value=off?0:1};
document.addEventListener('visibilitychange',hush);addEventListener('blur',()=>{away=true;hush()});addEventListener('focus',()=>{away=false;hush()});
const hold=on=>{clearTimeout(last);window.minguoHold=on;if(on){if(document.pointerLockElement)document.exitPointerLock();last=setTimeout(()=>hold(false),120000)}hush()};      // 廣告出錯沒有通知結束時，兩分鐘後自己放開
window.minguoBreak=name=>{
  if(!sdk||!GAME||busy)return;busy=true;const end=()=>{busy=false;if(window.minguoHold)hold(false)};
  try{Promise.resolve(sdk.showAd({type:name==='start'?'start':'next',name:name==='start'?'start-game':name,beforeAd:()=>hold(true),afterAd:()=>hold(false),adBreakDone:end})).catch(end)}catch(e){end()}
  setTimeout(()=>{if(!window.minguoHold)busy=false},15000);
};
if(APP){
  addEventListener('y8sdk.ready',()=>{if(sdk)return;try{const s=y8.sdk();s.init({appId:APP,autoLogin:false},GAME?{gameId:GAME}:undefined);sdk=s;
    if(s.getPlatformLocale)s.getPlatformLocale().then(l=>{let kept=null;try{kept=localStorage.getItem('minguo-lang')}catch(e){}if(!kept&&l&&l!=='en'&&TEXT[l]){langId=l;const p=document.querySelector('#lang');if(p)p.value=l;paint()}}).catch(()=>{})}catch(e){console.warn('Y8',e)}});
  if(window.y8&&window.y8.emitReadyEvent)window.y8.emitReadyEvent();
}
})();
