using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer=System.Windows.Forms.Timer;
namespace TouchDeck {
internal static class Program {
 [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr p);
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [STAThread]static void Main(string[] args){try{if(!SetProcessDpiAwarenessContext(new IntPtr(-4)))SetProcessDPIAware();}catch{SetProcessDPIAware();}
 Lang22.Select("system");Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
 if(args.Length>0&&args[0]=="--self-test"){string test=Path.GetFullPath(args.Length>1?args[1]:Path.Combine(Path.GetTempPath(),"TouchDeck-QA-"+Guid.NewGuid().ToString("N")));Lang22.Select("de");Config.TestPath21=Path.Combine(test,"qa-private","config.xml");Environment.ExitCode=SelfTest.Run(test);return;}
 Config c;try{c=Config.Load(Config.FilePath);}catch(Exception e){MessageBox.Show(Lang22.T("Einstellungen konnten nicht gelesen werden. Standardprofil wird verwendet.\n")+e.Message,"TouchDeck");c=Config.TesterMode?Config.Empty21():Config.Defaults();}
 Lang22.Select(c.Language);try{Bundle21.Prepare();}catch(Exception e){MessageBox.Show(Lang22.T("Programmressourcen: ")+e.Message,"TouchDeck");return;} bool created;using(var mutex=new Mutex(true,"Local\\TouchDeckDesktopV1",out created)) {if(!created){if(!args.Contains("--autostart"))MessageBox.Show(Lang22.T("TouchDeck läuft bereits."));return;}using(var form=new Dashboard(c))Application.Run(form);}
 }

}
internal sealed partial class Dashboard:Form {
 const int WS_EX_NOACTIVATE=0x08000000,WS_EX_TOOLWINDOW=0x80,WM_MOUSEACTIVATE=0x21,WM_POINTERACTIVATE=0x024B,WM_POINTERDOWN=0x0246,WM_POINTERUP=0x0247,WM_POINTERUPDATE=0x0245,WM_POINTERCAPTURECHANGED=0x024C;
 public Config Config; public Profile CurrentProfile; public Page CurrentPage;
 static readonly string OwnProcessName=Process.GetCurrentProcess().ProcessName;readonly Timer timer=new Timer(); Screen[] screens;int screenIndex;int mixerOffset=0,tabOffset=0,profileOffset=0;
 volatile AudioState audio=new AudioState();volatile MediaState media=new MediaState();int audioBusy,mediaBusy,actionBusy;DateTime nextAudio=DateTime.MinValue,nextMedia=DateTime.MinValue;
 string focus="",lastExternalProcess="",status=Lang22.T("Bereit"),lastInput="";Color statusColor=Palette.Muted;IntPtr lastExternalWindow=IntPtr.Zero,pressedForeground=IntPtr.Zero;DateTime resultUntil=DateTime.MinValue;
 float scale=1,ox,oy,logicalWidth=1280,sidebarW=220,mainLeft=244,mainRight=1252,mainW=1008;const float DW=1280,DH=720;
 class Hit {public string Id;public RectangleF Bounds;public Action<PointF> Act;public Tile Tile;}
 List<Hit> hits=new List<Hit>();string pressedId;Page pressedPage;IntPtr pressedTarget;PointF pressedPoint;int pointerId=-1;bool mouseActive,mouseFromTouch,pointerFromTouch;DateTime pointerTime=DateTime.MinValue;Point? lastDesktopCursor;
 [DllImport("user32.dll")]static extern bool GetPointerType(uint pointerId,out uint pointerType);
 [DllImport("user32.dll")]static extern IntPtr GetMessageExtraInfo();
 readonly Wallpaper wallpaper=new Wallpaper();readonly Timer frameTimer=new Timer();
 bool settingsOpen=false;string wallpaperError="";string updateStatus=Lang22.T("Noch nicht geprüft");UpdateInfo updateInfo;int updateBusy;DateTime nextUpdate=DateTime.MinValue;
 Editor editor;NotifyIcon tray;bool running=true;Dictionary<Tile,bool> toggles=new Dictionary<Tile,bool>();HardwareState hardware=new HardwareState();
 public Dashboard(Config cfg){Config=cfg;Config.Fix();Text=Lang22.T("TouchDeck • Bedienung");FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;BackColor=Palette.Bg;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
 screens=Screen.AllScreens;screenIndex=SelectMonitor();SetProfile(Config.Profiles.FirstOrDefault(x=>x.Name==Config.CurrentProfile)??Config.Profiles[0]);Place();
 tray=new NotifyIcon{Icon=SystemIcons.Application,Text="TouchDeck",Visible=false};var menu=new ContextMenuStrip();menu.Items.Add(Lang22.T("Editor öffnen"),null,(s,e)=>OpenEditor());menu.Items.Add(Lang22.T("Monitor wechseln"),null,(s,e)=>NextMonitor());menu.Items.Add(Lang22.T("Automatische Maus-Rückführung umschalten"),null,(s,e)=>ToggleAutoCursor());menu.Items.Add(Lang22.T("Maus 30 Sekunden freigeben"),null,(s,e)=>PauseAutoCursor());menu.Items.Add(Lang22.T("Makros stoppen"),null,(s,e)=>CancelMacros21());menu.Items.Add(Lang22.T("Aktionsverlauf"),null,(s,e)=>OpenHistory21());menu.Items.Add(Lang22.T("Beenden"),null,(s,e)=>Close());tray.ContextMenuStrip=menu;tray.DoubleClick+=(s,e)=>OpenEditor();
 LoadWallpaper();LoadClockFace();timer.Interval=100;timer.Tick+=Tick;timer.Start();
 frameTimer.Interval=33;frameTimer.Tick+=(sender,e)=>{RememberDesktopCursor();AdvanceGesture();AdvanceAutoCursor();if(wallpaper.TakeFrame())Invalidate();};RememberDesktopCursor();frameTimer.Start();}
 int SelectMonitor(){if(Config.Monitor>=1){if(!String.IsNullOrWhiteSpace(Config.MonitorDevice)){int exact=Array.FindIndex(screens,display=>String.Equals(display.DeviceName,Config.MonitorDevice,StringComparison.OrdinalIgnoreCase));if(exact>=0)return exact;}else if(Config.Monitor<=screens.Length)return Config.Monitor-1;}int n=-1;long area=Int64.MaxValue;for(int i=0;i<screens.Length;i++)if(!screens[i].Primary){long a=(long)screens[i].Bounds.Width*screens[i].Bounds.Height;if(a<area){n=i;area=a;}}return n<0?0:n;}
 void Place(){if(screens.Length==0)return;Screen s=screens[screenIndex];Rectangle b=s.Bounds;if(s.Primary&&s.Bounds.Width/(double)s.Bounds.Height<2.5){Rectangle w=s.WorkingArea;int width=Math.Min(1120,w.Width),height=Math.Min(630,w.Height);b=new Rectangle(w.Right-width,w.Bottom-height,width,height);}Bounds=b;Invalidate();}
 public void NextMonitor(){CancelGesture();screens=Screen.AllScreens;screenIndex=(screenIndex+1)%screens.Length;Config.Monitor=screenIndex+1;Config.MonitorDevice=screens[screenIndex].DeviceName;Place();Save();}
 protected override void OnShown(EventArgs e){base.OnShown(e);tray.Visible=true;RegisterHotkeys21();}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=WS_EX_NOACTIVATE|WS_EX_TOOLWINDOW;return p;}}
 protected override bool ShowWithoutActivation{get{return true;}}
 public void SetProfile(Profile p){if(p==null)return;CancelGesture();RememberPage21();CurrentProfile=p;int pi=Config.Profiles.IndexOf(p);if(pi<profileOffset||pi>=profileOffset+4)profileOffset=Math.Max(0,pi-2);CurrentPage=FirstPage21(p);Config.CurrentProfile=p.Name;mixerOffset=0;tabOffset=0;Invalidate();}
 void SelectPage(Page p){if(p==null)return;CancelGesture();if(CurrentPage==null||CurrentPage.ParentId!=p.ParentId)tabOffset=0;CurrentPage=p;mixerOffset=0;Invalidate();}
 public void ApplyConfig(Config c){CancelMacros21();c.NativeTools=Config.NativeTools;c.Language=Config.Language;c.Fix();
 // Design/update preferences live on the deck; an open editor may hold an old snapshot.
 c.WallpaperPath=Config.WallpaperPath;c.WallpaperFit=Config.WallpaperFit;c.WallpaperDim=Config.WallpaperDim;
 c.UpdateManifestUrl=Config.UpdateManifestUrl;c.AutoUpdateCheck=Config.AutoUpdateCheck;c.UpdateCheckHours=Config.UpdateCheckHours;c.BeamGaugePort=Config.BeamGaugePort;c.BeamMotionPort=Config.BeamMotionPort;
 CopyNewPreferences(Config,c);Config=c;toggles.Clear();var p=c.Profiles.FirstOrDefault(x=>x.Name==c.CurrentProfile)??c.Profiles[0];string oldPage=CurrentPage.Name;SetProfile(p);SelectPage(p.Pages.FirstOrDefault(x=>x.Name==oldPage)??p.Pages[0]);screenIndex=SelectMonitor();Place();Save();RegisterHotkeys21();nextAudio=nextMedia=DateTime.MinValue;}
 public void Save(){try{Config.Save(Config.FilePath);}catch(Exception e){Status(Lang22.T("Speichern: ")+e.Message,false);}}
 public void OpenEditor(){SetSettings(false);if(editor!=null&&!editor.IsDisposed){editor.Activate();return;}editor=new Editor(this,Config.Copy());Screen s=Screen.PrimaryScreen;editor.StartPosition=FormStartPosition.Manual;Rectangle w=s.WorkingArea;editor.Bounds=new Rectangle(w.X+Math.Max(0,(w.Width-1120)/2),w.Y+Math.Max(0,(w.Height-790)/2),Math.Min(1120,w.Width),Math.Min(790,w.Height));if(screens[screenIndex].Primary)TopMost=false;editor.FormClosed+=(sender,args)=>{if(running)TopMost=true;};editor.Show();editor.Activate();}
 // Track the last cursor position outside the deck. Never lock the cursor or
 // forcibly move it on ordinary physical mouse input.
 void RememberDesktopCursor(){
  Point pos=Cursor.Position;TrackPrimaryCursor(pos);
  if(!Bounds.Contains(pos)&&screens!=null&&screens.Any(scr=>scr.Bounds.Contains(pos)))lastDesktopCursor=pos;
 }
 internal static bool ShouldRestoreTouchCursor(Rectangle deck,Point saved,Point current,Point touch){
  // Only restore a cursor displaced to the touch contact. If the physical
  // mouse was moved elsewhere in the meantime, leave it alone.
  return !deck.Contains(saved)&&deck.Contains(current)&&Math.Abs((long)current.X-touch.X)<=40&&Math.Abs((long)current.Y-touch.Y)<=40;
 }
 void RestoreTouchCursor(Point touch){
  if(!Config.RestoreCursorAfterTouch)return;
  if(!lastDesktopCursor.HasValue||screens==null)return;
  Point saved=AutoCursorDestination()??lastDesktopCursor.Value;
  if(screens.Any(scr=>scr.Bounds.Contains(saved))&&ShouldRestoreTouchCursor(Bounds,saved,Cursor.Position,touch))
   try{Cursor.Position=saved;}catch{}
 }
 void CompleteTouch(Point client){
  Point touch=PointToScreen(client);
  RestoreTouchCursor(touch);
  try{End(client);}finally{
   // Windows can promote the pointer release to a mouse message afterwards.
   // One deferred check only, with the same spatial guard; no cursor timer.
   if(!IsDisposed&&IsHandleCreated)try{BeginInvoke((Action)(()=>{if(!IsDisposed)RestoreTouchCursor(touch);}));}catch{}
  }
 }
 static bool IsTouchMouseMessage(){
  uint extra=unchecked((uint)GetMessageExtraInfo().ToInt64());
  return (extra&0xffffff00u)==0xff515700u&&(extra&0x80u)!=0;
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==WM_HOTKEY21){OnNativeHotkey21(m.WParam.ToInt32());return;}if(m.Msg==WM_MOUSEACTIVATE||m.Msg==WM_POINTERACTIVATE){m.Result=(IntPtr)3;return;}
  if(m.Msg==WM_POINTERDOWN||m.Msg==WM_POINTERUP){
   int id=(int)(m.WParam.ToInt64()&0xffff);long lp=m.LParam.ToInt64();
   var client=PointToClient(new Point(unchecked((short)(lp&0xffff)),unchecked((short)((lp>>16)&0xffff))));
   pointerTime=DateTime.UtcNow;
   if(m.Msg==WM_POINTERDOWN&&pointerId==-1&&!mouseActive){
    uint type;pointerFromTouch=GetPointerType((uint)id,out type)&&type==2;
    pointerId=id;RememberDesktopCursor();Begin(client,pointerFromTouch?"Touch":Lang22.T("Maus/Stift"));
   }else if(m.Msg==WM_POINTERUP&&pointerId==id){
    pointerId=-1;if(pointerFromTouch)CompleteTouch(client);else End(client);pointerFromTouch=false;
   }
   m.Result=IntPtr.Zero;return;
  }
  if(m.Msg==WM_POINTERUPDATE&&pointerId==(int)(m.WParam.ToInt64()&0xffff)){long position=m.LParam.ToInt64();CheckDragGesture(PointToClient(new Point(unchecked((short)(position&0xffff)),unchecked((short)((position>>16)&0xffff)))));m.Result=IntPtr.Zero;return;}
  if(m.Msg==WM_POINTERCAPTURECHANGED&&pointerId!=-1){pointerId=-1;pointerFromTouch=false;CancelGesture();}
  base.WndProc(ref m);
 }
 protected override void OnMouseDown(MouseEventArgs e){
  if(pointerId==-1&&!mouseActive&&e.Button==MouseButtons.Left&&(DateTime.UtcNow-pointerTime).TotalMilliseconds>=350){
   mouseActive=true;mouseFromTouch=IsTouchMouseMessage();RememberDesktopCursor();Begin(e.Location,mouseFromTouch?"Touch":Lang22.T("Maus"));Capture=true;
  }
 }
 protected override void OnMouseUp(MouseEventArgs e){
  if(mouseActive&&e.Button==MouseButtons.Left){
   mouseActive=false;if(mouseFromTouch)CompleteTouch(e.Location);else End(e.Location);mouseFromTouch=false;Capture=false;
  }
 }
 PointF Logical(Point p){return new PointF((p.X-ox)/scale,(p.Y-oy)/scale);}
 void Begin(Point p,string input){StopGesture();gestureConsumed=false;PointF point=Logical(p);var h=hits.LastOrDefault(x=>x.Bounds.Contains(point));pressedId=h==null?null:h.Id;pressedPage=CurrentPage;pressedPoint=point;pressedForeground=Input.GetForegroundWindow();pressedTarget=pressedForeground;lastInput=input;if(h!=null)StartGesture(h.Tile);Invalidate();}
 void End(Point p){PointF point=Logical(p);string id=pressedId;pressedId=null;if(gestureTile!=null&&gestureTile.Trigger=="LongPress"&&hits.Any(hit=>hit.Id==id&&hit.Bounds.Contains(point)))AdvanceGesture();bool consumed=gestureConsumed;StopGesture();gestureConsumed=false;if(consumed){Invalidate();return;}if(id!=null&&id.StartsWith("tile",StringComparison.Ordinal)&&pressedPage!=CurrentPage){Status(Lang22.T("Profil/Seite hat gewechselt – bitte erneut tippen."),false);return;}var h=hits.LastOrDefault(x=>x.Id==id&&x.Bounds.Contains(point));if(h!=null){try{h.Act(point);}catch(Exception e){Status(e.Message,false);}}Invalidate();}
 void Tick(object sender,EventArgs e){var now=DateTime.UtcNow;CheckMonitorLayout(now);var fg=Input.GetForegroundWindow();var name=Input.ProcessName(fg);if(fg!=Handle&&(editor==null||editor.IsDisposed||fg!=editor.Handle)&&!String.IsNullOrEmpty(name)&&name!=OwnProcessName){focus=name;lastExternalWindow=fg;lastExternalProcess=name;EvaluateProfile21(name,fg,now);} TickAutomation21();TickNativeTools21(now);
 EnsureYouTube();
 beam.Update(BeamProfile.IsProfile(CurrentProfile)||CurrentPage.Kind=="BeamTelemetry",Config.BeamGaugePort,Config.BeamMotionPort,now);
 if(Config.AutoUpdateCheck&&!String.IsNullOrWhiteSpace(Config.UpdateManifestUrl)&&now>=nextUpdate&&updateBusy==0)CheckUpdates();
 if(now>=nextAudio&&Interlocked.CompareExchange(ref audioBusy,1,0)==0){nextAudio=now.AddMilliseconds(1200);string mic=Config.Microphone;Task.Run(()=>{try{audio=Audio.Snapshot(mic);}finally{Interlocked.Exchange(ref audioBusy,0);}});}
 if(now>=nextMedia&&Interlocked.CompareExchange(ref mediaBusy,1,0)==0){nextMedia=now.AddSeconds(3);string target=Config.MediaTarget;Task.Run(()=>{try{media=Media.Read(target);}finally{Interlocked.Exchange(ref mediaBusy,0);}});}
 if(CurrentPage.Kind=="Hardware"||HasHardwareWidget21()){uint pid=0;if(lastExternalWindow!=IntPtr.Zero)Input.GetWindowThreadProcessId(lastExternalWindow,out pid);hardware.Update(pid,focus,Config.AmdMetricsPath);}if(resultUntil!=DateTime.MinValue&&now>=resultUntil){resultUntil=DateTime.MinValue;status=Lang22.T("Bereit");statusColor=Palette.Muted;}Invalidate();}
 void Status(string text,bool ok){status=text;statusColor=ok?Palette.Good:Palette.Bad;resultUntil=DateTime.UtcNow.AddSeconds(5);Invalidate();}
 void RefreshAudio(){nextAudio=DateTime.MinValue;}
 void RefreshMedia(){nextMedia=DateTime.MinValue;}
 void CycleMic(){var m=audio.Mics;var list=new List<string>{""};list.AddRange(m.Select(x=>x.Id));int i=list.IndexOf(Config.Microphone);Config.Microphone=list[(i+1)%list.Count];Save();RefreshAudio();Status(Config.Microphone==""?Lang22.T("Standardmikrofon ausgewählt"):m.First(x=>x.Id==Config.Microphone).Name,true);}
 void CycleMedia(){var list=new List<string>{""};list.AddRange(media.Sources);int i=list.IndexOf(Config.MediaTarget);Config.MediaTarget=list[(i+1)%list.Count];Save();RefreshMedia();Status(Config.MediaTarget==""?Lang22.T("Automatische Medienquelle"):Config.MediaTarget,true);}
 void CycleProfile(){int i=Config.Profiles.IndexOf(CurrentProfile);SetProfile(Config.Profiles[(i+1)%Config.Profiles.Count]);Save();}
 static int Number(string s,int fallback){int n;return Int32.TryParse(s,out n)?n:fallback;}
 void Execute(Tile b){Execute21(b,CurrentPage,CurrentProfile,pressedTarget);}
 void CheckTarget(IntPtr target){if(target==Handle||String.IsNullOrEmpty(Input.ProcessName(target))||Input.ProcessName(target)==OwnProcessName)throw new InvalidOperationException(Lang22.T("Öffne zuerst ein anderes aktives Fenster."));Input.Ensure(target);}
 static bool MacroProcessAllowed(bool gamePage,string gameProcess,string active){
  return !gamePage||(!String.IsNullOrWhiteSpace(gameProcess)&&ProgramCatalog.Matches(active,gameProcess));
 }
 void CheckMacroTarget(IntPtr target,bool gamePage,string gameProcess){
  CheckTarget(target);
  if(!MacroProcessAllowed(gamePage,gameProcess,Input.ProcessName(target)))throw new InvalidOperationException(Lang22.T("Makros sind nur im aktiven Spiel ")+(gameProcess??"")+Lang22.T(".exe verfügbar."));
 }
 internal static bool CheckGameGuard(){return MacroProcessAllowed(true,"cs2.exe","CS2")&&!MacroProcessAllowed(true,"cs2","notepad")&&!MacroProcessAllowed(true,"","cs2")&&MacroProcessAllowed(false,"","notepad");}
 void FocusTest(IntPtr target){RunAction(()=>{CheckTarget(target);Input.Wait(700,target);return Lang22.T("Fokus blieb 700 ms aktiv: ")+Input.ProcessName(target);});}

 void DirectAudio(string app,int value,bool absolute,bool mute){RunAction(()=>{if(app=="@master")Audio.SetEndpoint(0,"",value,absolute,mute);else if(app=="@mic")Audio.SetEndpoint(1,Config.Microphone,value,absolute,mute);else Audio.ChangeApp(app,value,absolute,mute);return Lang22.T("Audio aktualisiert");});}
 static GraphicsPath Round(RectangleF r,float radius){var path=new GraphicsPath();float d=2*radius;path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Y,d,d,270,90);path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.X,r.Bottom-d,d,d,90,90);path.CloseFigure();return path;}
 static void Panel(Graphics g,RectangleF r,Color fill,Color border,float radius=12){using(var p=Round(r,radius))using(var b=new SolidBrush(fill))using(var pen=new Pen(border)){g.FillPath(b,p);g.DrawPath(pen,p);}}
 static void Txt(Graphics g,string value,RectangleF r,float size,Color color,FontStyle style=FontStyle.Regular,bool center=false){using(var f=new Font("Segoe UI",size,style,GraphicsUnit.Pixel))using(var b=new SolidBrush(color))using(var sf=new StringFormat(StringFormat.GenericDefault)){sf.Trimming=StringTrimming.EllipsisCharacter;sf.FormatFlags=StringFormatFlags.NoWrap;sf.Alignment=center?StringAlignment.Center:StringAlignment.Near;sf.LineAlignment=StringAlignment.Center;g.DrawString(value??"",f,b,r,sf);}}
 static Color Light(Color c){return Color.FromArgb(Math.Min(255,c.R+28),Math.Min(255,c.G+28),Math.Min(255,c.B+28));}
 void HitBox(string id,RectangleF r,Action<PointF> act,Tile tile=null){hits.Add(new Hit{Id=id,Bounds=r,Act=act,Tile=tile});}
 void Small(Graphics g,string id,string text,float x,float y,float w,float h,Action action,bool selected=false){var r=new RectangleF(x,y,w,h);ButtonPanel(g,r,pressedId==id?Light(Palette.Panel2):selected?Palette.Parse("#36365c"):Palette.Panel2,selected?Palette.Accent:Palette.Border,10);Txt(g,text,r,16,selected?Palette.Text:Palette.Muted,FontStyle.Bold,true);HitBox(id,r,p=>action());}
 void DrawTile(Graphics g,Tile tile,int index){if(DrawWidget21(g,tile,index))return;float cw=mainW/CurrentPage.Columns;var r=new RectangleF(mainLeft+tile.X*cw,184+tile.Y*151,tile.W*cw-12,tile.H*151-12);var color=Palette.Parse(tile.Color);string id="tile"+index;Step first=tile.Steps.FirstOrDefault();string sub="";string icon=tile.Icon;
 if(first!=null){switch(first.Action){case "MicMute":if(audio.Mic!=null){color=audio.Mic.Muted?Palette.Parse("#63353f"):Palette.Parse("#24594a");sub=audio.Mic.Muted?Lang22.T("STUMM"):Lang22.T("AKTIV");}else sub=Lang22.T("Kein Mikro");break;case "MasterMute":if(audio.Master!=null){sub=audio.Master.Muted?Lang22.T("STUMM"):Lang22.T("TON AN");if(audio.Master.Muted)color=Palette.Parse("#63353f");}break;case "MasterVolume":case "MasterSet":sub=audio.Master==null?"–":audio.Master.Volume+" %";break;case "MediaToggle":icon=media.Playing?"Ⅱ":"▶";sub=media.Playing?Lang22.T("Wiedergabe"):"Play / Pause";break;case "MediaSource":sub=String.IsNullOrEmpty(Config.MediaTarget)?Lang22.T("Automatisch"):ShortSource(Config.MediaTarget);break;case "MicSource":sub=audio.Mic==null?Lang22.T("Nicht verfügbar"):audio.Mic.Name;break;case "AppVolume":case "AppSet":case "AppMute":var a=audio.Apps.FirstOrDefault(x=>x.Name.Equals(first.Target,StringComparison.OrdinalIgnoreCase));sub=a==null?Lang22.T("Inaktiv"):a.Muted?Lang22.T("STUMM"):a.Volume+" %";break;case "Folder":sub=Lang22.T("Ordner öffnen");break;case "Page":sub=Lang22.T("Seite öffnen");break;case "Key":sub=first.Target;break;case "AppKey":sub=first.Value+" / "+first.Target;break;case "LaunchApp":case "Launch":sub=Lang22.T("Programm starten");break;case "ToggleKey":bool enabled;toggles.TryGetValue(tile,out enabled);sub=enabled?Lang22.T("Zustand 2"):Lang22.T("Zustand 1");if(enabled)color=Palette.Parse("#24594a");break;case "Hold":sub=first.Target+Lang22.T(" halten");break;default:break;}}
 if(first==null)sub=Lang22.T("Nicht belegt");
 if(tile.Steps.Count>1)sub=tile.Steps.Count+Lang22.T(" Aktionen");
 if(tile.Trigger=="Repeat")sub="↻ "+tile.RepeatMs+" ms";else if(tile.Trigger=="Hold")sub=Lang22.T("Gedrückt halten");else if(tile.Trigger=="LongPress")sub=Lang22.T("Kurz / lang");
 Features18.PaintTile(g,r,Config,tile,pressedId==id?Light(color):color,Light(color),pressedId==id);
 Color labelColor=Features18.Opaque(tile.TextColor,Palette.Text),glyphColor=Features18.Opaque(tile.IconColor,Palette.Text);
 if(first!=null&&String.IsNullOrWhiteSpace(icon)){
  if(first.Action=="LaunchApp")icon=ProgramCatalog.AppIcon(first.Target);
  else if(first.Action=="Launch"&&ProgramCatalog.IsExe(first.Target))icon=first.Target;
 }
 Image image=ProgramIcons.Get(icon);if(image!=null){float size=Math.Max(1,Math.Min(tile.IconSize>0?tile.IconSize:48,r.Width-16));g.DrawImage(image,r.X+(r.Width-size)/2,r.Y+Math.Max(1,(64-size)/2),size,size);}else Txt(g,ProgramIcons.Fallback(icon),new RectangleF(r.X+8,r.Y+10,r.Width-16,52),Math.Min(tile.IconSize>0?tile.IconSize:36,r.Width/3),glyphColor,FontStyle.Bold,true);
 Txt(g,tile.Label,new RectangleF(r.X+10,r.Y+66,r.Width-20,31),tile.LabelSize>0?tile.LabelSize:Math.Min(23,Math.Max(13,r.Width/7)),labelColor,FontStyle.Bold,true);
 if(tile.ShowSubtext)Txt(g,sub,new RectangleF(r.X+10,r.Y+100,r.Width-20,24),Math.Min(14,Math.Max(10,r.Width/10)),Features18.Opaque(tile.TextColor,Color.FromArgb(217,227,239)),FontStyle.Regular,true);
 HitBox(id,r,p=>Execute(tile),tile);}
 static string ShortSource(string s){if(String.IsNullOrEmpty(s))return Lang22.T("Keine Quelle");return s.Length>30?s.Substring(0,30)+"…":s;}
 void DrawMixer(Graphics g){var rows=new List<AudioItem>();if(audio.Master!=null)rows.Add(new AudioItem{Name="Windows",Id="@master",Volume=audio.Master.Volume,Muted=audio.Master.Muted});if(audio.Mic!=null)rows.Add(new AudioItem{Name=Lang22.T("Mikrofon • ")+audio.Mic.Name,Id="@mic",Volume=audio.Mic.Volume,Muted=audio.Mic.Muted});rows.AddRange(audio.Apps);int max=Math.Max(0,rows.Count-5);mixerOffset=Math.Max(0,Math.Min(max,mixerOffset));
 if(rows.Count==0)Txt(g,String.IsNullOrEmpty(audio.Error)?Lang22.T("Keine aktiven Audiositzungen"):Lang22.T("Audiogeräte nicht verfügbar: ")+audio.Error,new RectangleF(mainLeft,210,mainW,80),23,Palette.Muted);
 for(int i=0;i<Math.Min(5,rows.Count-mixerOffset);i++){var a=rows[i+mixerOffset];int y=188+i*81;Panel(g,new RectangleF(mainLeft,y,mainW,70),Palette.Panel,Palette.Border,12);Txt(g,a.Name,new RectangleF(mainLeft+18,y+8,mainW*.24f-26,54),20,Palette.Text,FontStyle.Bold);var bar=new RectangleF(mainLeft+mainW*.24f,y+18,mainW*.76f-312,34);Panel(g,bar,Palette.Panel2,Palette.Border,8);float f=bar.Width*a.Volume/100f;if(f>2){using(var b=new SolidBrush(a.Muted?Palette.Bad:Palette.Accent))g.FillRectangle(b,bar.X+2,bar.Y+2,Math.Max(0,f-4),bar.Height-4);}Txt(g,a.Volume+"%",new RectangleF(mainRight-300,y+12,76,45),18,Palette.Text,FontStyle.Bold,true);HitBox("slider"+a.Id,bar,p=>DirectAudio(a.Id,(int)Math.Round((p.X-bar.X)/bar.Width*100),true,false));Small(g,"minus"+a.Id,"−",mainRight-218,y+11,57,48,()=>DirectAudio(a.Id,-5,false,false));Small(g,"plus"+a.Id,"+",mainRight-153,y+11,57,48,()=>DirectAudio(a.Id,5,false,false));Small(g,"mute"+a.Id,a.Muted?Lang22.T("AUS"):Lang22.T("TON"),mainRight-88,y+11,78,48,()=>DirectAudio(a.Id,0,false,true),a.Muted);}
 Small(g,"mixup","↑",mainRight-162,604,74,40,()=>{mixerOffset=Math.Max(0,mixerOffset-5);Invalidate();});Small(g,"mixdown","↓",mainRight-76,604,74,40,()=>{mixerOffset=Math.Min(max,mixerOffset+5);Invalidate();});Txt(g,Lang22.T("Programme erscheinen, sobald Windows eine Audiositzung erkennt."),new RectangleF(mainLeft,606,mainW-180,37),17,Palette.Muted);}
 void MetricCard(Graphics g,float x,float y,float width,float height,string title,string value,string source,Color accent,double? ratio=null){
  var r=new RectangleF(x,y,width,height);Panel(g,r,Palette.Panel,Palette.Border,14);
  using(var b=new SolidBrush(accent))g.FillRectangle(b,r.X+18,r.Y+21,5,21);
  Txt(g,title,new RectangleF(r.X+35,r.Y+12,r.Width-52,39),22,Palette.Muted,FontStyle.Bold);
  Txt(g,value,new RectangleF(r.X+18,r.Y+56,r.Width-36,76),58,Palette.Text,FontStyle.Bold);
  if(ratio.HasValue){var bar=new RectangleF(r.X+19,r.Y+137,r.Width-38,10);Panel(g,bar,Palette.Panel2,Palette.Border,4);float ww=(float)(bar.Width*Math.Max(0,Math.Min(1,ratio.Value)));if(ww>1)using(var b=new SolidBrush(accent))g.FillRectangle(b,bar.X,bar.Y,ww,bar.Height);}
  Txt(g,source,new RectangleF(r.X+19,r.Bottom-38,r.Width-38,27),15,Palette.Muted);
 }
 static string Value(double? v,string unit){return v.HasValue?Math.Round(v.Value).ToString("0")+" "+unit:"–";}
 void ChooseAmdLog(){
  using(var dlg=new OpenFileDialog{Title=Lang22.T("AMD-Metrikprotokoll auswählen"),Filter="AMD-Metrikprotokoll (*.csv)|*.csv",CheckFileExists=true}){
   var initial=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AMD","CN");
   if(Directory.Exists(initial))dlg.InitialDirectory=initial;
   if(dlg.ShowDialog(this)!=DialogResult.OK)return;
   Config.AmdMetricsPath=dlg.FileName;Save();Status(Lang22.T("AMD-Log ausgewählt"),true);
  }
 }
 void DrawHardware(Graphics g){
  SensorSnapshot s=hardware.Snapshot;double? fps=s.Fps;if(!hardware.Preview&&s.FpsPid!=0&&s.FpsPid!=hardware.CurrentPid)fps=null;
  float width=(mainW-30)/3,height=197;float x1=mainLeft,x2=mainLeft+width+15,x3=mainLeft+(width+15)*2,y1=188,y2=400;
  Color blue=Palette.Parse("#81a9ff"),teal=Palette.Good,amber=Palette.Parse("#ffc776");
  MetricCard(g,x1,y1,width,height,Lang22.T("CPU-Auslastung"),hardware.CpuReady?hardware.Cpu+" %":"–",Lang22.T("Windows · gesamte CPU"),blue,hardware.CpuReady?(double?)hardware.Cpu/100:null);
  MetricCard(g,x2,y1,width,height,Lang22.T("CPU-Temperatur"),Value(s.CpuTemp,"°C"),s.CpuTemp.HasValue?s.CpuSource:Lang22.T("AMD-Metriklog aktivieren"),amber);
  MetricCard(g,x3,y1,width,height,Lang22.T("Arbeitsspeicher"),hardware.RamReady?hardware.Ram+" %":"–",Lang22.T("Windows · RAM-Belegung"),blue,hardware.RamReady?(double?)hardware.Ram/100:null);
  MetricCard(g,x1,y2,width,height,Lang22.T("GPU-Auslastung"),Value(s.GpuLoad,"%"),s.GpuLoad.HasValue?s.GpuSource:Lang22.T("Kein GPU-Messwert"),teal,s.GpuLoad.HasValue?s.GpuLoad.Value/100:(double?)null);
  MetricCard(g,x2,y2,width,height,Lang22.T("GPU-Temperatur"),Value(s.GpuTemp,"°C"),s.GpuTemp.HasValue?s.GpuSource:Lang22.T("Kein GPU-Temperatursensor"),amber);
  MetricCard(g,x3,y2,width,height,"FPS",Value(fps,"FPS"),fps.HasValue?s.FpsSource+" · "+s.FpsProcess:String.IsNullOrEmpty(s.FpsSource)?Lang22.T("Keine FPS-Quelle"):s.FpsSource,teal);
  string statusText=String.IsNullOrEmpty(s.GpuName)?Lang22.T("Messwerte werden nur bei verfügbarer Quelle angezeigt."):"GPU: "+s.GpuName;
  Txt(g,statusText,new RectangleF(mainLeft,610,mainW-350,41),17,Palette.Muted);Small(g,"amdlog",Lang22.T("AMD-Log wählen"),mainRight-332,605,190,43,ChooseAmdLog);Small(g,"amdaauto",Lang22.T("Automatik"),mainRight-130,605,130,43,()=>{Config.AmdMetricsPath="";Save();Status(Lang22.T("AMD-Log automatisch suchen"),true);});
 }
 void DrawProfiles(Graphics g){
  using(var b=new SolidBrush(settingsOpen?Palette.Panel:ButtonLayer(wallpaper.Active?Color.FromArgb(224,Palette.Panel):Palette.Panel)))g.FillRectangle(b,0,0,sidebarW,DH);
  using(var p=new Pen(settingsOpen?Palette.Border:ButtonLayer(Palette.Border)))g.DrawLine(p,sidebarW,0,sidebarW,DH);
  Txt(g,"TouchDeck",new RectangleF(18,17,sidebarW-36,45),26,Palette.Text,FontStyle.Bold);Txt(g,Config.TesterMode?Lang22.T("2.2 Beta / Tester"):Lang22.T("2.2 Beta"),new RectangleF(20,62,sidebarW-40,20),12,Palette.Muted,FontStyle.Regular);
  Txt(g,"PROFILE",new RectangleF(20,88,sidebarW-40,28),16,Palette.Muted,FontStyle.Bold);
  int max=Math.Max(0,Config.Profiles.Count-4);profileOffset=Math.Max(0,Math.Min(max,profileOffset));
  int selected=Config.Profiles.IndexOf(CurrentProfile);
  for(int i=0;i<Math.Min(4,Config.Profiles.Count-profileOffset);i++){
   int index=i+profileOffset;var profile=Config.Profiles[index];float y=122+i*61;var r=new RectangleF(14,y,sidebarW-28,53);bool active=profile==CurrentProfile;
   ButtonPanel(g,r,active?Palette.Parse("#36365c"):Palette.Panel2,active?Palette.Accent:Palette.Border,10);
   using(var b=new SolidBrush(ButtonLayer(active?Palette.Accent:Palette.Muted)))g.FillRectangle(b,r.X+8,r.Y+10,4,33);
   Image picon=ProgramIcons.Get(profile.Icon);float tx=r.X+23;
   if(!String.IsNullOrWhiteSpace(profile.Icon)){
    var cover=new RectangleF(tx,r.Y+5,46,43);
    if(picon!=null){var state=g.Save();using(var clip=Round(cover,7)){g.SetClip(clip,CombineMode.Intersect);Wallpaper.DrawFit(g,picon,cover,"Cover");}g.Restore(state);}
    else {ButtonPanel(g,cover,Palette.Panel,Palette.Border,7);Txt(g,ProgramIcons.Fallback(profile.Icon),cover,16,Palette.Muted,FontStyle.Bold,true);}
    tx+=53;
   }
   Txt(g,profile.Name,new RectangleF(tx,r.Y+3,Math.Max(1,r.Right-tx-8),r.Height-6),String.IsNullOrWhiteSpace(profile.Icon)?20:16,active?Palette.Text:Palette.Muted,FontStyle.Bold);
   HitBox("profile-"+index,r,p=>{settingsOpen=false;specialView="";SetProfile(profile);Save();});
  }
  if(max>0){Small(g,"profile-up","<",14,370,(sidebarW-36)/2,36,()=>{profileOffset=Math.Max(0,profileOffset-1);});Small(g,"profile-down",">",sidebarW/2+4,370,(sidebarW-36)/2,36,()=>{profileOffset=Math.Min(max,profileOffset+1);});}
  Small(g,"native-tools","Tools",14,423,sidebarW-28,48,()=>OpenSpecial("NativeTools"),specialView=="NativeTools"&&!settingsOpen);
  Small(g,"clock-view",Lang22.T("Uhr"),14,485,(sidebarW-36)/2,48,()=>OpenSpecial("Clock"),specialView=="Clock"&&!settingsOpen);
  Small(g,"youtube-view","YouTube",sidebarW/2+4,485,(sidebarW-36)/2,48,()=>OpenSpecial("YouTube"),specialView=="YouTube"&&!settingsOpen);
  Small(g,"deck-view","Deck",14,543,(sidebarW-36)/2,46,()=>OpenSpecial(""),specialView==""&&!settingsOpen);Small(g,"eq-view","EQ",sidebarW/2+4,543,(sidebarW-36)/2,46,()=>OpenSpecial("Equalizer"),specialView=="Equalizer"&&!settingsOpen);
  Small(g,"profile-auto",Config.AutoProfile?Lang22.T("Auto-Profil: AN"):Lang22.T("Auto-Profil: AUS"),14,605,sidebarW-28,46,()=>{Config.AutoProfile=!Config.AutoProfile;Save();},Config.AutoProfile);
  Small(g,"settings",Lang22.T("⚙  Einstellungen"),14,660,sidebarW-28,46,()=>SetSettings(!settingsOpen),settingsOpen);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);Graphics g=e.Graphics;g.Clear(Palette.Bg);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  scale=Math.Max(.01f,Math.Min(ClientSize.Width/DW,ClientSize.Height/DH));logicalWidth=ClientSize.Width/scale;ox=0;oy=(ClientSize.Height-DH*scale)/2;sidebarW=logicalWidth>=1900?285:220;mainLeft=sidebarW+24;mainRight=logicalWidth-28;mainW=mainRight-mainLeft;g.TranslateTransform(ox,oy);g.ScaleTransform(scale,scale);hits=new List<Hit>();
  wallpaper.Draw(g,new RectangleF(0,0,logicalWidth,DH),Config.WallpaperFit,Config.WallpaperDim);
  DrawProfiles(g);
  if(settingsOpen){DrawSettings(g);DrawStatus(g);return;}
  if(specialView=="NativeTools"){DrawNativeTools21(g);DrawStatus(g);return;}
  if(specialView=="Clock"){DrawClockPage(g);DrawStatus(g);return;}
  if(specialView=="YouTube"){DrawYouTube(g);DrawStatus(g);return;}
  if(specialView=="Equalizer"){DrawEqualizer(g);DrawStatus(g);return;}
  string song=String.IsNullOrEmpty(media.Title)?(String.IsNullOrEmpty(media.Error)?Lang22.T("Keine aktive Mediensitzung"):Lang22.T("Medientasten-Modus")):media.Title+(String.IsNullOrEmpty(media.Artist)?"":"  /  "+media.Artist);
  Txt(g,CurrentProfile.Name,new RectangleF(mainLeft,14,mainW*.39f,48),34,Palette.Text,FontStyle.Bold);
  string detail=CurrentPage.IsGamePage?Lang22.T("Makros: ")+CurrentPage.GameProcess+Lang22.T(".exe  /  Aktiv: ")+(String.IsNullOrEmpty(focus)?"-":focus):Lang22.T("Aktiv: ")+(String.IsNullOrEmpty(focus)?"-":focus);
  Txt(g,detail,new RectangleF(mainLeft,65,mainW*.39f,28),15,CurrentPage.IsGamePage&&ProgramCatalog.Matches(focus,CurrentPage.GameProcess)?Palette.Good:Palette.Muted);
  float songLeft=mainLeft+mainW*.43f;
  if(DrawGlobalBar21(g,songLeft,mainRight-songLeft)){}else if(CurrentPage.Kind=="BeamTelemetry")Txt(g,"BeamNG • Live-Cockpit",new RectangleF(songLeft,24,mainRight-songLeft,53),21,Palette.Text,FontStyle.Bold);
  else if(WarThunder.IsProfile(CurrentProfile)&&CurrentPage.IsGamePage)Txt(g,Lang22.T("Eigene Kombinationen zuerst im Spiel belegen"),new RectangleF(songLeft,24,mainRight-songLeft,53),17,Palette.Muted,FontStyle.Bold);
  else if(Config.ClockHeader){Txt(g,song,new RectangleF(songLeft,12,mainRight-songLeft,35),17,Palette.Muted,FontStyle.Bold);Txt(g,ClockDesign.Time(DateTime.Now,Config),new RectangleF(songLeft,47,mainRight-songLeft,40),25,Palette.Text,FontStyle.Bold);}else Txt(g,song,new RectangleF(songLeft,24,mainRight-songLeft,53),20,Palette.Muted,FontStyle.Bold);
  var pages=CurrentProfile.Pages.Where(candidate=>candidate.ParentId==CurrentPage.ParentId).ToList();float tabsLeft=mainLeft;float tabsWidth=mainW;
  if(!String.IsNullOrEmpty(CurrentPage.ParentId)){var parent=CurrentProfile.Pages.FirstOrDefault(candidate=>candidate.Id==CurrentPage.ParentId);if(parent!=null){Small(g,"folder-back",Lang22.T("‹ Zurück"),mainLeft,110,110,52,()=>SelectPage(parent));tabsLeft+=122;tabsWidth-=122;}}
  int cap=Math.Max(3,Math.Min(12,(int)(tabsWidth/150)));bool overflow=pages.Count>cap;float available=tabsWidth-(overflow?104:0);int maxTab=Math.Max(0,pages.Count-cap);tabOffset=Math.Max(0,Math.Min(tabOffset,maxTab));float tw=available/Math.Max(1,Math.Min(cap,pages.Count));
  for(int i=0;i<Math.Min(cap,pages.Count-tabOffset);i++){var p=pages[i+tabOffset];Small(g,"page"+(i+tabOffset),p.Name,tabsLeft+i*tw,110,tw-10,52,()=>SelectPage(p),p==CurrentPage);}
  if(overflow){Small(g,"tabprev","<",mainRight-100,110,44,52,()=>{tabOffset=Math.Max(0,tabOffset-1);});Small(g,"tabnext",">",mainRight-44,110,44,52,()=>{tabOffset=Math.Min(maxTab,tabOffset+1);});}
  if(CurrentPage.Kind=="Mixer")DrawMixer(g);else if(CurrentPage.Kind=="Hardware")DrawHardware(g);else if(CurrentPage.Kind=="BeamTelemetry")DrawCockpit(g);else {
   for(int i=0;i<CurrentPage.Buttons.Count;i++)DrawTile(g,CurrentPage.Buttons[i],i);
   if(CurrentPage.Buttons.Count==0){
    Txt(g,Lang22.T("Noch keine Buttons"),new RectangleF(mainLeft,250,mainW,55),30,Palette.Text,FontStyle.Bold,true);Small(g,"empty-editor",Lang22.T("Editor öffnen"),mainLeft+(mainW-240)/2,390,240,64,()=>OpenEditor());
    Txt(g,Lang22.T("Im Editor + Button wählen und die gewünschten Aktionen hinzufügen."),new RectangleF(mainLeft,312,mainW,44),20,Palette.Muted,FontStyle.Regular,true);
   }
  }
  DrawStatus(g);
 }
 void DrawStatus(Graphics g){
  using(var b=new SolidBrush(statusColor))g.FillEllipse(b,mainLeft+2,674,10,10);Txt(g,status,new RectangleF(mainLeft+22,658,mainW-350,44),17,statusColor,FontStyle.Bold);Small(g,"macro-stop",Lang22.T("Stopp"),mainRight-318,659,105,44,()=>CancelMacros21());Small(g,"macro-history",Lang22.T("Verlauf"),mainRight-204,659,108,44,()=>OpenHistory21());Txt(g,lastInput,new RectangleF(mainRight-90,658,90,44),14,Palette.Muted,FontStyle.Regular,true);
 }
 void SetSettings(bool open){CancelGesture();if(settingsOpen&&!open)lastExternalProcess="";settingsOpen=open;if(open){settingsTab=0;helpOffset=0;}Invalidate();}
 void LoadWallpaper(){
  wallpaperError="";try{wallpaper.Set(Config.WallpaperPath);}catch(Exception e){wallpaper.Dispose();wallpaperError=e.Message;}Invalidate();
 }
 void PickWallpaper(){
  using(var dlg=new OpenFileDialog{Title=Lang22.T("Deck-Hintergrund auswählen (GIF, PNG, JPG …)"),Filter=DesignAssets.ImageFilter,CheckFileExists=true}){
   // The picker belongs on a normal desktop monitor, not on the touch deck.
   // Use our own temporary owner there instead of activating another app.
   Screen desktop=Screen.PrimaryScreen;
   if(screens.Length>1){
    if(lastDesktopCursor.HasValue&&!screens[screenIndex].Bounds.Contains(lastDesktopCursor.Value))
     desktop=Screen.FromPoint(lastDesktopCursor.Value);
    else if(screens[screenIndex].Primary)
     desktop=screens.Where(scr=>!scr.Primary).OrderByDescending(scr=>(long)scr.Bounds.Width*scr.Bounds.Height).First();
   }
   Rectangle area=desktop.WorkingArea;
   using(var host=new Form{StartPosition=FormStartPosition.Manual,FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,Opacity=0,Bounds=new Rectangle(area.Left+area.Width/2,area.Top+area.Height/2,1,1)}){
    host.Show();
    if(dlg.ShowDialog(host)!=DialogResult.OK)return;
   }
   try{string imported=DesignAssets.Import(dlg.FileName,false);wallpaper.Set(imported);Config.WallpaperPath=imported;wallpaperError="";Save();Status(wallpaper.Animated?Lang22.T("Animierter GIF-Hintergrund aktiv"):Lang22.T("Hintergrund übernommen"),true);}
   catch(Exception e){Status(Lang22.T("Hintergrund: ")+e.Message,false);}
  }
 }
 void RemoveWallpaper(){Config.WallpaperPath="";LoadWallpaper();Save();Status(Lang22.T("Standardhintergrund aktiv"),true);}
 void CycleFit(){var modes=new[]{"Cover","Contain","Stretch"};Config.WallpaperFit=modes[(Array.IndexOf(modes,Config.WallpaperFit)+1)%modes.Length];Save();Invalidate();}
 void Dim(int delta){Config.WallpaperDim=Math.Max(0,Math.Min(85,Config.WallpaperDim+delta));Save();Invalidate();}
 void ConfigureUpdates(){
  using(var dlg=new UpdateDialog(Config)){if(dlg.ShowDialog(this)!=DialogResult.OK)return;
   bool changed=Config.UpdateManifestUrl!=dlg.Address;
   Config.AutoUpdateCheck=dlg.Automatic;Config.UpdateManifestUrl=dlg.Address;Config.UpdateCheckHours=dlg.Hours;
   if(changed){updateInfo=null;updateStatus=Lang22.T("Noch nicht geprüft");}
   nextUpdate=DateTime.MinValue;Save();Invalidate();
  }
 }
 void CheckUpdates(){
  Uri uri;if(!UpdateService.ValidUrl(Config.UpdateManifestUrl,out uri)){updateStatus=Lang22.T("Keine HTTPS-Quelle konfiguriert");Status(Lang22.T("Update-Quelle in Einstellungen festlegen"),false);nextUpdate=DateTime.UtcNow.AddHours(Config.UpdateCheckHours);return;}
  if(Interlocked.CompareExchange(ref updateBusy,1,0)!=0)return;
  string address=Config.UpdateManifestUrl;nextUpdate=DateTime.UtcNow.AddHours(Config.UpdateCheckHours);updateStatus=Lang22.T("Prüfe auf Updates …");Invalidate();
  Task.Run(()=>{
   UpdateInfo info=null;string result;
   try{info=UpdateService.Check(address);result=info.Newer?Lang22.T("Verfügbar: v")+UpdateService.Display(info.Version):Lang22.T("Aktuell (v")+UpdateService.Display(UpdateService.Current)+")";}
   catch(Exception e){result=Lang22.T("Prüfung fehlgeschlagen: ")+e.Message;}
   if(running&&!IsDisposed)try{BeginInvoke((Action)(()=>{
    Interlocked.Exchange(ref updateBusy,0);if(Config.UpdateManifestUrl!=address){nextUpdate=DateTime.MinValue;return;}
    updateInfo=info;updateStatus=result;if(info!=null&&info.Newer)Status(Lang22.T("Neue TouchDeck-Version verfügbar"),true);Invalidate();
   }));}catch{Interlocked.Exchange(ref updateBusy,0);}
   else Interlocked.Exchange(ref updateBusy,0);
  });
 }
 void OpenUpdate(){
  if(updateInfo==null||!updateInfo.Newer){Status(Lang22.T("Kein neuer Download verfügbar"),false);return;}
  if(MessageBox.Show(this,Lang22.T("Download im Browser öffnen? Die Installation erfolgt manuell.\n")+updateInfo.Download.AbsoluteUri,"TouchDeck",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)
   Process.Start(new ProcessStartInfo(updateInfo.Download.AbsoluteUri){UseShellExecute=true});
 }

 protected override void OnFormClosing(FormClosingEventArgs e){CancelGesture();if(actionBusy!=0){Status(Lang22.T("Laufende Aktion – bitte warten"),false);e.Cancel=true;return;}running=false;Save();if(editor!=null&&!editor.IsDisposed)editor.Close();base.OnFormClosing(e);}
 protected override void Dispose(bool disposing){if(disposing){UnregisterHotkeys21();CancelMacros21();DisposeNativeTools21();StopGesture();running=false;timer.Dispose();frameTimer.Dispose();wallpaper.Dispose();beam.Dispose();youtube.Dispose();webplayer.Dispose();clockFace.Dispose();if(tray!=null){tray.Visible=false;tray.Dispose();}ProgramIcons.DisposeAll();}base.Dispose(disposing);}
 internal bool NativeTest(string dir){
  IntPtr handle=Handle;var m=Message.Create(handle,WM_MOUSEACTIVATE,IntPtr.Zero,IntPtr.Zero);WndProc(ref m);var p=Message.Create(handle,WM_POINTERACTIVATE,IntPtr.Zero,IntPtr.Zero);WndProc(ref p);
  bool ok=(GetWindowLong(handle,-20)&WS_EX_NOACTIVATE)!=0&&m.Result.ToInt32()==3&&p.Result.ToInt32()==3;Size old=ClientSize;
  audio=new AudioState{Master=new AudioItem{Name="Windows",Id="@master",Volume=80},Mic=new AudioItem{Name="Testmikrofon",Volume=75},Apps=new List<AudioItem>{new AudioItem{Name="Spotify",Id="Spotify",Volume=45},new AudioItem{Name="Discord",Id="Discord",Volume=90},new AudioItem{Name="cs2",Id="cs2",Volume=35}}};
  hardware.SetPreview();var original=CurrentProfile;int originalCount=Config.Profiles.Count;
  Config.Profiles.Add(new Profile{Name="Gaming",Processes="cs2",Pages=new List<Page>{Page.GameMacros("cs2")}});Config.Profiles.Add(new Profile{Name="Streaming",Pages=new List<Page>{new Page{Name="Start"}}});
  foreach(int width in new[]{1280,2560}){
   ClientSize=new Size(width,720);foreach(var item in new[]{Lang22.T("Medien"),"Programme","Mixer","System"}){
    SelectPage(original.Pages.First(x=>x.Name==item));
    using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(Path.Combine(dir,item+"-"+width+".png"));}
    if(hits.Any(h=>h.Bounds.Left<0||h.Bounds.Right>logicalWidth+.1f||h.Bounds.Bottom>720))ok=false;
   }
   if(!hits.Any(h=>h.Id=="profile-1")||!hits.Any(h=>h.Id=="profile-"+originalCount)||hits.Any(h=>h.Id=="editor"||h.Id=="monitor"||h.Id=="exit")||!hits.Any(h=>h.Id=="settings"))ok=false;
   SetProfile(Config.Profiles[originalCount]);using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(Path.Combine(dir,"Spielmakros-"+width+".png"));}
   if(hits.Any(h=>h.Bounds.Left<0||h.Bounds.Right>logicalWidth+.1f||h.Bounds.Bottom>720))ok=false;
   SetProfile(Config.Profiles.First(x=>WarThunder.IsProfile(x)));
   foreach(var pg in CurrentProfile.Pages){SelectPage(pg);using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(Path.Combine(dir,"WarThunder-"+pg.Name+"-"+width+".png"));}}
   SetProfile(Config.Profiles.First(BeamProfile.IsProfile));SelectPage(CurrentProfile.Pages.First(x=>x.Kind=="BeamTelemetry"));
   beam.StartPreview();using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(Path.Combine(dir,"BeamNG-Cockpit-"+width+".png"));}
   if(!hits.Any(h=>h.Id=="beam-setup")||hits.Any(h=>h.Bounds.Left<0||h.Bounds.Right>logicalWidth+.1f||h.Bounds.Bottom>720))ok=false;
   beam.Stop();using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(Path.Combine(dir,"BeamNG-Warten-"+width+".png"));}
   SetSettings(true);using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(Path.Combine(dir,"Einstellungen-"+width+".png"));}
   if(!hits.Any(h=>h.Id=="editor")||!hits.Any(h=>h.Id=="monitor")||!hits.Any(h=>h.Id=="exit")||!hits.Any(h=>h.Id=="return-mouse"))ok=false;
   for(int tab=1;tab<5;tab++){settingsTab=tab;using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(Path.Combine(dir,"Einstellungen-"+tab+"-"+width+".png"));}if(hits.Any(h=>h.Bounds.Left<0||h.Bounds.Right>logicalWidth+.1f||h.Bounds.Bottom>720))ok=false;}
   SetSettings(false);specialView="Clock";using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(Path.Combine(dir,"Uhr-"+width+".png"));}
   specialView="YouTube";using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(Path.Combine(dir,"YouTube-"+width+".png"));}
   specialView="Equalizer";using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(Path.Combine(dir,"Equalizer-"+width+".png"));}
   specialView="";
   SetSettings(false);SetProfile(original);
  }
  Config.Profiles.RemoveRange(originalCount,2);SetProfile(original);ClientSize=old;return ok;
 }
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
}
internal sealed class HardwareState {
 public int Cpu,Ram;public bool CpuReady,RamReady,Preview;public uint CurrentPid;
 ulong previousIdle,previousTotal;DateTime last=DateTime.MinValue,nextSensors=DateTime.MinValue;int sampling;readonly SensorProvider providers=new SensorProvider(); volatile SensorSnapshot snapshot=new SensorSnapshot();
 public SensorSnapshot Snapshot {get{return Preview||DateTime.UtcNow-snapshot.Captured<TimeSpan.FromSeconds(15)?snapshot:new SensorSnapshot();}}
 [StructLayout(LayoutKind.Sequential)]struct FileTime{public uint low,high;public ulong Value{get{return ((ulong)high<<32)|low;}}}
 [StructLayout(LayoutKind.Sequential)]struct MemoryInfo{public uint length,load;public ulong total,available,totalPage,availablePage,totalVirtual,availableVirtual,availableExtended;}
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out FileTime idle,out FileTime kernel,out FileTime user);
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref MemoryInfo m);
 public void Update(uint pid,string process,string amdLog){
  CurrentPid=pid;var now=DateTime.UtcNow;
  if(now-last>=TimeSpan.FromSeconds(1)){last=now;FileTime idle,kernel,user;if(GetSystemTimes(out idle,out kernel,out user)){ulong total=kernel.Value+user.Value;if(previousTotal>0&&total>previousTotal&&idle.Value>=previousIdle){ulong dt=total-previousTotal,di=idle.Value-previousIdle;Cpu=(int)Math.Max(0,Math.Min(100,100d*(dt-Math.Min(dt,di))/dt));CpuReady=true;}previousTotal=total;previousIdle=idle.Value;}
  var mem=new MemoryInfo{length=(uint)Marshal.SizeOf(typeof(MemoryInfo))};if(GlobalMemoryStatusEx(ref mem)){Ram=(int)mem.load;RamReady=true;}}
  if(now>=nextSensors&&Interlocked.CompareExchange(ref sampling,1,0)==0){nextSensors=now.AddSeconds(2);Task.Run(()=>{try{snapshot=providers.Read(pid,process,amdLog);}catch{snapshot=new SensorSnapshot();}finally{Interlocked.Exchange(ref sampling,0);}});}
 }
 internal void SetPreview(){Preview=true;Cpu=41;Ram=28;CpuReady=RamReady=true;snapshot=new SensorSnapshot{CpuTemp=61,GpuLoad=84,GpuTemp=64,Fps=144,GpuSource=Lang22.T("Beispiel · AMD ADL"),CpuSource=Lang22.T("Beispiel · CPU Package"),GpuName=Lang22.T("Beispiel-GPU"),FpsProcess=Lang22.T("Beispiel-Spiel"),FpsSource=Lang22.T("Beispiel · PresentMon")};}
}
}

