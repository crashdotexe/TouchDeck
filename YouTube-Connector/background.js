"use strict";
const endpoint="http://127.0.0.1:47671/exchange";
const tokenRE=/^[a-f0-9]{48}$/i;
let pairingPromise;
async function pairing(){
  if(!pairingPromise) pairingPromise=(async()=>{
    const s=await chrome.storage.local.get(["token","clientId"]);
    let id=s.clientId;
    if(!/^[a-f0-9-]{36}$/i.test(id||"")){id=crypto.randomUUID();await chrome.storage.local.set({clientId:id});}
    return {token:s.token||"",id};
  })();
  return await pairingPromise;
}
chrome.storage.onChanged.addListener((changes,area)=>{if(area==="local"&&(changes.token||changes.clientId))pairingPromise=null;});
function allowedSender(sender){
  if(!sender.tab||!Number.isInteger(sender.tab.id)||sender.frameId!==0)return false;
  try{return ["https://www.youtube.com","https://music.youtube.com"].includes(new URL(sender.url).origin);}catch{return false;}
}
chrome.runtime.onMessage.addListener((message,sender,sendResponse)=>{
  if(message?.type!=="touchdeck-report"||!allowedSender(sender))return false;
  (async()=>{
    try{
      const {token,id}=await pairing();
      if(!tokenRE.test(token)){sendResponse({ok:false,reason:"Nicht gekoppelt"});return;}
      const body={...message.report,Source:id+":"+sender.tab.id};
      const abort=new AbortController();const timeout=setTimeout(()=>abort.abort(),1900);
      try{
        const res=await fetch(endpoint,{method:"POST",headers:{"Content-Type":"application/json","X-TouchDeck-Token":token},body:JSON.stringify(body),cache:"no-store",credentials:"omit",signal:abort.signal});
        if(!res.ok){sendResponse({ok:false,reason:res.status===401?"Code ungültig":"TouchDeck nicht verfügbar"});return;}
        const response=await res.json();sendResponse({ok:true,command:response.Command||null});
      }finally{clearTimeout(timeout);}
    }catch{sendResponse({ok:false,reason:"TouchDeck nicht erreichbar"});}
  })();
  return true;
});
