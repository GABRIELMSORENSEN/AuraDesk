using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text;
using System.Text.RegularExpressions;
partial class Aura {
 // Read only the base texture. Never unpack paths or execute scene scripts.
 sealed class TextureEntry {public string key;public long pos;public int size;public double score;}
 static int Bound(int n,int max){if(n<0||n>max)throw new InvalidDataException();return n;}
 static string PkgName(BinaryReader r){return Encoding.UTF8.GetString(r.ReadBytes(Bound(r.ReadInt32(),4096)));}
 static int RunLength(byte[] src,ref int i,int value){
 if(value==15){int b;do{b=src[i++];value=checked(value+b);}while(b==255);}return value;
 }
 static byte[] ExpandBlock(byte[] src,int size){
 byte[] dst=new byte[Bound(size,160000000)];int i=0,j=0;
 while(i<src.Length){
 int token=src[i++],n=RunLength(src,ref i,token>>4);
 Buffer.BlockCopy(src,i,dst,j,n);i+=n;j+=n;if(i==src.Length)break;
 int d=src[i++]|src[i++]<<8;if(d==0||d>j)throw new InvalidDataException();
 n=checked(4+RunLength(src,ref i,token&15));Bound(n,size-j);
 while(n-->0){dst[j]=dst[j-d];j++;}
 }
 if(j!=size)throw new InvalidDataException();return dst;
 }
 static byte[] Blocks(byte[] src,int w,int h,int format){
 int step=src.Length==((w+3)/4)*((h+3)/4)*16?16:8;
 if(src.Length!=((w+3)/4)*((h+3)/4)*step)throw new InvalidDataException();
 var dst=new byte[w*h*4];var colors=new byte[12];int p=0;
 for(int y=0;y<h;y+=4)for(int x=0;x<w;x+=4,p+=step){
 int c=p+step-8;
 for(int a=0;a<2;a++){
 int v=BitConverter.ToUInt16(src,c+a*2);
 colors[a*3]=(byte)((v>>11)*255/31);colors[a*3+1]=(byte)(((v>>5)&63)*255/63);colors[a*3+2]=(byte)((v&31)*255/31);
 }
 bool four=step==16||BitConverter.ToUInt16(src,c)>BitConverter.ToUInt16(src,c+2);
 for(int a=0;a<3;a++){
 int v=colors[a],u=colors[a+3];colors[a+6]=(byte)(four?(2*v+u)/3:(v+u)/2);colors[a+9]=(byte)(four?(v+2*u)/3:0);
 }
 uint ids=BitConverter.ToUInt32(src,c+4);
 for(int a=0;a<16;a++,ids>>=2){
 int xx=x+a%4,yy=y+a/4;if(xx>=w||yy>=h)continue;
 int q=(yy*w+xx)*4,k=(int)(ids&3)*3;
 dst[q]=colors[k+2];dst[q+1]=colors[k+1];dst[q+2]=colors[k];int alpha=255;
 if(step==16){
 int first=src[p],second=src[p+1],code=(int)((BitConverter.ToUInt64(src,p)>>(16+a*3))&7);
 if(code==0)alpha=first;else if(code==1)alpha=second;
 else if(first>second)alpha=((8-code)*first+(code-1)*second)/7;
 else if(code<=5)alpha=((6-code)*first+(code-1)*second)/5;
 else alpha=code==6?0:255;
 }else if(!four&&k==9)alpha=0;
 dst[q+3]=(byte)alpha;
 }
 }
 return dst;
 }
 static BitmapSource BaseTexture(BinaryReader r,TextureEntry t){
 var stream=r.BaseStream;stream.Position=t.pos+18;
 int fmt=r.ReadInt32();r.ReadInt32();stream.Position+=8;
 int width=Bound(r.ReadInt32(),16384),height=Bound(r.ReadInt32(),16384);
 stream.Position=t.pos+46;
 string ver=Encoding.ASCII.GetString(r.ReadBytes(9)).TrimEnd('\0');
 bool simple=ver=="TEXB0001";
 if(!simple&&ver!="TEXB0002"&&ver!="TEXB0003"&&ver!="TEXB0004")return null;
 if(r.ReadInt32()!=1)return null;
 int embedded=simple||ver=="TEXB0002"?-1:r.ReadInt32();
 if(ver=="TEXB0004"&&r.ReadInt32()!=0)return null;
 r.ReadInt32();
 int w=Bound(r.ReadInt32(),16384),h=Bound(r.ReadInt32(),16384);
 Bound(w*h,40000000);if(width<1||height<1||width>w||height>h)return null;
 int compressed=simple?0:r.ReadInt32(),raw=simple?0:r.ReadInt32(),length=Bound(r.ReadInt32(),160000000);
 if(stream.Position+length>t.pos+t.size)return null;
 byte[] data=r.ReadBytes(length);if(compressed==1)data=ExpandBlock(data,raw);
 BitmapSource img;
 if(embedded>=0){
 using(var ms=new MemoryStream(data)){
 var dec=BitmapDecoder.Create(ms,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);img=dec.Frames[0];
 if(img.PixelWidth!=w||img.PixelHeight!=h)return null;
 }
 }else{
 if(fmt==0&&data.Length==w*h*4){
 for(int p=0;p<data.Length;p+=4){byte tmp=data[p];data[p]=data[p+2];data[p+2]=tmp;}
 }else if(fmt==4||fmt==6)data=Blocks(data,w,h,fmt);else return null;
 img=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,data,w*4);
 }
 if(width!=w||height!=h)img=new CroppedBitmap(img,new System.Windows.Int32Rect(0,0,width,height));
 img.Freeze();return img;
 }
 static object Field(Dictionary<string,object> obj,string key){
 object v;if(!obj.TryGetValue(key,out v))return null;
 var map=v as Dictionary<string,object>;
 if(map!=null)map.TryGetValue("value",out v);
 return v;
 }
 static double Num(object value,double fallback){
 double v;var culture=System.Globalization.CultureInfo.InvariantCulture;
 return double.TryParse(Convert.ToString(value,culture),System.Globalization.NumberStyles.Float,culture,out v)&&Math.Abs(v)<100000?v:fallback;
 }
 static double Axis(Dictionary<string,object> obj,string key,int index,double fallback){
 var tokens=Convert.ToString(Field(obj,key)).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
 return index<tokens.Length?Num(tokens[index],fallback):fallback;
 }
 // Project the author's UVs onto the model in its saved rest pose.
 static BitmapSource Puppet(BinaryReader r,TextureEntry model,BitmapSource src,out System.Windows.Rect bounds){
 bounds=System.Windows.Rect.Empty;
 if(model==null||model.size<128||model.size>16000000)return null;
 r.BaseStream.Position=model.pos;
 var bytes=r.ReadBytes(model.size);
 int off=Array.IndexOf(bytes,(byte)15,9);
 while(off>=0&&off<512&&BitConverter.ToUInt32(bytes,off)!=0x0180000f)off=Array.IndexOf(bytes,(byte)15,off+1);
 if(off<0||off>=512)return null;
 int len=BitConverter.ToInt32(bytes,off+4),n=len/80;off+=8;
 if(len%80!=0||n<3||n>65535||off+len+4>bytes.Length)return null;
 int size=BitConverter.ToInt32(bytes,off+len);
 if(size<=0||size>900000||size%6!=0||off+len+4+size>bytes.Length)return null;
 double[] x=new double[n],y=new double[n],u=new double[n],v=new double[n];
 int sw=src.PixelWidth,sh=src.PixelHeight;
 for(int i=0;i<n;i++){
 int pos=off+i*80;
 x[i]=BitConverter.ToSingle(bytes,pos);y[i]=-BitConverter.ToSingle(bytes,pos+4);
 u[i]=BitConverter.ToSingle(bytes,pos+72)*sw;v[i]=BitConverter.ToSingle(bytes,pos+76)*sh;
 if(!(Math.Abs(x[i])<32000&&Math.Abs(y[i])<32000&&Math.Abs(u[i])<sw*2&&Math.Abs(v[i])<sh*2))return null;
 }
 double left=Math.Floor(x.Min()),top=Math.Floor(y.Min());
 int w=(int)(Math.Ceiling(x.Max())-left),h=(int)(Math.Ceiling(y.Max())-top);
 if(w<1||h<1||(long)w*h>36000000)return null;
 bounds=new System.Windows.Rect(left,top,w,h);
 for(int i=0;i<n;i++){x[i]-=left;y[i]-=top;}
 var data=new int[sw*sh];var output=new int[w*h];
 new FormatConvertedBitmap(src,PixelFormats.Pbgra32,null,0).CopyPixels(data,sw*4,0);
 long work=0;
 for(int p=off+len+4;p<off+len+4+size;p+=6){
 int a=BitConverter.ToUInt16(bytes,p),b=BitConverter.ToUInt16(bytes,p+2),c=BitConverter.ToUInt16(bytes,p+4);
 if(a>=n||b>=n||c>=n)return null;
 double dx=x[b]-x[a],dy=y[b]-y[a],ex=x[c]-x[a],ey=y[c]-y[a],det=dx*ey-dy*ex;
 if(Math.Abs(det)<0.00001)continue;
 int x0=(int)Math.Min(x[a],Math.Min(x[b],x[c])),x1=(int)Math.Ceiling(Math.Max(x[a],Math.Max(x[b],x[c])));
 int y0=(int)Math.Min(y[a],Math.Min(y[b],y[c])),y1=(int)Math.Ceiling(Math.Max(y[a],Math.Max(y[b],y[c])));
 work+=(x1-x0)*(long)(y1-y0);if(work>220000000)return null;
 for(int j=y0;j<y1;j++)for(int i=x0;i<x1;i++){
 double px=i+.5-x[a],py=j+.5-y[a],s=(px*ey-py*ex)/det,t=(py*dx-px*dy)/det;
 if(s<-.000001||t<-.000001||s+t>1.000001)continue;
 int col=(int)(u[a]+s*(u[b]-u[a])+t*(u[c]-u[a])),row=(int)(v[a]+s*(v[b]-v[a])+t*(v[c]-v[a]));
 if(col>=0&&row>=0&&col<sw&&row<sh)output[j*w+i]=data[row*sw+col];
 }
 }
 var image=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,output,w*4);image.Freeze();return image;
 }
 static BitmapSource VideoFrame(BinaryReader reader,TextureEntry part){
 var ff=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WinGet\Links\ffmpeg.exe");
 if(!File.Exists(ff))return null;
 var stream=reader.BaseStream;stream.Position=part.pos+46;
 string version=Encoding.ASCII.GetString(reader.ReadBytes(8));
 if(version!="TEXB0003"&&version!="TEXB0004")return null;
 stream.Position=part.pos+(version=="TEXB0003"?83:87);
 int length=reader.ReadInt32();
 if(length<32||length>256000000||stream.Position+length>part.pos+part.size)return null;
 var tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".mp4");
 try{
 using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write)){
 var buffer=new byte[65536];
 while(length>0){int count=stream.Read(buffer,0,Math.Min(length,buffer.Length));if(count==0)return null;output.Write(buffer,0,count);length-=count;}
 }
 var args=@"-nostdin -loglevel error -protocol_whitelist file -threads 2 -i """+tmp+@""" -frames:v 1 -an -threads 1 -f image2pipe -vcodec png -";
 using(var proc=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ff,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true}))
 using(var result=new MemoryStream()){
 proc.StandardOutput.BaseStream.CopyTo(result);proc.WaitForExit();if(proc.ExitCode!=0||result.Length==0)return null;
 result.Position=0;var pic=BitmapFrame.Create(result,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);pic.Freeze();return pic;
 }
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static BitmapSource Layers(BinaryReader r,List<TextureEntry> parts,Dictionary<string,object>[] objects,Func<string,string> json,int width,int height,HashSet<string> backgrounds){
 if(width<1||height<1||width>16384||height>16384||(long)width*height>36000000)return null;
 var layers=new List<Tuple<TextureEntry,Dictionary<string,object>>>();
 var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 foreach(var obj in objects){
 var name=Field(obj,"image") as string;
 if(string.IsNullOrEmpty(name)||name.StartsWith("models/workshop/")||name.StartsWith("models/util/")||Equals(Field(obj,"visible"),false)||Num(Field(obj,"alpha"),1)<=0)continue;
 string mat=Regex.Match(json(name),@"""material""\s*:\s*""([^""]+)""").Groups[1].Value;
 var tex=Regex.Match(json(mat),@"""textures""\s*:\s*\[\s*""([^""]+)""").Groups[1].Value;
 if(tex==""||Regex.IsMatch(tex,@"(mask|normal|noise|depth|^workshop/)",RegexOptions.IgnoreCase))continue;
 var t=parts.FirstOrDefault(x=>string.Equals(x.key,"materials/"+tex+".tex",StringComparison.OrdinalIgnoreCase));
 if(t==null||t.size<90||!used.Add(t.key))continue;
 r.BaseStream.Position=t.pos+22;int flags=r.ReadInt32();
 bool video=(flags&32)!=0;
 if(!video&&(flags&4)!=0)continue;
 if(Axis(obj,"size",0,0)==width&&Axis(obj,"size",1,0)==height)backgrounds.Add(t.key);
 layers.Add(Tuple.Create(t,obj));
 }
 if(layers.Count==0||layers.Count>128)return null;
 if(layers.Count==1){
 var first=layers[0];backgrounds.Add(first.Item1.key);
 if(Axis(first.Item2,"size",0,0)==width&&Axis(first.Item2,"size",1,0)==height&&!json(Convert.ToString(first.Item2["image"])).Contains("\"puppet\""))return null;
 }
 var visual=new DrawingVisual();int drawn=0;long budget=0;
 var ancestors=objects.Where(x=>x.ContainsKey("id")).GroupBy(x=>Convert.ToString(x["id"])).ToDictionary(g=>g.Key,g=>g.First());
 using(var dc=visual.RenderOpen()){
 foreach(var layer in layers){
 var obj=layer.Item2;double sx=Axis(obj,"scale",0,1),sy=Axis(obj,"scale",1,1);
 double x=Axis(obj,"origin",0,width/2.0),y=Axis(obj,"origin",1,height/2.0);
 var node=obj;
 for(int level=0;level<12&&node.ContainsKey("parent");level++){
 if(!ancestors.TryGetValue(Convert.ToString(node["parent"]),out node))break;
 double ax=Axis(node,"scale",0,1),ay=Axis(node,"scale",1,1);
 x=x*ax+Axis(node,"origin",0,width/2.0);y=y*ay+Axis(node,"origin",1,height/2.0);sx*=ax;sy*=ay;
 }
 if(Math.Abs(sx)>30||Math.Abs(sy)>30||sx==0||sy==0)continue;
 BitmapSource image;
 r.BaseStream.Position=layer.Item1.pos+22;
 if((r.ReadInt32()&32)!=0){image=VideoFrame(r,layer.Item1);if(image==null)throw new NotSupportedException();}
 else try{image=BaseTexture(r,layer.Item1);}catch{continue;}
 if(image==null)continue;
 budget+=(long)image.PixelWidth*image.PixelHeight;if(budget>66000000)break;
 double w=Axis(obj,"size",0,image.PixelWidth),h=Axis(obj,"size",1,image.PixelHeight);if(w<=0||h<=0)continue;
 dc.PushTransform(new TranslateTransform(x,height-y));
 dc.PushTransform(new RotateTransform(-Axis(obj,"angles",2,0)*180/Math.PI));
 dc.PushTransform(new ScaleTransform(sx,sy));
 dc.PushOpacity(Math.Max(0,Math.Min(1,Num(Field(obj,"alpha"),1))));
 var rect=new System.Windows.Rect(-w/2,-h/2,w,h);
 var modelName=Regex.Match(json(Convert.ToString(obj["image"])),@"""puppet""\s*:\s*""([^""]+)""").Groups[1].Value;
 if(modelName!=""){
 System.Windows.Rect box;
 var puppet=Puppet(r,parts.FirstOrDefault(t=>t.key==modelName),image,out box);
 if(puppet!=null){image=puppet;rect=box;}
 }
 dc.DrawImage(image,rect);drawn++;
 dc.Pop();dc.Pop();dc.Pop();dc.Pop();
 }
 }
 if(drawn<1)return null;
 var result=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
 result.Render(visual);result.Freeze();return result;
 }
 static BitmapSource PackageImage(string path){
 using(var r=new BinaryReader(File.OpenRead(path))){
 if(!PkgName(r).StartsWith("PKGV"))return null;
 var parts=new List<TextureEntry>();int count=Bound(r.ReadInt32(),50000);
 for(int i=0;i<count;i++){
 var t=new TextureEntry{key=PkgName(r),pos=r.ReadUInt32(),size=Bound(r.ReadInt32(),int.MaxValue)};
 parts.Add(t);
 }
 var s=r.BaseStream;long start=s.Position;
 foreach(var t in parts){t.pos+=start;if(t.pos+t.size>s.Length)return null;}
 // Prefer the texture referenced by a full-canvas scene object over shader maps.
 var backgrounds=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 try{
 Func<string,string> json=name=>{
 var part=parts.FirstOrDefault(x=>string.Equals(x.key,name,StringComparison.OrdinalIgnoreCase));
 if(part==null||part.size>2000000)return "";
 s.Position=part.pos;return Encoding.UTF8.GetString(r.ReadBytes(part.size));};
 var data=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string,object>>(json("scene.json"));
 var general=(Dictionary<string,object>)data["general"];
 var canvas=(Dictionary<string,object>)general["orthogonalprojection"];
 int cw=Convert.ToInt32(canvas["width"]),ch=Convert.ToInt32(canvas["height"]);
 var objects=((System.Collections.IEnumerable)data["objects"]).OfType<Dictionary<string,object>>().Take(256).ToArray();
 var composite=Layers(r,parts,objects,json,cw,ch,backgrounds);
 if(composite!=null)return composite;
 }catch(NotSupportedException){return null;}catch(Exception){}
 var candidates=new List<TextureEntry>();
 foreach(var t in parts){
 if(!t.key.EndsWith(".tex",StringComparison.OrdinalIgnoreCase)||t.size<90)continue;
 s.Position=t.pos;if(Encoding.ASCII.GetString(r.ReadBytes(4))!="TEXV")continue;
 s.Position=t.pos+18;int fmt=r.ReadInt32();if((r.ReadInt32()&4)!=0)continue;if(fmt!=0&&fmt!=4&&fmt!=6)continue;
 s.Position=t.pos+34;int width=r.ReadInt32(),height=r.ReadInt32();
 if(width<192||height<128||width>16384||height>16384)continue;
 string key=t.key.ToLowerInvariant();
 if(Regex.IsMatch(key,@"(normal|mask|depth|noise|/workshop/|/presets/|/effects/|_n\.tex)"))continue;
 t.score=(double)width*height*Math.Min(1.0,0.35+t.size/(double)(width*height));
 if(Regex.IsMatch(key,@"(background|背景|/bg[ ._0-9])"))t.score*=1.6;
 if(!backgrounds.Contains(key))continue;
 candidates.Add(t);
 }
 foreach(var t in candidates.OrderByDescending(v=>v.score).Take(8)){
 try{var image=BaseTexture(r,t);if(image!=null)return image;}catch(Exception){}
 }
 return null;
 }}
 static string FindEmbedded(string pkg,string id){
 if(!Regex.IsMatch(id,@"^\d{5,18}$"))return null;
 using(var r=new BinaryReader(File.OpenRead(pkg))){
 if(!PkgName(r).StartsWith("PKGV"))return null;
 int count=Bound(r.ReadInt32(),50000);
 var parts=new List<TextureEntry>();
 for(int i=0;i<count;i++)parts.Add(new TextureEntry{key=PkgName(r),pos=r.ReadUInt32(),size=Bound(r.ReadInt32(),int.MaxValue)});
 var s=r.BaseStream;long start=s.Position;
 TextureEntry candidate=null;
 foreach(var t in parts.Where(x=>x.key.EndsWith(".tex")&&x.size>=100).OrderByDescending(x=>x.size)){
 t.pos+=start;if(t.pos+t.size>s.Length)return null;
 s.Position=t.pos+22;int flags=r.ReadInt32();s.Position+=8;int width=r.ReadInt32(),height=r.ReadInt32();
 if(width<192||height<128||t.key.Contains("/masks/"))continue;
 if((flags&32)==0)return null;
 s.Position=t.pos+46;string ver=Encoding.ASCII.GetString(r.ReadBytes(8));if(ver!="TEXB0003"&&ver!="TEXB0004")continue;
 s.Position=t.pos+(ver=="TEXB0003"?83:87);
 int size=r.ReadInt32();if(size<32||size>t.size-(s.Position-t.pos)||size>128000000)continue;
 long pos=s.Position;s.Position+=4;
 if(candidate==null&&Encoding.ASCII.GetString(r.ReadBytes(4))=="ftyp")candidate=new TextureEntry{pos=pos,size=size};
 }
 if(candidate==null)return null;
 var dir=Path.Combine(home,"SceneVideo");Directory.CreateDirectory(dir);
 var path=Path.Combine(dir,id+"-"+File.GetLastWriteTimeUtc(pkg).Ticks+".mp4");
 if(!File.Exists(path)){
 s.Position=candidate.pos;
 var bytes=r.ReadBytes(candidate.size);if(bytes.Length!=candidate.size)return null;
 using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write))file.Write(bytes,0,bytes.Length);
 }
 return new FileInfo(path).Length==candidate.size?path:null;
 }}
 static BitmapSource SceneImage(Item it){
 var path=Path.Combine(Path.GetDirectoryName(it.project),"scene.pkg");
 try{return PackageImage(path);}catch{return null;}
 }
 static void SaveScene(Item it){
 var dialog=new Microsoft.Win32.SaveFileDialog{FileName="Fundo "+WorkshopId(it)+".png",Filter="Fundo da cena|*.png",OverwritePrompt=true};
 if(dialog.ShowDialog()!=true)return;
 var image=SceneImage(it);if(image==null)throw new Exception("Fundo indisponível neste pacote.");
 var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));using(var output=File.Create(dialog.FileName))enc.Save(output);
 }
}
