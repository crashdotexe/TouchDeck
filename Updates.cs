using System;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Drawing;
using System.Windows.Forms;

namespace TouchDeck {
internal sealed class UpdateInfo {
 public Version Version;public Uri Download;
 public bool Newer{get{return Version.CompareTo(UpdateService.Current)>0;}}
}
internal static class UpdateService {
 public static Version Current{get{return Assembly.GetExecutingAssembly().GetName().Version;}}
 public static string Display(Version v){return v.ToString(v.Revision>0?4:v.Build>0?3:2);}
 public static bool ValidUrl(string text,out Uri uri){
  return Uri.TryCreate(text,UriKind.Absolute,out uri)&&uri.Scheme==Uri.UriSchemeHttps&&String.IsNullOrEmpty(uri.UserInfo)&&!String.IsNullOrEmpty(uri.Host);
 }
 public static UpdateInfo Parse(string body){
  string version=null,download=null;
  foreach(string raw in (body??"").Split('\n')){
   string line=raw.Trim();if(line.StartsWith("#")||line.Length==0)continue;
   int split=line.IndexOf('=');if(split<0)continue;
   string key=line.Substring(0,split).Trim(),value=line.Substring(split+1).Trim();
   if(key=="version"){if(version!=null)throw new FormatException(Lang22.T("Versionsangabe doppelt."));version=value;}
   if(key=="url"){if(download!=null)throw new FormatException(Lang22.T("Downloadangabe doppelt."));download=value;}
  }
  Version v;Uri url;
  if(!Version.TryParse(version,out v)||!ValidUrl(download,out url))throw new FormatException(Lang22.T("Update-Datei braucht version=... und url=https://..."));
  v=new Version(v.Major,v.Minor,Math.Max(0,v.Build),Math.Max(0,v.Revision));
  return new UpdateInfo{Version=v,Download=url};
 }
 public static UpdateInfo Check(string address){
  Uri uri;if(!ValidUrl(address,out uri))throw new ArgumentException(Lang22.T("Bitte eine HTTPS-Adresse für Updates eintragen."));
  ServicePointManager.SecurityProtocol|=(SecurityProtocolType)3072; // TLS 1.2 for older Framework defaults
  var req=(HttpWebRequest)WebRequest.Create(uri);req.Timeout=8000;req.ReadWriteTimeout=8000;req.AllowAutoRedirect=false;req.UserAgent="TouchDeck/"+Display(Current);req.Accept="text/plain";req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
  using(var res=(HttpWebResponse)req.GetResponse()){
   if(res.StatusCode!=HttpStatusCode.OK)throw new IOException(Lang22.T("Update-Quelle antwortet nicht mit HTTP 200."));
   using(var stream=res.GetResponseStream())using(var bytes=new MemoryStream()){
    byte[] buffer=new byte[2048];int n;while((n=stream.Read(buffer,0,buffer.Length))>0){if(bytes.Length+n>16384)throw new IOException(Lang22.T("Update-Datei zu groß."));bytes.Write(buffer,0,n);}
    return Parse(Encoding.UTF8.GetString(bytes.ToArray()).TrimStart((char)0xfeff));
   }
  }
 }
}
internal sealed class UpdateDialog:Form {
 readonly TextBox url=new TextBox();readonly CheckBox auto=new CheckBox();readonly NumericUpDown hours=new NumericUpDown();
 public string Address{get{return url.Text.Trim();}}public bool Automatic{get{return auto.Checked;}}public int Hours{get{return (int)hours.Value;}}
 public UpdateDialog(Config cfg){
  Text=Lang22.T("TouchDeck • Update-Einstellungen");StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;ClientSize=new Size(585,263);BackColor=Palette.Bg;ForeColor=Palette.Text;Font=new Font("Segoe UI",10);
  var panel=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(18),ColumnCount=1,RowCount=7};Controls.Add(panel);
  panel.RowStyles.Add(new RowStyle(SizeType.Absolute,30));panel.RowStyles.Add(new RowStyle(SizeType.Absolute,32));panel.RowStyles.Add(new RowStyle(SizeType.Absolute,42));panel.RowStyles.Add(new RowStyle(SizeType.Absolute,32));panel.RowStyles.Add(new RowStyle(SizeType.Absolute,28));panel.RowStyles.Add(new RowStyle(SizeType.Percent,100));panel.RowStyles.Add(new RowStyle(SizeType.Absolute,39));
  panel.Controls.Add(new Label{Text="HTTPS-Adresse der Update-Textdatei",Dock=DockStyle.Fill},0,0);url.Text=cfg.UpdateManifestUrl;url.Dock=DockStyle.Fill;panel.Controls.Add(url,0,1);
  panel.Controls.Add(new Label{Text=Lang22.T("Ohne Update-Quelle bleiben Prüfungen deaktiviert. Die Installation erfolgt immer manuell."),ForeColor=Palette.Muted,Dock=DockStyle.Fill},0,2);
  auto.Text=Lang22.T("Automatisch auf neue Versionen prüfen");auto.Checked=cfg.AutoUpdateCheck;auto.Dock=DockStyle.Fill;panel.Controls.Add(auto,0,3);
  var interval=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};interval.Controls.Add(new Label{Text=Lang22.T("Prüfintervall (Stunden)"),AutoSize=true,Margin=new Padding(0,4,12,0)});hours.Minimum=1;hours.Maximum=168;hours.Value=cfg.UpdateCheckHours;hours.Width=80;interval.Controls.Add(hours);panel.Controls.Add(interval,0,4);
  var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};var ok=new Button{Text=Lang22.T("Speichern"),Width=110,Height=32};var cancel=new Button{Text=Lang22.T("Abbrechen"),Width=110,Height=32,DialogResult=DialogResult.Cancel};buttons.Controls.Add(ok);buttons.Controls.Add(cancel);panel.Controls.Add(buttons,0,6);CancelButton=cancel;AcceptButton=ok;
  ok.Click+=(s,e)=>{Uri u;if((Address.Length>0&&!UpdateService.ValidUrl(Address,out u))||(Automatic&&Address.Length==0)){MessageBox.Show(this,Lang22.T("Für Updates ist eine gültige HTTPS-Adresse nötig."),"TouchDeck");return;}DialogResult=DialogResult.OK;Close();};
 }
}
}
