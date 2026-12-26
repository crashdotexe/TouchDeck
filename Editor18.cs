using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace TouchDeck {
internal sealed partial class Editor {
 void NewFolder(){
  CommitAll();
  if(!page.IsTilePage){Msg(Lang22.T("Ordner können auf Button- und Makroseiten erstellt werden."));return;}
  Point? slot=FreeCell();if(!slot.HasValue){Msg(Lang22.T("Für den Ordner wird ein freier Platz benötigt."));return;}
  var child=new Page{Name=Unique("Ordner",profile.Pages.Select(candidate=>candidate.Name)),ParentId=page.Id,Columns=page.Columns,Kind=page.Kind,GameProcess=page.GameProcess};
  var folder=Tile.Make(child.Name,"▣",slot.Value.X,slot.Value.Y,"Folder",child.Id,"","#514478");
  page.Buttons.Add(folder);profile.Pages.Add(child);page=child;RefreshNames();LoadPage();Msg(Lang22.T("Ordner erstellt. Oben links die übergeordnete Seite auswählen, um den Ordner-Button zu gestalten."));
 }
 void ExportOneProfile(){
  try{ValidateConfig();using(var dlg=new SaveFileDialog{Title=Lang22.T("Aktuelles Profil exportieren"),Filter=Lang22.T("TouchDeck Einzelprofil (*.tdprofile)|*.tdprofile"),FileName="TouchDeck-Profil.tdprofile"})if(dlg.ShowDialog(this)==DialogResult.OK){Features18.ExportProfile(profile,dlg.FileName);Msg(Lang22.T("Einzelprofil inklusive lokaler Bild-Icons exportiert."));}}
  catch(Exception error){Msg(error.Message);}
 }
 void ImportOneProfile(){
  using(var dlg=new OpenFileDialog{Title=Lang22.T("Einzelprofil importieren"),Filter=Lang22.T("TouchDeck Einzelprofil (*.tdprofile)|*.tdprofile"),CheckFileExists=true}){
   if(dlg.ShowDialog(this)!=DialogResult.OK)return;
   if(MessageBox.Show(this,Lang22.T("Nur vertrauenswürdige Profile importieren. Enthaltene Aktionen (Programme, URLs und Makros) vor Benutzung kontrollieren. Lokale EXE-Pfade ggf. anpassen."),"TouchDeck",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
   try{CommitAll();var imported=Features18.ImportProfile(dlg.FileName);foreach(var b in imported.Pages.SelectMany(pg=>pg.Buttons)){b.GlobalHotkey21="";b.Schedule21="";b.Global21=false;}if(cfg.Profiles.Any(candidate=>String.Equals(candidate.Name,imported.Name,StringComparison.OrdinalIgnoreCase)))imported.Name=Unique(imported.Name,cfg.Profiles.Select(candidate=>candidate.Name));cfg.Profiles.Add(imported);cfg.CurrentProfile=imported.Name;LoadAll();Msg(Lang22.T("Profil hinzugefügt. Aktionen prüfen, dann Übernehmen."));}catch(Exception error){Msg(Lang22.T("Profil: ")+error.Message);}
  }
 }
 void ConfigureTile(){
  if(tile==null){Msg(Lang22.T("Zuerst einen Button auswählen."));return;}CommitAll();
  using(var dlg=new TileOptions(tile,cfg)){if(dlg.ShowDialog(this)==DialogResult.OK){LoadTileFields();Msg(Lang22.T("Tile-Design und Auslösung geändert. Mit Übernehmen aktivieren."));}}
 }
}
internal sealed class TileOptions:Form {
 readonly Tile source,working;readonly Config cfg;
 readonly ComboBox mode=new ComboBox();readonly NumericUpDown repeat=new NumericUpDown(),longTime=new NumericUpDown(),opacity=new NumericUpDown(),border=new NumericUpDown(),radius=new NumericUpDown(),fontSize=new NumericUpDown(),iconSize=new NumericUpDown();
 readonly TextBox second=new TextBox();readonly CheckBox inherit=new CheckBox(),sub=new CheckBox();
 readonly TableLayoutPanel table=new TableLayoutPanel();
 internal TileOptions(Tile btn,Config config){
  source=btn;working=Features18.CopyTile(btn);cfg=config;
  Text=Lang22.T("TouchDeck • Tile-Design und Tastendruck");ClientSize=new Size(650,640);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;BackColor=Palette.Panel;ForeColor=Palette.Text;Font=new Font("Segoe UI",10); 
  table.Bounds=new Rectangle(16,12,618,520);table.ColumnCount=2;table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,238));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));table.AutoScroll=true;Controls.Add(table);
  AddRow(Lang22.T("Füllfarbe"),ColorField(working.Color,Palette.Panel2,value=>working.Color=value,false));
  AddRow(Lang22.T("Schriftfarbe"),ColorField(working.TextColor,Palette.Text,value=>working.TextColor=value,true));
  AddRow(Lang22.T("Icon-Farbe (nur Symboltext)"),ColorField(working.IconColor,Palette.Text,value=>working.IconColor=value,true));
  AddRow(Lang22.T("Rahmenfarbe"),ColorField(working.BorderColor,Palette.Border,value=>working.BorderColor=value,true));
  inherit.Text=Lang22.T("Globale Transparenz verwenden");inherit.AutoSize=true;inherit.Checked=working.Transparency<0;AddRow(Lang22.T("Transparenz"),inherit);
  SetupNumber(opacity,0,100,working.Transparency<0?(cfg.TransparentButtons?cfg.ButtonTransparency:0):working.Transparency);opacity.Enabled=!inherit.Checked;AddRow(Lang22.T("Eigene Transparenz (%, 100 = unsichtbar)"),opacity);
  SetupNumber(border,0,6,working.BorderWidth);AddRow(Lang22.T("Rahmenstärke (0 = kein Rahmen)"),border);
  SetupNumber(radius,0,30,working.CornerRadius);AddRow(Lang22.T("Eckenradius"),radius);
  SetupNumber(fontSize,0,32,working.LabelSize);AddRow(Lang22.T("Schriftgröße (0 = automatisch)"),fontSize);
  SetupNumber(iconSize,0,62,working.IconSize);AddRow(Lang22.T("Icon-Größe (0 = automatisch)"),iconSize);
  sub.Text=Lang22.T("Aktionsbeschreibung anzeigen");sub.AutoSize=true;sub.Checked=working.ShowSubtext;AddRow(Lang22.T("Zusatztext"),sub);
  mode.DropDownStyle=ComboBoxStyle.DropDownList;mode.Items.AddRange(new object[]{Lang22.T("Tippen (normal)"),Lang22.T("Halten bis losgelassen"),Lang22.T("Wiederholen solange gedrückt"),Lang22.T("Kurz / lang (zweite Taste)")});mode.SelectedIndex=Math.Max(0,Array.IndexOf(new[]{"Tap","Hold","Repeat","LongPress"},working.Trigger));AddRow(Lang22.T("Auslösung"),mode);
  SetupNumber(repeat,80,3000,working.RepeatMs);repeat.Increment=10;AddRow(Lang22.T("Wiederholabstand (ms)"),repeat);
  SetupNumber(longTime,250,3000,working.LongPressMs);longTime.Increment=50;AddRow(Lang22.T("Langer Druck ab (ms)"),longTime);
  second.Text=working.LongKey??"";second.BackColor=Palette.Panel2;second.ForeColor=Palette.Text;second.Width=185;AddRow(Lang22.T("Zweite Taste (z. B. Ctrl+F8)"),second);
  var hint=new Label{Text=Lang22.T("Halten/Wiederholen: eine einzelne Key-Aktion im Editor. Umschalten: ToggleKey als Aktion. Bild-Icons und Schrift bleiben vollständig deckend."),Bounds=new Rectangle(16,537,618,46),ForeColor=Palette.Muted};
  var reset=new Button{Text=Lang22.T("Design zurücksetzen"),Bounds=new Rectangle(16,590,160,34)};reset.Click+=(sender,args)=>{working.Color="#39496f";working.TextColor="";working.IconColor="";working.BorderColor="";working.Transparency=-1;working.BorderWidth=1;working.CornerRadius=16;working.LabelSize=0;working.IconSize=0;working.ShowSubtext=true;CommitAppearance();DialogResult=DialogResult.OK;};
  var ok=new Button{Text="OK",Bounds=new Rectangle(402,590,104,34)};var cancel=new Button{Text=Lang22.T("Abbrechen"),Bounds=new Rectangle(514,590,120,34),DialogResult=DialogResult.Cancel};
  ok.Click+=(sender,args)=>{try{
   if((mode.SelectedIndex==1||mode.SelectedIndex==2)&&!Features18.IsSingleKey(source))throw new InvalidOperationException(Lang22.T("Halten und Wiederholen benötigen genau eine Aktion vom Typ Key. Bitte zuerst im Makro-Editor einstellen."));
   if(mode.SelectedIndex==3){if(String.IsNullOrWhiteSpace(second.Text))throw new InvalidOperationException(Lang22.T("Zweite Tastenkombination eingeben."));Input.Parse(second.Text);}
   working.Transparency=inherit.Checked?-1:(int)opacity.Value;working.BorderWidth=(int)border.Value;working.CornerRadius=(int)radius.Value;working.LabelSize=(int)fontSize.Value;working.IconSize=(int)iconSize.Value;working.ShowSubtext=sub.Checked;CommitAppearance();
   source.Trigger=new[]{"Tap","Hold","Repeat","LongPress"}[mode.SelectedIndex];source.RepeatMs=(int)repeat.Value;source.LongPressMs=(int)longTime.Value;source.LongKey=second.Text.Trim();DialogResult=DialogResult.OK;
  }catch(Exception error){MessageBox.Show(this,error.Message,"TouchDeck");}};
  inherit.CheckedChanged+=(sender,args)=>opacity.Enabled=!inherit.Checked;
  Action update=()=>{repeat.Enabled=mode.SelectedIndex==2;longTime.Enabled=second.Enabled=mode.SelectedIndex==3;};mode.SelectedIndexChanged+=(sender,args)=>update();update();
  Controls.AddRange(new Control[]{hint,reset,ok,cancel});AcceptButton=ok;CancelButton=cancel;
 }
 void CommitAppearance(){source.Color=working.Color;source.TextColor=working.TextColor;source.IconColor=working.IconColor;source.BorderColor=working.BorderColor;source.Transparency=working.Transparency;source.BorderWidth=working.BorderWidth;source.CornerRadius=working.CornerRadius;source.LabelSize=working.LabelSize;source.IconSize=working.IconSize;source.ShowSubtext=working.ShowSubtext;}
 void AddRow(string caption,Control item){int row=table.RowCount++;table.RowStyles.Add(new RowStyle(SizeType.Absolute,33));var text=new Label{Text=caption,ForeColor=Palette.Muted,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",9)};table.Controls.Add(text,0,row);item.Anchor=AnchorStyles.Left;table.Controls.Add(item,1,row);}
 static void SetupNumber(NumericUpDown item,int lo,int hi,int value){item.Minimum=lo;item.Maximum=hi;item.Value=Features18.Clamp(value,lo,hi);item.Width=105;item.BackColor=Palette.Panel2;item.ForeColor=Palette.Text;}
 Control ColorField(string value,Color fallback,Action<string> setter,bool allowDefault){
  var row=new FlowLayoutPanel{Width=350,Height=31,WrapContents=false,Margin=new Padding(0)};
  var pick=new Button{Width=145,Height=27,Text=String.IsNullOrWhiteSpace(value)?Lang22.T("Standard"):value,BackColor=Features18.Opaque(value,fallback),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
  Action<Color> contrast=selected=>{pick.BackColor=selected;pick.ForeColor=selected.GetBrightness()>.53f?Color.Black:Color.White;};contrast(pick.BackColor);
  pick.Click+=(sender,args)=>{using(var chooser=new ColorDialog{Color=pick.BackColor,FullOpen=true})if(chooser.ShowDialog(this)==DialogResult.OK){string hex=String.Format("#{0:X2}{1:X2}{2:X2}",chooser.Color.R,chooser.Color.G,chooser.Color.B);setter(hex);pick.Text=hex;contrast(chooser.Color);}};
  row.Controls.Add(pick);
  if(allowDefault){var standard=new Button{Text=Lang22.T("Standard"),Width=90,Height=27};standard.Click+=(sender,args)=>{setter("");pick.Text=Lang22.T("Standard");contrast(fallback);};row.Controls.Add(standard);}return row;
 }
}
}
