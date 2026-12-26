using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace TouchDeck {
internal sealed partial class Dashboard {
 Tile gestureTile;Input.INPUT[] gestureKeys;bool gestureScanMode;int gestureTapMs;IntPtr gestureTarget;Page gesturePage;bool gestureReserved,gestureConsumed;
 readonly Stopwatch gestureClock=new Stopwatch();long nextPulse,pulseRelease;
 internal static int RepeatPulseMs(int tapMs,int repeatMs){return Math.Max(25,Math.Min(tapMs,Math.Max(25,repeatMs-25)));}
 void StartGesture(Tile btn){
  if(btn==null||btn.Trigger=="Tap"||btn.Trigger=="LongPress"&&String.IsNullOrWhiteSpace(btn.LongKey))return;
  gestureConsumed=btn.Trigger!="LongPress";
  if((btn.Trigger=="Hold"||btn.Trigger=="Repeat")&&!Features18.IsSingleKey(btn)){gestureConsumed=true;Status(Lang22.T("Halten/Wiederholen benötigt eine einzelne Key-Aktion."),false);return;}
  if(Interlocked.CompareExchange(ref actionBusy,1,0)!=0){gestureConsumed=true;Status(Lang22.T("Aktion läuft – bitte kurz warten"),false);return;}
  gestureReserved=true;gestureTile=btn;gestureTarget=pressedTarget;gesturePage=CurrentPage;gestureScanMode=gesturePage.IsGamePage&&Config.GameScanCodes;gestureTapMs=gesturePage.IsGamePage?Config.GameTapMs:35;gestureClock.Restart();
  try{
   CheckMacroTarget(gestureTarget,gesturePage.IsGamePage,gesturePage.GameProcess);
   if(btn.Trigger=="Hold"||btn.Trigger=="Repeat"){gestureKeys=Input.DownChord(btn.Steps[0].Target,gestureTarget,gestureScanMode);nextPulse=btn.RepeatMs;pulseRelease=RepeatPulseMs(gestureTapMs,btn.RepeatMs);Status((btn.Trigger=="Hold"?Lang22.T("Taste wird gehalten"):Lang22.T("Wiederholung aktiv"))+(gestureScanMode?" (Scan)":" (VK)"),true);}
  }catch(Exception error){StopGesture();gestureConsumed=true;Status(error.Message,false);}
 }
 void AdvanceGesture(){
  if(gestureTile==null)return;
  try{
   if(gesturePage!=CurrentPage||settingsOpen||specialView!="")throw new InvalidOperationException(Lang22.T("Seite gewechselt – Eingabe gestoppt."));
   Input.Ensure(gestureTarget);
   long elapsed=gestureClock.ElapsedMilliseconds;
   if(gestureTile.Trigger=="Repeat"){
    if(gestureKeys!=null&&elapsed>=pulseRelease){Input.UpChord(gestureKeys);gestureKeys=null;}
    if(gestureKeys==null&&elapsed>=nextPulse){gestureKeys=Input.DownChord(gestureTile.Steps[0].Target,gestureTarget,gestureScanMode);pulseRelease=elapsed+RepeatPulseMs(gestureTapMs,gestureTile.RepeatMs);nextPulse=elapsed+gestureTile.RepeatMs;}
   }else if(gestureTile.Trigger=="LongPress"){
    if(!gestureConsumed&&elapsed>=gestureTile.LongPressMs){gestureConsumed=true;gestureKeys=Input.DownChord(gestureTile.LongKey,gestureTarget,gestureScanMode);pulseRelease=elapsed+gestureTapMs;Status(Lang22.T("Langer Druck: ")+gestureTile.LongKey,true);}
    if(gestureKeys!=null&&elapsed>=pulseRelease){Input.UpChord(gestureKeys);gestureKeys=null;}
   }
  }catch(Exception error){StopGesture();gestureConsumed=true;Status(error.Message,false);}
 }
 void StopGesture(){
  if(gestureKeys!=null){Input.UpChord(gestureKeys);gestureKeys=null;}
  gestureTile=null;gesturePage=null;gestureClock.Stop();
  if(gestureReserved){gestureReserved=false;Interlocked.Exchange(ref actionBusy,0);}
 }
 void CancelGesture(){StopGesture();gestureConsumed=true;pressedId=null;Invalidate();}
 protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(mouseActive&&!Capture){mouseActive=false;CancelGesture();}}
 void CheckDragGesture(Point client){if(gestureTile==null)return;var point=Logical(client);if(!hits.Any(hit=>hit.Id==pressedId&&hit.Bounds.Contains(point)))CancelGesture();}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(mouseActive&&!mouseFromTouch)CheckDragGesture(e.Location);}
 void ManagePresets(){
  using(var dlg=new Form{Text=Lang22.T("TouchDeck • Design-Presets"),ClientSize=new Size(500,390),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Palette.Panel,ForeColor=Palette.Text,Font=new Font("Segoe UI",10)}){
   var info=new Label{Text=Lang22.T("Hintergrund, Transparenz und Uhr als Design speichern. Tile-Einzelstile bleiben unverändert."),Bounds=new Rectangle(16,12,468,50)};
   var list=new ListBox{Bounds=new Rectangle(16,66,468,180),BackColor=Palette.Panel2,ForeColor=Palette.Text};var name=new TextBox{Bounds=new Rectangle(16,256,468,28),BackColor=Palette.Panel2,ForeColor=Palette.Text};
   Action reload=()=>{list.Items.Clear();foreach(var preset in Config.DesignPresets)list.Items.Add(preset.Name);};reload();
   var save=new Button{Text=Lang22.T("Aktuelles speichern"),Bounds=new Rectangle(16,294,150,34)};
   var apply=new Button{Text=Lang22.T("Anwenden"),Bounds=new Rectangle(174,294,100,34)};
   var remove=new Button{Text=Lang22.T("Löschen"),Bounds=new Rectangle(282,294,90,34)};
   var close=new Button{Text=Lang22.T("Schließen"),Bounds=new Rectangle(380,294,104,34),DialogResult=DialogResult.Cancel};
   list.SelectedIndexChanged+=(sender,args)=>{if(list.SelectedIndex>=0)name.Text=Convert.ToString(list.SelectedItem);};
   save.Click+=(sender,args)=>{string value=name.Text.Trim();if(value.Length==0){MessageBox.Show(dlg,Lang22.T("Preset-Namen eingeben."));return;}var old=Config.DesignPresets.FirstOrDefault(preset=>String.Equals(preset.Name,value,StringComparison.OrdinalIgnoreCase));if(old!=null&&MessageBox.Show(dlg,Lang22.T("Preset überschreiben?"),"TouchDeck",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;if(old!=null)Config.DesignPresets.Remove(old);Config.DesignPresets.Add(DesignPreset.Capture(value,Config));Save();reload();list.SelectedIndex=Config.DesignPresets.Count-1;};
   apply.Click+=(sender,args)=>{if(list.SelectedIndex<0)return;var picked=Config.DesignPresets[list.SelectedIndex];picked.Apply(Config);LoadWallpaper();LoadClockFace();Save();Status("Preset: "+picked.Name,true);dlg.DialogResult=DialogResult.OK;};
   remove.Click+=(sender,args)=>{if(list.SelectedIndex<0)return;Config.DesignPresets.RemoveAt(list.SelectedIndex);Save();reload();};
   dlg.Controls.AddRange(new Control[]{info,list,name,save,apply,remove,close});dlg.CancelButton=close;
   bool wasTop=TopMost;try{TopMost=false;dlg.ShowDialog();}finally{TopMost=wasTop;}
  }
 }
}
}
