using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace TouchDeck {
internal sealed partial class Editor:Form {
 readonly Dashboard deck;Config cfg;Profile profile;Page page;Tile tile;bool loading,committing,previewing;readonly ComboBox profiles=new ComboBox(),pages=new ComboBox(),kind=new ComboBox(),monitor=new ComboBox();
 readonly TextBox profileName=new TextBox(),profileIcon=new TextBox(),processes=new TextBox(),pageName=new TextBox(),gameTarget=new TextBox(),label=new TextBox(),icon=new TextBox(),color=new TextBox();
 readonly NumericUpDown x=new NumericUpDown(),y=new NumericUpDown(),w=new NumericUpDown(),h=new NumericUpDown(),columns=new NumericUpDown();
 readonly CheckBox automatic=new CheckBox();readonly List<string> monitorDevices=new List<string>();readonly HotkeyGrid steps=new HotkeyGrid();readonly Label message=new Label(),stepHelp=new Label();readonly LayoutCanvas canvas=new LayoutCanvas();
 readonly Button apply=new Button(),colorButton=new Button();readonly Label gameTargetCaption=Caption(Lang22.T("Spiel-EXE / Prozessname"));readonly FlowLayoutPanel gameTargetRow=new FlowLayoutPanel();
 static readonly string[] Actions={"MediaToggle","MediaNext","MediaPrevious","MediaSource","MasterVolume","MasterSet","MasterMute","MicMute","MicSource","MicVolume","AppVolume","AppSet","AppMute","Key","Hold","Wait","Text","ToggleKey","Launch","LaunchApp","AppKey","Page","Folder","Profile","FocusTest","CancelMacro","IfProcessRunning","IfVariableEquals","Else","EndIf","SetVariable","TextTemplate","RunPreset"};
 public Editor(Dashboard deck,Config cfg){this.deck=deck;this.cfg=cfg;Text="TouchDeck • Editor";MinimumSize=new Size(880,700);Font=new Font("Segoe UI",10);BackColor=Palette.Bg;ForeColor=Palette.Text;StartPosition=FormStartPosition.CenterScreen;
 var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(12),BackColor=Palette.Bg};root.RowStyles.Add(new RowStyle(SizeType.Absolute,63));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,36));Controls.Add(root);
 var top=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,444));top.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.Controls.Add(top,0,0);
 var title=new Label{Text="TouchDeck  /  Editor",Font=new Font("Segoe UI",21,FontStyle.Bold),ForeColor=Palette.Text,AutoSize=false,Dock=DockStyle.Fill,TextAlign=ContentAlignment.TopLeft,Padding=new Padding(8,8,0,0)};top.Controls.Add(title,0,0);var toolbar=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.LeftToRight,WrapContents=false,Padding=new Padding(0,8,0,0)};top.Controls.Add(toolbar,1,0);toolbar.Controls.Add(Button("Import",()=>Import(),90));toolbar.Controls.Add(Button("Export",()=>Export(),90));SetupButton(apply,Lang22.T("Übernehmen"),()=>ApplyChanges(),132);apply.BackColor=Palette.Parse("#5144a4");toolbar.Controls.Add(apply);toolbar.Controls.Add(Button(Lang22.T("Schließen"),()=>Close(),98));
 var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,270));body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));root.Controls.Add(body,0,1);
 var nav=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,BackColor=Palette.Panel,Padding=new Padding(12)};body.Controls.Add(nav,0,0);
 nav.Controls.Add(Heading(Lang22.T("2.2 Werkzeuge")));nav.Controls.Add(Button(Lang22.T("Erweiterte Optionen"),()=>Advanced21(),216));nav.Controls.Add(Button(Lang22.T("Makro-Bibliothek"),()=>Presets21(),216));nav.Controls.Add(Button(Lang22.T("Buttons suchen"),()=>Search21(),216));nav.Controls.Add(Heading("Profile"));StyleCombo(profiles,216);nav.Controls.Add(profiles);nav.Controls.Add(Flow(Button(Lang22.T("+ Profil"),()=>NewProfile(),103),Button(Lang22.T("– Profil"),()=>DeleteProfile(),103)));nav.Controls.Add(Button(Lang22.T("+ Spielprofil…"),()=>NewGameProfile(),216));nav.Controls.Add(Flow(Button(Lang22.T("Profil import"),()=>ImportOneProfile(),103),Button(Lang22.T("Profil export"),()=>ExportOneProfile(),103)));
 nav.Controls.Add(Caption(Lang22.T("Profilname")));StyleText(profileName,216);nav.Controls.Add(profileName);nav.Controls.Add(Caption(Lang22.T("Profil-Cover / Icon")));StyleText(profileIcon,216);nav.Controls.Add(profileIcon);nav.Controls.Add(Flow(Button(Lang22.T("Bild wählen…"),()=>ChooseProfileCover(),126),Button(Lang22.T("Entfernen"),()=>{profileIcon.Text="";CommitAll();},80)));nav.Controls.Add(Caption(Lang22.T("Prozessnamen (z. B. cs2; EscapeFromTarkov)")));StyleText(processes,216);nav.Controls.Add(processes);
 automatic.Text=Lang22.T("Automatischer Profilwechsel");automatic.AutoSize=true;automatic.ForeColor=Palette.Text;nav.Controls.Add(automatic);
 nav.Controls.Add(Heading(Lang22.T("Seiten")));StyleCombo(pages,216);nav.Controls.Add(pages);nav.Controls.Add(Flow(Button(Lang22.T("+ Seite"),()=>NewPage(),103),Button(Lang22.T("– Seite"),()=>DeletePage(),103)));nav.Controls.Add(Button(Lang22.T("+ Spiel-Makroseite…"),()=>NewGamePage(),216));nav.Controls.Add(Button(Lang22.T("+ Ordner / Unterseite"),()=>NewFolder(),216));
 nav.Controls.Add(Caption(Lang22.T("Seitenname")));StyleText(pageName,216);nav.Controls.Add(pageName);nav.Controls.Add(Caption(Lang22.T("Seitentyp")));StyleCombo(kind,216);kind.Items.AddRange(new object[]{"Buttons","Audio-Mixer","System",Lang22.T("Spiel-Makros"),"BeamNG Cockpit"});nav.Controls.Add(kind);
    nav.Controls.Add(gameTargetCaption);gameTargetRow.Width=216;gameTargetRow.Height=38;gameTargetRow.WrapContents=false;gameTargetRow.FlowDirection=FlowDirection.LeftToRight;gameTargetRow.Margin=new Padding(0,0,0,4);StyleText(gameTarget,172);gameTargetRow.Controls.Add(gameTarget);gameTargetRow.Controls.Add(Button("…",()=>ChooseGameTarget(),34));nav.Controls.Add(gameTargetRow);
    nav.Controls.Add(Caption(Lang22.T("Raster: Spalten (6-12)")));SetupNumeric(columns,6,12);columns.Dock=DockStyle.None;columns.Width=216;nav.Controls.Add(columns);
 nav.Controls.Add(Heading(Lang22.T("Anzeige")));StyleCombo(monitor,216);monitor.Items.Add(Lang22.T("Automatisch"));monitorDevices.Add("");foreach(var s in Screen.AllScreens){monitor.Items.Add(s.DeviceName+"  "+s.Bounds.Width+"×"+s.Bounds.Height);monitorDevices.Add(s.DeviceName);}nav.Controls.Add(monitor);

 var right=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=6,Padding=new Padding(14,0,0,0)};right.RowStyles.Add(new RowStyle(SizeType.Absolute,40));right.RowStyles.Add(new RowStyle(SizeType.Percent,48));right.RowStyles.Add(new RowStyle(SizeType.Absolute,40));right.RowStyles.Add(new RowStyle(SizeType.Absolute,78));right.RowStyles.Add(new RowStyle(SizeType.Absolute,42));right.RowStyles.Add(new RowStyle(SizeType.Percent,52));body.Controls.Add(right,1,0);
 var layoutHead=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};layoutHead.Controls.Add(new Label{Text="Touch-Layout",ForeColor=Palette.Text,Font=new Font("Segoe UI",12,FontStyle.Bold),AutoSize=false,Width=112,Height=33,TextAlign=ContentAlignment.MiddleLeft});layoutHead.Controls.Add(Button("+ Button",()=>AddTile(),82));layoutHead.Controls.Add(Button(Lang22.T("+ Programm"),()=>AddProgram(),105));layoutHead.Controls.Add(Button("+ EXE…",()=>PickExecutables(),76));layoutHead.Controls.Add(Button(Lang22.T("Dupl."),()=>DuplicateTile(),62));layoutHead.Controls.Add(Button(Lang22.T("Löschen"),()=>DeleteTile(),72));right.Controls.Add(layoutHead,0,0);
 canvas.Dock=DockStyle.Fill;canvas.BackColor=Palette.Panel;canvas.AllowDrop=true;
    canvas.DragEnter+=(sender,e)=>{var files=e.Data.GetData(DataFormats.FileDrop) as string[];e.Effect=files!=null&&files.Any(ProgramCatalog.IsExe)?DragDropEffects.Copy:DragDropEffects.None;};
    canvas.DragDrop+=(sender,e)=>{var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files!=null)AddExecutables(files);};
    canvas.Selected+=(t)=>SelectTile(t);canvas.Moved+=(t)=>{LoadTileFields();canvas.Invalidate();};right.Controls.Add(canvas,0,1);
 var noteRow=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};noteRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));noteRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,220));var note=new Label{Text=Lang22.T("Buttons oder EXE-Dateien ins Layout ziehen."),ForeColor=Palette.Muted,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};noteRow.Controls.Add(note,0,0);noteRow.Controls.Add(Button(Lang22.T("Tile-Design / Tastendruck…"),()=>ConfigureTile(),216),1,0);right.Controls.Add(noteRow,0,2);
 var fields=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=7,RowCount=2,BackColor=Palette.Panel,Padding=new Padding(8)};fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,30));fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,24));fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,18));for(int i=0;i<4;i++)fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,7));fields.RowStyles.Add(new RowStyle(SizeType.Absolute,26));fields.RowStyles.Add(new RowStyle(SizeType.Absolute,34));
 string[] headers={Lang22.T("Beschriftung"),Lang22.T("Icon / Bildpfad"),Lang22.T("Farbe"),"X","Y",Lang22.T("B"),"H"};for(int i=0;i<headers.Length;i++)fields.Controls.Add(new Label{Text=headers[i],ForeColor=Palette.Muted,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},i,0);
 StyleText(label,150);label.Dock=DockStyle.Fill;fields.Controls.Add(label,0,1);
 var iconRow=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};iconRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));iconRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,34));StyleText(icon,110);icon.Dock=DockStyle.Fill;iconRow.Controls.Add(icon,0,0);var ib=Button("…",()=>ChooseIcon(),30);ib.Dock=DockStyle.Top;iconRow.Controls.Add(ib,1,0);fields.Controls.Add(iconRow,1,1);
 var colorRow=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};colorRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));colorRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,34));StyleText(color,80);color.Dock=DockStyle.Fill;colorRow.Controls.Add(color,0,0);SetupButton(colorButton,"…",()=>ChooseColor(),30);colorButton.Dock=DockStyle.Top;colorRow.Controls.Add(colorButton,1,0);fields.Controls.Add(colorRow,2,1);
 SetupNumeric(x,0,11);SetupNumeric(y,0,2);SetupNumeric(w,1,12);SetupNumeric(h,1,3);fields.Controls.Add(x,3,1);fields.Controls.Add(y,4,1);fields.Controls.Add(w,5,1);fields.Controls.Add(h,6,1);right.Controls.Add(fields,0,3);
 var macroHead=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};macroHead.Controls.Add(new Label{Text=Lang22.T("Aktionen / Makro"),ForeColor=Palette.Text,Font=new Font("Segoe UI",14,FontStyle.Bold),Width=184,Height=34,TextAlign=ContentAlignment.MiddleLeft});macroHead.Controls.Add(Button(Lang22.T("+ Aktion"),()=>AddStep(),98));macroHead.Controls.Add(Button(Lang22.T("Löschen"),()=>DeleteStep(),90));macroHead.Controls.Add(Button("↑",()=>MoveStep(-1),42));macroHead.Controls.Add(Button("↓",()=>MoveStep(1),42));macroHead.Controls.Add(Button(Lang22.T("Manuell…"),()=>ManualShortcut(),100));right.Controls.Add(macroHead,0,4);
 var macroArea=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2};macroArea.RowStyles.Add(new RowStyle(SizeType.Percent,100));macroArea.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
 steps.Dock=DockStyle.Fill;steps.BackgroundColor=Palette.Panel;steps.BorderStyle=BorderStyle.None;steps.GridColor=Palette.Border;steps.AllowUserToAddRows=false;steps.AllowUserToDeleteRows=false;steps.RowHeadersVisible=false;steps.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;steps.SelectionMode=DataGridViewSelectionMode.CellSelect;steps.MultiSelect=false;steps.EnableHeadersVisualStyles=false;steps.ColumnHeadersDefaultCellStyle.BackColor=Palette.Panel2;steps.ColumnHeadersDefaultCellStyle.ForeColor=Palette.Text;steps.DefaultCellStyle.BackColor=Palette.Panel;steps.DefaultCellStyle.ForeColor=Palette.Text;steps.DefaultCellStyle.SelectionBackColor=Palette.Parse("#514478");steps.DefaultCellStyle.SelectionForeColor=Palette.Text;steps.RowTemplate.Height=30;
 var actionColumn=new DataGridViewComboBoxColumn{Name="Action",HeaderText=Lang22.T("Aktion"),FillWeight=40,FlatStyle=FlatStyle.Flat};actionColumn.Items.AddRange(Actions);steps.Columns.Add(actionColumn);steps.Columns.Add(new DataGridViewTextBoxColumn{Name="Target",HeaderText=Lang22.T("Ziel / Taste / Text"),FillWeight=100});steps.Columns.Add(new DataGridViewTextBoxColumn{Name="Value",HeaderText=Lang22.T("Wert / ms / Argumente"),FillWeight=70});steps.DataError+=(s,e)=>{e.ThrowException=false;};steps.CurrentCellDirtyStateChanged+=(s,e)=>{if(steps.IsCurrentCellDirty)steps.CommitEdit(DataGridViewDataErrorContexts.Commit);};steps.CellValueChanged+=(s,e)=>{if(!loading)CommitSteps();UpdateHelp();};steps.SelectionChanged+=(s,e)=>UpdateHelp();steps.ShortcutRecorded+=(value)=>{Msg(Lang22.T("Aufgenommen: ")+value);UpdateHelp();};steps.ShortcutFailed+=(error)=>Msg(error);
 macroArea.Controls.Add(steps,0,0);stepHelp.Dock=DockStyle.Fill;stepHelp.ForeColor=Palette.Muted;stepHelp.TextAlign=ContentAlignment.MiddleLeft;macroArea.Controls.Add(stepHelp,0,1);right.Controls.Add(macroArea,0,5);
 message.ForeColor=Palette.Muted;message.Dock=DockStyle.Fill;message.TextAlign=ContentAlignment.MiddleLeft;root.Controls.Add(message,0,2);
 profiles.SelectedIndexChanged+=(s,e)=>{if(loading||profiles.SelectedIndex<0)return;CommitAll();profile=this.cfg.Profiles[profiles.SelectedIndex];LoadProfile();};
 pages.SelectedIndexChanged+=(s,e)=>{if(loading||pages.SelectedIndex<0)return;CommitAll();page=profile.Pages[pages.SelectedIndex];LoadPage();};
 profileName.Leave+=(s,e)=>{if(!loading){CommitAll();RefreshNames();}};pageName.Leave+=(s,e)=>{if(!loading){CommitAll();RefreshNames();}};kind.SelectedIndexChanged+=(s,e)=>{if(!loading&&page!=null){
    if(kind.SelectedIndex==3&&String.IsNullOrWhiteSpace(gameTarget.Text))
     gameTarget.Text=ProgramCatalog.ProcessId((processes.Text??"").Split(new[]{';',','},StringSplitOptions.RemoveEmptyEntries).FirstOrDefault());
    CommitAll();UpdateGameFields();canvas.Invalidate();}};gameTarget.Leave+=(s,e)=>{if(!loading)CommitAll();};
 columns.ValueChanged+=(s,e)=>ChangeColumns();label.TextChanged+=(s,e)=>UpdateTile();icon.TextChanged+=(s,e)=>UpdateTile();color.TextChanged+=(s,e)=>UpdateTile();x.ValueChanged+=(s,e)=>UpdateTile();y.ValueChanged+=(s,e)=>UpdateTile();w.ValueChanged+=(s,e)=>UpdateTile();h.ValueChanged+=(s,e)=>UpdateTile();
 LoadAll();}
 static FlowLayoutPanel Flow(params Control[] controls){var f=new FlowLayoutPanel{Width=216,Height=38,FlowDirection=FlowDirection.LeftToRight,WrapContents=false,Margin=new Padding(0,0,0,6)};f.Controls.AddRange(controls);return f;}
 static Label Heading(string s){return new Label{Text=s,AutoSize=false,Width=216,Height=35,Font=new Font("Segoe UI",12,FontStyle.Bold),ForeColor=Palette.Text,TextAlign=ContentAlignment.BottomLeft,Margin=new Padding(0,8,0,4)};}
 static Label Caption(string s){return new Label{Text=s,AutoSize=false,Width=216,Height=s.Length>32?42:25,ForeColor=Palette.Muted,TextAlign=ContentAlignment.BottomLeft,Margin=new Padding(0,4,0,2)};}
 static void StyleCombo(ComboBox c,int width){c.DropDownStyle=ComboBoxStyle.DropDownList;c.Width=width;c.FlatStyle=FlatStyle.Flat;c.BackColor=Palette.Panel2;c.ForeColor=Palette.Text;c.Margin=new Padding(0,0,0,6);}
 static void StyleText(TextBox t,int width){t.Width=width;t.BackColor=Palette.Panel2;t.ForeColor=Palette.Text;t.BorderStyle=BorderStyle.FixedSingle;t.Margin=new Padding(0,0,0,6);}
 static void SetupNumeric(NumericUpDown n,int min,int max){n.Minimum=min;n.Maximum=max;n.Value=min;n.Dock=DockStyle.Fill;n.BackColor=Palette.Panel2;n.ForeColor=Palette.Text;}
 static Button Button(string label,Action action,int width){var b=new Button();SetupButton(b,label,action,width);return b;}
 static void SetupButton(Button b,string label,Action action,int width){b.Text=label;b.Width=width;b.Height=32;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=Palette.Border;b.BackColor=Palette.Panel2;b.ForeColor=Palette.Text;b.Margin=new Padding(2);b.Click+=(s,e)=>action();}
 void LoadAll(){loading=true;profiles.Items.Clear();foreach(var p in cfg.Profiles)profiles.Items.Add(p.Name);profile=cfg.Profiles.FirstOrDefault(p=>p.Name==cfg.CurrentProfile)??cfg.Profiles[0];profiles.SelectedIndex=cfg.Profiles.IndexOf(profile);automatic.Checked=cfg.AutoProfile;int known=monitorDevices.FindIndex(device=>String.Equals(device,cfg.MonitorDevice,StringComparison.OrdinalIgnoreCase));monitor.SelectedIndex=cfg.Monitor>0&&cfg.MonitorDevice!=""&&known>0?known:Math.Max(0,Math.Min(monitor.Items.Count-1,cfg.Monitor));loading=false;LoadProfile();}
 void ChooseProfileCover(){
  using(var dlg=new OpenFileDialog{Title=Lang22.T("Profil-Cover oder Programm-Icon auswählen"),Filter=DesignAssets.CoverFilter,CheckFileExists=true}){
   if(dlg.ShowDialog(this)!=DialogResult.OK)return;try{profileIcon.Text=DesignAssets.Import(dlg.FileName,true);CommitAll();Msg(Lang22.T("Cover gewählt. Mit Übernehmen aktivieren."));}catch(Exception e){Msg("Cover: "+e.Message);}
  }
 }
 void LoadProfile(){loading=true;profileName.Text=profile.Name;profileIcon.Text=profile.Icon??"";processes.Text=profile.Processes;pages.Items.Clear();foreach(var p in profile.Pages)pages.Items.Add(Features18.PagePath(profile,p));page=profile.Pages[0];pages.SelectedIndex=0;loading=false;LoadPage();}
 void LoadPage(){loading=true;pageName.Text=page.Name;columns.Value=page.Columns;x.Maximum=page.Columns-1;w.Maximum=page.Columns;kind.SelectedIndex=page.Kind=="Mixer"?1:page.Kind=="Hardware"?2:page.IsGamePage?3:page.Kind=="BeamTelemetry"?4:0;gameTarget.Text=page.GameProcess??"";UpdateGameFields();tile=page.Buttons.FirstOrDefault();canvas.Page=page;canvas.Design=cfg;canvas.Active=tile;loading=false;LoadTileFields();}
 void RefreshNames(){loading=true;int p=cfg.Profiles.IndexOf(profile),i=profile.Pages.IndexOf(page);profiles.Items.Clear();foreach(var obj in cfg.Profiles)profiles.Items.Add(obj.Name);profiles.SelectedIndex=p;pages.Items.Clear();foreach(var obj in profile.Pages)pages.Items.Add(Features18.PagePath(profile,obj));pages.SelectedIndex=i;loading=false;}
 void CommitAll(){if(profile==null||page==null)return;CommitSteps();if(!String.IsNullOrWhiteSpace(profileName.Text))profile.Name=profileName.Text.Trim();if(!String.IsNullOrWhiteSpace(pageName.Text))page.Name=pageName.Text.Trim();profile.Processes=processes.Text.Trim();profile.Icon=profileIcon.Text.Trim();page.Kind=kind.SelectedIndex==1?"Mixer":kind.SelectedIndex==2?"Hardware":kind.SelectedIndex==3?"GameMacros":kind.SelectedIndex==4?"BeamTelemetry":"Tiles";page.GameProcess=ProgramCatalog.ProcessId(gameTarget.Text);cfg.AutoProfile=automatic.Checked;cfg.Monitor=Math.Max(0,monitor.SelectedIndex);cfg.MonitorDevice=cfg.Monitor<monitorDevices.Count?monitorDevices[cfg.Monitor]:"";}
 void SelectTile(Tile t){if(loading)return;CommitSteps();tile=t;canvas.Active=t;LoadTileFields();}
 void LoadTileFields(){loading=true;bool yes=tile!=null;label.Enabled=icon.Enabled=color.Enabled=x.Enabled=y.Enabled=w.Enabled=h.Enabled=steps.Enabled=yes;label.Text=yes?tile.Label:"";icon.Text=yes?tile.Icon:"";color.Text=yes?tile.Color:"#39496f";x.Value=yes?tile.X:0;y.Value=yes?tile.Y:0;w.Value=yes?tile.W:1;h.Value=yes?tile.H:1;steps.Rows.Clear();if(yes)foreach(var a in tile.Steps)steps.Rows.Add(Actions.Contains(a.Action)?a.Action:"Key",a.Target,a.Value);canvas.Active=tile;canvas.Invalidate();loading=false;UpdateHelp();}
 void UpdateTile(){if(loading||tile==null)return;tile.Label=label.Text;tile.Icon=icon.Text;tile.Color=color.Text;tile.X=(int)x.Value;tile.Y=(int)y.Value;tile.W=Math.Min(page.Columns-tile.X,(int)w.Value);tile.H=Math.Min(3-tile.Y,(int)h.Value);canvas.Invalidate();}
 void CommitSteps(){if(loading||committing||tile==null)return;committing=true;try{steps.EndEdit();var list=new List<Step>();foreach(DataGridViewRow r in steps.Rows){var a=Convert.ToString(r.Cells[0].Value);if(String.IsNullOrEmpty(a))continue;list.Add(new Step{Action=a,Target=Convert.ToString(r.Cells[1].Value),Value=Convert.ToString(r.Cells[2].Value)});}tile.Steps=list;}finally{committing=false;}}
 void UpdateHelp(){string a=steps.CurrentRow==null?"":Convert.ToString(steps.CurrentRow.Cells[0].Value);string help;switch(a){case "IfProcessRunning":help=Lang22.T("Ziel: Prozessname; Block mit Else (optional) und EndIf beenden.");break;case "IfVariableEquals":help=Lang22.T("Ziel: Variable, Wert: Vergleich; EndIf erforderlich.");break;case "SetVariable":help=Lang22.T("Ziel: Variablenname; Wert: Text.");break;case "TextTemplate":help=Lang22.T("Ziel: Text mit Platzhaltern {date}, {time}, {process}, {var:name}.");break;case "RunPreset":help=Lang22.T("Ziel: Name aus Makro-Bibliothek.");break;case "CancelMacro":help=Lang22.T("Stoppt laufende Makros; nur als Einzelaktion.");break;case "Key":help=Lang22.T("In das Zielfeld klicken und die Taste(n) drücken. Manuell… für nicht erfassbare Kombinationen. Wert leer lassen.");break;case "ToggleKey":help=Lang22.T("Ziel und Wert anklicken und je eine Kombination drücken. Wechselt bei jedem Tippen; nur einzeln verwendbar.");break;case "Hold":help=Lang22.T("Taste(n) im Zielfeld aufnehmen. Wert: Haltezeit in Millisekunden (25–15000).");break;case "Wait":help=Lang22.T("Wert: Wartezeit in Millisekunden (0–30000).");break;case "Text":help=Lang22.T("Ziel: Text, der ins aktive Fenster getippt wird.");break;case "LaunchApp":help=Lang22.T("Ziel: Name aus dem Programm-Katalog. Start kann den Fokus wechseln.");break;case "AppKey":help=Lang22.T("Ziel: Prozessname (z. B. chrome); Wert: Tastenkombination direkt aufnehmen. Nur bei aktivem Zielfenster.");break;case "Launch":help=Lang22.T("Ziel: Programmdatei oder URL. Wert: optionale Argumente. Kann den Fokus wechseln.");break;case "AppVolume":case "AppSet":case "AppMute":help=Lang22.T("Ziel: Prozessname (z. B. Spotify, chrome, cs2). Wert: +/- Prozentpunkte bzw. 0–100.");break;case "Page":case "Profile":help=Lang22.T("Ziel: Exakter Seiten- bzw. Profilname. Nur als einzelne Aktion.");break;case "MicVolume":case "MasterVolume":case "MasterSet":help=Lang22.T("Wert: z. B. -5 oder 5 Prozentpunkte; bei MasterSet absolut 0–100.");break;case "MediaToggle":case "MediaPrevious":case "MediaNext":help=Lang22.T("Ziel leer = gewählte Quelle / automatische Mediensteuerung.");break;default:help=Lang22.T("Aktionen werden von oben nach unten ausgeführt. Fokuswechsel stoppt Tastaturmakros.");break;}stepHelp.Text=help;}
 void UpdateGameFields(){bool isGame=kind.SelectedIndex==3;gameTargetCaption.Visible=isGame;gameTargetRow.Visible=isGame;}
 string PickGameExe(){
  using(var dlg=new OpenFileDialog{Title=Lang22.T("Spiel-EXE auswählen (nicht den Launcher)"),Filter=Lang22.T("Programme (*.exe)|*.exe"),CheckFileExists=true,Multiselect=false})return dlg.ShowDialog(this)==DialogResult.OK?dlg.FileName:null;
 }
 void ChooseGameTarget(){string path=PickGameExe();if(path==null)return;gameTarget.Text=ProgramCatalog.ProcessId(path);CommitAll();Msg(Lang22.T("Makroseite an ")+gameTarget.Text+Lang22.T(".exe gebunden."));}
 void NewGameProfile(){string path=PickGameExe();if(path!=null)CreateGameProfile(path);}
 internal void CreateGameProfile(string path){
  CommitAll();if(!ProgramCatalog.IsExe(path)){Msg(Lang22.T("Bitte eine gültige Spiel-EXE auswählen."));return;}
  string proc=ProgramCatalog.ProcessId(path),name=ProgramCatalog.DisplayName(path);
  var existing=cfg.Profiles.FirstOrDefault(p=>(p.Processes??"").Split(new[]{';',','},StringSplitOptions.RemoveEmptyEntries).Any(q=>ProgramCatalog.Matches(proc,q)));
  if(existing==null){
   if(cfg.Profiles.Any(p=>p.Name.Equals(name,StringComparison.OrdinalIgnoreCase)))name=Unique(name,cfg.Profiles.Select(p=>p.Name));
   existing=new Profile{Name=name,Processes=proc,Icon=Path.GetFullPath(path)};
   existing.Pages.Add(Page.GameMacros(proc));cfg.Profiles.Add(existing);
  }else if(String.IsNullOrEmpty(existing.Icon))existing.Icon=Path.GetFullPath(path);
  var macro=existing.Pages.FirstOrDefault(pg=>pg.IsGamePage&&ProgramCatalog.Matches(proc,pg.GameProcess));
  if(macro==null){macro=Page.GameMacros(proc);if(existing.Pages.Any(pg=>pg.Name.Equals(macro.Name,StringComparison.OrdinalIgnoreCase)))macro.Name=Unique("Makros",existing.Pages.Select(pg=>pg.Name));existing.Pages.Add(macro);}
  cfg.CurrentProfile=existing.Name;LoadAll();page=macro;RefreshNames();LoadPage();
  Msg(Lang22.T("Spielprofil erstellt: ")+existing.Name+Lang22.T(". Makros anlegen, dann Übernehmen."));
 }
 void NewGamePage(){
  string path=PickGameExe();if(path==null)return;CommitAll();
  var macro=Page.GameMacros(path);
  macro.Name=profile.Pages.Any(p=>p.Name.Equals("Makros",StringComparison.OrdinalIgnoreCase))?Unique(Lang22.T("Makros · ")+ProgramCatalog.ProcessId(path),profile.Pages.Select(p=>p.Name)):"Makros";
  profile.Pages.Add(macro);page=macro;RefreshNames();LoadPage();
  Msg(Lang22.T("Makroseite für ")+macro.GameProcess+Lang22.T(". Nur bei aktivem Spiel werden Tasten gesendet."));
 }
 void NewProfile(){CommitAll();var p=new Profile{Name=Unique("Profil",cfg.Profiles.Select(x=>x.Name))};p.Pages.Add(new Page{Name="Start"});cfg.Profiles.Add(p);profile=p;cfg.CurrentProfile=p.Name;LoadAll();}
 void DeleteProfile(){if(cfg.Profiles.Count<2){Msg(Lang22.T("Mindestens ein Profil erforderlich."));return;}if(MessageBox.Show(Lang22.T("Profil löschen?"),"TouchDeck",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;cfg.Profiles.Remove(profile);profile=cfg.Profiles[0];cfg.CurrentProfile=profile.Name;LoadAll();}
 void NewPage(){CommitAll();var p=new Page{Name=Unique("Seite",profile.Pages.Select(x=>x.Name))};profile.Pages.Add(p);page=p;RefreshNames();LoadPage();}
 void DeletePage(){if(profile.Pages.Any(candidate=>candidate.ParentId==page.Id)){Msg(Lang22.T("Zuerst die Unterseiten dieses Ordners löschen."));return;}if(profile.Pages.Count<2){Msg(Lang22.T("Mindestens eine Seite erforderlich."));return;}if(MessageBox.Show(Lang22.T("Seite löschen?"),"TouchDeck",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;string removedId=page.Id;profile.Pages.Remove(page);foreach(var otherPage in profile.Pages)otherPage.Buttons.RemoveAll(btn=>btn.Steps.Count==1&&btn.Steps[0].Action=="Folder"&&btn.Steps[0].Target==removedId);page=profile.Pages[0];RefreshNames();LoadPage();}
 static string Unique(string name,IEnumerable<string> names){var set=new HashSet<string>(names,StringComparer.OrdinalIgnoreCase);int i=1;while(set.Contains(name+" "+i))i++;return name+" "+i;}
 Point? FreeCell(){for(int yy=0;yy<3;yy++)for(int xx=0;xx<page.Columns;xx++)if(!page.Buttons.Any(b=>new Rectangle(b.X,b.Y,b.W,b.H).Contains(xx,yy)))return new Point(xx,yy);return null;}
 void ChangeColumns(){if(loading||page==null)return;int n=(int)columns.Value;if(page.Buttons.Any(b=>b.X+b.W>n)){loading=true;columns.Value=page.Columns;loading=false;Msg(Lang22.T("Zuerst Buttons links innerhalb des neuen Rasters platzieren."));return;}page.Columns=n;loading=true;x.Maximum=n-1;w.Maximum=n;loading=false;canvas.Invalidate();}
 void PickExecutables(){
  using(var fd=new OpenFileDialog{Title=Lang22.T("EXE-Datei(en) hinzufügen"),Filter=Lang22.T("Programme (*.exe)|*.exe"),CheckFileExists=true,Multiselect=true})
   if(fd.ShowDialog(this)==DialogResult.OK)AddExecutables(fd.FileNames);
 }
 void AddExecutables(IEnumerable<string> paths){
  CommitAll();var files=paths.Where(ProgramCatalog.IsExe).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
  if(files.Count==0){Msg(Lang22.T("Bitte vorhandene EXE-Dateien auswählen."));return;}
  int newPages=0,added=0;Tile last=null;
  if(!page.IsTilePage){page=profile.Pages.FirstOrDefault(p=>p.Name.Equals("Programme",StringComparison.OrdinalIgnoreCase)&&p.IsTilePage&&!p.IsGamePage);
   if(page==null){page=new Page{Name=profile.Pages.Any(p=>p.Name.Equals("Programme",StringComparison.OrdinalIgnoreCase))?Unique("Programme",profile.Pages.Select(p=>p.Name)):"Programme",Columns=10};profile.Pages.Add(page);newPages++;}}
  foreach(string path in files){
   var cell=FreeCell();
   if(!cell.HasValue){page=new Page{Name=Unique("Programme",profile.Pages.Select(p=>p.Name)),Columns=10};profile.Pages.Add(page);newPages++;cell=FreeCell();}
   last=ProgramCatalog.ExeTile(path,cell.Value.X,cell.Value.Y);page.Buttons.Add(last);added++;
  }
  RefreshNames();LoadPage();SelectTile(last);
  Msg(added+Lang22.T(" EXE-Datei(en) mit Programm-Icon hinzugefügt")+(newPages>0?" · "+newPages+Lang22.T(" neue Seite(n)"):"")+Lang22.T(". Mit Übernehmen speichern."));
 }
 void AddProgram(){
  CommitAll();if(!page.IsTilePage){Msg(Lang22.T("Bitte eine Button- oder Makroseite auswählen."));return;}
  Point? cell=FreeCell();if(!cell.HasValue){Msg(Lang22.T("Kein freier Platz. Raster vergrößern oder neue Seite erstellen."));return;}
  var presets=ProgramCatalog.Presets();Tile selected=null;string[] ownFiles=null;
  using(var dlg=new Form{Text=Lang22.T("Programme und Hotkeys hinzufügen"),Width=600,Height=560,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Palette.Panel,ForeColor=Palette.Text,Font=Font})
  using(var iconList=new ImageList{ImageSize=new Size(32,32),ColorDepth=ColorDepth.Depth32Bit}){
   var info=new Label{Text=Lang22.T("Wähle einen Programmstart oder fertigen Hotkey. Eigene EXE-Dateien sind ebenfalls möglich."),Bounds=new Rectangle(16,12,552,56),ForeColor=Palette.Muted};
   var list=new ListView{Bounds=new Rectangle(16,72,552,365),BackColor=Palette.Panel2,ForeColor=Palette.Text,BorderStyle=BorderStyle.FixedSingle,View=View.Details,FullRowSelect=true,HideSelection=false,MultiSelect=false,SmallImageList=iconList};
   list.Columns.Add(Lang22.T("Programm / Aktion"),275);list.Columns.Add(Lang22.T("Funktion"),255);
   foreach(var b in presets){var a=b.Steps[0];var entry=new ListViewItem(b.Label);entry.SubItems.Add(a.Action=="LaunchApp"?Lang22.T("Starten"):a.Action=="AppKey"?a.Value+" ("+a.Target+")":a.Action=="Key"?a.Target:Lang22.T("Mediensteuerung"));Image image=ProgramIcons.Get(b.Icon);
    if(image!=null){iconList.Images.Add(new Bitmap(image));entry.ImageIndex=iconList.Images.Count-1;}list.Items.Add(entry);}
   if(list.Items.Count>0)list.Items[0].Selected=true;
   var own=Button(Lang22.T("Eigene EXE…"),()=>{using(var fd=new OpenFileDialog{Title=Lang22.T("Programme auswählen"),Filter=Lang22.T("Programme (*.exe)|*.exe"),CheckFileExists=true,Multiselect=true})if(fd.ShowDialog(dlg)==DialogResult.OK){ownFiles=fd.FileNames;dlg.DialogResult=DialogResult.OK;}},156);own.Location=new Point(16,455);
   var ok=Button(Lang22.T("Hinzufügen"),()=>{if(list.SelectedIndices.Count>0){selected=presets[list.SelectedIndices[0]];dlg.DialogResult=DialogResult.OK;}},130);ok.Location=new Point(300,455);
   var cancel=Button(Lang22.T("Abbrechen"),()=>{dlg.DialogResult=DialogResult.Cancel;},130);cancel.Location=new Point(438,455);
   list.DoubleClick+=(a,b)=>{if(list.SelectedIndices.Count>0){selected=presets[list.SelectedIndices[0]];dlg.DialogResult=DialogResult.OK;}};
   dlg.Controls.AddRange(new Control[]{info,list,own,ok,cancel});dlg.AcceptButton=ok;dlg.CancelButton=cancel;if(dlg.ShowDialog(this)!=DialogResult.OK)return;
  }
  if(ownFiles!=null){AddExecutables(ownFiles);return;}
  if(selected==null)return;
  selected.X=cell.Value.X;selected.Y=cell.Value.Y;page.Buttons.Add(selected);SelectTile(selected);Msg(Lang22.T("Button hinzugefügt. Mit Übernehmen speichern."));
 }
 void AddTile(){CommitAll();if(!page.IsTilePage){Msg(Lang22.T("Für eigene Buttons bitte Buttons oder Spiel-Makros wählen."));return;}Point? cell=FreeCell();if(!cell.HasValue){Msg(Lang22.T("Kein freier Platz auf der Seite."));return;}var b=page.IsGamePage?new Tile{Label=Lang22.T("Neues Makro"),Icon="⌘",X=cell.Value.X,Y=cell.Value.Y}:Tile.Make(Lang22.T("Neuer Button"),"",cell.Value.X,cell.Value.Y,"Key","F9","","#39496f");page.Buttons.Add(b);SelectTile(b);}
 void DuplicateTile(){if(tile==null)return;CommitAll();Point? cell=FreeCell();if(!cell.HasValue){Msg(Lang22.T("Kein freier Platz."));return;}var b=Features18.CopyTile(tile);b.Global21=false;b.GlobalHotkey21="";b.Schedule21="";b.Label=tile.Label+" 2";b.X=cell.Value.X;b.Y=cell.Value.Y;b.W=1;b.H=1;page.Buttons.Add(b);SelectTile(b);}
 void DeleteTile(){if(tile==null)return;if(tile.Steps.Any(step=>step.Action=="Folder")&&profile.Pages.Any(candidate=>tile.Steps.Any(step=>step.Action=="Folder"&&step.Target==candidate.Id))){Msg(Lang22.T("Ordner über die Seitenliste öffnen und dort die Seite löschen (Unterseiten zuerst)."));return;}page.Buttons.Remove(tile);tile=null;SelectTile(page.Buttons.FirstOrDefault());}
 void AddStep(){if(tile==null)return;CommitSteps();tile.Steps.Add(new Step{Action="Key",Target="F9"});LoadTileFields();steps.CurrentCell=steps.Rows[steps.Rows.Count-1].Cells[0];}
 void DeleteStep(){if(tile==null||steps.CurrentRow==null)return;int n=steps.CurrentRow.Index;CommitSteps();if(n<tile.Steps.Count)tile.Steps.RemoveAt(n);LoadTileFields();}
 void MoveStep(int delta){if(tile==null||steps.CurrentRow==null)return;int n=steps.CurrentRow.Index;CommitSteps();int dest=n+delta;if(dest<0||dest>=tile.Steps.Count)return;var s=tile.Steps[n];tile.Steps.RemoveAt(n);tile.Steps.Insert(dest,s);LoadTileFields();steps.CurrentCell=steps.Rows[dest].Cells[0];}
 void ManualShortcut(){
   if(steps.CurrentRow==null){Msg(Lang22.T("Wähle zuerst eine Tastaturaktion."));return;}
   int row=steps.CurrentRow.Index;
   if(!steps.CurrentIsCapture && steps.IsCaptureCell(row,1))steps.CurrentCell=steps.Rows[row].Cells[1];else if(!steps.CurrentIsCapture && steps.IsCaptureCell(row,2))steps.CurrentCell=steps.Rows[row].Cells[2];
   if(!steps.CurrentIsCapture){Msg(Lang22.T("Manuelle Tasteneingabe ist für Key, Hold, ToggleKey und AppKey verfügbar."));return;}
   var cell=steps.CurrentCell;
   using(var dlg=new Form{Text=Lang22.T("Tastenkombination eingeben"),Width=470,Height=185,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Palette.Panel,ForeColor=Palette.Text,Font=Font}){
     var hint=new Label{Text=Lang22.T("Beispiel: Ctrl+Shift+L, F9, Alt+Tab oder ShiftKey"),AutoSize=false,Bounds=new Rectangle(16,12,425,31),ForeColor=Palette.Muted};
     var box=new TextBox{Text=Convert.ToString(cell.Value),Bounds=new Rectangle(16,45,425,30),BackColor=Palette.Panel2,ForeColor=Palette.Text};
     var ok=new Button{Text="OK",Bounds=new Rectangle(244,86,95,34),DialogResult=DialogResult.OK};
     var cancel=new Button{Text=Lang22.T("Abbrechen"),Bounds=new Rectangle(346,86,95,34),DialogResult=DialogResult.Cancel};
     dlg.Controls.AddRange(new Control[]{hint,box,ok,cancel});dlg.AcceptButton=ok;dlg.CancelButton=cancel;dlg.Shown+=(a,b)=>{box.Focus();box.SelectAll();};
     if(dlg.ShowDialog(this)!=DialogResult.OK)return;
     try{string input=box.Text.Trim();Input.Parse(input);cell.Value=input;Msg(Lang22.T("Übernommen: ")+input);}
     catch(Exception e){Msg(Lang22.T("Ungültige Taste: ")+e.Message);}
   }
 }
 void ChooseIcon(){if(tile==null)return;using(var dlg=new OpenFileDialog{Filter=Lang22.T("Bilder, Icons und Programme|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico;*.exe|Alle Dateien|*.*")})if(dlg.ShowDialog(this)==DialogResult.OK)icon.Text=dlg.FileName;}
 void ChooseColor(){if(tile==null)return;using(var dlg=new ColorDialog{Color=Palette.Parse(color.Text)})if(dlg.ShowDialog(this)==DialogResult.OK)color.Text=ColorTranslator.ToHtml(dlg.Color);}
 void ValidateConfig(){CommitAll();var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var p in cfg.Profiles){if(!names.Add(p.Name))throw new InvalidOperationException(Lang22.T("Profilname doppelt: ")+p.Name);var pn=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var pg in p.Pages){if(!String.IsNullOrEmpty(pg.ParentId)&&!p.Pages.Any(parent=>parent.Id==pg.ParentId&&parent.IsTilePage&&parent.Buttons.Any(btn=>btn.Steps.Count==1&&btn.Steps[0].Action=="Folder"&&btn.Steps[0].Target==pg.Id)))throw new InvalidOperationException(Lang22.T("Ordner ")+pg.Name+Lang22.T(" braucht einen Ordner-Button auf seiner übergeordneten Seite. Alternativ die Unterseite löschen."));if(!pn.Add(pg.Name))throw new InvalidOperationException(Lang22.T("Seitenname doppelt: ")+pg.Name);if(!pg.IsTilePage)continue;if(pg.IsGamePage&&(String.IsNullOrWhiteSpace(pg.GameProcess)||pg.GameProcess.IndexOfAny(new[]{';',','})>=0))throw new InvalidOperationException(Lang22.T("Spiel-Makroseite benötigt genau einen Zielprozess: ")+pg.Name);for(int i=0;i<pg.Buttons.Count;i++){var b=pg.Buttons[i];var r=new Rectangle(b.X,b.Y,b.W,b.H);for(int j=0;j<i;j++){var o=pg.Buttons[j];if(r.IntersectsWith(new Rectangle(o.X,o.Y,o.W,o.H)))throw new InvalidOperationException(Lang22.T("Überlappende Buttons: ")+p.Name+" / "+pg.Name+" / "+b.Label);}if((b.Trigger=="Hold"||b.Trigger=="Repeat")&&!Features18.IsSingleKey(b))throw new InvalidOperationException("Tile "+b.Label+Lang22.T(": Halten/Wiederholen braucht eine einzelne Key-Aktion. Tile-Design / Tastendruck prüfen."));if(b.Trigger=="LongPress")Input.Parse(b.LongKey);foreach(var s in b.Steps){if(s.Action=="Folder"&&!p.Pages.Any(candidate=>candidate.Id==s.Target))throw new InvalidOperationException(Lang22.T("Ordnerziel fehlt: ")+b.Label);if(s.Action=="Key"||s.Action=="Hold")Input.Parse(s.Target);if(s.Action=="ToggleKey"){Input.Parse(s.Target);Input.Parse(s.Value);}if(s.Action=="AppKey"){if(String.IsNullOrWhiteSpace(s.Target))throw new InvalidOperationException(Lang22.T("AppKey braucht einen Prozessnamen."));Input.Parse(s.Value);}if(b.Steps.Count>1&&new[]{"Page","Folder","Profile","MicSource","MediaSource","FocusTest","ToggleKey","CancelMacro"}.Contains(s.Action))throw new InvalidOperationException(s.Action+Lang22.T(" muss eine einzelne Aktion sein."));}}}}}
 void ApplyChanges(){try{ValidateConfig();ValidateAdvanced21();cfg.CurrentProfile=profile.Name;deck.ApplyConfig(cfg.Copy());Msg(Lang22.T("Übernommen und gespeichert."));}catch(Exception e){Msg(e.Message);}}
 void Import(){using(var dlg=new OpenFileDialog{Filter="TouchDeck Profile (*.xml)|*.xml"})if(dlg.ShowDialog(this)==DialogResult.OK){try{cfg=Config.Load(dlg.FileName);cfg.ExternalTriggersEnabled21=false;LoadAll();Msg(Lang22.T("Import geladen. Mit Übernehmen aktivieren."));}catch(Exception e){Msg(e.Message);}}}
 void Export(){try{ValidateConfig();using(var dlg=new SaveFileDialog{Filter="TouchDeck Profile (*.xml)|*.xml",FileName="TouchDeck-Profile.xml"})if(dlg.ShowDialog(this)==DialogResult.OK){cfg.Save(dlg.FileName);Msg(Lang22.T("Profile exportiert."));}}catch(Exception e){Msg(e.Message);}}
 void Msg(string s){message.Text=s;}
 internal bool CheckShortcutRecording(){
   NewPage();AddTile();steps.CurrentCell=steps.Rows[0].Cells[1];
   if(!steps.SimulateCommand(Keys.Control|Keys.Shift|Keys.L))return false;
   if(Convert.ToString(steps.CurrentCell.Value)!="Ctrl+Shift+L")return false;
   if(!steps.SimulateCommand(Keys.ShiftKey))return false;
   if(Convert.ToString(steps.CurrentCell.Value)!="Ctrl+Shift+L")return false;
   steps.SimulateCommand(Keys.F9);if(Convert.ToString(steps.CurrentCell.Value)!="F9")return false;
   steps.Rows[0].Cells[0].Value="Hold";steps.CurrentCell=steps.Rows[0].Cells[1];
   steps.SimulateCommand(Keys.Alt|Keys.F1);if(Convert.ToString(steps.CurrentCell.Value)!="Alt+F1")return false;
   steps.CurrentCell=steps.Rows[0].Cells[2];steps.CurrentCell.Value="250";if(steps.RecordKey(Keys.A))return false;
   steps.Rows[0].Cells[0].Value="ToggleKey";steps.CurrentCell=steps.Rows[0].Cells[1];steps.SimulateCommand(Keys.Control|Keys.D1);
   steps.CurrentCell=steps.Rows[0].Cells[2];steps.SimulateCommand(Keys.Control|Keys.D2);
   CommitAll();ValidateConfig();return tile.Steps[0].Target=="Ctrl+1"&&tile.Steps[0].Value=="Ctrl+2";
 }
 internal bool CheckProgramEdits(){
  NewPage();columns.Value=12;if(page.Columns!=12)return false;
  var b=Tile.Make("Chrome Test","CH",11,2,"AppKey","chrome","Ctrl+T","#315f50");page.Buttons.Add(b);SelectTile(b);
  steps.CurrentCell=steps.Rows[0].Cells[2];if(!steps.SimulateCommand(Keys.Control|Keys.Shift|Keys.T))return false;
  CommitAll();ValidateConfig();if(tile.Steps[0].Value!="Ctrl+Shift+T"||tile.Steps[0].Target!="chrome")return false;
  columns.Value=6;if(page.Columns!=12||columns.Value!=12)return false;return true;
 }
 internal bool CheckV14(){
  NewPage();AddExecutables(new[]{Application.ExecutablePath});
  if(tile==null||tile.Steps.Count!=1||tile.Steps[0].Action!="Launch"||tile.Steps[0].Target!=Path.GetFullPath(Application.ExecutablePath)||tile.Icon!=tile.Steps[0].Target)return false;
  CreateGameProfile(Application.ExecutablePath);
  if(!page.IsGamePage||!ProgramCatalog.Matches(profile.Processes,page.GameProcess)||String.IsNullOrEmpty(profile.Icon))return false;
  AddTile();if(tile.Steps.Count!=0)return false;AddStep();steps.CurrentCell=steps.Rows[0].Cells[1];steps.SimulateCommand(Keys.F8);
  CommitAll();ValidateConfig();return tile.Steps.Count==1&&tile.Steps[0].Target=="F8";
 }
 internal bool CheckCover(){profileIcon.Text="QA-Cover";CommitAll();return profile.Icon=="QA-Cover"&&cfg.Copy().Profiles.First(p=>p.Name==profile.Name).Icon=="QA-Cover";}
 internal bool CheckEdits(){NewPage();AddTile();label.Text="QA Macro";steps.Rows[0].Cells[0].Value="Key";steps.Rows[0].Cells[1].Value="Ctrl+Shift+M";AddStep();steps.Rows[1].Cells[0].Value="Wait";steps.Rows[1].Cells[2].Value="250";CommitAll();ValidateConfig();return tile!=null&&tile.Label=="QA Macro"&&tile.Steps.Count==2&&tile.Steps[0].Target=="Ctrl+Shift+M"&&tile.Steps[1].Action=="Wait"&&tile.Steps[1].Value=="250";} protected override bool ShowWithoutActivation{get{return previewing;}} internal void Preview(string path){previewing=true;StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(-30000,-30000,1120,790);Show();Application.DoEvents();using(var bitmap=new Bitmap(1120,790)){DrawToBitmap(bitmap,new Rectangle(0,0,1120,790));bitmap.Save(path);}Hide();}
}
internal sealed class LayoutCanvas:Control {
 public Page Page;public Config Design;public Tile Active;public event Action<Tile> Selected,Moved;Tile dragging;Point anchor;RectangleF area;float cw,ch;
 public LayoutCanvas(){DoubleBuffered=true;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);Graphics g=e.Graphics;g.Clear(Palette.Panel);if(Page==null)return;area=new RectangleF(12,12,Math.Max(1,Width-24),Math.Max(1,Height-24));cw=area.Width/Page.Columns;ch=area.Height/3;if(!Page.IsTilePage){using(var b=new SolidBrush(Palette.Muted))g.DrawString(Page.Kind=="Mixer"?Lang22.T("Automatischer Audio-Mixer"):Page.Kind=="BeamTelemetry"?Lang22.T("BeamNG Live-Cockpit – OutGauge + MotionSim"):Lang22.T("CPU / RAM – automatische Systemseite"),Font,b,20,20);return;}using(var p=new Pen(Palette.Border))for(int yy=0;yy<3;yy++)for(int xx=0;xx<Page.Columns;xx++)g.DrawRectangle(p,area.X+cw*xx,area.Y+ch*yy,cw-3,ch-3);
 foreach(var t in Page.Buttons){var r=new RectangleF(area.X+cw*t.X,area.Y+ch*t.Y,cw*t.W-3,ch*t.H-3);Features18.PaintTile(g,r,Design??new Config(),t,Palette.Parse(t.Color),Palette.Border,false);if(t==Active)using(var p=new Pen(Palette.Accent,2))g.DrawRectangle(p,r.X,r.Y,r.Width,r.Height);using(var b=new SolidBrush(Features18.Opaque(t.TextColor,Palette.Text)))using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter}){
  Image img=ProgramIcons.Get(t.Icon);if(img!=null&&r.Width>20&&r.Height>30){
   float size=Math.Min(32,Math.Min(r.Width-8,r.Height*.46f));g.DrawImage(img,r.X+(r.Width-size)/2,r.Y+4,size,size);
   var labelArea=new RectangleF(r.X+2,r.Y+size+5,Math.Max(1,r.Width-4),Math.Max(1,r.Height-size-6));g.DrawString(t.Label,Font,b,labelArea,fmt);
  }else g.DrawString(t.Label,Font,b,r,fmt);
 }}}
 Point Cell(Point p){return new Point(Math.Max(0,Math.Min(Page.Columns-1,(int)((p.X-area.X)/Math.Max(1,cw)))),Math.Max(0,Math.Min(2,(int)((p.Y-area.Y)/Math.Max(1,ch)))));}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(Page==null||!Page.IsTilePage||e.Button!=MouseButtons.Left)return;var c=Cell(e.Location);var t=Page.Buttons.LastOrDefault(b=>new Rectangle(b.X,b.Y,b.W,b.H).Contains(c));dragging=t;if(t!=null){anchor=new Point(c.X-t.X,c.Y-t.Y);Active=t;if(Selected!=null)Selected(t);Capture=true;Invalidate();}}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(dragging==null||e.Button!=MouseButtons.Left)return;var c=Cell(e.Location);int nx=Math.Max(0,Math.Min(Page.Columns-dragging.W,c.X-anchor.X)),ny=Math.Max(0,Math.Min(3-dragging.H,c.Y-anchor.Y));var r=new Rectangle(nx,ny,dragging.W,dragging.H);if(Page.Buttons.Any(b=>b!=dragging&&r.IntersectsWith(new Rectangle(b.X,b.Y,b.W,b.H))))return;dragging.X=nx;dragging.Y=ny;if(Moved!=null)Moved(dragging);Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=null;Capture=false;}
}
}





