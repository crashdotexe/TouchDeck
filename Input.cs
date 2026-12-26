using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Diagnostics;
namespace TouchDeck {
internal static class Input {
 [StructLayout(LayoutKind.Sequential)] internal struct INPUT {public uint type;public UNION u;}
 [StructLayout(LayoutKind.Explicit)] internal struct UNION {[FieldOffset(0)]public KEYBDINPUT ki;[FieldOffset(0)]public MOUSEINPUT mi;}
 [StructLayout(LayoutKind.Sequential)] internal struct KEYBDINPUT {public ushort vk,scan;public uint flags,time; public UIntPtr extra;}
 [StructLayout(LayoutKind.Sequential)] internal struct MOUSEINPUT {public int dx,dy;public uint data,flags,time;public UIntPtr extra;}
 [DllImport("user32.dll",SetLastError=true)] static extern uint SendInput(uint count,INPUT[] data,int size);
 [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr handle,out uint pid);
 [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint threadId);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint MapVirtualKeyEx(uint key,uint mapType,IntPtr layout);
 internal static string ForegroundName(){return ProcessName(GetForegroundWindow());}
 internal static string ProcessName(IntPtr hwnd){try{uint pid;GetWindowThreadProcessId(hwnd,out pid);using(var p=Process.GetProcessById((int)pid))return p.ProcessName;}catch{return "";}}
 static INPUT Key(ushort vk,ushort scan,uint flags){return new INPUT{type=1,u=new UNION{ki=new KEYBDINPUT{vk=vk,scan=scan,flags=flags}}};}
 static void Send(params INPUT[] input){if(SendInput((uint)input.Length,input,Marshal.SizeOf(typeof(INPUT)))!=input.Length) throw new InvalidOperationException(Lang22.T("Windows hat die Eingabe blockiert (z. B. Administratorrechte)."));}
 static uint Extended(ushort k){return k==0x21||k==0x22||k==0x23||k==0x24||k==0x25||k==0x26||k==0x27||k==0x28||k==0x2d||k==0x2e||k==0x5b||k==0x5c||k==0xa3||k==0xa5||k==0x6f?1u:0u;}
 internal static void MediaKey(ushort vk){Send(Key(vk,0,Extended(vk)),Key(vk,0,Extended(vk)|2));}
 internal static ushort[] Parse(string combo){var ks=new List<ushort>();foreach(string input in (combo??"").Split('+')){string s=input.Trim();if(s.Length==0)throw new FormatException(Lang22.T("Leere Taste"));if(s.Equals("ctrl",StringComparison.OrdinalIgnoreCase)||s.Equals("strg",StringComparison.OrdinalIgnoreCase))s="ControlKey";else if(s.Equals("shift",StringComparison.OrdinalIgnoreCase)||s.Equals("umschalt",StringComparison.OrdinalIgnoreCase))s="ShiftKey";else if(s.Equals("alt",StringComparison.OrdinalIgnoreCase))s="Menu";else if(s.Equals("win",StringComparison.OrdinalIgnoreCase))s="LWin";else if(s.Equals("enter",StringComparison.OrdinalIgnoreCase))s="Return";else if(s.Equals("esc",StringComparison.OrdinalIgnoreCase))s="Escape";else if(s.Length==1&&char.IsDigit(s[0]))s="D"+s;
 Keys k;if(!Enum.TryParse<Keys>(s,true,out k)||((int)k)<=0||((int)k)>255)throw new FormatException(Lang22.T("Unbekannte Taste: ")+input);if(!ks.Contains((ushort)k))ks.Add((ushort)k);}
 return ks.ToArray();}
 internal static void Ensure(IntPtr target){if(target==IntPtr.Zero||GetForegroundWindow()!=target)throw new InvalidOperationException(Lang22.T("Fokus hat gewechselt; Makro wurde gestoppt."));}
 internal static void Wait(int ms,IntPtr target){ms=Math.Max(0,Math.Min(30000,ms));for(int done=0;done<ms;){Ensure(target);int part=Math.Min(50,ms-done);Thread.Sleep(part);done+=part;}Ensure(target);}
 // Standard Windows SendInput: use physical scan-code events for game
 // pages, without changing focus, installing drivers or bypassing input policy.
 internal static INPUT EncodeDown(ushort vk,uint mapped,bool scanMode){
  uint prefix=mapped>>8;ushort scan=(ushort)(mapped&0xff);
  // MAPVK_VK_TO_VSC_EX represents E0 extended keys in the high byte.
  // Some special keys (e.g. E1 Pause) require the normal virtual-key form.
  if(scanMode&&scan!=0&&(prefix==0||prefix==0xe0))return Key(0,scan,8u|(prefix==0xe0?1u:0u));
  return Key(vk,0,Extended(vk));
 }
 internal static INPUT EncodeUp(INPUT down){down.u.ki.flags|=2u;return down;}
 internal static INPUT[] DownChord(string combo,IntPtr target,bool scanMode=false){
  var keys=Parse(combo);var downs=new List<INPUT>();Ensure(target);
  uint pid;uint thread=GetWindowThreadProcessId(target,out pid);IntPtr layout=scanMode?GetKeyboardLayout(thread):IntPtr.Zero;
  try{
   foreach(var vk in keys){Ensure(target);uint mapped=scanMode?MapVirtualKeyEx(vk,4,layout):0;INPUT down=EncodeDown(vk,mapped,scanMode);Send(down);downs.Add(down);}
   return downs.ToArray();
  }catch{UpChord(downs.ToArray());throw;}
 }
 // Keep the precise encoding from key-down, even if the foreground window
 // or keyboard layout changes before release.
 internal static void UpChord(INPUT[] keys){if(keys==null)return;for(int i=keys.Length-1;i>=0;i--)try{Send(EncodeUp(keys[i]));}catch{}}
 internal static void Chord(string combo,int hold,IntPtr target,bool scanMode=false){INPUT[] downs=null;try{downs=DownChord(combo,target,scanMode);Wait(Math.Max(25,hold),target);}finally{UpChord(downs);}}
 internal static void Delay(int ms,CancellationToken cancel){ms=Math.Max(0,Math.Min(30000,ms));if(cancel.WaitHandle.WaitOne(ms))cancel.ThrowIfCancellationRequested();}
 internal static void Wait(int ms,IntPtr target,CancellationToken cancel){ms=Math.Max(0,Math.Min(30000,ms));for(int done=0;done<ms;){cancel.ThrowIfCancellationRequested();Ensure(target);int part=Math.Min(50,ms-done);Delay(part,cancel);done+=part;}cancel.ThrowIfCancellationRequested();Ensure(target);}
 internal static void Chord(string combo,int hold,IntPtr target,bool scanMode,CancellationToken cancel){INPUT[] downs=null;try{cancel.ThrowIfCancellationRequested();downs=DownChord(combo,target,scanMode);Wait(Math.Max(25,hold),target,cancel);}finally{UpChord(downs);}}
 internal static void Text(string value,IntPtr target,CancellationToken cancel){if(value==null)return;if(value.Length>2000)throw new ArgumentException(Lang22.T("Maximal 2000 Zeichen."));foreach(char c in value){cancel.ThrowIfCancellationRequested();Ensure(target);Send(Key(0,c,4),Key(0,c,6));Delay(5,cancel);}}
 internal static bool CheckScanEncoding(){
  var normal=EncodeDown(0x42,0x30,true);var ext=EncodeDown(0x27,0xe04d,true);var released=EncodeUp(ext);var standard=EncodeDown(0x42,0x30,false);var fallback=EncodeDown(0x13,0xe145,true);
  return normal.u.ki.vk==0&&normal.u.ki.scan==0x30&&normal.u.ki.flags==8&&ext.u.ki.vk==0&&ext.u.ki.scan==0x4d&&ext.u.ki.flags==9&&released.u.ki.flags==11&&released.u.ki.scan==ext.u.ki.scan&&ext.u.ki.flags==9&&standard.u.ki.vk==0x42&&standard.u.ki.scan==0&&standard.u.ki.flags==0&&fallback.u.ki.vk==0x13&&fallback.u.ki.flags==0&&Marshal.SizeOf(typeof(INPUT))==(IntPtr.Size==8?40:28);
 }
 internal static void Text(string value,IntPtr target){if(value==null)return;if(value.Length>2000)throw new ArgumentException(Lang22.T("Maximal 2000 Zeichen pro Textschritt."));foreach(char c in value){Ensure(target);Send(Key(0,c,4),Key(0,c,6));Thread.Sleep(5);}}
}
}
