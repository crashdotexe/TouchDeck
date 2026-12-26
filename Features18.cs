using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;

namespace TouchDeck {
public class DesignPreset {
 public string Name="",WallpaperPath="",WallpaperFit="Cover",ClockStyle="Digital",ClockColor="#E9EFFF",ClockFacePath="";
 public int WallpaperDim=45,ButtonTransparency=55,ClockSize=90;
 public bool TransparentButtons,ClockSeconds=true,ClockDate=true,Clock24Hour=true,ClockHeader;
 internal static DesignPreset Capture(string name,Config c){return new DesignPreset{Name=name,WallpaperPath=c.WallpaperPath,WallpaperFit=c.WallpaperFit,WallpaperDim=c.WallpaperDim,ButtonTransparency=c.ButtonTransparency,TransparentButtons=c.TransparentButtons,ClockStyle=c.ClockStyle,ClockColor=c.ClockColor,ClockFacePath=c.ClockFacePath,ClockSize=c.ClockSize,ClockSeconds=c.ClockSeconds,ClockDate=c.ClockDate,Clock24Hour=c.Clock24Hour,ClockHeader=c.ClockHeader};}
 internal void Apply(Config c){c.WallpaperPath=WallpaperPath;c.WallpaperFit=WallpaperFit;c.WallpaperDim=WallpaperDim;c.ButtonTransparency=ButtonTransparency;c.TransparentButtons=TransparentButtons;c.ClockStyle=ClockStyle;c.ClockColor=ClockColor;c.ClockFacePath=ClockFacePath;c.ClockSize=ClockSize;c.ClockSeconds=ClockSeconds;c.ClockDate=ClockDate;c.Clock24Hour=Clock24Hour;c.ClockHeader=ClockHeader;c.Fix();}
}
public class ProfilePackage {public Profile Profile;public List<ProfileAsset> Assets=new List<ProfileAsset>();}
public class ProfileAsset {public string Id,Extension;public byte[] Data;}
internal static class Features18 {
 internal static int Clamp(int value,int lo,int hi){return Math.Max(lo,Math.Min(hi,value));}
 internal static void Fix(Config c){
  if(c.DesignPresets==null)c.DesignPresets=new List<DesignPreset>();
  c.DesignPresets.RemoveAll(preset=>preset==null||String.IsNullOrWhiteSpace(preset.Name));
  foreach(var prof in c.Profiles)FixProfile(prof);
  // Only the unchanged stock countermeasures binding gets the new repeat default.
  if(c.LayoutVersion<18)foreach(var prof in c.Profiles.Where(WarThunder.IsProfile))foreach(var pg in prof.Pages.Where(candidate=>candidate.Name=="Luft"))foreach(var btn in pg.Buttons.Where(candidate=>candidate.Label=="Flares / Chaff"&&IsSingleKey(candidate)&&candidate.Steps[0].Target=="Ctrl+Shift+6"&&candidate.Trigger=="Tap"))btn.Trigger="Repeat";
  c.LayoutVersion=Math.Max(18,c.LayoutVersion);
 }
 internal static void FixProfile(Profile prof){
  var ids=new HashSet<string>(StringComparer.Ordinal);
  foreach(var pg in prof.Pages){if(String.IsNullOrWhiteSpace(pg.Id)||!ids.Add(pg.Id)){pg.Id=Guid.NewGuid().ToString("N");ids.Add(pg.Id);}pg.ParentId=pg.ParentId??"";}
  foreach(var pg in prof.Pages){
   var seen=new HashSet<string>{pg.Id};var node=pg;
   while(!String.IsNullOrEmpty(node.ParentId)){
    var parent=prof.Pages.FirstOrDefault(candidate=>candidate.Id==node.ParentId);
    if(parent==null||!seen.Add(parent.Id)){pg.ParentId="";break;}node=parent;
   }
   foreach(var btn in pg.Buttons){
    if(!new[]{"Tap","Hold","Repeat","LongPress"}.Contains(btn.Trigger))btn.Trigger="Tap";
    btn.RepeatMs=Clamp(btn.RepeatMs,80,3000);btn.LongPressMs=Clamp(btn.LongPressMs,250,3000);
    btn.Transparency=Clamp(btn.Transparency,-1,100);btn.BorderWidth=Clamp(btn.BorderWidth,0,6);btn.CornerRadius=Clamp(btn.CornerRadius,0,30);btn.LabelSize=Clamp(btn.LabelSize,0,32);btn.IconSize=Clamp(btn.IconSize,0,62);
   }
  }
 }
 internal static bool IsSingleKey(Tile btn){return btn!=null&&btn.Steps!=null&&btn.Steps.Count==1&&btn.Steps[0].Action=="Key";}
 internal static string PagePath(Profile prof,Page pg){
  var pieces=new List<string>{pg.Name};var seen=new HashSet<string>{pg.Id};
  while(!String.IsNullOrEmpty(pg.ParentId)){var parent=prof.Pages.FirstOrDefault(candidate=>candidate.Id==pg.ParentId);if(parent==null||!seen.Add(parent.Id))break;pieces.Insert(0,parent.Name);pg=parent;}
  return String.Join(" / ",pieces);
 }
 internal static Color Opaque(string value,Color fallback){if(String.IsNullOrWhiteSpace(value))return fallback;try{var parsed=ColorTranslator.FromHtml(value);return Color.FromArgb(parsed.R,parsed.G,parsed.B);}catch{return fallback;}}
 internal static Color Layer(Config c,Tile btn,Color value){int amount=btn.Transparency>=0?btn.Transparency:c.TransparentButtons?c.ButtonTransparency:0;return Color.FromArgb((int)Math.Round(value.A*(100-Clamp(amount,0,100))/100.0),value.R,value.G,value.B);}
 internal static void PaintTile(Graphics g,RectangleF r,Config c,Tile btn,Color fill,Color border,bool pressed){
  if(r.Width<=0||r.Height<=0)return;float radius=Math.Min(btn.CornerRadius,Math.Min(r.Width,r.Height)/2f);
  using(var path=new GraphicsPath()){
   if(radius<1)path.AddRectangle(r);else{float d=2*radius;path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);path.CloseFigure();}
   using(var brush=new SolidBrush(Layer(c,btn,fill)))g.FillPath(brush,path);
   if(btn.BorderWidth>0)using(var pen=new Pen(Layer(c,btn,pressed?Palette.Accent:Opaque(btn.BorderColor,border)),btn.BorderWidth)){pen.Alignment=PenAlignment.Inset;g.DrawPath(pen,path);}
  }
 }
 internal static Tile CopyTile(Tile btn){using(var stream=new MemoryStream()){var serializer=new XmlSerializer(typeof(Tile));serializer.Serialize(stream,btn);stream.Position=0;return (Tile)serializer.Deserialize(stream);}}
 static readonly string[] ImageExtensions={".png",".jpg",".jpeg",".bmp",".gif",".ico",".tif",".tiff"};
 internal static void ExportProfile(Profile prof,string path){
  Profile copy;using(var stream=new MemoryStream()){var serializer=new XmlSerializer(typeof(Profile));serializer.Serialize(stream,prof);stream.Position=0;copy=(Profile)serializer.Deserialize(stream);}
  var pack=new ProfilePackage{Profile=copy};var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);long total=0;
  Func<string,string> asset=icon=>{
   if(String.IsNullOrEmpty(icon)||!File.Exists(icon)||!ImageExtensions.Contains(Path.GetExtension(icon).ToLowerInvariant()))return icon;
   string existing;if(map.TryGetValue(icon,out existing))return existing;
   long length=new FileInfo(icon).Length;if(length>16*1024*1024||total+length>32*1024*1024)throw new IOException("Profilbilder: maximal 16 MB pro Bild und 32 MB insgesamt.");
   var rec=new ProfileAsset{Id="@asset:"+Guid.NewGuid().ToString("N"),Extension=Path.GetExtension(icon).ToLowerInvariant(),Data=File.ReadAllBytes(icon)};total+=rec.Data.Length;pack.Assets.Add(rec);map.Add(icon,rec.Id);return rec.Id;
  };
  copy.Icon=asset(copy.Icon);foreach(var pg in copy.Pages)foreach(var btn in pg.Buttons)btn.Icon=asset(btn.Icon);
  using(var file=File.Create(path))new XmlSerializer(typeof(ProfilePackage)).Serialize(file,pack);
 }
 internal static Profile ImportProfile(string path){
  if(new FileInfo(path).Length>48L*1024*1024)throw new IOException("Profildatei ist zu groß.");
  ProfilePackage pack;using(var reader=XmlReader.Create(path,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=48L*1024*1024})){pack=(ProfilePackage)new XmlSerializer(typeof(ProfilePackage)).Deserialize(reader);}
  if(pack.Profile==null||pack.Profile.Pages==null||pack.Profile.Pages.Count==0||pack.Profile.Pages.Count>200)throw new IOException("Ungültiges Profil.");
  if(pack.Profile.Pages.Any(pg=>pg==null||pg.Buttons==null||pg.Buttons.Count>36||pg.Buttons.Any(btn=>btn==null||btn.Steps==null||btn.Steps.Any(step=>step==null))))throw new IOException("Ungültige Buttons.");
  var map=new Dictionary<string,string>(StringComparer.Ordinal);var created=new List<string>();long total=0;
  try{
   foreach(var rec in pack.Assets??new List<ProfileAsset>()){
    if(rec==null||rec.Data==null||rec.Data.Length>16*1024*1024||rec.Id==null||!rec.Id.StartsWith("@asset:",StringComparison.Ordinal)||map.ContainsKey(rec.Id)||!ImageExtensions.Contains(rec.Extension))throw new IOException("Ungültiges Profilbild.");
    total+=rec.Data.Length;if(total>32*1024*1024)throw new IOException("Profilbilder zu groß.");
    string tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+rec.Extension);
    try{File.WriteAllBytes(tmp,rec.Data);string imported=DesignAssets.Import(tmp,true);created.Add(imported);map.Add(rec.Id,imported);}finally{if(File.Exists(tmp))File.Delete(tmp);}
   }
   Func<string,string> restore=icon=>{string found;if(icon!=null&&icon.StartsWith("@asset:",StringComparison.Ordinal)){if(!map.TryGetValue(icon,out found))throw new IOException("Profilbild fehlt.");return found;}if(String.IsNullOrEmpty(icon))return "";
    // Only embedded image data and literal symbol/catalog names can be resolved during rendering.
    if(icon.IndexOfAny(new[]{'/', '\\', ':'})>=0&&!icon.StartsWith("@app:",StringComparison.OrdinalIgnoreCase))return "";
    return icon;};
   pack.Profile.Icon=restore(pack.Profile.Icon);foreach(var pg in pack.Profile.Pages)foreach(var btn in pg.Buttons)btn.Icon=restore(btn.Icon);
   var normalized=new Config{LayoutVersion=18,Profiles=new List<Profile>{pack.Profile}};normalized.Fix();return normalized.Profiles[0];
  }catch{foreach(string file in created)try{File.Delete(file);}catch{}throw;}
 }
}
}
