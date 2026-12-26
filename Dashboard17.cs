using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace TouchDeck {
internal sealed partial class Dashboard {
 string specialView="";
 int settingsTab=0,helpOffset=0,helpKind=0,ytOffset=0;
 string ytSource="";
 readonly Wallpaper clockFace=new Wallpaper();
 readonly YouTubeBridge youtube=new YouTubeBridge();
 string clockError="";
 readonly Dictionary<string,string> docCache=new Dictionary<string,string>();
 static void CopyNewPreferences(Config old,Config next){
  next.DesignPresets=old.DesignPresets;next.TransparentButtons=old.TransparentButtons;next.ButtonTransparency=old.ButtonTransparency;next.RestoreCursorAfterTouch=old.RestoreCursorAfterTouch;next.AutoReturnCursor=old.AutoReturnCursor;next.Equalizer=old.Equalizer;next.GameScanCodes=old.GameScanCodes;next.GameTapMs=old.GameTapMs;
  next.ClockStyle=old.ClockStyle;next.ClockColor=old.ClockColor;next.ClockFacePath=old.ClockFacePath;next.ClockSize=old.ClockSize;next.ClockSeconds=old.ClockSeconds;next.ClockDate=old.ClockDate;next.Clock24Hour=old.Clock24Hour;next.ClockHeader=old.ClockHeader;
  next.YouTubeMode=old.YouTubeMode;next.YouTubeEnabled=old.YouTubeEnabled;next.YouTubeToken=old.YouTubeToken;next.YouTubePlaylistUrl=old.YouTubePlaylistUrl;
 }
 internal static Color TransparentColor(Color color,bool mode,int transparency){
  return !mode?color:Color.FromArgb((int)Math.Round(color.A*(100-Math.Max(0,Math.Min(100,transparency)))/100.0),color.R,color.G,color.B);
 }
 Color ButtonLayer(Color color){return TransparentColor(color,Config.TransparentButtons&&!settingsOpen,Config.ButtonTransparency);}
 void ButtonPanel(Graphics g,RectangleF r,Color fill,Color border,float radius=12){Panel(g,r,ButtonLayer(fill),ButtonLayer(border),radius);}
 void OpenSpecial(string view){CancelGesture();settingsOpen=false;specialView=view;lastExternalProcess="";ytOffset=0;Invalidate();}
 static string OnOff(bool value){return value?Lang22.T("AN"):Lang22.T("AUS");}
 void ReturnMouse(){
  Screen[] current=Screen.AllScreens;Screen target=Screen.PrimaryScreen;
  if(current.Length>1&&Bounds.Contains(new Point(target.Bounds.Left+target.Bounds.Width/2,target.Bounds.Top+target.Bounds.Height/2)))
   target=current.Where(x=>!x.Primary).OrderByDescending(x=>(long)x.Bounds.Width*x.Bounds.Height).First();
  Rectangle area=target.WorkingArea;
  Point destination=new Point(area.Left+area.Width/2,area.Top+area.Height/2);
  if(lastDesktopCursor.HasValue&&target.Bounds.Contains(lastDesktopCursor.Value)&&!Bounds.Contains(lastDesktopCursor.Value))destination=lastDesktopCursor.Value;
  if(Bounds.Contains(destination)&&current.Length==1){
   var corners=new[]{new Point(area.Left+12,area.Top+12),new Point(area.Right-13,area.Top+12),new Point(area.Left+12,area.Bottom-13),new Point(area.Right-13,area.Bottom-13)};
   foreach(var corner in corners)if(area.Contains(corner)&&!Bounds.Contains(corner)){destination=corner;break;}
  }
  try{Cursor.Position=destination;RememberDesktopCursor();Status(Lang22.T("Maus zum Desktop zurückgeholt"),true);}catch(Exception e){Status(e.Message,false);}
 }
 Screen DesktopScreen(){
  Screen desktop=Screen.PrimaryScreen;
  if(screens.Length>1){if(lastDesktopCursor.HasValue&&!screens[screenIndex].Bounds.Contains(lastDesktopCursor.Value))desktop=Screen.FromPoint(lastDesktopCursor.Value);else if(screens[screenIndex].Primary)desktop=screens.First(s=>!s.Primary);}
  return desktop;
 }
 DialogResult DesktopDialog(CommonDialog dialog){
  Rectangle area=DesktopScreen().WorkingArea;
  using(var host=new Form{StartPosition=FormStartPosition.Manual,FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,Opacity=0,Bounds=new Rectangle(area.Left+area.Width/2,area.Top+area.Height/2,1,1)}){
   host.Show();return dialog.ShowDialog(host);
  }
 }
 void LoadClockFace(){clockError="";try{clockFace.Set(Config.ClockFacePath);}catch(Exception e){clockFace.Dispose();clockError=e.Message;}}
 void ChooseClockFace(){
  using(var dlg=new OpenFileDialog{Title=Lang22.T("Eigenes Zifferblatt ohne Zeiger wählen"),Filter=Lang22.T("Zifferblätter (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp"),CheckFileExists=true}){
   if(DesktopDialog(dlg)!=DialogResult.OK)return;
   try{var path=DesignAssets.Import(dlg.FileName,false);clockFace.Set(path);Config.ClockFacePath=path;Config.ClockStyle="Eigenes Zifferblatt";clockError="";Save();Status(Lang22.T("Zifferblatt übernommen"),true);}catch(Exception e){Status(e.Message,false);}
  }
 }
 void ChooseClockColor(){
  using(var dlg=new ColorDialog{Color=Palette.Parse(Config.ClockColor),FullOpen=true}){
   if(DesktopDialog(dlg)!=DialogResult.OK)return;Config.ClockColor=String.Format("#{0:X2}{1:X2}{2:X2}",dlg.Color.R,dlg.Color.G,dlg.Color.B);Save();Invalidate();
  }
 }
 void CycleClock(){var styles=ClockDesign.Styles;Config.ClockStyle=styles[(Array.IndexOf(styles,Config.ClockStyle)+1)%styles.Length];Save();Invalidate();}
 void SetClockSize(int delta){Config.ClockSize=Math.Max(50,Math.Min(100,Config.ClockSize+delta));Save();Invalidate();}
 void ChangeTransparency(int value){Config.ButtonTransparency=Math.Max(0,Math.Min(100,value));Save();Invalidate();}
 void OpenLink(string url){try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch(Exception e){Status(e.Message,false);}}
 void DrawClockPage(Graphics g){
  Txt(g,Lang22.T("Uhr"),new RectangleF(mainLeft,14,mainW-160,54),34,Palette.Text,FontStyle.Bold);
  Small(g,"clock-settings",Lang22.T("Design ändern"),mainRight-164,25,164,50,()=>{SetSettings(true);settingsTab=2;});
  ClockDesign.Draw(g,new RectangleF(mainLeft,110,mainW,530),Config,DateTime.Now,clockFace);
 }
 void SettingCard(Graphics g,float x,float y,float width,float height,string title){
  Panel(g,new RectangleF(x,y,width,height),Palette.Panel,Palette.Border,14);
  Txt(g,title,new RectangleF(x+18,y+12,width-36,42),23,Palette.Text,FontStyle.Bold);
 }
 void SettingsLabel(Graphics g,string text,float x,float y,float width,float height=30){Txt(g,text,new RectangleF(x,y,width,height),16,Palette.Muted);}
 void DrawSettings(Graphics g){
  Txt(g,Lang22.T("Einstellungen"),new RectangleF(mainLeft,10,mainW-170,51),34,Palette.Text,FontStyle.Bold);
  Txt(g,"TouchDeck v"+UpdateService.Display(UpdateService.Current),new RectangleF(mainLeft,60,mainW-170,27),16,Palette.Muted);
  Small(g,"settings-back",Lang22.T("Zurück"),mainRight-142,25,142,54,()=>SetSettings(false));
  string[] names={Lang22.T("Allgemein"),"Design",Lang22.T("Uhren"),"YouTube",Lang22.T("Updates & Hilfe")};
  float tabW=mainW/names.Length;
  for(int i=0;i<names.Length;i++){int index=i;Small(g,"settingstab"+i,names[i],mainLeft+i*tabW,100,tabW-7,50,()=>{settingsTab=index;helpOffset=0;Invalidate();},settingsTab==i);}
  float w=(mainW-14)/2,a=mainLeft,b=a+w+14,pad=18,bw=w-36;
  if(settingsTab==0){
   SettingCard(g,a,166,w,478,Lang22.T("TouchDeck verwalten"));SettingCard(g,b,166,w,478,Lang22.T("Maus, Fokus & Spieltasten"));
   Small(g,"editor",Lang22.T("Editor öffnen"),a+pad,224,bw,52,OpenEditor);Small(g,"monitor",Lang22.T("Monitor wechseln"),a+pad,285,bw,54,NextMonitor);
   SettingsLabel(g,"Monitor "+(screenIndex+1)+Lang22.T(" von ")+screens.Length,a+pad,345,bw);
   Small(g,"settings-auto",Lang22.T("Auto-Profil: ")+OnOff(Config.AutoProfile),a+pad,389,bw,52,()=>{Config.AutoProfile=!Config.AutoProfile;Save();},Config.AutoProfile);
   Small(g,"startup",Lang22.T("Windows-Autostart: ")+OnOff(startupRegistered),a+pad,449,bw,53,ToggleStartup,startupRegistered);
   Small(g,"language22",LanguageButton22(),a+pad,510,bw,49,ChooseLanguage22);Small(g,"exit",Lang22.T("TouchDeck beenden"),a+pad,570,bw,52,()=>{if(MessageBox.Show(this,Lang22.T("TouchDeck wirklich beenden?"),"TouchDeck",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)Close();});
   Small(g,"return-mouse",Lang22.T("Maus zurück auf Desktop"),b+pad,227,bw,62,ReturnMouse);
   Small(g,"restore-touch",Lang22.T("Maus nach Touch zurück: ")+OnOff(Config.RestoreCursorAfterTouch),b+pad,302,bw,62,()=>{Config.RestoreCursorAfterTouch=!Config.RestoreCursorAfterTouch;Save();},Config.RestoreCursorAfterTouch);
   Small(g,"auto-mouse",Lang22.T("Maus automatisch zurück: ")+OnOff(Config.AutoReturnCursor),b+pad,369,bw,48,ToggleAutoCursor,Config.AutoReturnCursor);
   Small(g,"game-input-mode",Lang22.T("Spiel-Eingabe: ")+(Config.GameScanCodes?"Scancode":Lang22.T("Virtuelle Taste")),b+pad,425,bw,50,()=>{Config.GameScanCodes=!Config.GameScanCodes;Save();},Config.GameScanCodes);
   Small(g,"game-tap-duration",Lang22.T("Spiel-Tastendruck: ")+Config.GameTapMs+" ms",b+pad,488,bw,50,()=>{int[] delays={50,90,120,160,220};Config.GameTapMs=delays[(Array.IndexOf(delays,Config.GameTapMs)+1)%delays.Length];Save();});
   SettingsLabel(g,Lang22.T("Maus-Automatik: nur bei separatem Zweitdisplay."),b+pad,548,bw,33);Small(g,"auto-mouse-pause",Lang22.T("Maus 30 Sek. freigeben"),b+pad,588,bw,42,PauseAutoCursor);
  }else if(settingsTab==1){
   SettingCard(g,a,166,w,478,Lang22.T("Hintergrund"));SettingCard(g,b,166,w,478,Lang22.T("Transparenz"));
   var prev=new RectangleF(a+pad,223,bw,135);Panel(g,prev,Palette.Bg,Palette.Border,9);
   if(wallpaper.Active){var st=g.Save();using(var clip=Round(prev,9)){g.SetClip(clip,CombineMode.Intersect);wallpaper.Draw(g,prev,Config.WallpaperFit,Config.WallpaperDim);}g.Restore(st);}
   else Txt(g,String.IsNullOrEmpty(wallpaperError)?Lang22.T("Kein Hintergrundbild"):Lang22.T("Bild nicht verfügbar"),prev,17,Palette.Muted,FontStyle.Regular,true);
   Small(g,"wallpaper-choose",Lang22.T("Bild / GIF wählen"),a+pad,369,bw,50,PickWallpaper);
   Small(g,"wallpaper-remove",Lang22.T("Entfernen"),a+pad,427,bw,46,RemoveWallpaper);
   string fit=Config.WallpaperFit=="Cover"?Lang22.T("Füllen"):Config.WallpaperFit=="Contain"?Lang22.T("Einpassen"):Lang22.T("Strecken");
   Small(g,"wallpaper-fit",Lang22.T("Darstellung: ")+fit,a+pad,480,bw,48,CycleFit);
   SettingsLabel(g,Lang22.T("Abdunklung: ")+Config.WallpaperDim+" %",a+pad,534,bw);
   Small(g,"wallpaper-dim-less","−",a+pad,573,(bw-10)/2,48,()=>Dim(-10));
   Small(g,"wallpaper-dim-more","+",a+pad+(bw+10)/2,573,(bw-10)/2,48,()=>Dim(10));
   Small(g,"transparent-toggle",Lang22.T("Transparentmodus: ")+OnOff(Config.TransparentButtons),b+pad,223,bw,54,()=>{Config.TransparentButtons=!Config.TransparentButtons;Save();},Config.TransparentButtons);
   SettingsLabel(g,Lang22.T("Button-Transparenz: ")+Config.ButtonTransparency+" %",b+pad,283,bw,32);
   var bar=new RectangleF(b+pad,323,bw,43);Panel(g,bar,Palette.Panel2,Palette.Border,8);
   using(var br=new SolidBrush(Palette.Accent))g.FillRectangle(br,bar.X+3,bar.Y+3,(bar.Width-6)*Config.ButtonTransparency/100f,bar.Height-6);
   HitBox("transparent-slider",bar,q=>ChangeTransparency((int)Math.Round((q.X-bar.X)/bar.Width*100)));
   Small(g,"trans-less","− 5 %",b+pad,379,(bw-10)/2,49,()=>ChangeTransparency(Config.ButtonTransparency-5));
   Small(g,"trans-more","+ 5 %",b+pad+(bw+10)/2,379,(bw-10)/2,49,()=>ChangeTransparency(Config.ButtonTransparency+5));
   var example=new RectangleF(b+pad,443,bw,126);
   using(var gradient=new LinearGradientBrush(example,Color.FromArgb(37,76,139),Color.FromArgb(132,41,108),32f))g.FillRectangle(gradient,example);
   if(wallpaper.Active)wallpaper.Draw(g,example,Config.WallpaperFit,Config.WallpaperDim);
   var tile=new RectangleF(example.X+18,example.Y+10,example.Width-36,example.Height-20);
   Panel(g,tile,TransparentColor(Palette.Panel2,Config.TransparentButtons,Config.ButtonTransparency),TransparentColor(Palette.Border,Config.TransparentButtons,Config.ButtonTransparency),14);
   Txt(g,"♫",new RectangleF(tile.X,tile.Y+3,tile.Width,51),40,Palette.Text,FontStyle.Bold,true);
   Txt(g,"Play / Pause",new RectangleF(tile.X,tile.Y+53,tile.Width,43),22,Palette.Text,FontStyle.Bold,true);
   Small(g,"design-presets",Lang22.T("Design-Presets verwalten"),b+pad,581,bw,46,ManagePresets);
  }else if(settingsTab==2){
   SettingCard(g,a,166,w,478,Lang22.T("Uhrendesign"));SettingCard(g,b,166,w,478,Lang22.T("Live-Vorschau"));
   Small(g,"clock-style",Lang22.T(Config.ClockStyle)+"  ›",a+pad,224,bw,52,CycleClock);
   Small(g,"clock-color",Lang22.T("Farbe auswählen"),a+pad,284,bw,49,ChooseClockColor);
   Small(g,"clock-seconds",Lang22.T("Sekunden: ")+OnOff(Config.ClockSeconds),a+pad,341,(bw-10)/2,46,()=>{Config.ClockSeconds=!Config.ClockSeconds;Save();},Config.ClockSeconds);
   Small(g,"clock-format",Config.Clock24Hour?Lang22.T("24 Stunden"):Lang22.T("12 Stunden"),a+pad+(bw+10)/2,341,(bw-10)/2,46,()=>{Config.Clock24Hour=!Config.Clock24Hour;Save();});
   Small(g,"clock-date",Lang22.T("Datum: ")+OnOff(Config.ClockDate),a+pad,395,(bw-10)/2,46,()=>{Config.ClockDate=!Config.ClockDate;Save();},Config.ClockDate);
   Small(g,"clock-header",Lang22.T("Deck-Kopf: ")+OnOff(Config.ClockHeader),a+pad+(bw+10)/2,395,(bw-10)/2,46,()=>{Config.ClockHeader=!Config.ClockHeader;Save();},Config.ClockHeader);
   SettingsLabel(g,Lang22.T("Uhrgröße: ")+Config.ClockSize+" %",a+pad,452,bw);
   Small(g,"clock-size-less","−",a+pad,487,(bw-10)/2,44,()=>SetClockSize(-10));Small(g,"clock-size-more","+",a+pad+(bw+10)/2,487,(bw-10)/2,44,()=>SetClockSize(10));
   Small(g,"clock-face",Lang22.T("Eigenes Zifferblatt importieren"),a+pad,548,bw,62,ChooseClockFace);
   var prev=new RectangleF(b+pad,224,bw,260);Panel(g,prev,Palette.Bg,Palette.Border,10);
   if(wallpaper.Active)wallpaper.Draw(g,prev,Config.WallpaperFit,Config.WallpaperDim);
   ClockDesign.Draw(g,prev,Config,DateTime.Now,clockFace);
   if(!String.IsNullOrEmpty(clockError))SettingsLabel(g,Lang22.T("Zifferblatt fehlt – Standardanzeige"),b+pad,486,bw);
   Small(g,"clock-rainmeter",Lang22.T("Design-Ideen: Rainmeter"),b+pad,520,bw,45,()=>OpenLink("https://www.rainmeter.net/discover/"));
   Small(g,"clock-commons",Lang22.T("Zifferblätter: Wikimedia Commons"),b+pad,575,bw,45,()=>OpenLink("https://commons.wikimedia.org/wiki/Category:Clock_faces"));
  }else if(settingsTab==3){
   DrawYouTubeSettings(g,a,b,w,pad,bw);
  }else{
   float lw=Math.Min(350,mainW*.38f),dx=mainLeft+lw+14,dw=mainW-lw-14;
   SettingCard(g,mainLeft,166,lw,478,Lang22.T("Versionsupdates"));
   Small(g,"update-config",Lang22.T("Update-Einstellungen"),mainLeft+18,224,lw-36,53,ConfigureUpdates);
   SettingsLabel(g,Config.AutoUpdateCheck?Lang22.T("Auto-Prüfung alle ")+Config.UpdateCheckHours+Lang22.T(" Std."):Lang22.T("Automatische Prüfung aus"),mainLeft+18,283,lw-36);
   Small(g,"update-check",updateBusy==0?Lang22.T("Jetzt prüfen"):Lang22.T("Prüfe …"),mainLeft+18,320,lw-36,50,CheckUpdates);
   using(var f=new Font("Segoe UI",15,FontStyle.Regular,GraphicsUnit.Pixel))using(var br=new SolidBrush(Palette.Muted))g.DrawString(updateStatus,f,br,new RectangleF(mainLeft+18,381,lw-36,88));
   if(updateInfo!=null&&updateInfo.Newer)Small(g,"update-download",Lang22.T("Download öffnen"),mainLeft+18,473,lw-36,51,OpenUpdate,true);
   SettingsLabel(g,Lang22.T("Installation manuell"),mainLeft+18,572,lw-36);
   SettingCard(g,dx,166,dw,478,Lang22.T("Anleitung & Änderungen"));
   Small(g,"readme","README",dx+18,222,(dw-46)/2,45,()=>{helpKind=0;helpOffset=0;},helpKind==0);
   Small(g,"changelog",Lang22.T("Änderungsprotokoll"),dx+18+(dw-26)/2,222,(dw-46)/2,45,()=>{helpKind=1;helpOffset=0;},helpKind==1);
   DrawDocument(g,new RectangleF(dx+18,276,dw-36,296),helpKind==0?"HILFE.txt":"CHANGELOG.txt");
   Small(g,"doc-prev","↑",dx+18,582,70,44,()=>{helpOffset=Math.Max(0,helpOffset-10);});
   Small(g,"doc-next","↓",dx+96,582,70,44,()=>{helpOffset+=10;});
   Small(g,"doc-open",Lang22.T("Datei öffnen"),dx+dw-151,582,133,44,()=>OpenDoc(helpKind==0?"HILFE.txt":"CHANGELOG.txt"));
  }
 }
 string DocText(string name){
  string value;if(docCache.TryGetValue(name,out value))return value;
  string path=Path.Combine(Bundle21.Root,name);try{value=File.ReadAllText(path);}catch{value=name=="HILFE.txt"?Lang22.T("TouchDeck: Profile links wählen, im Editor eigene Buttons und Aktionen hinzufügen. Design, Uhr und YouTube in Einstellungen konfigurieren."):Lang22.T("Version 1.7: Transparenz, Uhren, YouTube-Browseranbindung, Maus zurückholen und integrierte Hilfe.");}
  docCache[name]=value;return value;
 }
 void OpenDoc(string name){string path=Path.Combine(Bundle21.Root,name);if(File.Exists(path))OpenLink(path);else Status(Lang22.T("Dokument nicht gefunden"),false);}
 void DrawDocument(Graphics g,RectangleF r,string name){
  var rows=new List<string>();
  using(var f=new Font("Segoe UI",16,FontStyle.Regular,GraphicsUnit.Pixel)){
   foreach(string raw in DocText(name).Replace("\r","").Split('\n')){
    string line="";
    foreach(string word in raw.Split(' ')){string candidate=line.Length==0?word:line+" "+word;if(line.Length>0&&g.MeasureString(candidate,f).Width>r.Width-4){rows.Add(line);line=word;}else line=candidate;}
    rows.Add(line);
   }
   int count=(int)(r.Height/23);helpOffset=Math.Max(0,Math.Min(helpOffset,Math.Max(0,rows.Count-count)));
   for(int i=0;i<count&&helpOffset+i<rows.Count;i++)Txt(g,rows[helpOffset+i],new RectangleF(r.X,r.Y+i*23,r.Width,23),16,Palette.Text);
  }
 }
 void EnsureYouTube(){youtube.Configure(Config.YouTubeMode=="Connector"&&Config.YouTubeEnabled,Config.YouTubeToken);}
 void ToggleYouTube(){
  Config.YouTubeEnabled=!Config.YouTubeEnabled;if(Config.YouTubeEnabled&&!YouTubeBridge.ValidToken(Config.YouTubeToken))Config.YouTubeToken=YouTubeBridge.NewToken();
  EnsureYouTube();Save();Invalidate();
 }
 void CopyYouTubeCode(){if(!YouTubeBridge.ValidToken(Config.YouTubeToken)){Config.YouTubeToken=YouTubeBridge.NewToken();Save();}try{Clipboard.SetText(Config.YouTubeToken);Status(Lang22.T("Kopplungscode kopiert"),true);}catch(Exception e){Status(e.Message,false);}}
 void ResetYouTubeCode(){Config.YouTubeToken=YouTubeBridge.NewToken();EnsureYouTube();Save();Status(Lang22.T("Neuer Code – Erweiterung erneut koppeln"),true);}
 void OpenExtensionFolder(){var path=Path.Combine(Bundle21.Root,"YouTube-Connector");if(Directory.Exists(path))OpenLink(path);else Status(Lang22.T("YouTube-Connector fehlt im Programmordner"),false);}
 void EditPlaylist(){
  using(var dlg=new Form{Text=Lang22.T("YouTube-Playlist einstellen"),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.Manual,ClientSize=new Size(570,165),BackColor=Palette.Bg,ForeColor=Palette.Text,Font=new Font("Segoe UI",10)}){
   var area=DesktopScreen().WorkingArea;dlg.Location=new Point(area.X+(area.Width-dlg.Width)/2,area.Y+(area.Height-dlg.Height)/2);
   var label=new Label{Text=Lang22.T("YouTube-/YouTube-Music-Playlist- oder Videolink"),AutoSize=false,Bounds=new Rectangle(16,12,538,32)};
   var input=new TextBox{Text=Config.YouTubePlaylistUrl,Bounds=new Rectangle(16,48,538,30)};
   var ok=new Button{Text=Lang22.T("Speichern"),Bounds=new Rectangle(430,105,124,39)};var cancel=new Button{Text=Lang22.T("Abbrechen"),Bounds=new Rectangle(300,105,120,39),DialogResult=DialogResult.Cancel};
   dlg.Controls.AddRange(new Control[]{label,input,ok,cancel});dlg.AcceptButton=ok;dlg.CancelButton=cancel;
   ok.Click+=(s,e)=>{string url=input.Text.Trim();if(url.Length>0&&!YouTubeBridge.ValidPageUrl(url)){MessageBox.Show(dlg,Lang22.T("Nur HTTPS-Links von youtube.com oder music.youtube.com."),"TouchDeck");return;}if(Config.YouTubePlaylistUrl!=url)webplayer.Stop();Config.YouTubePlaylistUrl=url;Save();dlg.DialogResult=DialogResult.OK;dlg.Close();};dlg.ShowDialog();
  }
 }
 void OpenPlaylist(){OpenLink(YouTubeBridge.ValidPageUrl(Config.YouTubePlaylistUrl)?Config.YouTubePlaylistUrl:"https://music.youtube.com/");}
 void DrawConnectorSettings(Graphics g,float a,float b,float w,float pad,float bw){
  SettingCard(g,a,166,w,478,Lang22.T("Browser-Verbindung"));SettingCard(g,b,166,w,478,Lang22.T("Einmalige Einrichtung"));
  Small(g,"youtube-enable",Lang22.T("YouTube-Anbindung: ")+OnOff(Config.YouTubeEnabled),a+pad,224,bw,56,ToggleYouTube,Config.YouTubeEnabled);
  SettingsLabel(g,Config.YouTubeEnabled?youtube.State:Lang22.T("Lokale Verbindung deaktiviert"),a+pad,284,bw,40);
  Small(g,"youtube-copy",Lang22.T("Kopplungscode kopieren"),a+pad,337,bw,52,CopyYouTubeCode);
  Small(g,"youtube-reset",Lang22.T("Neuen Code erstellen"),a+pad,399,bw,46,ResetYouTubeCode);
  Small(g,"youtube-url",Lang22.T("Playlist-Link einstellen"),a+pad,455,bw,51,EditPlaylist);
  Small(g,"youtube-launch",Lang22.T("YouTube öffnen"),a+pad,521,bw,52,OpenPlaylist);
  SettingsLabel(g,Lang22.T("1. Chrome/Edge: Erweiterungen öffnen."),b+pad,223,bw,35);
  SettingsLabel(g,Lang22.T("2. Entwicklermodus einschalten."),b+pad,264,bw,35);
  SettingsLabel(g,Lang22.T("3. Entpackte Erweiterung laden."),b+pad,305,bw,35);
  Small(g,"youtube-extension",Lang22.T("Connector-Ordner öffnen"),b+pad,346,bw,52,OpenExtensionFolder);
  SettingsLabel(g,Lang22.T("4. Connector-Symbol: Code einfügen."),b+pad,411,bw,35);
  SettingsLabel(g,Lang22.T("5. YouTube / Music öffnen und neu laden."),b+pad,451,bw,36);
  SettingsLabel(g,Lang22.T("Nur der lokale Browser wird gesteuert."),b+pad,497,bw,36);
  Small(g,"youtube-help",Lang22.T("Browser-Anleitung"),b+pad,552,bw,55,()=>OpenLink("https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world"));
 }
 void SendYouTube(YouTubeSession source,string command,string key=""){
  if(source==null){Status(Lang22.T("Kein verbundener YouTube-Tab"),false);return;}
  if(youtube.Queue(source.Source,command,key))Status(Lang22.T("Befehl an Browser vorgemerkt"),true);else Status(Lang22.T("Tab nicht verfügbar oder Befehl läuft"),false);
 }
 void MediaFallback(string command){RunAction(()=>Media.Execute(command,Config.MediaTarget));}
 void DrawConnectorYouTube(Graphics g){
  Txt(g,"YouTube",new RectangleF(mainLeft,14,mainW-160,53),34,Palette.Text,FontStyle.Bold);
  Small(g,"yt-mode","Connector",mainRight-322,25,158,50,CycleYouTubeMode);Small(g,"yt-config",Lang22.T("Einstellungen"),mainRight-150,25,150,50,()=>{SetSettings(true);settingsTab=3;});
  var all=youtube.Sessions();var source=all.FirstOrDefault(candidateSession=>candidateSession.Source==ytSource)??all.FirstOrDefault();
  if(source!=null&&ytSource!=source.Source){ytSource=source.Source;ytOffset=0;}
  float lw=Math.Max(300,mainW*.38f),dx=mainLeft+lw+14,dw=mainW-lw-14;
  Panel(g,new RectangleF(mainLeft,108,lw,538),ButtonLayer(Palette.Panel),ButtonLayer(Palette.Border),14);
  Panel(g,new RectangleF(dx,108,dw,538),ButtonLayer(Palette.Panel),ButtonLayer(Palette.Border),14);
  float x=mainLeft+18,ww=lw-36;
  Txt(g,source==null?Lang22.T("Medien"):source.Site,new RectangleF(x,124,ww,45),25,Palette.Text,FontStyle.Bold);
  Txt(g,source==null?(Config.YouTubeEnabled?youtube.State:Lang22.T("Browser-Connector aus")):source.Playing?Lang22.T("Wiedergabe"):Lang22.T("Pausiert"),new RectangleF(x,170,ww,32),17,source!=null?Palette.Good:Palette.Muted);
  string title=source==null?media.Title:source.Title;string artist=source==null?media.Artist:source.Artist;
  Txt(g,String.IsNullOrWhiteSpace(title)?Lang22.T("Noch kein Titel"):title,new RectangleF(x,217,ww,59),25,Palette.Text,FontStyle.Bold);
  Txt(g,artist,new RectangleF(x,280,ww,35),17,Palette.Muted);
  float cw=(ww-16)/3;Small(g,"yt-prev","◀",x,335,cw,63,()=>{if(source!=null)SendYouTube(source,"previous");else MediaFallback("MediaPrevious");});
  Small(g,"yt-play",(source!=null?source.Playing:media.Playing)?"Ⅱ":"▶",x+cw+8,335,cw,63,()=>{if(source!=null)SendYouTube(source,"toggle");else MediaFallback("MediaToggle");});
  Small(g,"yt-next","▶▶",x+2*cw+16,335,cw,63,()=>{if(source!=null)SendYouTube(source,"next");else MediaFallback("MediaNext");});
  Small(g,"yt-open",Lang22.T("Playlist im Browser öffnen"),x,419,ww,57,OpenPlaylist);
  if(all.Count>1)Small(g,"yt-source",Lang22.T("Tab wechseln (")+all.Count+")",x,489,ww,51,()=>{ytSource=all[(all.IndexOf(source)+1)%all.Count].Source;ytOffset=0;});
  SettingsLabel(g,source==null?Lang22.T("Ersatz: Windows-Medientasten"):source.Feedback,x,574,ww,46);
  Txt(g,Lang22.T("Warteschlange / Playlist"),new RectangleF(dx+18,124,dw-36,42),24,Palette.Text,FontStyle.Bold);
  if(source==null||source.Tracks.Count==0){
   Txt(g,source==null?Lang22.T("Kein Browser verbunden"):Lang22.T("Keine Playlist im geöffneten Tab"),new RectangleF(dx+18,238,dw-36,46),22,Palette.Text,FontStyle.Bold,true);
   Txt(g,source==null?Lang22.T("Connector in Einstellungen koppeln."):Lang22.T("Playlist oder Warteschlange im Browser öffnen."),new RectangleF(dx+18,290,dw-36,44),17,Palette.Muted,FontStyle.Regular,true);
  }else{
   int count=source.Tracks.Count,max=Math.Max(0,count-6);ytOffset=Math.Max(0,Math.Min(max,ytOffset));
   for(int i=0;i<Math.Min(6,count-ytOffset);i++){
    var track=source.Tracks[i+ytOffset];var r=new RectangleF(dx+16,175+i*67,dw-32,59);
    ButtonPanel(g,r,track.Current?Palette.Parse("#36365c"):Palette.Panel2,track.Current?Palette.Accent:Palette.Border,10);
    Txt(g,track.Current?"▶":(i+ytOffset+1).ToString(),new RectangleF(r.X+8,r.Y+5,37,49),16,track.Current?Palette.Good:Palette.Muted,FontStyle.Bold,true);
    Txt(g,track.Title,new RectangleF(r.X+50,r.Y+4,r.Width-60,27),19,Palette.Text,FontStyle.Bold);
    Txt(g,track.Artist,new RectangleF(r.X+50,r.Y+33,r.Width-60,23),14,Palette.Muted);
    HitBox("yt-song-"+track.Key,r,q=>SendYouTube(source,"select",track.Key));
   }
   Small(g,"yt-up","↑",dx+16,589,68,44,()=>{ytOffset=Math.Max(0,ytOffset-6);});
   Small(g,"yt-down","↓",dx+92,589,68,44,()=>{ytOffset=Math.Min(max,ytOffset+6);});
   Txt(g,(ytOffset+1)+"–"+Math.Min(count,ytOffset+6)+" / "+count,new RectangleF(dx+170,589,dw-186,44),16,Palette.Muted);
  }
 }
}
}
