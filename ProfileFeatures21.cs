using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Diagnostics;

namespace TouchDeck {
public partial class Tile {
 public bool Global21=false;
 public string Widget21="None",Note21="";
}
public partial class Profile {
 public bool KeepWhileRunning21=false,RememberPage21=false;
 public string WindowTitleContains21="";
}
public partial class Page {
 public bool AutoReturn21=false;
}
internal static class ProfileFeatures21 {
 internal static readonly string[] Widgets={"None","Clock","CPU","RAM","GPU","GPU-Temp","CPU-Temp","FPS","Volume","Mic","Media"};
 internal static bool CanPin(Page p,Tile b){return p!=null&&p.Kind=="Tiles"&&b!=null&&b.Trigger=="Tap"&&b.Widget21=="None"&&b.Steps!=null&&b.Steps.Count>0&&!b.Steps.Any(s=>s==null||s.Action=="Folder"||s.Action=="Page");}
 internal static IEnumerable<Tile> GlobalTiles(Config c){return c.Profiles.SelectMany(p=>p.Pages).SelectMany(p=>p.Buttons.Where(b=>b.Global21&&CanPin(p,b))).Take(6);}
 internal static void Fix(Config c){
  if(c.NativeTools==null)c.NativeTools=new NativeToolsSettings21();c.NativeTools.Fix();
  Automation21.Fix(c);int count=0;
  foreach(var p in c.Profiles){
   p.WindowTitleContains21=(p.WindowTitleContains21??"").Trim();if(p.WindowTitleContains21.Length>120)p.WindowTitleContains21=p.WindowTitleContains21.Substring(0,120);
   foreach(var pg in p.Pages){
    if(String.IsNullOrEmpty(pg.ParentId))pg.AutoReturn21=false;
    foreach(var b in pg.Buttons){
     if(!Widgets.Contains(b.Widget21))b.Widget21="None";b.Note21=b.Note21??"";if(b.Note21.Length>500)b.Note21=b.Note21.Substring(0,500);
     if(b.Widget21!="None"){b.Trigger="Tap";b.Global21=false;b.GlobalHotkey21="";b.Schedule21="";}
     if(b.Global21){if(!CanPin(pg,b)||count>=6)b.Global21=false;else count++;}
    }
   }
  }
 }
 internal static bool Matches(Profile p,string process,string title){
  return !String.IsNullOrWhiteSpace(p.Processes)&&(p.Processes??"").Split(new[]{',',';'},StringSplitOptions.RemoveEmptyEntries).Any(q=>ProgramCatalog.Matches(process,q))&&
   (String.IsNullOrWhiteSpace(p.WindowTitleContains21)||(title??"").IndexOf(p.WindowTitleContains21,StringComparison.OrdinalIgnoreCase)>=0);
 }
 internal static bool Keep(Profile p,Func<string,bool> running){
  return p!=null&&p.KeepWhileRunning21&&!String.IsNullOrWhiteSpace(p.Processes)&&p.Processes.Split(new[]{',',';'},StringSplitOptions.RemoveEmptyEntries).Any(q=>running(q.Trim()));
 }
 internal static Profile Pick(Config c,Profile current,string process,string title,Func<string,bool> running){
  if(Keep(current,running))return current;
  var matched=c.Profiles.Where(p=>Matches(p,process,title)).OrderByDescending(p=>!String.IsNullOrWhiteSpace(p.WindowTitleContains21)).FirstOrDefault();
  return matched??(!String.IsNullOrWhiteSpace(current.Processes)?c.Profiles.FirstOrDefault(p=>String.IsNullOrWhiteSpace(p.Processes))??c.Profiles[0]:current);
 }
 internal static bool Test(){
  var c=Config.Defaults();var p=c.Profiles[0];var a=p.Pages[0].Buttons[0];a.Global21=true;
  var special=new Profile{Name="QA",Processes="chrome",WindowTitleContains21="YouTube",KeepWhileRunning21=true};special.Pages.Add(new Page());c.Profiles.Add(special);
  Fix(c);var copy=c.Copy();
  return GlobalTiles(copy).Count()==1&&Matches(special,"chrome","YouTube - Browser")&&!Matches(special,"chrome","Other")&&Pick(c,special,"notepad","",q=>true)==special&&Pick(c,special,"notepad","",q=>false)==p;
 }
}
internal sealed partial class Dashboard {
 readonly Dictionary<Profile,string> lastPage21=new Dictionary<Profile,string>();
 DateTime nextProfileCheck21=DateTime.MinValue;
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr hwnd,StringBuilder text,int max);
 void EvaluateProfile21(string name,IntPtr hwnd,DateTime now){
  if(!Config.AutoProfile||settingsOpen||specialView!=""||(editor!=null&&!editor.IsDisposed)||now<nextProfileCheck21)return;
  nextProfileCheck21=now.AddMilliseconds(700);
  var title=new StringBuilder(512);try{GetWindowText(hwnd,title,title.Capacity);}catch{}
  var chosen=ProfileFeatures21.Pick(Config,CurrentProfile,name,title.ToString(),Automation21.ProcessRunning);
  if(chosen!=CurrentProfile)SetProfile(chosen);
 }
 void RememberPage21(){if(CurrentProfile!=null&&CurrentPage!=null&&CurrentProfile.RememberPage21)lastPage21[CurrentProfile]=CurrentPage.Id;}
 Page FirstPage21(Profile p){string id;return p.RememberPage21&&lastPage21.TryGetValue(p,out id)?p.Pages.FirstOrDefault(x=>x.Id==id)??p.Pages[0]:p.Pages.FirstOrDefault(x=>String.IsNullOrEmpty(x.ParentId))??p.Pages[0];}
 void AutoReturn21(Page origin){
  if(origin==null||origin!=CurrentPage||!origin.AutoReturn21)return;
  var parent=CurrentProfile.Pages.FirstOrDefault(x=>x.Id==origin.ParentId);if(parent!=null)SelectPage(parent);
 }
 bool DrawGlobalBar21(Graphics g,float start,float width){
  var tiles=ProfileFeatures21.GlobalTiles(Config).ToList();if(tiles.Count==0)return false;
  float sw=width/tiles.Count;
  Txt(g,"GLOBALE LEISTE",new RectangleF(start,8,width,19),12,Palette.Muted,FontStyle.Bold);
  for(int n=0;n<tiles.Count;n++){
   Tile b=tiles[n];string id="tile-global-"+n;var r=new RectangleF(start+n*sw,30,sw-5,58);Color color=Palette.Parse(b.Color);string caption=b.Label;
   var first=b.Steps[0];if(first.Action=="MicMute"&&audio.Mic!=null){color=audio.Mic.Muted?Palette.Parse("#63353f"):Palette.Parse("#24594a");caption+=" "+(audio.Mic.Muted?"AUS":"AN");}
   else if(first.Action=="MasterMute"&&audio.Master!=null&&audio.Master.Muted)color=Palette.Parse("#63353f");
   Features18.PaintTile(g,r,Config,b,pressedId==id?Light(color):color,Palette.Accent,pressedId==id);
   Txt(g,caption,new RectangleF(r.X+4,r.Y+4,r.Width-8,r.Height-8),Math.Min(16,Math.Max(12,r.Width/8)),Features18.Opaque(b.TextColor,Palette.Text),FontStyle.Bold,true);
   HitBox(id,r,q=>Execute(b));
  }return true;
 }
 bool HasHardwareWidget21(){return CurrentPage!=null&&CurrentPage.Buttons.Any(b=>new[]{"CPU","RAM","GPU","GPU-Temp","CPU-Temp","FPS"}.Contains(b.Widget21));}
 bool DrawWidget21(Graphics g,Tile b,int index){
  if(b.Widget21=="None"||!ProfileFeatures21.Widgets.Contains(b.Widget21))return false;
  float cw=mainW/CurrentPage.Columns;var r=new RectangleF(mainLeft+b.X*cw,184+b.Y*151,b.W*cw-12,b.H*151-12);
  string id="tile-widget-"+index,top=b.Label,value="-",detail="";double? percent=null;Color color=Palette.Accent;
  var s=hardware.Snapshot;
  switch(b.Widget21){
   case "Clock":value=DateTime.Now.ToString(Config.ClockSeconds?"HH:mm:ss":"HH:mm");detail=DateTime.Now.ToString("dd.MM.yyyy");break;
   case "CPU":if(hardware.CpuReady){value=hardware.Cpu+" %";percent=hardware.Cpu/100d;}detail="Windows | CPU";break;
   case "RAM":if(hardware.RamReady){value=hardware.Ram+" %";percent=hardware.Ram/100d;}detail="Windows | RAM";break;
   case "GPU":if(s.GpuLoad.HasValue){value=Value(s.GpuLoad,"%");percent=s.GpuLoad/100d;}detail=s.GpuSource;break;
   case "GPU-Temp":value=Value(s.GpuTemp,"°C");detail=s.GpuSource;break;
   case "CPU-Temp":value=Value(s.CpuTemp,"°C");detail=s.CpuSource;break;
   case "FPS":double? f=s.Fps;if(!hardware.Preview&&s.FpsPid!=0&&s.FpsPid!=hardware.CurrentPid)f=null;value=Value(f,"FPS");detail=s.FpsSource;break;
   case "Volume":case "Mic":var a=b.Widget21=="Volume"?audio.Master:audio.Mic;if(a!=null){value=a.Muted?"STUMM":a.Volume+" %";percent=a.Volume/100d;}detail="Balken antippen";break;
   case "Media":value=media.Playing?"PAUSE":"PLAY";detail=String.IsNullOrEmpty(media.Title)?"Keine Medien":media.Title;break;
  }
  Features18.PaintTile(g,r,Config,b,Palette.Parse(b.Color),Palette.Accent,pressedId==id);
  Txt(g,top,new RectangleF(r.X+8,r.Y+5,r.Width-16,26),Math.Min(15,r.Width/8),Palette.Muted,FontStyle.Bold,true);
  Txt(g,value,new RectangleF(r.X+7,r.Y+33,r.Width-14,58),Math.Min(35,Math.Max(15,r.Width/5)),Palette.Text,FontStyle.Bold,true);
  var bar=new RectangleF(r.X+12,r.Y+95,r.Width-24,18);
  if(percent.HasValue){using(var bg=new SolidBrush(Palette.Panel))g.FillRectangle(bg,bar);using(var fg=new SolidBrush(color))g.FillRectangle(fg,bar.X,bar.Y,(float)(bar.Width*Math.Max(0,Math.Min(1,percent.Value))),bar.Height);}
  if(b.ShowSubtext)Txt(g,String.IsNullOrEmpty(detail)?"Keine Messquelle":detail,new RectangleF(r.X+6,r.Y+116,r.Width-12,18),Math.Min(12,r.Width/9),Palette.Muted,FontStyle.Regular,true);
  if(b.Widget21=="Volume"||b.Widget21=="Mic")HitBox(id,bar,q=>{var a=b.Widget21=="Volume"?audio.Master:audio.Mic;if(a==null){Status("Kein Audiogerät verfügbar",false);return;}DirectAudio(b.Widget21=="Volume"?"@master":"@mic",(int)Math.Round(100*Math.Max(0,Math.Min(1,(q.X-bar.X)/bar.Width))),true,false);});
  else if(b.Widget21=="Media")HitBox(id,r,q=>RunAction(()=>Media.Execute("MediaToggle",Config.MediaTarget)));
  return true;
 }
}
}
