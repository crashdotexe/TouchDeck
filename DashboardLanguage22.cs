using System;
using System.Drawing;
using System.Windows.Forms;

namespace TouchDeck {
internal sealed partial class Dashboard {
 string LanguageButton22(){
  return (Lang22.German?"Sprache: ":"Language: ")+Lang22.Choice(Config.Language);
 }
 void ChooseLanguage22(){
  ToolDialog21(()=>{
   using(var f=new Form{Text="TouchDeck – Language / Sprache",ClientSize=new Size(460,196),Font=new Font("Segoe UI",10),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Palette.Panel,ForeColor=Palette.Text}){
    var title=new Label{Text=Lang22.German?"Anzeigesprache auswählen":"Choose display language",Bounds=new Rectangle(16,12,428,28),ForeColor=Palette.Text};
    var choice=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(16,45,428,30)};
    var values=new[]{"system","de","en"};
    choice.Items.AddRange(new object[]{Lang22.German?"System (automatisch)":"System (automatic)","Deutsch","English"});
    choice.SelectedIndex=Array.IndexOf(values,Lang22.Normalize(Config.Language));
    var note=new Label{Text=Lang22.German?"Die neue Sprache wird beim nächsten Start verwendet. Deine Profile und Makros bleiben unverändert.":"The new language will be used next time you start TouchDeck. Your profiles and macros stay unchanged.",Bounds=new Rectangle(16,83,428,56),ForeColor=Palette.Muted};
    var ok=new Button{Text=Lang22.German?"Speichern":"Save",Bounds=new Rectangle(228,148,104,34),DialogResult=DialogResult.OK};
    var cancel=new Button{Text=Lang22.German?"Abbrechen":"Cancel",Bounds=new Rectangle(340,148,104,34),DialogResult=DialogResult.Cancel};
    f.Controls.AddRange(new Control[]{title,choice,note,ok,cancel});f.AcceptButton=ok;f.CancelButton=cancel;
    if(f.ShowDialog()!=DialogResult.OK)return;
    string previous=Config.Language,next=values[Math.Max(0,choice.SelectedIndex)];
    if(previous==next)return;
    Config.Language=next;
    try{Config.Save(Config.FilePath);}catch{Config.Language=previous;throw;}
    Status(Lang22.German?"Sprache gespeichert – bitte TouchDeck neu starten.":"Language saved – please restart TouchDeck.",true);
    Invalidate();
   }
  });
 }
 internal bool PreviewLanguage22(string dir){
  var old=ClientSize;bool wasOpen=settingsOpen;int wasTab=settingsTab;
  try{
   foreach(int width in new[]{1280,2560}){
    ClientSize=new Size(width,720);SetSettings(true);settingsTab=0;
    using(var bitmap=new Bitmap(width,720))using(var g=Graphics.FromImage(bitmap)){
     OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));
     bitmap.Save(System.IO.Path.Combine(dir,"language-"+(Lang22.German?"de":"en")+"-"+width+".png"));
    }
    if(!hits.Exists(h=>h.Id=="language22")||hits.Exists(h=>h.Bounds.Left<0||h.Bounds.Right>logicalWidth+.1f||h.Bounds.Bottom>720))return false;
   }
   return true;
  }finally{ClientSize=old;settingsOpen=wasOpen;settingsTab=wasTab;}
 }
}
}
