"use strict";
(()=>{
 const music=location.hostname==="music.youtube.com";
 let busy=false,lastCommand="",ack="",feedback="",trackMap=new Map();
 let lastUrl=location.href;
 const query=(s,el=document)=>el.querySelector(s);
 const text=(el)=>String(el?.textContent||el?.getAttribute("title")||"").replace(/\s+/g," ").trim().slice(0,180);
 const visible=(el)=>!!(el&&el.getClientRects().length&&getComputedStyle(el).visibility!=="hidden");
 function firstText(el,selectors){
   for(const selector of selectors){const t=text(query(selector,el));if(t)return t;}
   return "";
 }
 function hash(s){let h=2166136261;for(let i=0;i<s.length;i++){h^=s.charCodeAt(i);h=Math.imul(h,16777619);}return (h>>>0).toString(16);}
 function player(){return query("video.html5-main-video")||query("video");}
 function gather(){
   const selectors=music?
     ['ytmusic-player-queue-item','ytmusic-playlist-shelf-renderer ytmusic-responsive-list-item-renderer','ytmusic-playlist-shelf-renderer ytmusic-two-row-item-renderer']:
     ['ytd-playlist-panel-video-renderer','ytd-playlist-video-renderer'];
   let nodes=[];
   for(const selector of selectors){nodes=Array.from(document.querySelectorAll(selector)).filter(visible);if(nodes.length)break;}
   const tracks=[],map=new Map(),duplicates=new Map();
   for(const el of nodes.slice(0,100)){
     const title=firstText(el,music?[".song-title","#song-title","yt-formatted-string.title","a.yt-simple-endpoint",".title"]:["#video-title","span#video-title"]);
     if(!title)continue;
     const artist=firstText(el,music?[".byline","#byline",".secondary-flex-columns","yt-formatted-string.secondary-text"]:["#byline","#channel-name",".ytd-channel-name"]);
     const anchor=query('a[href*="watch?v="]',el)||query("a#wc-endpoint",el);
     // Keep the command tied to this exact currently rendered title/link.
     const prefix=hash((anchor?.getAttribute("href")||"")+"|"+title+"|"+artist);
     const occurrence=(duplicates.get(prefix)||0)+1;duplicates.set(prefix,occurrence);
     const key=prefix+"-"+occurrence;
     const current=el.hasAttribute("selected")||el.hasAttribute("currently-playing")||el.getAttribute("aria-selected")==="true"||el.classList.contains("selected");
     const target=music?(query("ytmusic-play-button-renderer button",el)||query("ytmusic-play-button-renderer",el)||query(".song-title",el)||anchor||el):(anchor||query("#video-title",el)||el);
     tracks.push({Key:key,Title:title,Artist:artist,Current:current});map.set(key,target);
   }
   trackMap=map;return tracks;
 }
 function snapshot(){
   const video=player();
   const title=music?firstText(document,["ytmusic-player-bar .title","ytmusic-player-bar .song-title"]):firstText(document,["ytd-watch-metadata h1 yt-formatted-string","ytd-watch-metadata h1","#title h1"]);
   const artist=music?firstText(document,["ytmusic-player-bar .byline","ytmusic-player-bar .subtitle"]):firstText(document,["ytd-watch-metadata #channel-name","ytd-video-owner-renderer #channel-name"]);
   return {Site:music?"YouTube Music":"YouTube",Title:title,Artist:artist,Playing:!!(video&&!video.paused&&!video.ended),Visible:document.visibilityState==="visible",Tracks:gather(),Ack:ack,Feedback:feedback};
 }
 const button=(selectors)=>{for(const selector of selectors){const el=query(selector);if(el&&visible(el)&&!el.disabled&&el.getAttribute("aria-disabled")!=="true"){el.click();return true;}}return false;};
 async function execute(command){
   if(!command||typeof command.Id!=="string"||command.Id===lastCommand)return;
   lastCommand=command.Id;ack=command.Id;
   try{
     if(command.Action==="select"){
       gather();const target=trackMap.get(command.Key);
       if(!target||!target.isConnected)throw Error("Titel nicht mehr sichtbar – Playlist neu laden");
       target.click();feedback="Titelauswahl an Browser gesendet";
     }else if(command.Action==="toggle"){
       const v=player();if(!v)throw Error("Kein aktiver Browser-Player");
       if(v.paused){await Promise.race([v.play(),new Promise((resolve,reject)=>setTimeout(()=>reject(Error("Browser hat die Wiedergabe nicht bestätigt")),2400))]);}else v.pause();feedback="Wiedergabe umgeschaltet";
     }else if(command.Action==="next"||command.Action==="previous"){
       const next=command.Action==="next";
       const selectors=music?(next?["ytmusic-player-bar .next-button","ytmusic-player-bar #next-button"]:["ytmusic-player-bar .previous-button","ytmusic-player-bar #previous-button"]):(next?[".ytp-next-button"]:[".ytp-prev-button"]);
       if(!button(selectors)){
         const list=gather(),index=list.findIndex(t=>t.Current),wanted=index+(next?1:-1);
         if(index<0||wanted<0||wanted>=list.length)throw Error("Kein passender Titel in Warteschlange");
         const target=trackMap.get(list[wanted].Key);if(!target||!target.isConnected)throw Error("Titel nicht verfügbar");target.click();
       }
       feedback="Titelwechsel an Browser gesendet";
     }else throw Error("Unbekannter Befehl");
   }catch(e){feedback=String(e?.message||e).slice(0,180);}
 }
 async function poll(){
   if(busy)return;
   if(lastUrl!==location.href){lastUrl=location.href;feedback="";}
   busy=true;
   try{
     const report=snapshot();
     const response=await chrome.runtime.sendMessage({type:"touchdeck-report",report});
     if(response?.ok&&response.command)await execute(response.command);
   }catch{}finally{busy=false;}
 }
 setInterval(poll,1200);poll();
 document.addEventListener("visibilitychange",poll);
})();
