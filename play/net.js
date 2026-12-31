// 房號連線：借 PeerJS 的公用伺服器互相找到對方，之後兩個瀏覽器直接對傳，遊戲資料不經過任何伺服器。
(()=>{
const ABC='ABCDEFGHJKMNPQRSTUVWXYZ23456789',PRE='minguo-rider-',SERVER='wss://0.peerjs.com/peerjs?key=peerjs&version=1.5.4',ICE={iceServers:[{urls:['stun:stun.l.google.com:19302','stun:stun.cloudflare.com:3478']}]},MAX=65536;
const local=location.hostname==='localhost',query=new URLSearchParams(location.search),clean=s=>(s||'').toUpperCase().replace(/[^A-Z0-9]/g,'').slice(0,6);
const rnd=n=>Array.from(crypto.getRandomValues(new Uint8Array(n)),b=>ABC[b%ABC.length]).join('');
let ws=null,me='',token='',role='',state='',code='',next=1,beat=0,tries=0,again=0,limit=0,serial=0,redo=0,since=0,left=0,free=null;const peers=new Map(),inbox=[];
// 房號記在這台裝置上：房主離開再回來，還是同一間房。同時開兩個分頁時，第二個分頁另外抽一個號碼
const keep=(k,v)=>{try{if(v===undefined)return JSON.parse(localStorage.getItem(k)||'null');localStorage.setItem(k,JSON.stringify(v))}catch(e){}return null};
const mine=()=>{let r=keep('minguo-room');if(!r||!/^[A-Z0-9]{6}$/.test(r.code)||!r.token)keep('minguo-room',r={code:rnd(6),token:rnd(12)});return r};
const claim=c=>new Promise(ok=>{if(!navigator.locks)return ok(true);navigator.locks.request('minguo-room-'+c,{ifAvailable:true},l=>{ok(!!l);return l?new Promise(x=>free=x):null}).catch(()=>ok(true))});
const link=()=>location.origin+location.pathname+'?room='+code;
const signal=(type,dst,payload)=>{if(ws&&ws.readyState===1)ws.send(JSON.stringify({type,dst,payload}))};
const by=(src,c)=>[...peers.values()].find(p=>p.src===src&&p.conn===c);

function open(){
  clearTimeout(again);const s=ws=new WebSocket(`${SERVER}&id=${me}&token=${token}`);
  s.onmessage=e=>{if(s!==ws)return;let m;try{m=JSON.parse(e.data)}catch(x){return}handle(m)};
  s.onclose=()=>{if(s!==ws||!role)return;ws=null;if(role==='guest'&&state==='joined')return;if(++tries>5&&!state.startsWith('open')){fail('net');return}again=setTimeout(open,Math.min(20000,1000*tries))};
}
function handle(m){
  const d=m.payload||{};
  if(m.type==='OPEN'){tries=0;clearInterval(beat);beat=setInterval(()=>signal('HEARTBEAT'),5000);if(role==='host')state='open:'+code;else{since=since||Date.now();dial()}}
  else if(m.type==='ID-TAKEN'){const s=ws;ws=null;s.close();if(role==='host'&&!state.startsWith('open')){code=rnd(6);me=PRE+code;open()}else if(role==='host')again=setTimeout(open,5000);else fail('net')}
  else if(m.type==='ERROR'||m.type==='INVALID-KEY')fail('net');
  else if(m.type==='EXPIRE'){if(role==='guest'&&state.startsWith('joining')&&by(m.src,d.connectionId||[...peers.values()][0]?.conn))wait()}
  else if(m.type==='OFFER'&&role==='host'&&d.sdp){if([...peers.values()].filter(p=>!p.up).length>6)return;const p=peer(m.src,String(d.connectionId));p.pc.ondatachannel=e=>channel(p,e.channel);
    p.late=setTimeout(()=>{if(!p.up)drop(p)},25000);p.pc.setRemoteDescription(d.sdp).then(()=>{flush(p);return p.pc.createAnswer()}).then(a=>p.pc.setLocalDescription(a)).then(()=>signal('ANSWER',p.src,{type:'data',connectionId:p.conn,sdp:p.pc.localDescription})).catch(()=>drop(p))}
  else if(m.type==='ANSWER'&&role==='guest'&&d.sdp){const p=by(m.src,d.connectionId);if(p)p.pc.setRemoteDescription(d.sdp).then(()=>flush(p)).catch(()=>fail('path'))}
  else if(m.type==='CANDIDATE'&&d.candidate){const p=by(m.src,d.connectionId);if(!p)return;if(p.pc.remoteDescription)p.pc.addIceCandidate(d.candidate).catch(()=>{});else if(p.wait.length<60)p.wait.push(d.candidate)}
}
// 房主可能剛好切出去貼連結：每隔幾秒再敲一次門，一分半鐘都沒人應才放棄
function wait(){clearTimeout(limit);for(const p of [...peers.values()])drop(p);if(Date.now()-since>90000){fail('none');return}state='joining:wait';clearTimeout(redo);redo=setTimeout(()=>{if(role!=='guest')return;if(ws&&ws.readyState===1)dial();else if(!ws){clearTimeout(again);open()}},2500)}
function flush(p){for(const c of p.wait.splice(0))p.pc.addIceCandidate(c).catch(()=>{})}
function peer(src,conn){
  const p={id:next++,src,conn,pc:new RTCPeerConnection(ICE),ch:null,wait:[],up:false,dead:false,late:0};peers.set(p.id,p);
  p.pc.onicecandidate=e=>{if(e.candidate)signal('CANDIDATE',src,{type:'data',connectionId:conn,candidate:e.candidate})};
  p.pc.onconnectionstatechange=()=>{if(p.pc.connectionState==='failed'){if(role==='guest'&&!p.up)lost();else drop(p)}};
  return p;
}
// 第一次打洞沒成功很常見，再試一次才說連不起來
let holes=0;function lost(){if(++holes>2){fail('path');return}clearTimeout(limit);for(const p of [...peers.values()])drop(p);clearTimeout(redo);redo=setTimeout(()=>{if(role==='guest'&&ws&&ws.readyState===1)dial()},800)}
function channel(p,ch){
  p.ch=ch;ch.binaryType='arraybuffer';
  const up=()=>{if(p.up||p.dead)return;p.up=true;clearTimeout(p.late);inbox.push([1,p.id,null]);if(role==='guest'){clearTimeout(limit);clearTimeout(redo);state='joined';keep('minguo-last',code);const s=ws;ws=null;clearInterval(beat);if(s)s.close()}};
  ch.onopen=up;if(ch.readyState==='open')up();ch.onclose=()=>drop(p);
  ch.onmessage=e=>{
    if(p.dead||!(e.data instanceof ArrayBuffer))return;const b=new Uint8Array(e.data);if(!b.length||b.length>MAX){drop(p);return}
    // 分頁在背景時沒有人來拿：位置和畫面這種只要最新的，舊的直接換掉
    if(b[0]===2||b[0]===12)for(let i=inbox.length-1;i>=0&&inbox[i][1]===p.id;i--){if(inbox[i][0]===2&&inbox[i][2][0]===b[0]){inbox[i][2]=b;return}if(inbox.length-i>40)break}
    if(inbox.length>4000){drop(p);return}inbox.push([2,p.id,b])};
}
function drop(p){if(p.dead)return;p.dead=true;clearTimeout(p.late);peers.delete(p.id);if(p.up)inbox.push([3,p.id,null]);setTimeout(()=>{try{p.pc.close()}catch(e){}},400)}
function dial(){if(peers.size)return;clearTimeout(limit);limit=setTimeout(()=>{if(role==='guest'&&state.startsWith('joining'))lost()},20000);const p=peer(PRE+code,'dc_'+rnd(10));channel(p,p.pc.createDataChannel('game',{ordered:true}));p.pc.createOffer().then(o=>p.pc.setLocalDescription(o)).then(()=>signal('OFFER',p.src,{type:'data',connectionId:p.conn,label:'game',reliable:true,serialization:'raw',sdp:p.pc.localDescription})).catch(()=>fail('path'))}
function fail(why){stop();state='err:'+why}
function stop(){role='';state='';since=holes=0;clearTimeout(redo);if(free){free();free=null}clearTimeout(again);clearTimeout(limit);clearInterval(beat);const s=ws;ws=null;if(s)s.close();for(const p of [...peers.values()])drop(p);inbox.length=0;tries=0}
function begin(what,c){
  stop();if(!window.RTCPeerConnection||!window.WebSocket){state='err:old';return}role=what==='host'?'host':'guest';token=rnd(12);code=what==='host'?'':clean(c);const n=++serial;
  if(what==='host'){state='opening';const r=mine(),fix=local&&clean(query.get('code'));claim(r.code).then(ok=>{if(n!==serial||role!=='host')return;if(fix)code=fix;else if(ok){code=r.code;token=r.token}else code=rnd(6);me=PRE+code;open()});return}else{if(code.length!==6){role='';state='err:none';return}me=PRE+'g-'+rnd(16);state='joining';limit=setTimeout(()=>{if(n===serial&&state==='joining')fail('net')},22000)}
  open();
}
async function copy(t,ask){try{await navigator.clipboard.writeText(t)}catch(e){window.prompt(ask,t)}}
addEventListener('pagehide',()=>stop());
// 手機切到別的 App 時配對連線會悄悄斷掉：回來就重新報到，房號不變，已經連上的朋友不受影響
const back=()=>{if(role!=='host'||!state.startsWith('open'))return;const s=ws;ws=null;if(s)s.close();clearTimeout(again);tries=0;open()};
document.addEventListener('visibilitychange',()=>{if(document.hidden)left=Date.now();else if(left&&Date.now()-left>8000)back()});addEventListener('online',back);
// 開著好友房時切到別的分頁、別的視窗，瀏覽器會停掉畫面更新，房主的世界一停大家都卡住。
// 背景計時器不會被停，用它接手推動遊戲；沒有連線的人照舊會停下來。手機把瀏覽器整個凍住時沒有辦法。
const live=()=>state==='joined'||state.startsWith('open:');
const raf=window.requestAnimationFrame.bind(window),caf=window.cancelAnimationFrame.bind(window),jobs=new Map();let job=0,drawn=0,clock=null;
const step=(id,t)=>{const j=jobs.get(id);if(!j)return;jobs.delete(id);j.f(t)};
// 平台版看廣告時（minguoHold）單人遊戲停住；好友房裡大家照樣繼續
const ask=id=>{const j=jobs.get(id);if(j)j.h=raf(t=>{if(window.minguoHold&&!live()){ask(id);return}drawn=performance.now();step(id,t)})};
window.requestAnimationFrame=f=>{const id=++job;jobs.set(id,{f,h:0});ask(id);return id};
window.cancelAnimationFrame=id=>{const j=jobs.get(id);if(j){caf(j.h);jobs.delete(id)}};
const push=()=>{if(!live()||!document.hidden&&performance.now()-drawn<400)return;for(const[id,j]of[...jobs]){caf(j.h);step(id,performance.now())}};
try{clock=new Worker(URL.createObjectURL(new Blob(['setInterval(()=>postMessage(0),33)'],{type:'text/javascript'})));clock.onmessage=push}catch(e){setInterval(push,33)}
window.minguoNet={
  state:()=>state,room:()=>clean(query.get('room')),last:()=>keep('minguo-last')||'',name:()=>{try{return localStorage.getItem('minguo-name')||''}catch(e){return ''}},
  go(what,arg){if(what==='host'||what==='join')begin(what,arg);else if(what==='stop')stop();else if(what==='fresh'){keep('minguo-room',{code:rnd(6),token:rnd(12)});begin('host')}else if(what==='drop'){const p=peers.get(+arg);if(p)drop(p)}else if(what==='name'){try{localStorage.setItem('minguo-name',arg)}catch(e){}}
    else if(what==='code')copy(code,arg);else if(what==='link')copy(link(),arg);else if(what==='share'){if(navigator.share)navigator.share({title:document.title,text:arg,url:link()}).catch(()=>{});else copy(link(),arg)}},
  canShare:()=>!!navigator.share,
  poll:()=>inbox.shift()||null,
  send(id,b){const p=peers.get(id);if(!p||!p.up)return;if(p.ch.readyState!=='open'||p.ch.bufferedAmount>2e6){drop(p);return}try{p.ch.send(b)}catch(e){drop(p)}}
};
})();
