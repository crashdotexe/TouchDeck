"use strict";
const code=document.getElementById("code"),state=document.getElementById("state");
chrome.storage.local.get("token").then(s=>{if(s.token)state.textContent="Code saved. Open or reload the YouTube tab.";});
document.getElementById("save").addEventListener("click",async()=>{
 const token=code.value.trim().toLowerCase();
 if(!/^[a-f0-9]{48}$/.test(token)){state.textContent="Paste a valid code from TouchDeck.";return;}
 await chrome.storage.local.set({token});code.value="";state.textContent="Code saved. Reload the YouTube tab.";
});
document.getElementById("clear").addEventListener("click",async()=>{await chrome.storage.local.remove("token");code.value="";state.textContent="Disconnected.";});
