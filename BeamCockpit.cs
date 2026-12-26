using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace TouchDeck {
internal sealed partial class Dashboard {
 readonly BeamTelemetry beam=new BeamTelemetry();
 int mapZoom=1;readonly int[] mapSpans={100,250,500,1000,2000};
 static string Num(float value){return value.ToString("0");}
 static void Meter(Graphics g,RectangleF r,float value,Color color){
  Panel(g,r,Palette.Panel2,Palette.Border,5);
  float w=(r.Width-4)*Math.Max(0,Math.Min(1,value));
  if(w>0)using(var b=new SolidBrush(color))g.FillRectangle(b,r.X+2,r.Y+2,w,r.Height-4);
 }
 void BeamPedal(Graphics g,string label,float x,float y,float width,float? ratio,Color color){
  Txt(g,label,new RectangleF(x,y,width*.25f,28),16,Palette.Muted,FontStyle.Bold);
  Meter(g,new RectangleF(x+width*.28f,y+4,width*.55f,20),ratio??0,color);
  Txt(g,ratio.HasValue?Num(ratio.Value*100)+"%":"–",new RectangleF(x+width*.85f,y,width*.15f,28),16,Palette.Text,FontStyle.Bold,true);
 }
 void BeamLamp(Graphics g,string label,BeamGauge s,uint mask,RectangleF rect,Color color){
  bool on=s!=null&&s.LightAvailable(mask)&&s.LightOn(mask);
  Panel(g,rect,on?Color.FromArgb(85,color):Palette.Panel2,on?color:Palette.Border,7);
  Txt(g,label,rect,14,on?color:Palette.Muted,FontStyle.Bold,true);
 }
 void BeamSetup(){
  using(var dlg=new BeamPortsDialog(Config.BeamGaugePort,Config.BeamMotionPort)){
   if(dlg.ShowDialog(this)!=DialogResult.OK)return;
   Config.BeamGaugePort=dlg.GaugePort;Config.BeamMotionPort=dlg.MotionPort;beam.Stop();Save();Status(Lang22.T("BeamNG-UDP-Ports gespeichert"),true);
  }
 }
 void DrawCockpit(Graphics g){
  BeamGauge s=beam.Gauge;BeamMotion m=beam.Motion;
  float mapWidth=Math.Max(300,mainW*.39f),leftWidth=mainW-mapWidth-14;
  float x=mainLeft,mx=x+leftWidth+14;Color cyan=Palette.Parse("#7ee1ff"),teal=Palette.Good,amber=Palette.Parse("#ffc776");
  var dash=new RectangleF(x,184,leftWidth,251);Panel(g,dash,Palette.Panel,Palette.Border,16);
  Txt(g,s==null?Lang22.T("OUTGAUGE • WARTET"):"OUTGAUGE • LIVE",new RectangleF(x+18,192,leftWidth-36,28),15,s==null?Palette.Muted:teal,FontStyle.Bold);
  float col=leftWidth/3;
  Txt(g,s==null?"–":Num(s.Speed),new RectangleF(x+12,223,col-12,96),76,Palette.Text,FontStyle.Bold,true);
  Txt(g,"km/h",new RectangleF(x+12,313,col-12,25),19,Palette.Muted,FontStyle.Regular,true);
  Txt(g,s==null?"–":s.GearLabel,new RectangleF(x+col,223,col,96),76,cyan,FontStyle.Bold,true);
  Txt(g,Lang22.T("GANG"),new RectangleF(x+col,313,col,25),16,Palette.Muted,FontStyle.Bold,true);
  Txt(g,s==null?"–":Num(s.Rpm),new RectangleF(x+col*2,223,col-12,96),Math.Min(58,(col-12)/3),Palette.Text,FontStyle.Bold,true);
  Txt(g,Lang22.T("U/min"),new RectangleF(x+col*2,313,col-12,25),19,Palette.Muted,FontStyle.Regular,true);
  float rpmMax=s==null?8000:Math.Max(8000,(float)Math.Ceiling(s.Rpm/4000)*4000);
  Meter(g,new RectangleF(x+18,352,leftWidth-36,16),s==null?0:s.Rpm/rpmMax,cyan);
  Txt(g,s==null?Lang22.T("Keine Live-Daten"):Lang22.T("Drehzahlskala 0–")+Num(rpmMax),new RectangleF(x+18,370,leftWidth-36,24),14,Palette.Muted);
  float lampW=(leftWidth-36-5*7)/6;float lx=x+18;
  BeamLamp(g,"‹",s,32,new RectangleF(lx,398,lampW,28),teal);
  BeamLamp(g,"›",s,64,new RectangleF(lx+lampW+7,398,lampW,28),teal);
  BeamLamp(g,Lang22.T("LICHT"),s,2,new RectangleF(lx+(lampW+7)*2,398,lampW,28),cyan);
  BeamLamp(g,Lang22.T("BREMSE"),s,4,new RectangleF(lx+(lampW+7)*3,398,lampW,28),Palette.Bad);
  BeamLamp(g,"ABS",s,1024,new RectangleF(lx+(lampW+7)*4,398,lampW,28),amber);
  BeamLamp(g,"TC",s,16,new RectangleF(lx+(lampW+7)*5,398,lampW,28),amber);
  var lower=new RectangleF(x,447,leftWidth,198);Panel(g,lower,Palette.Panel,Palette.Border,16);
  float pedalW=leftWidth*.47f,statX=x+pedalW+25,statW=leftWidth-pedalW-43;
  Txt(g,Lang22.T("PEDALE"),new RectangleF(x+18,454,pedalW-18,28),15,Palette.Muted,FontStyle.Bold);
  BeamPedal(g,"Gas",x+18,486,pedalW-21,s==null?(float?)null:s.Throttle,teal);
  BeamPedal(g,"Bremse",x+18,526,pedalW-21,s==null?(float?)null:s.Brake,Palette.Bad);
  BeamPedal(g,Lang22.T("Kupplung"),x+18,566,pedalW-21,s==null?(float?)null:s.Clutch,cyan);
  Txt(g,Lang22.T("KRAFTSTOFF"),new RectangleF(statX,454,statW,26),15,Palette.Muted,FontStyle.Bold);
  Txt(g,s==null?"–":Num(s.Fuel*100)+" %",new RectangleF(statX,480,statW,33),27,Palette.Text,FontStyle.Bold);
  Meter(g,new RectangleF(statX,519,statW,13),s==null?0:s.Fuel,teal);
  Txt(g,Lang22.T("Motor  ")+(s==null?"–":Num(s.EngineTemp)+" °C"),new RectangleF(statX,540,statW,28),17,Palette.Text);
  Txt(g,Lang22.T("Öl  ")+(s==null?"–":Num(s.OilTemp)+" °C"),new RectangleF(statX,570,statW,28),17,Palette.Text);
  Txt(g,"Turbo  "+(s==null||!s.HasTurbo?"–":s.Turbo.ToString("0.0")+" bar"),new RectangleF(statX,600,statW,28),17,Palette.Text);
  Panel(g,new RectangleF(mx,184,mapWidth,461),Palette.Panel,Palette.Border,16);
  Txt(g,Lang22.T("FAHRSPUR · X/Y"),new RectangleF(mx+16,193,mapWidth-32,29),21,Palette.Text,FontStyle.Bold);
  Txt(g,m==null?Lang22.T("MOTIONSIM • WARTET"):"MOTIONSIM • LIVE",new RectangleF(mx+16,224,mapWidth-32,24),15,m==null?Palette.Muted:teal,FontStyle.Bold);
  RectangleF plot=new RectangleF(mx+16,254,mapWidth-32,259);
  DrawBeamRoute(g,plot,m,cyan);
  Txt(g,m==null?Lang22.T("Keine Positionsdaten"):("X "+Num(m.X)+Lang22.T("   Y ")+Num(m.Y)+Lang22.T("   Höhe ")+Num(m.Z)+" m"),new RectangleF(mx+16,515,mapWidth-32,28),14,Palette.Muted);
  float buttonW=(mapWidth-32-3*6)/4;float bx=mx+16;
  Small(g,"beam-zoom-out","−",bx,548,buttonW,43,()=>{mapZoom=Math.Min(mapSpans.Length-1,mapZoom+1);Invalidate();});
  Small(g,"beam-zoom-in","+",bx+buttonW+6,548,buttonW,43,()=>{mapZoom=Math.Max(0,mapZoom-1);Invalidate();});
  Small(g,"beam-clear","Reset",bx+(buttonW+6)*2,548,buttonW,43,()=>{beam.ClearRoute();Invalidate();});
  Small(g,"beam-setup","UDP",bx+(buttonW+6)*3,548,buttonW,43,BeamSetup);
  string msg=beam.GaugeError!=""?beam.GaugeError:beam.MotionError!=""?beam.MotionError:s==null||m==null?Lang22.T("BeamNG: UDP-Protokolle aktivieren"):Lang22.T("Nur Fahrspur, keine Straßenkarte");
  Txt(g,msg,new RectangleF(mx+16,604,mapWidth-32,30),14,beam.GaugeError!=""||beam.MotionError!=""?Palette.Bad:Palette.Muted);
 }
 void DrawBeamRoute(Graphics g,RectangleF area,BeamMotion m,Color color){
  using(var brush=new SolidBrush(Palette.Bg))g.FillRectangle(brush,area);
  if(m==null){Txt(g,Lang22.T("Warte auf MotionSim"),area,19,Palette.Muted,FontStyle.Bold,true);return;}
  var save=g.Save();try{
   g.SetClip(area,CombineMode.Intersect);
   float cx=area.X+area.Width/2,cy=area.Y+area.Height/2;float scaleMap=Math.Min(area.Width,area.Height)/mapSpans[mapZoom];
   using(var grid=new Pen(Color.FromArgb(90,Palette.Border))){
    for(int i=-5;i<=5;i++){float dx=i*mapSpans[mapZoom]*scaleMap/5;g.DrawLine(grid,cx+dx,area.Top,cx+dx,area.Bottom);g.DrawLine(grid,area.Left,cy+dx,area.Right,cy+dx);}
   }
   Func<PointF,PointF> pr=p=>new PointF(cx+(p.X-m.X)*scaleMap,cy-(p.Y-m.Y)*scaleMap);
   var points=beam.Route.Select(pr).ToArray();
   if(points.Length>1)using(var pen=new Pen(color,3)){pen.LineJoin=LineJoin.Round;g.DrawLines(pen,points);}
   float v=(float)Math.Sqrt(m.Vx*m.Vx+m.Vy*m.Vy);
   using(var brush=new SolidBrush(Palette.Text)){
    if(v>1){
     float dx=m.Vx/v,dy=-m.Vy/v;
     g.FillPolygon(brush,new[]{new PointF(cx+dx*13,cy+dy*13),new PointF(cx-dx*8-dy*7,cy-dy*8+dx*7),new PointF(cx-dx*8+dy*7,cy-dy*8-dx*7)});
    }else g.FillEllipse(brush,cx-5,cy-5,10,10);
   }
   using(var pen=new Pen(Palette.Text,2))g.DrawLine(pen,area.Left+12,area.Bottom-13,area.Left+12+mapSpans[mapZoom]*scaleMap/5,area.Bottom-13);
   Txt(g,(mapSpans[mapZoom]/5)+" m",new RectangleF(area.Left+12,area.Bottom-36,100,20),13,Palette.Muted);
  }finally{g.Restore(save);}
 }
}
internal sealed class BeamPortsDialog:Form {
 readonly NumericUpDown gauge=new NumericUpDown(),motion=new NumericUpDown();
 public int GaugePort{get{return (int)gauge.Value;}} public int MotionPort{get{return (int)motion.Value;}}
 public BeamPortsDialog(int gaugePort,int motionPort){
  Text="BeamNG.drive • UDP-Verbindung";FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;StartPosition=FormStartPosition.Manual;ClientSize=new Size(525,266);BackColor=Palette.Bg;ForeColor=Palette.Text;Font=new Font("Segoe UI",10);
  Rectangle area=Screen.PrimaryScreen.WorkingArea;Location=new Point(area.Left+Math.Max(0,(area.Width-Width)/2),area.Top+Math.Max(0,(area.Height-Height)/2));
  var l=new Label{Text=Lang22.T("In BeamNG: Optionen → Andere → Protokolle\nOutGauge und MotionSim aktivieren. IP: 127.0.0.1.\nDie Ports müssen mit den hier eingetragenen übereinstimmen."),Location=new Point(16,16),Size=new Size(492,80),ForeColor=Palette.Text};Controls.Add(l);
  Controls.Add(new Label{Text=Lang22.T("OutGauge (Fahrzeugdaten)"),Location=new Point(18,107),AutoSize=true});Controls.Add(new Label{Text="MotionSim (Position)",Location=new Point(18,154),AutoSize=true});
  gauge.Minimum=1024;gauge.Maximum=65535;gauge.Value=gaugePort;gauge.Location=new Point(350,104);gauge.Width=140;
  motion.Minimum=1024;motion.Maximum=65535;motion.Value=motionPort;motion.Location=new Point(350,151);motion.Width=140;Controls.Add(gauge);Controls.Add(motion);
  var save=new Button{Text=Lang22.T("Speichern"),Location=new Point(350,211),Size=new Size(140,36)};var cancel=new Button{Text=Lang22.T("Abbrechen"),Location=new Point(200,211),Size=new Size(140,36),DialogResult=DialogResult.Cancel};
  save.Click+=(sender,e)=>{if(GaugePort==MotionPort){MessageBox.Show(this,Lang22.T("OutGauge und MotionSim brauchen unterschiedliche Ports."));return;}DialogResult=DialogResult.OK;Close();};Controls.Add(save);Controls.Add(cancel);AcceptButton=save;CancelButton=cancel;
 }
}
}
