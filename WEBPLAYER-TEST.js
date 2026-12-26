"use strict";
// Browser state test with a mock iframe, never connects to YouTube.
const vm=require("vm"),fs=require("fs"),assert=require("assert");
const script=fs.readFileSync(__dirname+"/YouTube-Player/player.js","utf8");
const videoA="abcdefghijk",videoB="lmnopqrstuv";
const token="a".repeat(48),timerQueue=[],responses=[],reports=[],external=[],el={},events={};
let playerOptions,player,observer,hidden=false;
function node(id){return el[id]||(el[id]={textContent:"",clientWidth:500,clientHeight:280,handlers:{},addEventListener(k,f){this.handlers[k]=f;}});}
const document={get visibilityState(){return hidden?"hidden":"visible";},getElementById(id){return id==="yt-api"?(external.length?external[0]:null):node(id);},createElement(){return {};},head:{appendChild(n){external.push(n);}},addEventListener(k,f){events[k]=f;}};
const calls=[];
class FakePlayer{
 constructor(id,options){playerOptions=options;player=this;this.st=2;this.idx=0;}
 cuePlaylist(sel){calls.push(["cue",sel.list]);}
 getPlaylist(){return [videoA,videoB];}
 getPlaylistIndex(){return this.idx;}
 getVideoUrl(){return "https://www.youtube.com/watch?v="+this.getPlaylist()[this.idx];}
 getPlayerState(){return this.st;}
 getCurrentTime(){return 20;}getDuration(){return 90;}
 playVideo(){this.st=1;calls.push(["play"]);}
 pauseVideo(){this.st=2;calls.push(["pause"]);}
 playVideoAt(i){this.idx=i;this.st=1;calls.push(["select",i]);}
 nextVideo(){calls.push(["next"]);}previousVideo(){calls.push(["previous"]);}
 setShuffle(on){calls.push(["shuffle",on]);}setLoop(on){calls.push(["loop",on]);}
}
const memory={};const context={document,location:{hash:"#"+token,pathname:"/player",origin:"http://127.0.0.1:47672"},history:{replaceState(){}},sessionStorage:{getItem:k=>memory[k]||null,setItem:(k,v)=>memory[k]=v},crypto:require("crypto").webcrypto,URL,AbortController,YT:{Player:FakePlayer},IntersectionObserver:class{constructor(fn){observer=fn;}observe(){}},addEventListener(k,f){events[k]=f;},setTimeout(fn,delay){const job={fn,delay,cancelled:false};timerQueue.push(job);return job;},clearTimeout(job){job.cancelled=true;},fetch:async(url,options)=>{assert.equal(url,"/exchange");assert.equal(options.headers["X-TouchDeck-Player"],token);reports.push(JSON.parse(options.body));const response=responses.shift()||{selection:{kind:"playlist",id:"PLtestqueue"}};return {status:response.status||200,ok:!response.status,json:async()=>response};},console};
context.window=context;
const flush=()=>new Promise(resolve=>setImmediate(resolve));
async function tick(response){responses.push(response||{});await flush();const job=timerQueue.find(entry=>entry.delay===750&&!entry.cancelled&&!entry.used);assert(job,"poll timer");job.used=true;job.fn();await flush();}
(async()=>{
 vm.runInNewContext(script,context);
 await flush();
 assert(playerOptions,"Player created");assert.equal(playerOptions.playerVars.autoplay,0);assert.equal(playerOptions.playerVars.origin,context.location.origin);
 assert.equal(external[0].src,"https://www.youtube.com/iframe_api");
 observer([{isIntersecting:true,intersectionRatio:1}]);playerOptions.events.onReady();assert.equal(calls[0][0],"cue");
 await tick({command:{id:"select-1",action:"select",index:1,video:videoB}});
 assert(calls.some(entry=>entry[0]==="select"&&entry[1]===1));assert.equal(player.idx,1);
 await tick({command:{id:"mismatch",action:"select",index:0,video:videoB}});
 assert.equal(player.idx,1);
 await tick({command:{id:"loop-1",action:"loop"}});
 assert(calls.some(entry=>entry[0]==="loop"&&entry[1]===true));
 hidden=true;events.visibilitychange();assert.equal(player.st,2);assert(calls.some(entry=>entry[0]==="pause"));
 await tick({command:{id:"hidden-1",action:"toggle"}});assert.equal(player.st,2);
 hidden=false;observer([{isIntersecting:true,intersectionRatio:1}]);await tick({command:{id:"toggle-2",action:"toggle"}});assert.equal(player.st,1);
 await tick({status:401});assert.equal(player.st,2);
 assert(reports.some(report=>report.tracks.length===2&&report.ready===true));
 console.log("Webplayer mock: playlist cue, select + stale-index guard, loop, hidden pause, resume, unauthorized disconnect and token header OK.");
})().catch(err=>{console.error(err);process.exit(1);});
