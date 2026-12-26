"use strict";
const vm=require("node:vm"),fs=require("node:fs"),assert=require("node:assert/strict"),path=require("node:path");
const root=path.join(__dirname,"YouTube-Connector");
const wait=()=>new Promise(resolve=>setImmediate(resolve));
function el(value=""){
 return {textContent:value,isConnected:true,disabled:false,clicked:0,classList:{contains:()=>false},getClientRects:()=>[1],
   hasAttribute:()=>false,getAttribute:()=>null,querySelector:()=>null,click(){this.clicked++;}};
}
async function testContent(music){
 const title=music?".song-title":"#video-title";
 const artist=music?".byline":"#byline";
 const selector=music?"ytmusic-player-queue-item":"ytd-playlist-panel-video-renderer";
 const t1=el(),t2=el(),a1=el(),a2=el(),title1=el("Test Alpha"),title2=el("Test Beta");
 a1.getAttribute=n=>n==="href"?"/watch?v=demoA&list=P":null;
 a2.getAttribute=n=>n==="href"?"/watch?v=demoB&list=P":null;
 for(const [row,anchor,name] of [[t1,a1,title1],[t2,a2,title2]]){
  row.querySelector=s=>s===title?name:s===artist?el("Test Artist"):s==='a[href*="watch?v="]'?anchor:null;
 }
 t1.hasAttribute=s=>s==="selected";
 const video={paused:false,ended:false,pause(){this.paused=true;},play(){this.paused=false;return Promise.resolve();}};
 const reports=[];let interval;
 const ctx={location:{hostname:music?"music.youtube.com":"www.youtube.com",href:"https://"+(music?"music":"www")+".youtube.com/watch?v=demoA"},
  document:{querySelector:s=>s==="video.html5-main-video"?video:null,querySelectorAll:s=>s===selector?[t1,t2]:[],visibilityState:"visible",addEventListener(){}},
  getComputedStyle:()=>({visibility:"visible"}),setInterval:f=>{interval=f;},setTimeout,clearTimeout,
  chrome:{runtime:{sendMessage:async msg=>{
   reports.push(JSON.parse(JSON.stringify(msg.report)));
   if(reports.length===1)return {ok:true,command:{Id:"one",Action:"select",Key:msg.report.Tracks[1].Key}};
   if(reports.length===2)return {ok:true,command:{Id:"two",Action:"toggle",Key:""}};
   return {ok:true,command:{Id:"two",Action:"toggle",Key:""}};
  }}},console};
 vm.runInNewContext(fs.readFileSync(path.join(root,"content.js"),"utf8"),ctx);
 await wait();await wait();
 assert.equal(reports[0].Tracks.length,2);
 assert.equal(reports[0].Tracks[1].Title,"Test Beta");
 assert.equal(reports[0].Tracks[0].Current,true);
 assert.equal((music?title2:a2).clicked,1);
 interval();await wait();await wait();
 assert.equal(reports[1].Ack,"one");assert.equal(video.paused,true);
 interval();await wait();await wait();
 assert.equal(reports[2].Ack,"two");assert.equal(video.paused,true);
 console.log((music?"YouTube Music":"YouTube")+": mock queue, track selection, toggle and command dedup OK");
}
async function testBackground(){
 let listener;const calls=[];const token="a".repeat(48);
 const ctx={chrome:{storage:{local:{get:async()=>({token,clientId:"00000000-0000-4000-8000-000000000001"}),set:async()=>{}},onChanged:{addListener(){}}},runtime:{onMessage:{addListener:f=>listener=f}}},
  crypto:require("node:crypto").webcrypto,URL,AbortController,setTimeout,clearTimeout,fetch:async(url,options)=>{calls.push({url,options});return {ok:true,json:async()=>({Command:{Id:"abc",Action:"toggle",Key:""}})};}};
 vm.runInNewContext(fs.readFileSync(path.join(root,"background.js"),"utf8"),ctx);
 assert.equal(listener({type:"touchdeck-report",report:{}},{tab:{id:5},frameId:0,url:"https://example.invalid"},()=>{}),false);
 const response=await new Promise(resolve=>assert.equal(listener({type:"touchdeck-report",report:{Site:"YouTube"}},{tab:{id:5},frameId:0,url:"https://www.youtube.com/watch?v=demo"},resolve),true));
 assert.equal(response.ok,true);assert.equal(calls[0].url,"http://127.0.0.1:47671/exchange");assert.equal(calls[0].options.headers["X-TouchDeck-Token"],token);
 assert.equal(JSON.parse(calls[0].options.body).Source,"00000000-0000-4000-8000-000000000001:5");
 console.log("Background: sender allowlist, local endpoint, pairing token and command relay OK");
}
(async()=>{await testContent(false);await testContent(true);await testBackground();})().catch(e=>{console.error(e);process.exitCode=1;});
