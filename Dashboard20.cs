using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace TouchDeck {
internal sealed partial class Dashboard {
 bool startupRegistered=StartupService.IsRegistered();
 Point? lastPrimaryCursor;
 DateTime cursorPauseUntil=DateTime.MinValue,nextMonitorCheck=DateTime.MinValue,nextEqCheck=DateTime.MinValue;
 string eqStatus=Lang22.T("Nicht verbunden – Equalizer APO erforderlich");
 void ToggleStartup(){
  try{StartupService.Set(!StartupService.IsRegistered(),Application.ExecutablePath);startupRegistered=StartupService.IsRegistered();Status(startupRegistered?Lang22.T("Windows-Autostart registriert"):Lang22.T("Windows-Autostart ausgeschaltet"),true);}
  catch(Exception ex){Status("Autostart: "+ex.Message,false);}
 }
 void ToggleAutoCursor(){Config.AutoReturnCursor=!Config.AutoReturnCursor;cursorPauseUntil=DateTime.MinValue;Save();Status(Config.AutoReturnCursor?Lang22.T("Automatische Mausrückführung AN"):Lang22.T("Automatische Mausrückführung AUS"),true);}
 void PauseAutoCursor(){cursorPauseUntil=DateTime.UtcNow.AddSeconds(30);Status(Lang22.T("Maus 30 Sekunden freigegeben"),true);}
 internal static bool ShouldAutoReturn(Rectangle deckScreen,Rectangle primaryScreen,Point cursor,bool enabled,bool suspended){
  return enabled&&!suspended&&deckScreen!=primaryScreen&&deckScreen.Contains(cursor)&&!primaryScreen.Contains(cursor);
 }
 internal static Point PrimaryDestination(Rectangle primary,Rectangle workArea,Point? previous){
  if(previous.HasValue&&primary.Contains(previous.Value))return previous.Value;
  Rectangle safe=workArea.Width>0&&workArea.Height>0?workArea:primary;
  return new Point(safe.Left+safe.Width/2,safe.Top+safe.Height/2);
 }
 Screen PrimaryForCursor(){return screens==null?null:screens.FirstOrDefault(display=>display.Primary);}
 Point? AutoCursorDestination(){
  if(!Config.AutoReturnCursor||screens==null||screens.Length<2||screenIndex<0||screenIndex>=screens.Length||screens[screenIndex].Primary)return null;
  var primary=PrimaryForCursor();if(primary==null)return null;
  return PrimaryDestination(primary.Bounds,primary.WorkingArea,lastPrimaryCursor);
 }
 void TrackPrimaryCursor(Point pos){var primary=PrimaryForCursor();if(primary!=null&&primary.Bounds.Contains(pos))lastPrimaryCursor=pos;}
 void AdvanceAutoCursor(){
  if(!Config.AutoReturnCursor||screens==null||screens.Length<2||screenIndex<0||screenIndex>=screens.Length||screens[screenIndex].Primary)return;
  // Touch must finish before the real mouse is moved. Settings, editor and
  // dialog interactions are never trapped. Ctrl+Shift is a temporary override.
  bool suspended=pointerId!=-1||mouseActive||gestureTile!=null||settingsOpen||DateTime.UtcNow<cursorPauseUntil||
   (DateTime.UtcNow-pointerTime).TotalMilliseconds<180||Control.MouseButtons!=MouseButtons.None||
   (Control.ModifierKeys&(Keys.Control|Keys.Shift))==(Keys.Control|Keys.Shift);
  if(suspended)return;
  foreach(Form form in Application.OpenForms)if(form!=this&&form.Visible)return;
  var primary=PrimaryForCursor();if(primary==null)return;
  Point pos=Cursor.Position;
  if(!ShouldAutoReturn(screens[screenIndex].Bounds,primary.Bounds,pos,true,false))return;
  Point destination=PrimaryDestination(primary.Bounds,primary.WorkingArea,lastPrimaryCursor);
  try{Cursor.Position=destination;RememberDesktopCursor();}catch{}
 }
 void CheckMonitorLayout(DateTime now){
  if(now<nextMonitorCheck)return;nextMonitorCheck=now.AddSeconds(2);startupRegistered=StartupService.IsRegistered();
  try{
   var current=Screen.AllScreens;
   bool changed=screens==null||current.Length!=screens.Length;
   if(!changed)for(int i=0;i<current.Length;i++)if(current[i].DeviceName!=screens[i].DeviceName||current[i].Bounds!=screens[i].Bounds||current[i].Primary!=screens[i].Primary){changed=true;break;}
   if(changed&&current.Length>0){CancelGesture();screens=current;screenIndex=SelectMonitor();Place();}
  }catch{}
 }
 void RefreshEq(){
  if(DateTime.UtcNow<nextEqCheck)return;
  nextEqCheck=DateTime.UtcNow.AddSeconds(3);eqStatus=ApoEqualizer.Describe(Config.Equalizer);
 }
 void EqChanged(Action<EqualizerSettings> change){
  try{
   var previous=Config.Equalizer;var next=previous.Copy();change(next);next.Fix();
   if(previous.Enabled||next.Enabled)ApoEqualizer.Apply(next);
   Config.Equalizer=next;Save();nextEqCheck=DateTime.MinValue;RefreshEq();Status(next.Enabled?Lang22.T("APO-Filterdatei aktualisiert"):Lang22.T("Equalizer-Einstellung gespeichert"),true);
  }catch(Exception ex){Status("EQ: "+ex.Message,false);nextEqCheck=DateTime.MinValue;RefreshEq();}
 }
 void SelectEqOutput(){
  var output=audio.Master;if(output==null){Status(Lang22.T("Kein aktives Windows-Ausgabegerät erkannt"),false);return;}
  string id=ApoEqualizer.EndpointGuid(output.Id);if(id==""){Status(Lang22.T("Ausgabegerät konnte nicht eindeutig zugeordnet werden"),false);return;}
  EqChanged(eq=>{eq.DeviceId=id;eq.DeviceName=output.Name;});
 }
 void ToggleEq(){
  if(Config.Equalizer.Enabled){EqChanged(eq=>eq.Enabled=false);return;}
  if(String.IsNullOrWhiteSpace(Config.Equalizer.Folder)){Status(Lang22.T("Zuerst Equalizer APO verbinden"),false);return;}
  if(Config.Equalizer.DeviceId==""){SelectEqOutput();if(Config.Equalizer.DeviceId=="")return;}
  EqChanged(eq=>eq.Enabled=true);
 }
 void ConnectEq(){
  if(!String.IsNullOrWhiteSpace(Config.Equalizer.Folder)&&ApoEqualizer.IsLinked(Config.Equalizer.Folder)){Status(Lang22.T("APO bereits verbunden. Zum Wechsel zuerst trennen."),true);return;}
  string found=ApoEqualizer.FindFolder();
  using(var dlg=new OpenFileDialog{Title=Lang22.T("Equalizer APO config.txt auswählen"),Filter=Lang22.T("Equalizer APO (config.txt)|config.txt|Textdateien (*.txt)|*.txt"),FileName="config.txt",CheckFileExists=true}){
   if(found!="")dlg.InitialDirectory=found;
   if(DesktopDialog(dlg)!=DialogResult.OK)return;
   string folder=Path.GetDirectoryName(dlg.FileName);
   if(!String.Equals(Path.GetFileName(dlg.FileName),"config.txt",StringComparison.OrdinalIgnoreCase)||!ApoEqualizer.ValidFolder(folder)){Status(Lang22.T("Kein gültiger Equalizer-APO-Konfigurationsordner"),false);return;}
   if(MessageBox.Show(Lang22.T("TouchDeck legt eine eigene Filterdatei an und fügt eine Include-Zeile zu Beginn von config.txt hinzu. Die bisherige Datei wird gesichert. EQ bleibt zunächst AUS. Fortfahren?"),Lang22.T("Equalizer APO verbinden"),MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
   try{
    var next=Config.Equalizer.Copy();next.Folder=folder;next.Enabled=false;
    var output=audio.Master;if(output!=null){next.DeviceId=ApoEqualizer.EndpointGuid(output.Id);next.DeviceName=output.Name;}
    next.Fix();ApoEqualizer.RegisterFiles(folder,next);Config.Equalizer=next;Save();nextEqCheck=DateTime.MinValue;RefreshEq();Status(Lang22.T("APO verbunden – Gerät im APO Device Selector aktivieren"),true);
   }catch(Exception ex){Status("APO: "+ex.Message,false);}
  }
 }
 void DisconnectEq(){
  if(String.IsNullOrWhiteSpace(Config.Equalizer.Folder)){Status(Lang22.T("Equalizer APO nicht verbunden"),false);return;}
  try{
   var next=Config.Equalizer.Copy();next.Enabled=false;
   // Disable our filter before unlinking locally; keep the include and backup.
   if(ApoEqualizer.IsLinked(next.Folder))ApoEqualizer.Apply(next);
   next.Folder="";Config.Equalizer=next;Save();nextEqCheck=DateTime.MinValue;RefreshEq();Status(Lang22.T("APO getrennt – TouchDeck-Filter ausgeschaltet"),true);
  }catch(Exception ex){Status(Lang22.T("Trennen nicht möglich: ")+ex.Message,false);}
 }
 void ExportEq(){
  var copy=Config.Equalizer.Copy();
  if(copy.DeviceId==""){var output=audio.Master;if(output!=null){copy.DeviceId=ApoEqualizer.EndpointGuid(output.Id);copy.DeviceName=output.Name;}}
  if(copy.DeviceId==""){Status(Lang22.T("Zuerst das Windows-Ausgabegerät auswählen"),false);return;}
  copy.Folder="export";copy.Enabled=true;
  using(var dlg=new SaveFileDialog{Title=Lang22.T("EQ-Filter exportieren"),Filter="Equalizer APO (*.txt)|*.txt",FileName=ApoEqualizer.FileName}){
   if(DesktopDialog(dlg)!=DialogResult.OK)return;
   try{File.WriteAllText(dlg.FileName,ApoEqualizer.Render(copy),Encoding.ASCII);Status(Lang22.T("Filter exportiert – in APO einbinden"),true);}catch(Exception ex){Status(ex.Message,false);}
  }
 }
 static string Decibels(int value){return (value>0?"+":"")+value+" dB";}
 static string FrequencyLabel(int frequency){return frequency>=1000?(frequency/1000).ToString()+"k":frequency.ToString();}
 void DrawEqualizer(Graphics g){
  RefreshEq();var eq=Config.Equalizer;
  Txt(g,"Equalizer",new RectangleF(mainLeft,12,mainW-200,53),34,Palette.Text,FontStyle.Bold);
  Txt(g,eqStatus,new RectangleF(mainLeft,66,mainW-200,30),16,String.IsNullOrWhiteSpace(eq.Folder)?Palette.Muted:Palette.Text);
  Small(g,"eq-toggle",eq.Enabled?Lang22.T("EQ: AN"):Lang22.T("EQ: AUS"),mainRight-164,25,164,50,ToggleEq,eq.Enabled);
  float inset=18,top=120,width=mainW-2*inset;
  Panel(g,new RectangleF(mainLeft,108,mainW,398),ButtonLayer(Palette.Panel),ButtonLayer(Palette.Border),14);
  float cell=width/10f;float y0=207,y1=425,zero=(y0+y1)/2;
  for(int band=0;band<10;band++){
   int idx=band;float cx=mainLeft+inset+cell*(band+.5f);int gain=eq.Gains[band];
   Txt(g,FrequencyLabel(ApoEqualizer.Frequencies[band])+" Hz",new RectangleF(cx-cell/2,top+7,cell,38),Math.Min(18,cell*.24f),Palette.Text,FontStyle.Bold,true);
   Txt(g,Decibels(gain),new RectangleF(cx-cell/2,top+47,cell,34),16,Palette.Muted,FontStyle.Bold,true);
   var track=new RectangleF(cx-9,y0,18,y1-y0);Panel(g,track,Palette.Panel2,Palette.Border,8);
   using(var mid=new Pen(Palette.Muted,1))g.DrawLine(mid,cx-18,zero,cx+18,zero);
   float knob=y0+(12-gain)*(y1-y0)/24f;
   using(var brush=new SolidBrush(gain<0?Palette.Parse("#5B9FC2"):Palette.Accent)){if(Math.Abs(knob-zero)>1)g.FillRectangle(brush,cx-6,Math.Min(knob,zero),12,Math.Abs(knob-zero));g.FillEllipse(brush,cx-15,knob-10,30,20);}
   var hit=new RectangleF(cx-cell*.45f,y0-14,cell*.9f,y1-y0+28);
   HitBox("eq-band-"+band,hit,point=>EqChanged(setting=>{setting.Gains[idx]=Math.Max(-12,Math.Min(12,(int)Math.Round(12-(point.Y-y0)*24/(y1-y0))));setting.Preset=Lang22.T("Manuell");}));
   Small(g,"eq-dec-"+band,"−",cx-cell*.43f,454,cell*.40f,36,()=>EqChanged(setting=>{setting.Gains[idx]--;setting.Preset=Lang22.T("Manuell");}));
   Small(g,"eq-inc-"+band,"+",cx+cell*.03f,454,cell*.40f,36,()=>EqChanged(setting=>{setting.Gains[idx]++;setting.Preset=Lang22.T("Manuell");}));
  }
  float presetW=(mainW-4*8)/5;
  for(int i=0;i<ApoEqualizer.PresetNames.Length;i++){int idx=i;Small(g,"eq-preset-"+i,ApoEqualizer.PresetNames[i],mainLeft+i*(presetW+8),517,presetW,44,()=>EqChanged(setting=>ApoEqualizer.SetPreset(setting,idx)),eq.Preset==ApoEqualizer.PresetNames[i]);}
  float half=(mainW-12)/2;Small(g,"eq-output",Lang22.T("Ausgabe: ")+(String.IsNullOrWhiteSpace(eq.DeviceName)?Lang22.T("Aktuelles Gerät wählen"):eq.DeviceName),mainLeft,570,half,44,SelectEqOutput);
  Small(g,"eq-preamp-less",Lang22.T("Pegelreserve −"),mainLeft+half+12,570,(half-90)/2,44,()=>EqChanged(setting=>setting.Preamp-=1));
  Txt(g,Decibels(ApoEqualizer.EffectivePreamp(eq)),new RectangleF(mainLeft+half+12+(half-90)/2,570,90,44),16,Palette.Muted,FontStyle.Bold,true);
  Small(g,"eq-preamp-more",Lang22.T("Pegelreserve +"),mainRight-(half-90)/2,570,(half-90)/2,44,()=>EqChanged(setting=>setting.Preamp+=1));
  float ctrl=(mainW-24)/4;
  Small(g,"eq-connect",String.IsNullOrWhiteSpace(eq.Folder)?Lang22.T("APO verbinden"):Lang22.T("APO trennen"),mainLeft,622,ctrl,36,String.IsNullOrWhiteSpace(eq.Folder)?(Action)ConnectEq:(Action)DisconnectEq);
  Small(g,"eq-export",Lang22.T("Filter exportieren"),mainLeft+ctrl+8,622,ctrl,36,ExportEq);
  Small(g,"eq-apo","Equalizer APO",mainLeft+2*(ctrl+8),622,ctrl,36,()=>OpenLink(ApoEqualizer.ProjectUrl));
  Small(g,"eq-reset",Lang22.T("Zurücksetzen"),mainLeft+3*(ctrl+8),622,ctrl,36,()=>EqChanged(setting=>ApoEqualizer.SetPreset(setting,0)));
 }
}
}
