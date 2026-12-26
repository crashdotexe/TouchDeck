using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace TouchDeck {
internal static class DesignAssets {
 public const string ImageFilter="Bilder (*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff)|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff|Alle Dateien (*.*)|*.*";
 public const string CoverFilter="Bilder und Icons (*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff;*.ico;*.exe)|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff;*.ico;*.exe|Alle Dateien (*.*)|*.*";
 public static string Import(string path,bool cover){
  string ext=Path.GetExtension(path).ToLowerInvariant();
  if(cover&&ext==".exe"){if(!ProgramCatalog.IsExe(path))throw new IOException(Lang22.T("EXE nicht gefunden."));return Path.GetFullPath(path);}
  var size=new FileInfo(path).Length;if(size>64L*1024*1024)throw new IOException(Lang22.T("Bild ist größer als 64 MB."));
  if(cover&&ext==".ico"){using(var icon=new Icon(path)){}}
  else using(var img=Image.FromFile(path)){if(img.Width>10000||img.Height>10000||(long)img.Width*img.Height>40000000)throw new IOException(Lang22.T("Bildauflösung ist zu groß."));}
  string dir=Path.Combine(Path.GetDirectoryName(Config.FilePath),"assets");Directory.CreateDirectory(dir);
  string dest=Path.Combine(dir,Guid.NewGuid().ToString("N")+ext);File.Copy(path,dest);return dest;
 }
}
internal sealed class Wallpaper:IDisposable {
 Image image;MemoryStream data;EventHandler frame;string path="";volatile bool pending;
 public bool Active{get{return image!=null;}}
 public bool Animated{get{return image!=null&&ImageAnimator.CanAnimate(image);}}
 public string PathValue{get{return path;}}
 // GDI+ requires the source stream to stay alive for every animated frame.
 public void Set(string file){
  file=file??"";if(file==path&&image!=null)return;
  if(String.IsNullOrWhiteSpace(file)){Dispose();return;}
  MemoryStream next=null;Image nextImage=null;
  try{
   var info=new FileInfo(file);if(info.Length>64L*1024*1024)throw new IOException(Lang22.T("Bild ist größer als 64 MB."));
   next=new MemoryStream(File.ReadAllBytes(file),false);nextImage=Image.FromStream(next,true,true);
   if(nextImage.Width>10000||nextImage.Height>10000||(long)nextImage.Width*nextImage.Height>40000000)throw new IOException(Lang22.T("Bildauflösung ist zu groß."));
   Dispose();image=nextImage;data=next;path=file;nextImage=null;next=null;
   if(ImageAnimator.CanAnimate(image)){frame=(s,e)=>{pending=true;};ImageAnimator.Animate(image,frame);}
  }finally{if(nextImage!=null)nextImage.Dispose();if(next!=null)next.Dispose();}
 }
 public bool TakeFrame(){if(!pending)return false;pending=false;return true;}
 public static void DrawFit(Graphics g,Image img,RectangleF bounds,string mode){
  if(img==null||bounds.Width<=0||bounds.Height<=0)return;
  float sx=bounds.Width/img.Width,sy=bounds.Height/img.Height;
  float ratio=mode=="Contain"?Math.Min(sx,sy):Math.Max(sx,sy);
  RectangleF dest=mode=="Stretch"?bounds:new RectangleF(bounds.X+(bounds.Width-img.Width*ratio)/2,bounds.Y+(bounds.Height-img.Height*ratio)/2,img.Width*ratio,img.Height*ratio);
  var state=g.Save();
  try{g.SetClip(bounds,CombineMode.Intersect);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(img,dest);}
  finally{g.Restore(state);}
 }
 public void Draw(Graphics g,RectangleF r,string mode,int dim){
  if(image==null)return;try{if(Animated)ImageAnimator.UpdateFrames(image);DrawFit(g,image,r,mode);
   if(dim>0)using(var b=new SolidBrush(Color.FromArgb((int)(Math.Max(0,Math.Min(85,dim))*2.55),0,0,0)))g.FillRectangle(b,r);
  }catch{}
 }
 public void Dispose(){
  if(image!=null){if(frame!=null)try{ImageAnimator.StopAnimate(image,frame);}catch{}image.Dispose();image=null;}
  if(data!=null){data.Dispose();data=null;}frame=null;path="";pending=false;
 }
}
}
