using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;

namespace TouchDeck {
// Actual icon data from the installed executable or Windows Shell. Nothing
// needs to be downloaded. Cache both successful and unsuccessful lookups.
internal static class ProgramIcons {
 sealed class Entry {public Image Image;public DateTime Retry;}
 static readonly Dictionary<string,Entry> Cache=new Dictionary<string,Entry>(StringComparer.OrdinalIgnoreCase);
 static readonly object Gate=new object();
 [StructLayout(LayoutKind.Sequential)]struct SIZE {public int cx,cy;}
 [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IShellItemImageFactory {
  [PreserveSig]int GetImage(SIZE size,int flags,out IntPtr bitmap);
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,PreserveSig=true)]
 static extern int SHCreateItemFromParsingName(string path,IntPtr bind,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IShellItemImageFactory factory);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr h);
 static Image ShellImage(string parsingPath){
  IShellItemImageFactory f=null;IntPtr hb=IntPtr.Zero;
  try{
   var iid=typeof(IShellItemImageFactory).GUID;
   if(SHCreateItemFromParsingName(parsingPath,IntPtr.Zero,ref iid,out f)!=0||f==null)return null;
   // SIIGBF_ICONONLY | SIIGBF_BIGGERSIZEOK
   if(f.GetImage(new SIZE{cx=64,cy=64},0x4|0x1,out hb)!=0||hb==IntPtr.Zero)return null;
   using(var b=Image.FromHbitmap(hb))return new Bitmap(b);
  }catch{return null;}finally{if(hb!=IntPtr.Zero)DeleteObject(hb);if(f!=null)try{Marshal.ReleaseComObject(f);}catch{}}
 }
 static Image ExeImage(string p){
  if(String.IsNullOrWhiteSpace(p)||!File.Exists(p))return null;
  try{using(var icon=Icon.ExtractAssociatedIcon(p)){return icon==null?null:icon.ToBitmap();}}
  catch{return null;}
 }
 static Image Read(string token){
  if(token.StartsWith("@app:",StringComparison.OrdinalIgnoreCase)){
   string name=token.Substring(5);Image special=null;
   if(name.Equals("Rechner",StringComparison.OrdinalIgnoreCase))
    special=ShellImage(@"shell:AppsFolder\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App");
   else if(name.Equals("Einstellungen",StringComparison.OrdinalIgnoreCase))
    special=ShellImage(@"shell:AppsFolder\windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel");
   if(special!=null)return special;
   string path=ProgramCatalog.ResolveExecutable(name);
   Image icon=ExeImage(path)??(path==null?null:ShellImage(path));
   if(icon!=null)return icon;
   string shortcut=ProgramCatalog.FindShortcut(name);
   return shortcut==null?null:ShellImage(shortcut);
  }
  if(!Path.IsPathRooted(token)||!File.Exists(token))return null;
  if(Path.GetExtension(token).Equals(".exe",StringComparison.OrdinalIgnoreCase))return ExeImage(token);
  if(Path.GetExtension(token).Equals(".ico",StringComparison.OrdinalIgnoreCase)){using(var i=new Icon(token))return i.ToBitmap();}
  using(var b=Image.FromFile(token))return new Bitmap(b);
 }
 public static Image Get(string token){
  if(String.IsNullOrWhiteSpace(token))return null;
  // Do not scan files or cache arbitrary icon text.
  try{if(!token.StartsWith("@app:",StringComparison.OrdinalIgnoreCase)&&!Path.IsPathRooted(token))return null;}catch{return null;}
  lock(Gate){
   Entry entry;if(Cache.TryGetValue(token,out entry)&&(entry.Image!=null||DateTime.UtcNow<entry.Retry))return entry.Image;
   Image result=null;try{result=Read(token);}catch{}
   Cache[token]=new Entry{Image=result,Retry=DateTime.UtcNow.AddSeconds(60)};
   return result;
  }
 }
 public static string Fallback(string token){
  if(token!=null&&token.StartsWith("@app:",StringComparison.OrdinalIgnoreCase)){
   string name=token.Substring(5);if(name.Equals("War Thunder",StringComparison.OrdinalIgnoreCase))return "WT";return name.Length>3?name.Substring(0,3).ToUpperInvariant():name;
  }
  try{if(!String.IsNullOrWhiteSpace(token)&&Path.IsPathRooted(token)){string n=Path.GetFileNameWithoutExtension(token);return n.Length>3?n.Substring(0,3).ToUpperInvariant():n;}}catch{}
  return token??"";
 }
 public static void DisposeAll(){lock(Gate){foreach(var e in Cache.Values)if(e.Image!=null)e.Image.Dispose();Cache.Clear();}}
}
}
