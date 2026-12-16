using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Aura {
 static Color WheelColor(double hue,double s,double v){
  double t=hue*6,f=t-Math.Floor(t),a=v*(1-s),b=v*(1-s*f),d=v*(1-s*(1-f));
  switch((int)t%6){
   case 0:return Color.FromScRgb(1,Linear(v),Linear(d),Linear(a));
   case 1:return Color.FromScRgb(1,Linear(b),Linear(v),Linear(a));
   case 2:return Color.FromScRgb(1,Linear(a),Linear(v),Linear(d));
   case 3:return Color.FromScRgb(1,Linear(a),Linear(b),Linear(v));
   case 4:return Color.FromScRgb(1,Linear(d),Linear(a),Linear(v));
   default:return Color.FromScRgb(1,Linear(v),Linear(a),Linear(b));
  }
 }
 static float Linear(double x){return (float)(x<=.04045?x/12.92:Math.Pow((x+.055)/1.055,2.4));}
 static string BackupPath(string path){
  using(var hash=System.Security.Cryptography.SHA256.Create()){
   string id=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(path.ToLowerInvariant()))).Replace("-","");
   return Path.Combine(home,"RainmeterBackup",id+".ini");
  }
 }
 static void TintSkin(string path,string rgba){
  var raw=File.ReadAllBytes(path);
  Encoding codec=new UTF8Encoding(false,true);
  if(raw.Length>=2&&raw[0]==255&&raw[1]==254)codec=Encoding.Unicode;
  else if(raw.Length>=2&&raw[0]==254&&raw[1]==255)codec=Encoding.BigEndianUnicode;
  string text;
  try{text=codec.GetString(raw);}catch(DecoderFallbackException){codec=Encoding.Default;text=codec.GetString(raw);}
  string next=Regex.Replace(text,@"(?im)^([ \t]*(?:FontColor|Color|TextColor|ImageTint)[ \t]*=[ \t]*)[^\r\n]*",m=>m.Groups[1].Value+rgba);
  next=Regex.Replace(next,@"(?im)^([ \t]*Shape\d*[ \t]*=[^\r\n]*)$",m=>Regex.Replace(m.Value,@"(?i)((?:StrokeColor|Fill[\t ]+Color)[ \t]+)(#[^|#]+#|[\d ,]+)(?=\s*(\||$))",n=>n.Groups[2].Value.Trim().EndsWith(",0")&&n.Groups[2].Value.Split(',').Length==4?n.Value:n.Groups[1].Value+rgba));
  if(next==text)throw new InvalidOperationException("A skin não tem cores editáveis no arquivo principal.");
  string backup=BackupPath(path);Directory.CreateDirectory(Path.GetDirectoryName(backup));
  if(!File.Exists(backup))File.Copy(path,backup);
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  File.WriteAllBytes(tmp,codec.GetBytes(next));File.Replace(tmp,path,null);
 }
 void ChooseTint(ScreenPage owner,string path,Action changed,Action<string,int> selected=null){
  StackPanel panel;var dlg=Dialog(selected==null?"Cores do widget":"Cor do wallpaper",410,580,out panel);
  var board=Add(panel,new Canvas{Width=250,Height=250},0,10);
  byte[] pixels=new byte[250*250*4];
  for(int i=0;i<62500;i++){
   double x=i%250-125,y=i/250-125,s=Math.Sqrt(x*x+y*y)/124;
   if(s>1)continue;
   var color=WheelColor((Math.Atan2(y,x)/(2*Math.PI)+1)%1,s,1);
   pixels[i*4]=color.B;pixels[i*4+1]=color.G;pixels[i*4+2]=color.R;pixels[i*4+3]=255;
  }
  var wheel=Add(board,new Image{Width=250,Height=250,Source=BitmapSource.Create(250,250,96,96,PixelFormats.Bgra32,null,pixels,1000)});
  var dot=Add(board,new System.Windows.Shapes.Ellipse{Width=16,Height=16,Stroke=Brushes.White,StrokeThickness=2,Fill=Brushes.Black,IsHitTestVisible=false});
  var sample=Add(panel,new Border{Height=34,CornerRadius=new CornerRadius(8)},0,6);
  var value=Add(panel,Label("",13,"#ffffff"),0,6);
  Add(panel,Label("Brilho",13,dim),0,5);
  var light=Add(panel,new Slider{Minimum=0,Maximum=1,Value=1});
  Add(panel,Label("Opacidade",13,dim),0,5);
  var alpha=Add(panel,new Slider{Minimum=.05,Maximum=1,Value=selected==null?1:.18});
  double h=0,sat=0;string rgba="";
  Action update=()=>{
   Color c=WheelColor(h,sat,light.Value);c.A=(byte)Math.Round(alpha.Value*255);
   sample.Background=new SolidColorBrush(c);wheel.Opacity=light.Value;
   Canvas.SetLeft(dot,117+Math.Cos(h*2*Math.PI)*sat*124);Canvas.SetTop(dot,117+Math.Sin(h*2*Math.PI)*sat*124);
   rgba=String.Format("{0},{1},{2},{3}",c.R,c.G,c.B,c.A);
   value.Text=String.Format("#{0:X2}{1:X2}{2:X2}     •     {3:P0}",c.R,c.G,c.B,alpha.Value);
  };
  Action<Point> move=p=>{double x=p.X-125,y=p.Y-125;h=(Math.Atan2(y,x)/(Math.PI*2)+1)%1;sat=Math.Min(1,Math.Sqrt(x*x+y*y)/124);update();};
  board.Background=Brushes.Transparent;
  board.MouseLeftButtonDown+=(a,e)=>{board.CaptureMouse();move(e.GetPosition(board));};
  board.MouseMove+=(a,e)=>{if(board.IsMouseCaptured)move(e.GetPosition(board));};
  board.MouseLeftButtonUp+=delegate{board.ReleaseMouseCapture();};
  light.ValueChanged+=delegate{update();};alpha.ValueChanged+=delegate{update();};update();
  var buttons=Add(panel,Row(),0,16);
  Add(buttons,Button("Usar cor",()=>{if(selected!=null)selected(value.Text.Substring(0,7),(int)Math.Round(alpha.Value*100));else{TintSkin(path,rgba);changed();}dlg.Close();},true));
  var restore=Add(buttons,Button("Restaurar",()=>{File.Copy(BackupPath(path),path,true);changed();dlg.Close();}),6);
  if(selected==null)restore.IsEnabled=File.Exists(BackupPath(path));else restore.Visibility=Visibility.Collapsed;
  Add(buttons,Button("Cancelar",()=>dlg.Close()),6);dlg.Push();
 }
}
