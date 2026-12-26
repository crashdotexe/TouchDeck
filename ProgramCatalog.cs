using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace TouchDeck {
internal static class ProgramCatalog {
 // These are the current default launcher tiles. Removed apps remain launchable
 // by a user's explicit custom EXE or older non-catalog macros.
 static readonly string[] Names={"Discord","Steam","Chrome","OBS","Explorer","Rechner","Einstellungen"};
 static readonly string[] Colors={"#484b83","#264d67","#315f50","#42465d","#54523a","#414e65","#414e65"};
 static readonly string[] Removed={"Edge","Firefox","Spotify"};
 public static string AppIcon(string name){return "@app:"+name;}
 public static List<Tile> Presets(){
  var r=new List<Tile>();
  for(int i=0;i<Names.Length;i++)r.Add(Tile.Make(Names[i],AppIcon(Names[i]),i,0,"LaunchApp",Names[i],"",Colors[i]));
  r.Add(Tile.Make("Steam-Overlay",AppIcon("Steam"),0,1,"Key","Shift+Tab","","#264d67"));
  r.Add(Tile.Make("Screenshot",AppIcon("Steam"),1,1,"Key","F12","","#264d67"));
  r.Add(Tile.Make("Neuer Tab",AppIcon("Chrome"),2,1,"AppKey","chrome","Ctrl+T","#315f50"));
  r.Add(Tile.Make("Tab schließen",AppIcon("Chrome"),3,1,"AppKey","chrome","Ctrl+W","#315f50"));
  r.Add(Tile.Make("Tab zurückholen",AppIcon("Chrome"),4,1,"AppKey","chrome","Ctrl+Shift+T","#315f50"));
  r.Add(Tile.Make("Nächster Tab",AppIcon("Chrome"),5,1,"AppKey","chrome","Ctrl+Tab","#315f50"));
  r.Add(Tile.Make("Chrome zurück",AppIcon("Chrome"),6,1,"AppKey","chrome","Alt+Left","#315f50"));
  r.Add(Tile.Make("Discord Mute*",AppIcon("Discord"),7,1,"Key","Ctrl+Shift+M","","#484b83"));
  r.Add(Tile.Make("Discord Deafen*",AppIcon("Discord"),8,1,"Key","Ctrl+Shift+D","","#484b83"));
  r.Add(Tile.Make("Play / Pause","PLAY",0,2,"MediaToggle","","","#294d73"));
  r.Add(Tile.Make("Weiter",">>",1,2,"MediaNext","","","#294d73"));
  r.Add(Tile.Make("Zurück","<<",2,2,"MediaPrevious","","","#294d73"));
  return r;
 }
 public static Page DefaultPage(){return new Page{Name="Programme",Columns=10,Buttons=Presets()};}
 static bool Eq(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 static bool IsRemoved(Tile t){
  return t.Steps.Count==1 && t.Steps[0].Action=="LaunchApp" && Removed.Any(a=>Eq(a,t.Steps[0].Target));
 }
 static readonly Dictionary<string,string> LegacyIcons=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
  {"Discord","DC"},{"Steam","ST"},{"Chrome","CH"},{"OBS","OBS"},{"Explorer","FILES"},{"Rechner","CALC"},{"Einstellungen","SET"},
  {"Steam-Overlay","ST"},{"Screenshot","F12"},{"Neuer Tab","CH +"},{"Tab schließen","CH X"},{"Tab zurückholen","CH R"},{"Nächster Tab","CH >"},{"Chrome zurück","CH <"},{"Discord Mute*","MIC"},{"Discord Deafen*","DC"}};
 public static void Migrate14(Config c){
  var presets=Presets();
  foreach(var p in c.Profiles)foreach(var pg in p.Pages){
   bool catalog=Eq(pg.Name,"Programme");
   // Repack only the untouched launcher row; custom placement is retained.
   var row=pg.Buttons.Where(t=>t.Y==0).ToList();
   bool stockRow=catalog && row.Count>0 && row.All(t=>t.W==1&&t.H==1&&t.Steps.Count==1&&t.Steps[0].Action=="LaunchApp"&&
       (Names.Any(n=>Eq(n,t.Steps[0].Target))||Removed.Any(n=>Eq(n,t.Steps[0].Target))) && Eq(t.Label,t.Steps[0].Target));
   if(catalog)pg.Buttons.RemoveAll(IsRemoved);
   if(stockRow && !pg.Buttons.Any(t=>t.Y==0&&t.H>1)){
    var kept=pg.Buttons.Where(t=>t.Y==0).OrderBy(t=>t.X).ToList();
    if(kept.Count<=pg.Columns)for(int i=0;i<kept.Count;i++)kept[i].X=i;
   }
   foreach(var t in pg.Buttons){
    if(t.Steps.Count!=1)continue;
    var a=t.Steps[0];string old;
    // Replace generated text icons, not user-supplied photos or custom icons.
    if(a.Action=="LaunchApp" && Names.Any(n=>Eq(n,a.Target)) &&
       (String.IsNullOrWhiteSpace(t.Icon)||(LegacyIcons.TryGetValue(a.Target,out old)&&Eq(old,t.Icon))))
      t.Icon=AppIcon(a.Target);
    if(a.Action=="Launch"&&Eq(a.Target,"discord://")&&(String.IsNullOrEmpty(t.Icon)||Eq(t.Icon,"D")))t.Icon=AppIcon("Discord");
    // Related stock hotkeys only on Program pages, to avoid changing macros
    // called 'Screenshot' or similar on unrelated user pages.
    if(catalog){
     var preset=presets.FirstOrDefault(b=>Eq(b.Label,t.Label)&&b.Steps[0].Action==a.Action&&Eq(b.Steps[0].Target,a.Target)&&Eq(b.Steps[0].Value,a.Value));
     if(preset!=null&&preset.Icon.StartsWith("@app:")&&
        (String.IsNullOrEmpty(t.Icon)||(LegacyIcons.TryGetValue(t.Label,out old)&&Eq(old,t.Icon))))t.Icon=preset.Icon;
    }
   }
  }
 }
 static string PF=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),PX=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),LA=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static string Combine(string root,string sub){return String.IsNullOrEmpty(root)?null:Path.Combine(root,sub);}
 static string Clean(string p){return String.IsNullOrWhiteSpace(p)?null:Environment.ExpandEnvironmentVariables(p.Trim().Trim('"'));}
 static string Existing(params string[] paths){foreach(string raw in paths){string p=Clean(raw);if(!String.IsNullOrEmpty(p)&&File.Exists(p))return p;}return null;}
 static string RegistryValue(RegistryKey hive,string keyName,string value){try{using(var key=hive.OpenSubKey(keyName))return key==null?null:Clean(Convert.ToString(key.GetValue(value)));}catch{return null;}}
 static string AppPath(string exe){
  foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine})
   foreach(var sub in new[]{@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths\"}){
    var p=Existing(RegistryValue(hive,sub+exe,null));if(p!=null)return p;
   }
  return null;
 }
 static string DiscordExecutable(){
  string path=AppPath("Discord.exe");if(path!=null)return path;
  try{
   var root=Combine(LA,"Discord");
   if(Directory.Exists(root)){
    // Discord updates live in versioned app-* subdirectories.
    var files=Directory.GetDirectories(root,"app-*").Select(d=>Path.Combine(d,"Discord.exe")).Where(File.Exists).OrderByDescending(f=>File.GetLastWriteTimeUtc(f));
    path=files.FirstOrDefault();if(path!=null)return path;
   }
  }catch{}
  return null;
 }
 public static string ResolveExecutable(string name){
  string win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
  switch((name??"").ToLowerInvariant()){
   case "discord":return DiscordExecutable();
   case "war thunder":
    foreach(var proc in Process.GetProcessesByName("aces"))using(proc){try{var candidate=Existing(proc.MainModule.FileName);if(candidate!=null)return candidate;}catch{}}
    return Existing(AppPath("aces.exe"),Combine(RegistryValue(Registry.CurrentUser,@"Software\Valve\Steam","SteamPath"),@"steamapps\common\War Thunder\win64\aces.exe"),Combine(PX,@"Steam\steamapps\common\War Thunder\win64\aces.exe"),Combine(PF,@"War Thunder\win64\aces.exe"),Combine(PX,@"War Thunder\win64\aces.exe"));
   case "steam":return Existing(RegistryValue(Registry.CurrentUser,@"Software\Valve\Steam","SteamExe"),Combine(RegistryValue(Registry.CurrentUser,@"Software\Valve\Steam","SteamPath"),"steam.exe"),AppPath("steam.exe"),Combine(PX,@"Steam\steam.exe"),Combine(PF,@"Steam\steam.exe"));
   case "chrome":return Existing(AppPath("chrome.exe"),Combine(PF,@"Google\Chrome\Application\chrome.exe"),Combine(PX,@"Google\Chrome\Application\chrome.exe"),Combine(LA,@"Google\Chrome\Application\chrome.exe"));
   case "obs":return Existing(AppPath("obs64.exe"),Combine(PF,@"obs-studio\bin\64bit\obs64.exe"),Combine(PX,@"obs-studio\bin\64bit\obs64.exe"));
   case "explorer":return Existing(Combine(win,"explorer.exe"));
   case "rechner":return Existing(Combine(Environment.SystemDirectory,"calc.exe"));
   case "einstellungen":return Existing(Combine(win,@"ImmersiveControlPanel\SystemSettings.exe"));
   case "edge":return Existing(AppPath("msedge.exe"),Combine(PX,@"Microsoft\Edge\Application\msedge.exe"),Combine(PF,@"Microsoft\Edge\Application\msedge.exe"));
   case "firefox":return Existing(AppPath("firefox.exe"),Combine(PF,@"Mozilla Firefox\firefox.exe"),Combine(PX,@"Mozilla Firefox\firefox.exe"));
   case "spotify":return Existing(AppPath("Spotify.exe"),Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Spotify\Spotify.exe"));
   default:return null;
  }
 }
 public static string FindShortcut(string name){
  // Fallback for nonstandard/portable installations that have a Start menu link.
  string[] names;
  switch((name??"").ToLowerInvariant()){
   case "discord":names=new[]{"Discord"};break;
   case "war thunder":names=new[]{"War Thunder"};break;
   case "steam":names=new[]{"Steam"};break;
   case "chrome":names=new[]{"Google Chrome","Chrome"};break;
   case "obs":names=new[]{"OBS Studio","OBS Studio (64bit)","OBS Studio (64-bit)","OBS"};break;
   case "explorer":names=new[]{"Explorer","File Explorer","Datei-Explorer"};break;
   case "rechner":names=new[]{"Rechner","Calculator"};break;
   case "einstellungen":names=new[]{"Einstellungen","Settings"};break;
   default:return null;
  }
  foreach(var folder in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.CommonPrograms})try{
   string root=Environment.GetFolderPath(folder);if(!Directory.Exists(root))continue;
   string link=Directory.EnumerateFiles(root,"*.lnk",SearchOption.AllDirectories).FirstOrDefault(f=>names.Any(n=>Eq(n,Path.GetFileNameWithoutExtension(f))));
   if(link!=null)return link;
  }catch{}
  return null;
 }
 public static void LaunchPath(string target,string args){
  if(String.IsNullOrWhiteSpace(target))throw new ArgumentException("Kein Programm angegeben.");
  var info=new ProcessStartInfo(target,args??""){UseShellExecute=true};
  if(File.Exists(target))info.WorkingDirectory=Path.GetDirectoryName(Path.GetFullPath(target));
  Process.Start(info);
 }
 public static bool IsExe(string p){try{return !String.IsNullOrWhiteSpace(p)&&Path.GetExtension(p).Equals(".exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(p);}catch{return false;}}
 public static string DisplayName(string path){try{
   var f=FileVersionInfo.GetVersionInfo(path);
   string n=f.FileDescription;
   if(!String.IsNullOrWhiteSpace(n) && n.Length<=80 && !Eq(n,"Application"))return n.Trim();
  }catch{}
  return Path.GetFileNameWithoutExtension(path);
 }
 public static Tile ExeTile(string path,int x,int y){if(!IsExe(path))throw new ArgumentException("Bitte eine vorhandene EXE-Datei auswählen.");
  path=Path.GetFullPath(path);return Tile.Make(DisplayName(path),path,x,y,"Launch",path,"","#39496f");
 }
 public static void Launch(string name){
  string n=(name??"").ToLowerInvariant();
  if(n=="discord"){
   var update=Combine(LA,@"Discord\Update.exe");if(File.Exists(update)){LaunchPath(update,"--processStart Discord.exe");return;}
  }
  if(n=="rechner"){LaunchPath("calc.exe","");return;}
  if(n=="einstellungen"){LaunchPath("ms-settings:","");return;}
  if(n=="explorer"){LaunchPath("explorer.exe","");return;}
  var path=ResolveExecutable(name)??FindShortcut(name);if(path!=null){LaunchPath(path,"");return;}
  if(n=="discord"){LaunchPath("discord://","");return;}
  if(n=="steam"){LaunchPath("steam://open/main","");return;}
  if(n=="spotify"){LaunchPath("spotify:","");return;}
  throw new InvalidOperationException(name+" nicht gefunden. Im Editor eigene EXE auswählen.");
 }
 public static string ProcessId(string value){
  if(String.IsNullOrWhiteSpace(value))return "";
  try{
   string p=value.Trim().Trim('"').Replace('/','\\');
   int slash=p.LastIndexOf('\\');if(slash>=0)p=p.Substring(slash+1);
   if(p.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))p=p.Substring(0,p.Length-4);
   return p.Trim();
  }catch{return "";}
 }
 public static bool Matches(string current,string target){string a=ProcessId(current),b=ProcessId(target);return a.Length>0&&b.Length>0&&Eq(a,b);}
}
}
