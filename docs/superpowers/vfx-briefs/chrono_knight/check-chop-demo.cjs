const fs=require('node:fs');
const path=require('node:path');
const {spawn}=require('node:child_process');
const chrome='C:/Program Files/Google/Chrome/Application/chrome.exe';
const folder=__dirname;
const proc=spawn(chrome,['--headless=new','--disable-gpu','--no-first-run','--no-default-browser-check','--remote-debugging-port=9327','--user-data-dir='+path.join(folder,'.demo-browser'),'about:blank'],{windowsHide:true,stdio:'ignore'});
let socket;
(async()=>{
 let tabs;
 for(let i=0;i<50;i++){try{tabs=await(await fetch('http://127.0.0.1:9327/json')).json();break;}catch{await new Promise(r=>setTimeout(r,200));}}
 if(!tabs)throw Error('Headless browser did not start');
 socket=new WebSocket(tabs.find(t=>t.type==='page').webSocketDebuggerUrl);
 await new Promise(r=>socket.addEventListener('open',r,{once:true}));
 let id=0;const pending=new Map();socket.addEventListener('message',e=>{const m=JSON.parse(e.data);if(pending.has(m.id)){const p=pending.get(m.id);pending.delete(m.id);m.error?p.reject(Error(JSON.stringify(m.error))):p.resolve(m.result);}});
 const cmd=(method,params={})=>new Promise((resolve,reject)=>{pending.set(++id,{resolve,reject});socket.send(JSON.stringify({id,method,params}));});
 await cmd('Page.enable');await cmd('Runtime.enable');await cmd('Emulation.setDeviceMetricsOverride',{width:880,height:680,deviceScaleFactor:1,mobile:false});
 await cmd('Page.navigate',{url:'file:///'+path.join(folder,'chrono-chop-test.html').replaceAll('\\','/')});
 for(let i=0;i<100;i++){const r=await cmd('Runtime.evaluate',{expression:'document.getElementById("chrono-chop-demo")?.dataset.ready || document.getElementById("chrono-chop-demo")?.dataset.error',returnByValue:true});if(r.result.value){if(r.result.value!=='true')throw Error(r.result.value);break;}await new Promise(r=>setTimeout(r,150));}
 const state=await cmd('Runtime.evaluate',{expression:'JSON.stringify({ready:document.getElementById("chrono-chop-demo").dataset,spine:typeof spine,animation:chronoDemo?.track.animation.name,duration:chronoDemo?.track.animation.duration,slots:chronoDemo.skeleton.slots.map(s=>({slot:s.data.name,attachment:s.attachment?.name,bone:s.bone.data.name,x:s.bone.worldX,y:s.bone.worldY}))})',returnByValue:true});console.log(state.result.value);
 const blade=await cmd('Runtime.evaluate',{expression:'JSON.stringify({samples:chronoDemo.bladeSamples.filter((_,i)=>i%10===0),contact:chronoDemo.contact})',returnByValue:true});console.log('blade',blade.result.value);
 for(const t of [.78,.80,.82,.84,.86,.88,.94]){
  await cmd('Runtime.evaluate',{expression:`chronoDemo.draw(${t})`});
  const shot=await cmd('Page.captureScreenshot',{format:'png'});fs.writeFileSync(path.join(folder,'demo-check-'+t+'.png'),Buffer.from(shot.data,'base64'));
 }
 const comparison=await cmd('Runtime.evaluate',{expression:`JSON.stringify(['heavy','blade','arc','off'].map(mode=>{document.querySelector('[data-vfx]').value=mode;document.querySelector('[data-vfx]').dispatchEvent(new Event('change'));chronoDemo.draw(.84);const a=chronoDemo.canvas.getContext('2d').getImageData(0,0,880,550).data;return a.reduce((x,y)=>x+y,0);}))`,returnByValue:true});
 if(new Set(JSON.parse(comparison.result.value)).size!==4) throw Error('Comparison modes did not render three distinct frames');
 console.log('Four distinct comparison frames');
 await cmd('Runtime.evaluate',{expression:"document.querySelector('[data-vfx]').value='blade'"});
 await cmd('Runtime.evaluate',{expression:'document.querySelector("[data-speed]").value="1";document.querySelector("[data-play]").click()'});
 await new Promise(r=>setTimeout(r,300));
 const playback=await cmd('Runtime.evaluate',{expression:'JSON.stringify({playing:document.querySelector("[data-play]").textContent,time:Number(document.querySelector("#chrono-time").value)})',returnByValue:true});console.log('playback',playback.result.value);
 const checks=await cmd('Runtime.evaluate',{expression:'document.querySelector("[data-vfx]").click(); document.querySelector("[data-echo]").click(); document.querySelector("[data-speed]").value="1"; document.querySelector("[data-floor]").value="light"; document.querySelector("[data-floor]").dispatchEvent(new Event("change")); JSON.stringify({vfx:document.querySelector("[data-vfx]").checked,echo:document.querySelector("[data-echo]").checked,time:document.querySelector("[data-time]").textContent})',returnByValue:true});console.log('controls',checks.result.value);
 await cmd('Emulation.setDeviceMetricsOverride',{width:320,height:620,deviceScaleFactor:1,mobile:false});
 const narrow=await cmd('Runtime.evaluate',{expression:'JSON.stringify({width:document.documentElement.clientWidth,content:document.documentElement.scrollWidth})',returnByValue:true});console.log('narrow',narrow.result.value);
 await cmd('Browser.close');
})().catch(e=>{console.error(e);process.exitCode=1;}).finally(()=>{socket?.close();proc.kill();});
