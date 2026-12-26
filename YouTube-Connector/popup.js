"use strict";
const code=document.getElementById("code"),state=document.getElementById("state");
chrome.storage.local.get("token").then(s=>{if(s.token)state.textContent="Code gespeichert. YouTube-Tab öffnen oder neu laden.";});
document.getElementById("save").addEventListener("click",async()=>{
 const token=code.value.trim().toLowerCase();
 if(!/^[a-f0-9]{48}$/.test(token)){state.textContent="Bitte gültigen Code aus TouchDeck einfügen.";return;}
 await chrome.storage.local.set({token});code.value="";state.textContent="Code gespeichert. YouTube-Tab neu laden.";
});
document.getElementById("clear").addEventListener("click",async()=>{await chrome.storage.local.remove("token");code.value="";state.textContent="Verbindung getrennt.";});
