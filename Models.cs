using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;

namespace TouchDeck {
public partial class Config {
 public string Language="system"; public int LayoutVersion=0; public int Monitor=0;public string MonitorDevice=""; public bool AutoProfile=true; public string CurrentProfile="Desktop"; public string Microphone=""; public string MediaTarget=""; public string AmdMetricsPath="";
 public string WallpaperPath=""; public string WallpaperFit="Cover"; public int WallpaperDim=45; public string UpdateManifestUrl=""; public bool AutoUpdateCheck=false; public int UpdateCheckHours=24;
 public bool TransparentButtons=false; public int ButtonTransparency=55;
 public bool RestoreCursorAfterTouch=true;
 public bool AutoReturnCursor=true; public EqualizerSettings Equalizer=new EqualizerSettings();
 public bool GameScanCodes=true;public int GameTapMs=90;
 public string ClockStyle="Digital"; public string ClockColor="#E9EFFF"; public string ClockFacePath=""; public int ClockSize=90;
 public bool ClockSeconds=true; public bool ClockDate=true; public bool Clock24Hour=true; public bool ClockHeader=false;
 public string YouTubeMode="WebPlayer";public bool YouTubeEnabled=false; public string YouTubeToken=""; public string YouTubePlaylistUrl="";
 public int BeamGaugePort=4444; public int BeamMotionPort=4445;
 public List<DesignPreset> DesignPresets=new List<DesignPreset>();
 public List<Profile> Profiles=new List<Profile>();
 public static string TestPath21=null; public static bool TesterMode {get{
#if TESTER_BUILD
return true;
#else
return false;
#endif
}} public static Config Empty21(){var c=new Config{LayoutVersion=21,AutoProfile=false,AutoReturnCursor=false,RestoreCursorAfterTouch=false};var p=new Profile{Name="Desktop"};p.Pages.Add(new Page{Name="Start"});c.Profiles.Add(p);c.Fix();return c;} public static string FilePath {get {return TestPath21??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),TesterMode?"TouchDeck-Tester":"TouchDeck","config.xml");}}
 public static Config Load(string path){if(!File.Exists(path))return TesterMode?Empty21():Defaults(); using(var r=XmlReader.Create(path,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null})){var c=(Config)new XmlSerializer(typeof(Config)).Deserialize(r);
 if(c.LayoutVersion<21 && String.Equals(Path.GetFullPath(path),Path.GetFullPath(FilePath),StringComparison.OrdinalIgnoreCase)){
   try{string backup=Path.Combine(Path.GetDirectoryName(path),c.LayoutVersion<14?"config-v1.3-backup.xml":c.LayoutVersion<15?"config-v1.4-backup.xml":c.LayoutVersion<16?"config-v1.5-backup.xml":c.LayoutVersion<17?"config-v1.6-backup.xml":c.LayoutVersion<18?"config-v1.7-backup.xml":c.LayoutVersion<19?"config-v1.8-backup.xml":c.LayoutVersion<20?"config-v1.9-backup.xml":"config-v2.0-backup.xml");if(!File.Exists(backup))File.Copy(path,backup);}catch{}
 }
 c.Fix();return c;}}
 public void Save(string path){Fix();string dir=Path.GetDirectoryName(Path.GetFullPath(path));Directory.CreateDirectory(dir);string tmp=path+".tmp";using(var fs=File.Create(tmp))new XmlSerializer(typeof(Config)).Serialize(fs,this);if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
 public Config Copy(){using(var ms=new MemoryStream()){var s=new XmlSerializer(typeof(Config));s.Serialize(ms,this);ms.Position=0;return (Config)s.Deserialize(ms);}}
 public void Fix(){Language=Lang22.Normalize(Language);if(Profiles==null)Profiles=new List<Profile>();if(Profiles.Count==0)Profiles.Add(Defaults().Profiles[0]);foreach(var p in Profiles){if(String.IsNullOrWhiteSpace(p.Name))p.Name="Profil";if(p.Pages==null)p.Pages=new List<Page>();if(p.Pages.Count==0)p.Pages.Add(new Page{Name="Start"});foreach(var pg in p.Pages){pg.Columns=Math.Max(6,Math.Min(12,pg.Columns));if(String.IsNullOrWhiteSpace(pg.Name))pg.Name="Seite";if(pg.Buttons==null)pg.Buttons=new List<Tile>();foreach(var b in pg.Buttons){b.X=Math.Max(0,Math.Min(pg.Columns-1,b.X));b.Y=Math.Max(0,Math.Min(2,b.Y));b.W=Math.Max(1,Math.Min(pg.Columns-b.X,b.W));b.H=Math.Max(1,Math.Min(3-b.Y,b.H));if(b.Steps==null)b.Steps=new List<Step>();}}} if(LayoutVersion<13){var pp=Profiles.FirstOrDefault(x=>x.Name=="Desktop")??Profiles[0];if(!pp.Pages.Any(x=>x.Name.Equals("Programme",StringComparison.OrdinalIgnoreCase)))pp.Pages.Add(ProgramCatalog.DefaultPage());LayoutVersion=13;}if(LayoutVersion<14){ProgramCatalog.Migrate14(this);LayoutVersion=14;}if(LayoutVersion<15){WarThunder.Migrate(this);LayoutVersion=15;}if(LayoutVersion<16){BeamProfile.Migrate(this);LayoutVersion=16;}if(LayoutVersion<17)LayoutVersion=17;ButtonTransparency=Math.Max(0,Math.Min(100,ButtonTransparency));ClockSize=Math.Max(50,Math.Min(100,ClockSize));if(!ClockDesign.Styles.Contains(ClockStyle))ClockStyle="Digital";ClockColor=ClockDesign.Hex(ClockColor);if(ClockFacePath==null)ClockFacePath="";if(YouTubeToken==null)YouTubeToken="";if(YouTubePlaylistUrl==null)YouTubePlaylistUrl="";if(YouTubeEnabled&&!YouTubeBridge.ValidToken(YouTubeToken))YouTubeToken=YouTubeBridge.NewToken();if(BeamGaugePort<1024||BeamGaugePort>65535)BeamGaugePort=4444;if(BeamMotionPort<1024||BeamMotionPort>65535||BeamMotionPort==BeamGaugePort)BeamMotionPort=BeamGaugePort==4445?4444:4445;WallpaperDim=Math.Max(0,Math.Min(85,WallpaperDim));if(WallpaperFit!="Cover"&&WallpaperFit!="Contain"&&WallpaperFit!="Stretch")WallpaperFit="Cover";UpdateCheckHours=Math.Max(1,Math.Min(168,UpdateCheckHours));if(WallpaperPath==null)WallpaperPath="";if(UpdateManifestUrl==null)UpdateManifestUrl="";Features18.Fix(this);if(!new[]{"WebPlayer","Windows","Connector"}.Contains(YouTubeMode))YouTubeMode="WebPlayer";LayoutVersion=Math.Max(21,LayoutVersion);if(Equalizer==null)Equalizer=new EqualizerSettings();Equalizer.Fix();MonitorDevice=MonitorDevice??"";GameTapMs=Math.Max(50,Math.Min(250,GameTapMs));ProfileFeatures21.Fix(this);}
 public static Config Defaults(){var c=new Config();var p=new Profile{Name="Desktop"};var media=new Page{Name="Medien"};
 media.Buttons.Add(Tile.Make("Zurück","◀",0,0,"MediaPrevious","","", "#39496f"));media.Buttons.Add(Tile.Make("Play / Pause","▶",1,0,"MediaToggle","","","#294d73",2));media.Buttons.Add(Tile.Make("Weiter","▶▶",3,0,"MediaNext","","","#39496f"));media.Buttons.Add(Tile.Make("Medienquelle","♪",4,0,"MediaSource","","","#343b55",2));
 media.Buttons.Add(Tile.Make("Leiser","−",0,1,"MasterVolume","","-5","#284e47"));media.Buttons.Add(Tile.Make("Lauter","+",1,1,"MasterVolume","","5","#284e47"));media.Buttons.Add(Tile.Make("Ton aus","VOL",2,1,"MasterMute","","","#284e47"));media.Buttons.Add(Tile.Make("Mikrofon","MIC",3,1,"MicMute","","","#604154",2));media.Buttons.Add(Tile.Make("Mikro wählen","MIC",5,1,"MicSource","","","#604154"));
 media.Buttons.Add(Tile.Make("Mixer","MIX",0,2,"Page","Mixer","","#424168",2));media.Buttons.Add(Tile.Make("Makros","⌘",2,2,"Page","Makros","","#424168",2));media.Buttons.Add(Tile.Make("Discord",ProgramCatalog.AppIcon("Discord"),4,2,"Launch","discord://","","#454c83",2));p.Pages.Add(media);
 p.Pages.Add(new Page{Name="Mixer",Kind="Mixer"});var macro=new Page{Name="Makros"};macro.Buttons.Add(Tile.Make("Beispiel: F9","F9",0,0,"Key","F9","","#424168"));macro.Buttons.Add(Tile.Make("Discord Mute*","MIC",1,0,"Key","Ctrl+Shift+M","","#604154",2));macro.Buttons.Add(Tile.Make("Screenshot","PRT",3,0,"Key","PrintScreen","","#39496f",2));macro.Buttons.Add(Tile.Make("Fokus prüfen","✓",0,1,"FocusTest","","","#284e47",2));p.Pages.Add(macro);p.Pages.Add(new Page{Name="System",Kind="Hardware"});
 c.Profiles.Add(p);c.Fix();return c;}
}
public partial class Profile {public string Name="Profil";public string Processes="";public string Icon="";public List<Page> Pages=new List<Page>();}
public partial class Page {
 public string Id=Guid.NewGuid().ToString("N"),ParentId="";
 public string Name="Seite";public string Kind="Tiles";public int Columns=6;
 public string GameProcess="";public List<Tile> Buttons=new List<Tile>();
 [XmlIgnore] public bool IsTilePage {get{return Kind=="Tiles"||Kind=="GameMacros";}}
 [XmlIgnore] public bool IsGamePage {get{return Kind=="GameMacros";}}
 public static Page GameMacros(string process){return new Page{Name="Makros",Kind="GameMacros",Columns=8,GameProcess=ProgramCatalog.ProcessId(process)};}
}
public partial class Tile { public string Label="Button";public string Icon="";public string Color="#39496f";public int X,Y,W=1,H=1;public List<Step> Steps=new List<Step>(); 
public string Trigger="Tap",LongKey="",TextColor="",IconColor="",BorderColor="";
 public int RepeatMs=150,LongPressMs=500,Transparency=-1,BorderWidth=1,CornerRadius=16,LabelSize=0,IconSize=0;
 public bool ShowSubtext=true;
 public static Tile Make(string label,string icon,int x,int y,string action,string target,string value,string color,int w=1){return new Tile{Label=label,Icon=icon,X=x,Y=y,W=w,Color=color,Steps=new List<Step>{new Step{Action=action,Target=target,Value=value}}};}
}
public partial class Step {public string Action="Key";public string Target="";public string Value="";}
public static class Palette {
 public static Color Bg=Color.FromArgb(13,16,24), Panel=Color.FromArgb(26,32,45), Panel2=Color.FromArgb(35,42,58), Border=Color.FromArgb(55,67,86), Text=Color.FromArgb(239,243,250), Muted=Color.FromArgb(153,170,194), Accent=Color.FromArgb(149,136,255), Good=Color.FromArgb(95,230,182), Bad=Color.FromArgb(255,123,136);
 public static Color Parse(string s){try{return ColorTranslator.FromHtml(s);}catch{return Panel2;}}
}
}



