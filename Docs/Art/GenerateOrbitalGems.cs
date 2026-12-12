// Galaxplode 18.3.2a. Standalone offline bake. Inputs are immutable and the destination must be new.
using System;
using System.Globalization;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

static class GenerateOrbitalGems {
static readonly string[] Names={"Red","Green","Blue","Yellow","Purple","Orange"};

// Same tables, premultiplied linear colour and C symbol geometry as the 18.3.1 study.
static float[] dec=Enumerable.Range(0,256).Select(i=>(float)(i<=10?i/3294.6:Math.Pow((i/255.0+.055)/1.055,2.4))).ToArray();
static byte[] enc=Enumerable.Range(0,65536).Select(i=>(byte)Math.Round(255*(i<=205?i/65535.0*12.92:1.055*Math.Pow(i/65535.0,1/2.4)-.055))).ToArray();
static int E(double f){return enc[(int)(Clamp(f)*65535+.5)];}
static double Clamp(double x){return x<=0?0:x>=1?1:x;}
static double Sq(double v){return v*v;}
static double Len(double x,double y){return Math.Sqrt(x*x+y*y);}

struct F {
 public double r,g,b,a;
 public F(int c,double alpha){r=dec[c>>16&255]*alpha;g=dec[c>>8&255]*alpha;b=dec[c&255]*alpha;a=alpha;}
 public static F operator +(F c,F d){return new F{r=c.r+d.r,g=c.g+d.g,b=c.b+d.b,a=c.a+d.a};}
 public static F operator *(F c,double k){return new F{r=c.r*k,g=c.g*k,b=c.b*k,a=c.a*k};}
 public static F Mix(F c,F d,double k){return c*(1-k)+d*k;}
 public F Over(F c){return this+c*(1-a);}
 public int ToPixel(){return a<=.001?0:((int)(Clamp(a)*255+.5)<<24)|(E(r/a)<<16)|(E(g/a)<<8)|E(b/a);}

}
static int[] light={0xff775d,0x30f393,0x19d2ff,0xffda48,0xc16bff,0xff8b23};
static int[] lip={0xff5748,0x01e099,0x00ccff,0xffb11c,0xc971ff,0xff7e23};
static int[] ink={0x560c2c,0x023447,0x0c1b62,0x773309,0x351056,0x712100};
static double[] comet={-36,4,42,-43,20,-13,41,-19,0,25};
static double[] bolt={3,-43,38,-43,12,-7,39,-7,-24,45,-9,9,-37,9};
static double[] star(int n,double r,double inner){
 var v=new double[n*4];for(int i=0;i<n*2;i++){double a=i*Math.PI/n,k=i%2==0?r:inner;v[i*2]=Math.Sin(a)*k;v[i*2+1]=-Math.Cos(a)*k;}return v;}
static double[] five=star(5,45,23),sun=star(4,31,14),spark=star(4,18,8.5);
static double Polygon(double x,double y,double[] v){
 bool inside=false;double best=999999;
 for(int i=0,j=v.Length-2;i<v.Length;j=i,i+=2){
  double dx=x-v[j],dy=y-v[j+1],ax=v[i]-v[j],ay=v[i+1]-v[j+1],t=Clamp((dx*ax+dy*ay)/(ax*ax+ay*ay));
  best=Math.Min(best,Sq(dx-ax*t)+Sq(dy-ay*t));
  if((v[j+1]>y)!=(v[i+1]>y)&&dx<dy*ax/ay)inside=!inside;
 }return Math.Sqrt(best)*(inside?1:-1);}
static double Mask(int id,double x,double y){
 if(id==4)return Math.Min(40-Len(x-2,y),Len(x-20,y+14)-32);
 switch(id){
  case 0:return Polygon(x,y-3,five);
  case 1:{
   double u=x*.945519-y*.325568,v=x*.325568+y*.945519;
   // Closest point on an ellipse, including the tips. Solved along a quadrant.
   double lo=0,hi=Math.PI/2,px=Math.Abs(u),py=Math.Abs(v);
   for(int i=0;i<12;i++){
    double t=(lo+hi)*.5,co=Math.Cos(t),si=Math.Sin(t);
    if((41*co-px)*41*si>(14*si-py)*14*co)lo=t;else hi=t;}
   double disk=28-Len(x,y);
   double arc=Len(41*Math.Cos(hi)-px,14*Math.Sin(hi)-py);
   double rim=4.5-arc;
   if(v<0)return Math.Max(disk,rim);
   return Math.Max(rim,Math.Min(disk,arc-12));}
  case 2:return Math.Max(25-Len(x+15,y-15),Polygon(x,y,comet));
  case 3:return Math.Max(Polygon(x+13,y-9,sun),Polygon(x-21,y+22,spark));
  default:return Polygon(x,y,bolt);
 }}
static F Shade(int id,double x,double y){
 double d=Mask(id,x,y);
 if(d < -9)return new F();
 // C. Bevel catches light at the upper left. A low, offset reflection and a chamfer
 // split the face in the same diagonal direction as the existing jewel.
 if(d<0){
  if(d< -5.5)return new F(light[id],.19*Clamp((d+9)/3.5)*Clamp(y/14)*Clamp((51-Math.Max(Math.Abs(x),Math.Abs(y)))/4));
  return new F(ink[id],.92);}
 double side=Clamp(.5+(Mask(id,x+.65,y+1)-d)*.45);
 double f=Clamp((.52*x+y+34)/80);
 var face=F.Mix(new F(0xffffff,.99),new F(light[id],.76),Clamp(f*1.15+(x+y>12?.29:-.04)));
 if(id==1 && x*.325568+y*.945519<2)face=F.Mix(face,new F(0xeeffff,1),.32);
 if(d<4.4)face=F.Mix(new F(lip[id],.88),new F(0xffffff,.995),side*.96);
 return face;
}

static int[] Symbol(int id){
 var pixels=new int[128*128];
 for(int y=12;y<116;y++)for(int x=12;x<116;x++){
  F total=new F();
  for(int b=0;b<4;b++)for(int a=0;a<4;a++)
   total+=Shade(id,x-64+(a+.5)/4,y-64+(b+.5)/4);
  pixels[128*y+x]=(total*(1.0/16)).ToPixel();
 }
 return pixels;
}

static F Linear(int argb){return new F(argb,((uint)argb>>24)/255.0);}
static F Sample(int[] slot,int x,int y){
 // Preserve the exact pixel-center mapping of the untrimmed 0.48-cell slot.
 double sx=(x+.5-256)*128/(512*.48)+63.5;
 double sy=(y+.5-256)*128/(512*.48)+63.5;
 if(sx<0 || sy<0 || sx>=127 || sy>=127)return new F();
 int i=(int)sx,j=(int)sy,p=j*128+i;
 return F.Mix(F.Mix(Linear(slot[p]),Linear(slot[p+1]),sx-i),
              F.Mix(Linear(slot[p+128]),Linear(slot[p+129]),sx-i),sy-j);
}

static void Transfer(Bitmap image,int[] pixels,bool writing){
 if(image.Width!=512||image.Height!=512)throw new InvalidDataException("Expected a 512 square.");
 var data=image.LockBits(new Rectangle(0,0,512,512),writing?ImageLockMode.WriteOnly:ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
 try{
  for(int y=0;y<512;y++){
   var row=IntPtr.Add(data.Scan0,data.Stride*y);
   if(writing)Marshal.Copy(pixels,y*512,row,512);
   else Marshal.Copy(row,pixels,y*512,512);
  }
 } finally {image.UnlockBits(data);}
}

static string PixelHash(int[] pixels){
 byte[] bytes=new byte[pixels.Length*4];
 for(int i=0;i<pixels.Length;i++){
  int p=pixels[i]; bytes[4*i]=(byte)(p>>16);bytes[4*i+1]=(byte)(p>>8);
  bytes[4*i+2]=(byte)p;bytes[4*i+3]=(byte)(p>>24);
 }
 using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
}

static void Main(string[] args){
 CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
 if(args.Length!=2 || Directory.Exists(args[1]))throw new ArgumentException("Use input folder and a new output folder.");
 string destination=Directory.CreateDirectory(args[1]).FullName;
 Console.WriteLine("CLR "+Environment.Version+" | "+Environment.OSVersion.VersionString+" | "+typeof(Bitmap).Assembly.FullName);
 Console.WriteLine("name slotRGBA sourceRGBA bakedRGBA");
 for(int id=0;id<Names.Length;id++){
  string file=Names[id]+".png";
  var gem=new int[512*512];
  using(var src=new Bitmap(Path.Combine(args[0],file),false))Transfer(src,gem,false);
  string original=PixelHash(gem);
  int[] slot=Symbol(id);
  for(int y=0;y<512;y++)for(int x=0;x<512;x++){
   F mark=Sample(slot,x,y);
   if(mark.a==0)continue; // Preserve even hidden colour bytes and low-alpha edge detail.
   int p=y*512+x;
   gem[p]=mark.Over(Linear(gem[p])).ToPixel();
  }
  using(var dst=new Bitmap(512,512,PixelFormat.Format32bppArgb)){
   Transfer(dst,gem,true);
   dst.Save(Path.Combine(destination,file),ImageFormat.Png);
  }
  Console.WriteLine(Names[id]+" "+PixelHash(slot)+" "+original+" "+PixelHash(gem));
 }
}
}
