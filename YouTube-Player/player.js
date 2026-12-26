"use strict";
(() => {
  const ui = {surface:document.getElementById("surface"), status:document.getElementById("status"), toggle:document.getElementById("toggle"), prev:document.getElementById("previous"), next:document.getElementById("next"), link:document.getElementById("openYoutube")};
  const tokenPattern = /^[a-f0-9]{48}$/;
  const idPattern = /^[a-zA-Z0-9_-]{11}$/;
  let token=location.hash.slice(1);
  try {
    if(tokenPattern.test(token)){sessionStorage.setItem("tdPlayerToken",token);history.replaceState(null,"",location.pathname);}
    else token=sessionStorage.getItem("tdPlayerToken")||"";
  } catch(_) {}
  function randomId(){const bytes=new Uint8Array(12);crypto.getRandomValues(bytes);return Array.from(bytes,b=>b.toString(16).padStart(2,"0")).join("");}
  let source=randomId();try{const oldSource=sessionStorage.getItem("tdPlayerSource:"+token);if(oldSource&&/^[a-f0-9]{24}$/.test(oldSource))source=oldSource;else sessionStorage.setItem("tdPlayerSource:"+token,source);}catch(_){}
  let player=null,ready=false,selection=null,feedback="",ack="",visibleInViewport=false,stopped=false,polling=false,failures=0,shuffle=false,loop=false;
  const apiStates={playing:1,paused:2};
  function show(message){feedback=message;ui.status.textContent=message;}
  function visible(){return document.visibilityState==="visible"&&visibleInViewport&&ui.surface.clientWidth>=200&&ui.surface.clientHeight>=200;}
  function call(method,fallback,...args){try{return player&&typeof player[method]==="function"?player[method](...args):fallback;}catch(_){return fallback;}}
  function pauseHidden(){if(!visible()&&ready&&call("getPlayerState",-1)===apiStates.playing){call("pauseVideo",null);show("Player ausgeblendet – Wiedergabe pausiert. Fenster sichtbar machen.");}}
  if(typeof IntersectionObserver==="function"){
    const observer=new IntersectionObserver(entries=>{visibleInViewport=entries.some(e=>e.isIntersecting&&e.intersectionRatio>=.5);pauseHidden();},{threshold:[0,.5,1]});observer.observe(ui.surface);
  } else {visibleInViewport=true;}
  document.addEventListener("visibilitychange",pauseHidden);
  window.addEventListener("pagehide",()=>{call("pauseVideo",null);});
  function report(){
    const raw=ready?call("getPlaylist",[]):[];
    let tracks=Array.isArray(raw)?raw.filter(id=>typeof id==="string"&&idPattern.test(id)).slice(0,500):[];
    const rawIndex=ready?call("getPlaylistIndex",-1):-1;const index=Number.isInteger(rawIndex)?rawIndex:-1;
    const url=ready?call("getVideoUrl",""):"";
    let video="";
    try {const parsed=new URL(url);const value=parsed.searchParams.get("v")||"";if(idPattern.test(value))video=value;}catch(_){}
    if(!video&&index>=0&&tracks[index])video=tracks[index];
    if(!tracks.length&&video)tracks=[video];
    const state=ready?call("getPlayerState",-1):-1;
    ui.toggle.textContent=state===apiStates.playing?"Ⅱ Pause":"▶ Wiedergabe";
    return {source,ready,visible:visible(),playing:state===apiStates.playing,tracks,index:tracks.length===1&&index<0?0:index,video,position:ready?Number(call("getCurrentTime",0))||0:0,duration:ready?Number(call("getDuration",0))||0:0,shuffle,loop,feedback,ack};
  }
  function toggle(){if(!ready){show("Player wird geladen …");return;}if(call("getPlayerState",-1)===apiStates.playing)call("pauseVideo",null);else if(visible())call("playVideo",null);else show("Player muss sichtbar sein.");}
  function command(cmd){
    if(!cmd||typeof cmd.id!=="string"||cmd.id===ack)return;
    ack=cmd.id;
    if(!ready){show("Player noch nicht bereit.");return;}
    if(cmd.action==="pause"){call("pauseVideo",null);return;}
    if(cmd.action==="toggle"){toggle();return;}
    if(cmd.action==="shuffle"){shuffle=!shuffle;call("setShuffle",null,shuffle);show(shuffle?"Zufall aktiviert":"Zufall deaktiviert");return;}
    if(cmd.action==="loop"){loop=!loop;call("setLoop",null,loop);show(loop?"Wiederholen aktiviert":"Wiederholen deaktiviert");return;}
    if(!visible()){show("Playerfenster sichtbar machen.");return;}
    if(cmd.action==="previous")call("previousVideo",null);
    if(cmd.action==="next")call("nextVideo",null);
    if(cmd.action==="select"&&Number.isInteger(cmd.index)&&cmd.index>=0){
      const ids=call("getPlaylist",[]);
      if(Array.isArray(ids)&&cmd.index<ids.length&&ids[cmd.index]===cmd.video)call("playVideoAt",null,cmd.index);
      else if(cmd.index===0&&idPattern.test(cmd.video)&&(!Array.isArray(ids)||!ids.length))call("playVideo",null);
      else show("Playlist wurde aktualisiert. Bitte Titel erneut wählen.");
    }
  }
  function onError(event){
    const labels={2:"Ungültiger Video- oder Playlist-Link.",5:"YouTube-Player konnte das Video nicht laden.",100:"Video nicht verfügbar oder privat.",101:"Dieses Video darf nicht eingebettet werden.",150:"Dieses Video darf nicht eingebettet werden.",153:"YouTube blockiert die Einbettung (Client-/Referer-Prüfung)."};
    show(labels[event.data]||("YouTube meldet Fehler "+event.data+"."));
  }
  function loadApi(){
    if(!selection||player||stopped)return;
    if(!window.YT||typeof YT.Player!=="function")return;
    const vars={autoplay:0,controls:1,playsinline:1,enablejsapi:1,origin:location.origin,rel:0};
    if(selection.kind==="playlist"){vars.listType="playlist";vars.list=selection.id;}
    const options={width:"100%",height:"100%",playerVars:vars,events:{
      onReady:()=>{ready=true;if(selection.kind==="playlist"){call("cuePlaylist",null,{listType:"playlist",list:selection.id});}else call("cueVideoById",null,selection.id);show("Bereit – bei Bedarf zuerst im Browser auf Wiedergabe drücken.");},
      onStateChange:e=>{if(e.data===apiStates.playing){if(!visible()){pauseHidden();return;}show("Wiedergabe");}else if(e.data===apiStates.paused&&visible())show("Pausiert");},
      onError,
      onAutoplayBlocked:()=>show("Browser blockiert automatischen Start. Einmal direkt im Player ▶ drücken.")
    }};
    if(selection.kind==="video")options.videoId=selection.id;
    player=new YT.Player("player",options);
  }
  window.onYouTubeIframeAPIReady=loadApi;
  function addApi(){
    if(document.getElementById("yt-api"))return;
    const script=document.createElement("script");script.id="yt-api";script.src="https://www.youtube.com/iframe_api";script.onerror=()=>show("YouTube API konnte nicht geladen werden. Internetverbindung prüfen.");document.head.appendChild(script);
  }
  async function exchange(){
    if(stopped||polling)return;polling=true;
    let deadline=null;try{
      const controller=new AbortController();deadline=setTimeout(()=>controller.abort(),2200);
      const data=await fetch("/exchange",{method:"POST",headers:{"Content-Type":"application/json","X-TouchDeck-Player":token},body:JSON.stringify(report()),cache:"no-store",signal:controller.signal});
      if(data.status===401||data.status===409){stopped=true;call("pauseVideo",null);show("Verbindung beendet. Player aus TouchDeck neu öffnen.");return;}
      if(!data.ok)throw Error("Verbindung fehlgeschlagen.");
      const result=await data.json();
      failures=0;
      if(!selection&&result.selection){selection=result.selection;const target=new URL(selection.kind==="playlist"?"https://www.youtube.com/playlist":"https://www.youtube.com/watch");target.searchParams.set(selection.kind==="playlist"?"list":"v",selection.id);ui.link.href=target.href;addApi();loadApi();}
      if(result.command)command(result.command);
      pauseHidden();
    } catch(_) {
      failures++;
      if(failures>=4){call("pauseVideo",null);show("TouchDeck nicht erreichbar – Player pausiert.");}
    } finally {if(deadline!==null)clearTimeout(deadline);polling=false;if(!stopped)setTimeout(exchange,750);}
  }
  ui.toggle.addEventListener("click",toggle);
  ui.prev.addEventListener("click",()=>{if(ready&&visible())call("previousVideo",null);});
  ui.next.addEventListener("click",()=>{if(ready&&visible())call("nextVideo",null);});
  if(!tokenPattern.test(token)){show("Player über TouchDeck öffnen. Kein Kopplungscode erforderlich.");return;}
  exchange();
})();
