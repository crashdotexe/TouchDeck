using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
namespace TouchDeck {
internal sealed partial class Editor {
 Form Dialog21(string title,int height){return new Form{Text=title,ClientSize=new Size(560,height),Font=new Font("Segoe UI",10),StartPosition=FormStartPosition.CenterParent,BackColor=Palette.Panel,ForeColor=Palette.Text,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};}
 void Advanced21(){
  CommitAll();using(var f=Dialog21(Lang22.T("TouchDeck 2.2 - Erweiterte Optionen"),520)){
   var global=new CheckBox{Text=Lang22.T("Button in globale Leiste aufnehmen"),Checked=tile!=null&&tile.Global21,AutoSize=true,Location=new Point(16,16),Enabled=tile!=null};
   var widget=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(16,65,255,28),Enabled=tile!=null};widget.Items.AddRange(ProfileFeatures21.Widgets);widget.SelectedItem=tile==null?"None":tile.Widget21;
   var note=new TextBox{Text=tile==null?"":tile.Note21,Bounds=new Rectangle(16,121,528,28),Enabled=tile!=null,MaxLength=500};
   var hotkey=new TextBox{Text=tile==null?"":tile.GlobalHotkey21,Bounds=new Rectangle(16,176,255,28),Enabled=tile!=null};
   var schedule=new TextBox{Text=tile==null?"":tile.Schedule21,Bounds=new Rectangle(289,176,255,28),Enabled=tile!=null};
   var enable=new CheckBox{Text=Lang22.T("Globale Hotkeys und Zeitplaene aktivieren"),Checked=cfg.ExternalTriggersEnabled21,AutoSize=true,Location=new Point(16,218)};
   var keep=new CheckBox{Text=Lang22.T("Profil aktiv lassen, solange Zielprozess laeuft"),Checked=profile.KeepWhileRunning21,AutoSize=true,Location=new Point(16,310)};
   var remember=new CheckBox{Text=Lang22.T("Letzte Seite beim Profilwechsel wiederherstellen"),Checked=profile.RememberPage21,AutoSize=true,Location=new Point(16,342)};
   var title=new TextBox{Text=profile.WindowTitleContains21,Bounds=new Rectangle(16,400,528,28),MaxLength=120};
   var autoReturn=new CheckBox{Text=Lang22.T("Nach erfolgreichem Makro zur uebergeordneten Seite"),Checked=page.AutoReturn21,AutoSize=true,Location=new Point(16,441),Enabled=!String.IsNullOrEmpty(page.ParentId)};
   var ok=new Button{Text="OK",Bounds=new Rectangle(338,478,100,34)};var close=new Button{Text=Lang22.T("Abbrechen"),Bounds=new Rectangle(444,478,100,34),DialogResult=DialogResult.Cancel};
   f.Controls.AddRange(new Control[]{global,widget,note,hotkey,schedule,enable,keep,remember,title,autoReturn,ok,close});
   Action<string,int,int,int> caption=(text,x,y,w)=>f.Controls.Add(new Label{Text=text,Bounds=new Rectangle(x,y,w,23),ForeColor=Palette.Muted});
   caption(Lang22.T("Live-Widget (ersetzt Aktion)"),16,42,255);caption(Lang22.T("Notiz / Suchtext"),16,98,528);caption(Lang22.T("Globaler Hotkey (Ctrl+Alt+F9)"),16,153,255);caption(Lang22.T("Zeitplan (HH:mm, taeglich)"),289,153,255);
   f.Controls.Add(new Label{Text=Lang22.T("Externe Trigger nur fuer Audio, Medien, Logik und Wartezeiten; keine Spielmakros. Hotkeys koennen von Windows belegt sein."),Bounds=new Rectangle(16,246,528,54),ForeColor=Palette.Muted});
   caption(Lang22.T("Fenstertitel muss enthalten (optional)"),16,377,528);
   f.AcceptButton=ok;f.CancelButton=close;
   ok.Click+=(s,e)=>{try{
    if(tile!=null){string w=Convert.ToString(widget.SelectedItem),h=hotkey.Text.Trim(),t=schedule.Text.Trim();uint mods,key;TimeSpan stamp;
     if(h!=""&&!Automation21.IsNativeHotkey(h,out mods,out key))throw new FormatException(Lang22.T("Hotkey braucht eine Kombination wie Ctrl+Alt+F9."));
     if(t!=""&&!Automation21.IsSchedule(t,out stamp))throw new FormatException(Lang22.T("Zeitplan: HH:mm."));
     if(global.Checked&&(w!="None"||!ProfileFeatures21.CanPin(page,tile)))throw new FormatException(Lang22.T("Globale Leiste: normale Tap-Aktion erforderlich."));
     if(global.Checked&&!tile.Global21&&ProfileFeatures21.GlobalTiles(cfg).Count()>=6)throw new FormatException(Lang22.T("Maximal sechs globale Buttons."));
     if((h!=""||t!="")&&(w!="None"||tile.Trigger!="Tap"||profile.Pages.Any(p=>p.IsGamePage)||!Automation21.IsScheduledSafe(tile.Steps,Automation21.SnapshotPresets(cfg.MacroPresets))))throw new FormatException(Lang22.T("Trigger benoetigt sichere Audio-/Medien-/Logikaktion ohne Spielmakros."));
     tile.Global21=global.Checked;tile.Widget21=w;tile.Note21=note.Text;tile.GlobalHotkey21=h;tile.Schedule21=t;if(w!="None"){tile.Trigger="Tap";tile.Global21=false;tile.GlobalHotkey21=tile.Schedule21="";}
    }
    cfg.ExternalTriggersEnabled21=enable.Checked;profile.KeepWhileRunning21=keep.Checked;profile.RememberPage21=remember.Checked;profile.WindowTitleContains21=title.Text;page.AutoReturn21=autoReturn.Checked&&autoReturn.Enabled;canvas.Invalidate();f.DialogResult=DialogResult.OK;f.Close();
   }catch(Exception ex){MessageBox.Show(f,ex.Message,Lang22.T("Optionen"));}};
   f.ShowDialog(this);
  }
 }
 void Presets21(){CommitAll();using(var f=Dialog21(Lang22.T("Makro-Bibliothek"),385)){
  var items=new ListBox{Bounds=new Rectangle(16,16,528,215),BackColor=Palette.Panel2,ForeColor=Palette.Text};var name=new TextBox{Bounds=new Rectangle(16,244,528,28)};
  var save=new Button{Text=Lang22.T("Aktuelle Schritte speichern"),Bounds=new Rectangle(16,284,245,38),Enabled=tile!=null};var remove=new Button{Text=Lang22.T("Auswahl loeschen"),Bounds=new Rectangle(270,284,180,38)};var close=new Button{Text=Lang22.T("Schliessen"),Bounds=new Rectangle(434,338,110,34),DialogResult=DialogResult.OK};
  Action refresh=()=>{items.Items.Clear();items.Items.AddRange(cfg.MacroPresets.Select(p=>p.Name).ToArray());};refresh();
  items.SelectedIndexChanged+=(s,e)=>{if(items.SelectedIndex>=0)name.Text=Convert.ToString(items.SelectedItem);};
  save.Click+=(s,e)=>{try{string n=name.Text.Trim();if(n==""||n.Length>80)throw new FormatException(Lang22.T("Name: 1-80 Zeichen."));var copy=Automation21.CopySteps(tile.Steps);var p=cfg.MacroPresets.FirstOrDefault(x=>String.Equals(x.Name,n,StringComparison.OrdinalIgnoreCase));if(p!=null&&MessageBox.Show(f,Lang22.T("Preset ersetzen?"),Lang22.T("Makro"),MessageBoxButtons.YesNo)!=DialogResult.Yes)return;var proposed=Automation21.SnapshotPresets(cfg.MacroPresets);proposed[n]=copy;Automation21.Validate(copy,proposed);if(p==null)cfg.MacroPresets.Add(new MacroPreset21{Name=n,Steps=copy});else p.Steps=copy;refresh();}catch(Exception ex){MessageBox.Show(f,ex.Message,Lang22.T("Makro"));}};
  remove.Click+=(s,e)=>{if(items.SelectedIndex<0)return;string n=Convert.ToString(items.SelectedItem);if(cfg.Profiles.SelectMany(p=>p.Pages).SelectMany(p=>p.Buttons).SelectMany(b=>b.Steps).Concat(cfg.MacroPresets.SelectMany(p=>p.Steps)).Any(s1=>s1.Action=="RunPreset"&&String.Equals(s1.Target,n,StringComparison.OrdinalIgnoreCase))){MessageBox.Show(f,Lang22.T("Preset wird noch verwendet."));return;}cfg.MacroPresets.RemoveAll(p=>p.Name==n);refresh();};
  f.Controls.AddRange(new Control[]{items,name,save,remove,close,new Label{Text=Lang22.T("Aufrufen: RunPreset mit Name als Ziel."),Bounds=new Rectangle(16,339,400,33)}});f.ShowDialog(this);
 }}
 sealed class SearchHit21 {internal Profile Profile;internal Page Page;internal Tile Tile;public override string ToString(){return Profile.Name+" / "+Page.Name+" / "+Tile.Label;}}
 void Search21(){CommitAll();using(var f=Dialog21(Lang22.T("Buttons suchen"),390)){
  var query=new TextBox{Bounds=new Rectangle(16,16,528,30)};var list=new ListBox{Bounds=new Rectangle(16,57,528,270),BackColor=Palette.Panel2,ForeColor=Palette.Text};var go=new Button{Text=Lang22.T("Zum Button"),Bounds=new Rectangle(414,340,130,38)};
  Action refresh=()=>{list.Items.Clear();var q=query.Text.Trim();foreach(var p in cfg.Profiles)foreach(var pg in p.Pages)foreach(var b in pg.Buttons)if((p.Name+" "+pg.Name+" "+b.Label+" "+b.Note21+" "+String.Join(" ",b.Steps.Select(s=>s.Action+" "+s.Target+" "+s.Value))).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0)list.Items.Add(new SearchHit21{Profile=p,Page=pg,Tile=b});};query.TextChanged+=(s,e)=>refresh();refresh();
  Action jump=()=>{var found=list.SelectedItem as SearchHit21;if(found==null)return;profiles.SelectedIndex=cfg.Profiles.IndexOf(found.Profile);pages.SelectedIndex=found.Profile.Pages.IndexOf(found.Page);SelectTile(found.Tile);f.Close();};go.Click+=(s,e)=>jump();list.DoubleClick+=(s,e)=>jump();f.Controls.AddRange(new Control[]{query,list,go});f.ShowDialog(this);
 }}
 void ValidateAdvanced21(){var presets=Automation21.SnapshotPresets(cfg.MacroPresets);foreach(var p in presets)Automation21.Validate(p.Value,presets);foreach(var b in cfg.Profiles.SelectMany(p=>p.Pages).SelectMany(p=>p.Buttons)){if(b.Widget21!="None")continue;if(b.Steps.Any(s=>Automation21.LogicActions.Contains(s.Action)))Automation21.Validate(b.Steps,presets);}}
}
}
