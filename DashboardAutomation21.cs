using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TouchDeck {
internal sealed partial class Dashboard {
 const int WM_HOTKEY21=0x0312;
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
 [DllImport("user32.dll",SetLastError=true)]static extern bool UnregisterHotKey(IntPtr hwnd,int id);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 sealed class AutomationJob21 {public Tile Tile;public Page Page;public Profile Profile;public uint Modifiers,Key;public string Minute;}
 sealed class HistoryRow21 {public DateTime Time;public string Label,Source,Result;public bool Success;}
 readonly List<HistoryRow21> automationHistory21=new List<HistoryRow21>();
 readonly Dictionary<int,AutomationJob21> nativeHotkeys21=new Dictionary<int,AutomationJob21>();
 readonly Queue<AutomationJob21> scheduleQueue21=new Queue<AutomationJob21>();
 readonly HashSet<Tile> scheduleDone21=new HashSet<Tile>();
 CancellationTokenSource actionCancellation21;
 string lastScheduleMinute21="",scheduleDay21="";
 void AddHistory21(string label,string source,string result,bool success){
  automationHistory21.Insert(0,new HistoryRow21{Time=DateTime.Now,Label=label??Lang22.T("Aktion"),Source=source??"TouchDeck",Result=result??"",Success=success});
  if(automationHistory21.Count>100)automationHistory21.RemoveRange(100,automationHistory21.Count-100);
 }
 void CancelMacros21(){
  bool wasBusy=actionCancellation21!=null||gestureTile!=null||scheduleQueue21.Count>0;
  scheduleQueue21.Clear();CancelGesture();
  if(actionCancellation21!=null)try{actionCancellation21.Cancel();}catch(ObjectDisposedException){}
  Status(wasBusy?Lang22.T("Makro-Stopp angefordert"):Lang22.T("Keine laufenden Makros"),true);
 }
 void RunAction21(string label,string source,Func<CancellationToken,string> action,Action onSuccess=null){
  if(Interlocked.CompareExchange(ref actionBusy,1,0)!=0){Status(Lang22.T("Aktion läuft - bitte kurz warten"),false);AddHistory21(label,source,Lang22.T("Übersprungen: andere Aktion läuft"),false);return;}
  var cancel=new CancellationTokenSource();actionCancellation21=cancel;
  Task.Run(()=>{
   string result;bool ok;try{cancel.Token.ThrowIfCancellationRequested();result=action(cancel.Token);cancel.Token.ThrowIfCancellationRequested();ok=true;}
   catch(OperationCanceledException){result=Lang22.T("Makro abgebrochen");ok=false;}
   catch(Exception e){result=e.Message;ok=false;}
   if(running&&!IsDisposed){try{BeginInvoke((Action)(()=>{
     if(actionCancellation21==cancel)actionCancellation21=null;
     cancel.Dispose();Interlocked.Exchange(ref actionBusy,0);AddHistory21(label,source,result,ok);Status(result,ok);if(ok&&onSuccess!=null)onSuccess();RefreshAudio();RefreshMedia();
    }));return;}catch{}}
   cancel.Dispose();Interlocked.Exchange(ref actionBusy,0);
  });
 }
 // General non-workflow actions keep their existing calling convention.
 void RunAction(Func<string> action){RunAction21(Lang22.T("Aktion"),"TouchDeck",token=>action());}
 void Execute21(Tile button,Page page,Profile profile,IntPtr target,string source="Touch",bool scheduled=false,AutomationJob21 hotkey=null){
  if(button==null||button.Steps==null||button.Steps.Count==0){Status(Lang22.T("Keine Aktion zugewiesen"),false);return;}
  var steps=Automation21.CopySteps(button.Steps);bool gamePage=page.IsGamePage;string gameProcess=page.GameProcess;
  bool scanMode=gamePage&&Config.GameScanCodes;int tapMs=gamePage?Config.GameTapMs:35;string label=button.Label;
  if(!scheduled&&hotkey==null&&steps.Count==1){Step s=steps[0];switch(s.Action){
   case "CancelMacro":CancelMacros21();return;
   case "Folder":var child=profile.Pages.FirstOrDefault(candidate=>candidate.Id==s.Target);if(child==null)Status(Lang22.T("Ordner nicht gefunden"),false);else SelectPage(child);return;
   case "Page":var picked=profile.Pages.FirstOrDefault(x=>x.Name.Equals(s.Target,StringComparison.OrdinalIgnoreCase));if(picked==null)Status(Lang22.T("Seite nicht gefunden: ")+s.Target,false);else SelectPage(picked);return;
   case "Profile":var next=Config.Profiles.FirstOrDefault(x=>x.Name.Equals(s.Target,StringComparison.OrdinalIgnoreCase));if(next==null)Status(Lang22.T("Profil nicht gefunden"),false);else {SetProfile(next);Save();}return;
   case "MicSource":CycleMic();return;case "MediaSource":CycleMedia();return;case "FocusTest":FocusTest(target);return;
   case "ToggleKey":bool on;toggles.TryGetValue(button,out on);string combo=on?s.Value:s.Target;
    RunAction21(label,source,cancel=>{CheckMacroTarget(target,gamePage,gameProcess);Input.Chord(combo,tapMs,target,scanMode,cancel);if(running)BeginInvoke((Action)(()=>{toggles[button]=!on;Invalidate();}));return Lang22.T("Umschaltung: ")+combo;});return;
  }}
  Dictionary<string,List<Step>> presets;
  try{presets=Automation21.SnapshotPresets(Config.MacroPresets);Automation21.Validate(steps,presets,scheduled);}
  catch(Exception e){Status(e.Message,false);AddHistory21(label,source,e.Message,false);return;}
  string selectedMic=Config.Microphone, selectedMedia=Config.MediaTarget, process=Input.ProcessName(target);
  RunAction21(label,source,cancel=>{
   if(hotkey!=null)WaitForHotkeyRelease21(hotkey,cancel);
   // Preserve the game focus guard even with nested conditions or presets.
   if(gamePage)CheckMacroTarget(target,true,gameProcess);
   string info=label;
   Automation21.Execute(steps,presets,process,Automation21.ProcessRunning,s=>{
    cancel.ThrowIfCancellationRequested();
    if(gamePage)CheckMacroTarget(target,true,gameProcess);
    switch(s.Action){
     case "MediaToggle":case "MediaNext":case "MediaPrevious":info=Media.Execute(s.Action,String.IsNullOrWhiteSpace(s.Target)?selectedMedia:s.Target);break;
     case "MasterVolume":Audio.SetEndpoint(0,"",Number(s.Value,5),false,false);break;case "MasterSet":Audio.SetEndpoint(0,"",Number(s.Value,50),true,false);break;case "MasterMute":Audio.SetEndpoint(0,"",0,false,true);break;
     case "MicMute":Audio.SetEndpoint(1,selectedMic,0,false,true);break;case "MicVolume":Audio.SetEndpoint(1,selectedMic,Number(s.Value,5),false,false);break;
     case "AppVolume":Audio.ChangeApp(s.Target,Number(s.Value,5),false,false);break;case "AppSet":Audio.ChangeApp(s.Target,Number(s.Value,50),true,false);break;case "AppMute":Audio.ChangeApp(s.Target,0,false,true);break;
     case "Key":CheckMacroTarget(target,gamePage,gameProcess);Input.Chord(s.Target,tapMs,target,scanMode,cancel);break;
     case "Hold":CheckMacroTarget(target,gamePage,gameProcess);Input.Chord(s.Target,Math.Max(25,Math.Min(15000,Number(s.Value,1000))),target,scanMode,cancel);break;
     case "Wait":if(scheduled||hotkey!=null)Input.Delay(Number(s.Value,500),cancel);else{CheckMacroTarget(target,gamePage,gameProcess);Input.Wait(Number(s.Value,500),target,cancel);}break;
     case "Text":CheckMacroTarget(target,gamePage,gameProcess);Input.Text(s.Target,target,cancel);break;
     case "LaunchApp":ProgramCatalog.Launch(s.Target);break;
     case "AppKey":CheckMacroTarget(target,gamePage,gameProcess);if(!ProgramCatalog.Matches(Input.ProcessName(target),s.Target))throw new InvalidOperationException(Lang22.T("Hotkey nur in ")+s.Target+Lang22.T(" aktiv."));Input.Chord(s.Value,tapMs,target,scanMode,cancel);break;
     case "Launch":ProgramCatalog.LaunchPath(s.Target,s.Value);break;
     default:throw new InvalidOperationException(Lang22.T("Unbekannte Aktion: ")+s.Action);
    }
   },cancel,scheduled);
   return gamePage?Lang22.T("Gesendet: ")+info+(scanMode?" (Scan)":" (VK)"):info;
  },()=>{if(!scheduled&&hotkey==null)AutoReturn21(page);});
 }
 static bool IsPressed21(int key){return(GetAsyncKeyState(key)&0x8000)!=0;}
 static void WaitForHotkeyRelease21(AutomationJob21 job,CancellationToken cancel){
  var clock=Stopwatch.StartNew();while(IsPressed21((int)job.Key)||((job.Modifiers&1)!=0&&IsPressed21(0x12))||((job.Modifiers&2)!=0&&IsPressed21(0x11))||((job.Modifiers&4)!=0&&IsPressed21(0x10))||((job.Modifiers&8)!=0&&(IsPressed21(0x5b)||IsPressed21(0x5c)))){
   cancel.ThrowIfCancellationRequested();if(clock.ElapsedMilliseconds>1500)throw new InvalidOperationException(Lang22.T("Hotkey bitte loslassen."));if(cancel.WaitHandle.WaitOne(20))cancel.ThrowIfCancellationRequested();
  }
 }
 IEnumerable<AutomationJob21> TriggerTiles21(){
  foreach(var profile in Config.Profiles){if(profile.Pages.Any(p=>p.IsGamePage))continue;foreach(var page in profile.Pages.Where(p=>p.Kind=="Tiles"))foreach(var tile in page.Buttons.Where(t=>t.Trigger=="Tap"&&t.Widget21=="None"))yield return new AutomationJob21{Tile=tile,Page=page,Profile=profile};}
 }
 void UnregisterHotkeys21(){if(IsHandleCreated)foreach(int id in nativeHotkeys21.Keys)try{UnregisterHotKey(Handle,id);}catch{}nativeHotkeys21.Clear();}
 void RegisterHotkeys21(){
  UnregisterHotkeys21();scheduleQueue21.Clear();lastScheduleMinute21=DateTime.Now.ToString("yyyyMMddHHmm",CultureInfo.InvariantCulture);
  if(!Config.ExternalTriggersEnabled21||!IsHandleCreated)return;
  Dictionary<string,List<Step>> presets;try{presets=Automation21.SnapshotPresets(Config.MacroPresets);}catch(Exception e){AddHistory21("Trigger",Lang22.T("Konfiguration"),e.Message,false);return;}
  var candidates=new List<AutomationJob21>();
  foreach(var job in TriggerTiles21()){
   if(String.IsNullOrWhiteSpace(job.Tile.GlobalHotkey21))continue;
   if(!Automation21.IsNativeHotkey(job.Tile.GlobalHotkey21,out job.Modifiers,out job.Key)){AddHistory21(job.Tile.Label,"Hotkey",Lang22.T("Ungültige Kombination"),false);continue;}
   try{Automation21.Validate(job.Tile.Steps,presets,true);}catch(Exception e){AddHistory21(job.Tile.Label,"Hotkey",e.Message,false);continue;}
   candidates.Add(job);
  }
  int id=3000;
  foreach(var group in candidates.GroupBy(j=>j.Modifiers*256+j.Key)){
   if(group.Count()!=1){foreach(var duplicate in group)AddHistory21(duplicate.Tile.Label,"Hotkey",Lang22.T("Doppelte Hotkey-Zuordnung"),false);continue;}
   var job=group.First();if(id>=3128){AddHistory21(job.Tile.Label,"Hotkey",Lang22.T("Maximal 128 Hotkeys möglich"),false);continue;}
   int current=id++;if(RegisterHotKey(Handle,current,job.Modifiers|0x4000u,job.Key))nativeHotkeys21.Add(current,job);else AddHistory21(job.Tile.Label,"Hotkey",Lang22.T("Kombination von Windows oder anderer App belegt"),false);
  }
 }
 void OnNativeHotkey21(int id){
  AutomationJob21 job;if(!Config.ExternalTriggersEnabled21||!nativeHotkeys21.TryGetValue(id,out job))return;
  if(settingsOpen||(editor!=null&&!editor.IsDisposed)||gestureReserved){AddHistory21(job.Tile.Label,"Hotkey",Lang22.T("Während Bearbeitung/Geste übersprungen"),false);return;}
  Execute21(job.Tile,job.Page,job.Profile,Input.GetForegroundWindow(),"Hotkey",false,job);
 }
 void TickAutomation21(){
  if(!Config.ExternalTriggersEnabled21){scheduleQueue21.Clear();return;}
  var now=DateTime.Now;string day=now.ToString("yyyyMMdd",CultureInfo.InvariantCulture),minute=now.ToString("yyyyMMddHHmm",CultureInfo.InvariantCulture);
  if(day!=scheduleDay21){scheduleDay21=day;scheduleDone21.Clear();}
  if(minute!=lastScheduleMinute21){
   scheduleQueue21.Clear();lastScheduleMinute21=minute;
   if(!settingsOpen&&(editor==null||editor.IsDisposed)){
    Dictionary<string,List<Step>> presets=null;try{presets=Automation21.SnapshotPresets(Config.MacroPresets);}catch(Exception ex){AddHistory21(Lang22.T("Zeitplan"),Lang22.T("Konfiguration"),ex.Message,false);}
    if(presets!=null)foreach(var job in TriggerTiles21()){
     TimeSpan time;if(!Automation21.IsSchedule(job.Tile.Schedule21,out time)||time.Hours!=now.Hour||time.Minutes!=now.Minute||!scheduleDone21.Add(job.Tile))continue;
     if(!Automation21.IsScheduledSafe(job.Tile.Steps,presets)){AddHistory21(job.Tile.Label,Lang22.T("Zeitplan"),Lang22.T("Nicht zugelassener Workflow (nur Audio/Medien/Logik/Wartezeit)"),false);continue;}
     if(scheduleQueue21.Count>=8){AddHistory21(job.Tile.Label,Lang22.T("Zeitplan"),Lang22.T("Warteschlange voll"),false);continue;}
     job.Minute=minute;scheduleQueue21.Enqueue(job);
    }
   }
  }
  if(scheduleQueue21.Count>0&&actionBusy==0&&!settingsOpen&&(editor==null||editor.IsDisposed)){var job=scheduleQueue21.Dequeue();if(job.Minute==minute)Execute21(job.Tile,job.Page,job.Profile,Input.GetForegroundWindow(),Lang22.T("Zeitplan"),true);}
 }
 void OpenHistory21(){
  using(var dlg=new Form{Text=Lang22.T("TouchDeck – Aktionsverlauf"),ClientSize=new Size(810,420),StartPosition=FormStartPosition.CenterScreen,BackColor=Palette.Panel,ForeColor=Palette.Text,Font=new Font("Segoe UI",10)}){
   var list=new ListView{Bounds=new Rectangle(12,12,786,350),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,View=View.Details,FullRowSelect=true,GridLines=true,BackColor=Palette.Panel2,ForeColor=Palette.Text};
   list.Columns.Add(Lang22.T("Zeit"),75);list.Columns.Add(Lang22.T("Button / Makro"),170);list.Columns.Add(Lang22.T("Quelle"),95);list.Columns.Add(Lang22.T("Ergebnis"),430);
   Action reload=()=>{list.BeginUpdate();list.Items.Clear();foreach(var row in automationHistory21){var item=new ListViewItem(row.Time.ToString("HH:mm:ss"));item.SubItems.Add(row.Label);item.SubItems.Add(row.Source);item.SubItems.Add((row.Success?"OK: ":"⚠ ")+row.Result);item.ForeColor=row.Success?Palette.Good:Palette.Bad;list.Items.Add(item);}list.EndUpdate();};reload();
   var clear=new Button{Text=Lang22.T("Verlauf löschen"),Bounds=new Rectangle(12,374,130,34),Anchor=AnchorStyles.Bottom|AnchorStyles.Left};clear.Click+=(s,e)=>{automationHistory21.Clear();reload();};
   var stop=new Button{Text=Lang22.T("Makros stoppen"),Bounds=new Rectangle(152,374,140,34),Anchor=AnchorStyles.Bottom|AnchorStyles.Left};stop.Click+=(s,e)=>CancelMacros21();
   var close=new Button{Text=Lang22.T("Schließen"),Bounds=new Rectangle(688,374,110,34),Anchor=AnchorStyles.Bottom|AnchorStyles.Right,DialogResult=DialogResult.Cancel};dlg.CancelButton=close;
   dlg.Controls.AddRange(new Control[]{list,clear,stop,close});bool top=TopMost;try{TopMost=false;dlg.ShowDialog();}finally{TopMost=top;}
  }
 }
}
}
