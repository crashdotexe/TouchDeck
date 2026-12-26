using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net;
using System.Net.Sockets;

namespace TouchDeck {
internal sealed class BeamGauge {
 public DateTime Time;public float Speed,Rpm,Turbo,EngineTemp,Fuel,OilTemp,Throttle,Brake,Clutch;
 public int Gear;public ushort Flags;public uint AvailableLights,Lights;
 public string GearLabel{get{return Gear==0?"R":Gear==1?"N":(Gear-1).ToString();}}
 public bool HasTurbo{get{return (Flags&8192)!=0;}}
 public bool LightAvailable(uint flag){return (AvailableLights&flag)!=0;}
 public bool LightOn(uint flag){return (Lights&flag)!=0;}
}
internal sealed class BeamMotion {
 public DateTime Time;public float X,Y,Z,Vx,Vy,Vz;
}
internal static class BeamPackets {
 // Official BeamNG OutGauge (92/96 bytes) and MotionSim ("BNG1", 88 bytes).
 static bool Finite(float v){return !Single.IsNaN(v)&&!Single.IsInfinity(v);}
 static float F(byte[] b,int at){return BitConverter.ToSingle(b,at);}
 static float Ratio(float n){return Math.Max(0,Math.Min(1,n));}
 public static BeamGauge Gauge(byte[] b,DateTime now){
  if(b==null||(b.Length!=92&&b.Length!=96)||b[4]!=(byte)'b'||b[5]!=(byte)'e'||b[6]!=(byte)'a'||b[7]!=(byte)'m')return null;
  foreach(int i in new[]{12,16,20,24,28,36,48,52,56})if(!Finite(F(b,i)))return null;
  if(Math.Abs(F(b,12))>5000||F(b,16)<0||F(b,16)>100000||b[10]>30)return null;
  return new BeamGauge{Time=now,Flags=BitConverter.ToUInt16(b,8),Gear=b[10],Speed=Math.Abs(F(b,12))*3.6f,Rpm=F(b,16),Turbo=F(b,20),EngineTemp=F(b,24),Fuel=Ratio(F(b,28)),OilTemp=F(b,36),
   AvailableLights=BitConverter.ToUInt32(b,40),Lights=BitConverter.ToUInt32(b,44),Throttle=Ratio(F(b,48)),Brake=Ratio(F(b,52)),Clutch=Ratio(F(b,56))};
 }
 public static BeamMotion Motion(byte[] b,DateTime now){
  if(b==null||b.Length!=88||b[0]!=(byte)'B'||b[1]!=(byte)'N'||b[2]!=(byte)'G'||b[3]!=(byte)'1')return null;
  foreach(int i in new[]{4,8,12,16,20,24})if(!Finite(F(b,i))||Math.Abs(F(b,i))>10000000)return null;
  return new BeamMotion{Time=now,X=F(b,4),Y=F(b,8),Z=F(b,12),Vx=F(b,16),Vy=F(b,20),Vz=F(b,24)};
 }
}
internal sealed class BeamTelemetry:IDisposable {
 UdpClient gaugeSocket,motionSocket;int gaugePort,motionPort;bool running,preview;
 DateTime gaugeRetry,motionRetry;BeamGauge gauge;BeamMotion motion;
 readonly List<PointF> route=new List<PointF>();
 public string GaugeError="",MotionError="";
 public BeamGauge Gauge{get{return gauge!=null&&(preview||DateTime.UtcNow-gauge.Time<TimeSpan.FromSeconds(2))?gauge:null;}}
 public BeamMotion Motion{get{return motion!=null&&(preview||DateTime.UtcNow-motion.Time<TimeSpan.FromSeconds(2))?motion:null;}}
 public IList<PointF> Route{get{return route.AsReadOnly();}}
 static UdpClient Open(int port){
  var socket=new UdpClient(AddressFamily.InterNetwork);
  try{socket.ExclusiveAddressUse=true;socket.Client.Bind(new IPEndPoint(IPAddress.Loopback,port));socket.Client.ReceiveTimeout=5;return socket;}
  catch{socket.Close();throw;}
 }
 void StopGauge(){if(gaugeSocket!=null){gaugeSocket.Close();gaugeSocket=null;}}
 void StopMotion(){if(motionSocket!=null){motionSocket.Close();motionSocket=null;}}
 public void Stop(){StopGauge();StopMotion();gauge=null;motion=null;route.Clear();running=false;preview=false;GaugeError=MotionError="";gaugeRetry=motionRetry=DateTime.MinValue;}
 public void Dispose(){Stop();}
 public void ClearRoute(){route.Clear();if(motion!=null)route.Add(new PointF(motion.X,motion.Y));}
 public void AcceptMotion(BeamMotion next){
  if(next==null)return;
  if(motion!=null){
   double dx=next.X-motion.X,dy=next.Y-motion.Y;
   if(next.Time-motion.Time>TimeSpan.FromSeconds(2)||dx*dx+dy*dy>250*250)route.Clear();
  }
  motion=next;
  if(route.Count==0){route.Add(new PointF(next.X,next.Y));return;}
  PointF last=route[route.Count-1];double x=next.X-last.X,y=next.Y-last.Y;
  if(x*x+y*y>=4){route.Add(new PointF(next.X,next.Y));if(route.Count>1200)route.RemoveRange(0,route.Count-1200);}
 }
 public void Update(bool active,int outPort,int posPort,DateTime now){
  if(preview)return;
  if(!active){if(running)Stop();return;}
  if(!running||gaugePort!=outPort||motionPort!=posPort){Stop();running=true;gaugePort=outPort;motionPort=posPort;}
  if(gaugeSocket==null&&now>=gaugeRetry){gaugeRetry=now.AddSeconds(3);try{gaugeSocket=Open(gaugePort);GaugeError="";}catch(SocketException ex){GaugeError="UDP "+gaugePort+": "+ex.SocketErrorCode;}catch(Exception ex){GaugeError=ex.Message;}}
  if(motionSocket==null&&now>=motionRetry){motionRetry=now.AddSeconds(3);try{motionSocket=Open(motionPort);MotionError="";}catch(SocketException ex){MotionError="UDP "+motionPort+": "+ex.SocketErrorCode;}catch(Exception ex){MotionError=ex.Message;}}
  // Only local datagrams. Poll a bounded number on the UI timer, never wait for the sender.
  if(gaugeSocket!=null)try{
   var sender=new IPEndPoint(IPAddress.Loopback,0);for(int i=0;i<128&&gaugeSocket.Available>0;i++){var sample=BeamPackets.Gauge(gaugeSocket.Receive(ref sender),now);if(sample!=null&&IPAddress.IsLoopback(sender.Address))gauge=sample;}
  }catch(SocketException ex){GaugeError="UDP "+gaugePort+": "+ex.SocketErrorCode;StopGauge();gaugeRetry=now.AddSeconds(3);}
  if(motionSocket!=null)try{
   var sender=new IPEndPoint(IPAddress.Loopback,0);for(int i=0;i<128&&motionSocket.Available>0;i++){var sample=BeamPackets.Motion(motionSocket.Receive(ref sender),now);if(sample!=null&&IPAddress.IsLoopback(sender.Address))AcceptMotion(sample);}
  }catch(SocketException ex){MotionError="UDP "+motionPort+": "+ex.SocketErrorCode;StopMotion();motionRetry=now.AddSeconds(3);}
 }
 // Deterministic values exclusively for --self-test screenshots.
 internal void StartPreview(){
  Stop();preview=true;var now=DateTime.UtcNow;
  gauge=new BeamGauge{Time=now,Speed=108,Rpm=3580,Gear=5,Flags=8192,Turbo=0.8f,Fuel=.64f,EngineTemp=89,OilTemp=96,Throttle=.53f,Brake=.06f,Clutch=0,AvailableLights=2047,Lights=32};
  for(int i=0;i<60;i++)AcceptMotion(new BeamMotion{Time=now,X=i*2.7f,Y=(float)(Math.Sin(i/12d)*30),Z=24,Vx=24,Vy=9});
 }
}
}
