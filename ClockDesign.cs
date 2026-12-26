using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;

namespace TouchDeck {
internal static class ClockDesign {
 public static readonly string[] Styles={"Digital","Minimal","Retro LED","Analog","Eigenes Zifferblatt"};
 static readonly CultureInfo German=CultureInfo.GetCultureInfo("de-DE");
 public static string Hex(string value){
  if(value!=null&&value.Length==7&&value[0]=='#'&&value.Substring(1).All(c=>Uri.IsHexDigit(c)))return value.ToUpperInvariant();
  return "#E9EFFF";
 }
 public static string Time(DateTime now,Config cfg){
  string fmt=cfg.Clock24Hour?"HH:mm":"hh:mm";
  if(cfg.ClockSeconds)fmt+=":ss";if(!cfg.Clock24Hour)fmt+=" tt";
  return now.ToString(fmt,CultureInfo.InvariantCulture);
 }
 public static string Date(DateTime now){return now.ToString(Lang22.German?"dddd, dd. MMMM yyyy":"dddd, MMMM d, yyyy",Lang22.DisplayCulture);}
 static void Text(Graphics g,string value,RectangleF r,string family,float px,Color color,FontStyle style){
  using(var f=new Font(family,Math.Max(12,px),style,GraphicsUnit.Pixel))using(var b=new SolidBrush(color))using(var sf=new StringFormat(StringFormat.GenericDefault)){
   sf.Alignment=StringAlignment.Center;sf.LineAlignment=StringAlignment.Center;sf.FormatFlags=StringFormatFlags.NoWrap;
   g.DrawString(value,f,b,r,sf);
  }
 }
 static PointF PointOn(PointF center,float radius,double turns){
  double rad=turns*2*Math.PI-Math.PI/2;return new PointF(center.X+(float)Math.Cos(rad)*radius,center.Y+(float)Math.Sin(rad)*radius);
 }
 static void Hand(Graphics g,PointF c,float size,double turns,float width,Color color){
  using(var p=new Pen(color,width)){p.StartCap=LineCap.Round;p.EndCap=LineCap.Round;g.DrawLine(p,c,PointOn(c,size,turns));}
 }
 public static void Draw(Graphics g,RectangleF r,Config cfg,DateTime time,Wallpaper face){
  var color=Palette.Parse(Hex(cfg.ClockColor));float factor=Math.Max(.5f,Math.Min(1f,cfg.ClockSize/100f));
  if(cfg.ClockStyle=="Analog"||cfg.ClockStyle=="Eigenes Zifferblatt"){
   float dateSpace=cfg.ClockDate?49:0;
   float d=Math.Min(r.Width-30,r.Height-dateSpace-16)*factor;
   var center=new PointF(r.X+r.Width/2,r.Y+(r.Height-dateSpace)/2);
   var dial=new RectangleF(center.X-d/2,center.Y-d/2,d,d);
   bool custom=cfg.ClockStyle=="Eigenes Zifferblatt"&&face!=null&&face.Active;
   if(custom){var state=g.Save();using(var clip=new GraphicsPath()){clip.AddEllipse(dial);g.SetClip(clip,CombineMode.Intersect);face.Draw(g,dial,"Contain",0);}g.Restore(state);}
   else{
    using(var pen=new Pen(Color.FromArgb(210,color),Math.Max(2,d*.009f)))g.DrawEllipse(pen,dial);
    for(int i=0;i<60;i++){
     float len=i%5==0?.055f:.022f;
     using(var pen=new Pen(Color.FromArgb(i%5==0?255:125,color),i%5==0?Math.Max(2,d*.008f):1.6f))
      g.DrawLine(pen,PointOn(center,d*.47f,i/60.0),PointOn(center,d*(.47f-len),i/60.0));
    }
    for(int i=1;i<=12;i++){
     var p=PointOn(center,d*.355f,i/12.0);Text(g,i.ToString(),new RectangleF(p.X-d*.075f,p.Y-d*.065f,d*.15f,d*.13f),"Segoe UI",d*.065f,color,FontStyle.Bold);
    }
   }
   Hand(g,center,d*.25f,(time.Hour%12+time.Minute/60.0)/12.0,Math.Max(4,d*.022f),color);
   Hand(g,center,d*.36f,(time.Minute+time.Second/60.0)/60.0,Math.Max(3,d*.013f),color);
   if(cfg.ClockSeconds)Hand(g,center,d*.40f,time.Second/60.0,Math.Max(1.5f,d*.006f),Palette.Accent);
   using(var b=new SolidBrush(color))g.FillEllipse(b,center.X-d*.015f,center.Y-d*.015f,d*.03f,d*.03f);
  }else{
   var txt=Time(time,cfg);string font=cfg.ClockStyle=="Retro LED"?"Consolas":cfg.ClockStyle=="Minimal"?"Segoe UI Light":"Bahnschrift";
   float px=Math.Min(r.Height*.40f,r.Width/(Math.Max(5,txt.Length)*.66f))*factor;
   var tr=new RectangleF(r.X+8,r.Y+10,r.Width-16,r.Height-(cfg.ClockDate?75:20));
   if(cfg.ClockStyle=="Retro LED"){
    Text(g,txt,new RectangleF(tr.X,tr.Y+3,tr.Width,tr.Height),font,px,Color.FromArgb(75,color),FontStyle.Bold);
   }
   Text(g,txt,tr,font,px,color,cfg.ClockStyle=="Minimal"?FontStyle.Regular:FontStyle.Bold);
  }
  if(cfg.ClockDate)Text(g,Date(time),new RectangleF(r.X+8,r.Bottom-56,r.Width-16,50),"Segoe UI",Math.Min(34,r.Width/21)*factor,color,FontStyle.Regular);
 }
}
}
