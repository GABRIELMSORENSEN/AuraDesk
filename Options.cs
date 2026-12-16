using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text.RegularExpressions;
using System.Net;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

partial class Aura {
 string ttb=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Packages\28017CharlesMilette.TranslucentTB_v826wp6bftszj\RoamingState\settings.json");
 string oldBar=Path.Combine(home,"ttb-original.json");
 bool Bar(bool transparent){
 if(!File.Exists(ttb))return !transparent;
 string json=File.ReadAllText(ttb),updated=json;
 if(transparent){
 if(!File.Exists(oldBar))File.Copy(ttb,oldBar);
 updated=Regex.Replace(json,@"""accent""\s*:\s*""\w+""","\"accent\": \"clear\"");
 updated=Regex.Replace(updated,@"""color""\s*:\s*""#[a-fA-F0-9]{6,8}""","\"color\": \"#00000000\"");
 updated=Regex.Replace(updated,@"""show_line""\s*:\s*true","\"show_line\": false");
 updated=Regex.Replace(updated,@"""enabled""\s*:\s*false","\"enabled\": true");
 }else if(File.Exists(oldBar))updated=File.ReadAllText(oldBar);
 else return true;
 // TranslucentTB watches settings.json. Replace it atomically to avoid a partial reload.
 if(updated!=json){
 var temp=ttb+"."+Guid.NewGuid().ToString("N")+".tmp";
 try{
 File.WriteAllText(temp,updated);
 File.Replace(temp,ttb,null);
 }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 if(transparent&&!Process.GetProcessesByName("TranslucentTB").Any())
 Process.Start("explorer.exe",@"shell:AppsFolder\28017CharlesMilette.TranslucentTB_v826wp6bftszj!TranslucentTB");
 if(!transparent&&File.Exists(oldBar))File.Delete(oldBar);
 return true;
 }
 sealed class ScreenPage {
 readonly Aura app;readonly StackPanel panel;
 object previous;ScreenPage parent;
 public double Width,Height;
 public event Action Closed,Loaded;
 public bool IsVisible{get{return app.pageTop==this;}}
 public ScreenPage(Aura host,StackPanel body,int width,int height){app=host;panel=body;Width=width;Height=height;}
 public void Push(){
 previous=app.Content;parent=app.pageTop;app.pageTop=this;
 app.browsing=true;app.ClearHero();
 panel.Width=Width-46;
 app.Content=new Viewbox{Child=panel,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly};
 if(Loaded!=null)Loaded();
 }
 public void Close(){
 if(!IsVisible)return;
 app.pageTop=parent;app.Content=previous;previous=null;
 if(Closed!=null)Closed();
 app.browsing=parent!=null;
 if(parent==null)app.QueueHero();
 }
 }
 ScreenPage pageTop;
 ScreenPage Dialog(string name,int width,int height,out StackPanel content){
 content=new StackPanel{Margin=new Thickness(23)};
 var screen=new ScreenPage(this,content,width,height);
 var header=Add(content,Row());
 Add(header,Button("‹  Voltar",screen.Close));
 Add(header,Label(name,21,"#FFFFFF"),14).Width=width-188;
 return screen;
 }
 sealed class GifReader : IDisposable {
 readonly MemoryStream input;
 readonly System.Drawing.Image gif;
 readonly System.Drawing.Bitmap buffer;
 readonly WriteableBitmap output;
 readonly byte[] delays;readonly int count;
 int frame;
 public GifReader(byte[] data){
 input=new MemoryStream(data);
 gif=System.Drawing.Image.FromStream(input);
 count=gif.GetFrameCount(System.Drawing.Imaging.FrameDimension.Time);
 if(count<2||gif.Width*(long)gif.Height>33554432){Dispose();throw new InvalidDataException();}
 try{delays=gif.GetPropertyItem(0x5100).Value;}catch{delays=new byte[0];}
 buffer=new System.Drawing.Bitmap(gif.Width,gif.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 output=new WriteableBitmap(gif.Width,gif.Height,96,96,PixelFormats.Pbgra32,null);
 }
 public int Next(Image target){
 gif.SelectActiveFrame(System.Drawing.Imaging.FrameDimension.Time,frame);
 using(var graphics=System.Drawing.Graphics.FromImage(buffer)){
 graphics.Clear(System.Drawing.Color.Transparent);graphics.DrawImageUnscaled(gif,0,0);}
 var bits=buffer.LockBits(new System.Drawing.Rectangle(0,0,buffer.Width,buffer.Height),System.Drawing.Imaging.ImageLockMode.ReadOnly,buffer.PixelFormat);
 try{output.WritePixels(new Int32Rect(0,0,buffer.Width,buffer.Height),bits.Scan0,bits.Stride*buffer.Height,bits.Stride);}
 finally{buffer.UnlockBits(bits);}
 target.Source=output;
 int ms=delays.Length>=frame*4+4?BitConverter.ToInt32(delays,frame*4)*10:100;
 frame=(frame+1)%count;return Math.Max(20,ms);
 }
 public void Dispose(){if(buffer!=null)buffer.Dispose();if(gif!=null)gif.Dispose();input.Dispose();}
 }
 static Action Animated(Image image,byte[] data){
 if(data==null||data.Length<6||data[0]!=71||data[1]!=73||data[2]!=70)return null;
 try{
 var gif=new GifReader(data);var clock=new DispatcherTimer();bool done=false;
 Action stop=()=>{if(done)return;done=true;clock.Stop();gif.Dispose();};
 Action frame=()=>{if(!done)try{clock.Interval=TimeSpan.FromMilliseconds(gif.Next(image));}catch{stop();}};
 clock.Tick+=delegate{if(image.IsVisible)frame();};frame();if(!done)clock.Start();return stop;
 }catch{return null;}}
 static Action AnimateFile(Image image,string file){
 try{if(File.Exists(file)&&file.EndsWith(".gif",StringComparison.OrdinalIgnoreCase))return Animated(image,File.ReadAllBytes(file));}catch{}return null;}
 static void ExportOriginal(Item item){
 if(item!=null&&item.kind=="Cena"){SaveScene(item);return;}
 if(item!=null&&IsWorkshopCover(item.file))throw new Exception("Esta é uma capa. Baixe o projeto original na Oficina.");
 if(item==null||!File.Exists(item.file)||item.kind=="Web"||item.kind=="HTML"||item.kind=="Cena")throw new Exception("Selecione um vídeo, uma foto ou um GIF original.");
 var dialog=new Microsoft.Win32.SaveFileDialog{FileName=Path.GetFileName(item.file),Filter="Arquivo original|*"+Path.GetExtension(item.file),OverwritePrompt=true};
 if(dialog.ShowDialog()!=true)return;
 if(string.Equals(item.file,dialog.FileName,StringComparison.OrdinalIgnoreCase))return;
 File.Copy(item.file,dialog.FileName,true);
 }
 void Volume(){if(player!=null){player.Volume=pref.volume/100.0;player.IsMuted=pref.mute||pref.volume==0||pref.quiet&&covered;}}
 bool covered;
 static string PlaybackLabel(MediaElement player){
 return player.Source!=null&&player.Source.IsFile&&string.Equals(Path.GetDirectoryName(player.Source.LocalPath),Path.Combine(home,"Playback"),StringComparison.OrdinalIgnoreCase)?"Cópia compatível":"Original";
 }
 static string CompatiblePath(Item it){
 string k=it.file+"|"+File.GetLastWriteTimeUtc(it.file).Ticks;
 using(var sha=System.Security.Cryptography.SHA256.Create())
 return Path.Combine(home,"Playback",BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(k))).Replace("-","")+".mp4");
 }
 static string PlaybackPath(Item it){
 var path=CompatiblePath(it);return File.Exists(path)?path:it.file;
 }
 static readonly System.Threading.SemaphoreSlim conversion=new System.Threading.SemaphoreSlim(1);
 static async Task<bool> Compatible(MediaElement video,Item it,Func<bool> live,Action<string> message){
 if(!live()||video.Source==null||!string.Equals(video.Source.LocalPath,it.file,StringComparison.OrdinalIgnoreCase))return false;
 video.Close();message("Preparando reprodução compatível na resolução original…");
 await conversion.WaitAsync();
 try{
 if(!live())return true;
 string path=CompatiblePath(it);
 if(!File.Exists(path)){
 bool ok=await Task.Run(()=>{
 var ff=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WinGet\Links\ffmpeg.exe");
 if(!File.Exists(ff))return false;
 string folder=Path.GetDirectoryName(path);Directory.CreateDirectory(folder);
 string temp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".part.mp4");
 try{
 var drive=new DriveInfo(Path.GetPathRoot(path));
 if(drive.AvailableFreeSpace<1700000000)return false;
 string args=@"-nostdin -loglevel error -protocol_whitelist file -threads 3 -i """+it.file+@""" -map 0:v:0 -map 0:a:0? -c:v libx264 -threads 3 -preset veryfast -crf 14 -pix_fmt yuv420p -c:a aac -b:a 192k """+temp+@"""";
 using(var proc=Process.Start(new ProcessStartInfo(ff,args){CreateNoWindow=true,UseShellExecute=false})){
 while(!proc.WaitForExit(1500)){
 var info=new FileInfo(temp);
 if(drive.AvailableFreeSpace<600000000||(info.Exists&&info.Length>1073741824)){proc.Kill();proc.WaitForExit();return false;}
 }
 if(proc.ExitCode!=0||!File.Exists(temp)||new FileInfo(temp).Length==0)return false;
 }
 File.Move(temp,path);
 foreach(var old in new DirectoryInfo(folder).GetFiles("*.mp4").Where(x=>Regex.IsMatch(x.Name,@"^[A-F0-9]{64}\.mp4$")&&x.FullName!=path).OrderByDescending(x=>x.LastWriteTimeUtc).Skip(2))try{old.Delete();}catch(IOException){}
 return true;
 }finally{if(File.Exists(temp))File.Delete(temp);}
 });
 if(!ok)return false;
 }
 if(live()){video.Source=new Uri(path);video.Play();}
 return true;
 }catch{return false;}finally{conversion.Release();}
 }
 static readonly string[] fitNames={"Preencher","Ajustar","Esticar"};
 static readonly string[] fitHints={"Preenche a tela e corta as bordas que sobram.","Mostra tudo sem cortes. Pode deixar barras nas laterais ou em cima e embaixo.","Ocupa toda a tela sem cortes, alterando as proporções."};
 static readonly System.Threading.SemaphoreSlim imageJobs=new System.Threading.SemaphoreSlim(2);
 static readonly Dictionary<string,BitmapSource> tileCache=new Dictionary<string,BitmapSource>();
 static BitmapSource OriginalTile(Item it){
 if(it.kind!="Cena"&&it.kind!="Vídeo")return Thumb(it.cover,464);
 if(it.kind=="Vídeo"&&File.Exists(it.cover)){var preview=Thumb(it.cover,464);if(preview!=null)return preview;}
 string media=it.kind=="Cena"?Path.Combine(Path.GetDirectoryName(it.file),"scene.pkg"):it.file;
 string key=media+"|"+File.GetLastWriteTimeUtc(media).Ticks;
 BitmapSource pic;
 lock(tileCache)if(tileCache.TryGetValue(key,out pic))return pic;
 if(it.kind=="Cena"){
 var src=SceneImage(it);if(src==null)return null;
 double scale=Math.Min(1,464.0/Math.Max(src.PixelWidth,src.PixelHeight));
 var scaled=new TransformedBitmap(src,new ScaleTransform(scale,scale));
 var copy=new WriteableBitmap(scaled);copy.Freeze();pic=copy;
 }else{
 string ff=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WinGet\Links\ffmpeg.exe");
 if(!File.Exists(ff))return null;
 string args=@"-nostdin -loglevel error -threads 1 -protocol_whitelist file -ss 0.2 -i """+media+@""" -an -frames:v 1 -vf scale=464:464:force_original_aspect_ratio=decrease -threads 1 -f image2pipe -vcodec png -";
 using(var proc=Process.Start(new ProcessStartInfo(ff,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true}))
 using(var ms=new MemoryStream()){
 proc.StandardOutput.BaseStream.CopyTo(ms);proc.WaitForExit();if(proc.ExitCode!=0||ms.Length==0)return null;
 ms.Position=0;pic=BitmapFrame.Create(ms,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);pic.Freeze();
 }}
 lock(tileCache){if(tileCache.Count>=48)tileCache.Clear();tileCache[key]=pic;}
 return pic;
 }
 static async Task<BitmapSource> TileAsync(Item it,Image target){
 await imageJobs.WaitAsync();
 try{if(!target.IsLoaded)return null;return await Task.Run(()=>OriginalTile(it));}
 catch{return null;}finally{imageJobs.Release();}
 }
 static async void LoadTile(Image target,Item it){
 if(target.Source==null)target.Source=await TileAsync(it,target);
 if(target.Source==null&&it.kind=="Cena"&&target.Parent is Grid){
 var parent=(Grid)target.Parent;
 if(parent.Children.OfType<TextBlock>().Any())return;
 var message=Label("Sem prévia",11,dim);message.HorizontalAlignment=HorizontalAlignment.Center;message.VerticalAlignment=VerticalAlignment.Top;message.Margin=new Thickness(0,24,0,0);parent.Children.Add(message);
 }
 }
 void Settings(){
 StackPanel box;var w=Dialog("Desempenho e áudio",505,650,out box);
 var target=current??active;
 bool canFit=target!=null&&target.kind!="Web"&&target.kind!="HTML";
 Add(box,Label("ENQUADRAMENTO",11,accent),0,15);
 var frameRow=Add(box,Row(),0,7);
 var mode=Add(frameRow,new ComboBox{ItemsSource=fitNames,SelectedIndex=canFit?StyleFor(target).fit:1,IsEnabled=canFit,Width=150,Height=32,VerticalContentAlignment=VerticalAlignment.Center});
 var guide=Add(frameRow,Label("",12,dim),12);guide.Width=285;guide.TextWrapping=TextWrapping.Wrap;
 Action updateGuide=()=>guide.Text=canFit?fitHints[mode.SelectedIndex]:"O conteúdo web controla a proporção.";
 mode.SelectionChanged+=delegate{updateGuide();};updateGuide();
 var targetLabel=Add(box,Label(target==null?"":target.name,12,dim),0,6);targetLabel.TextTrimming=TextTrimming.CharacterEllipsis;
 Add(box,Label("REPRODUÇÃO LOCAL",11,accent),0,18);
 var line=Add(box,Row(),0,10);
 var res=Add(line,new ComboBox{ItemsSource=new[]{"Original","540p","720p","1080p","1440p","2160p"},SelectedIndex=pref.profile,Width=184,Height=32,VerticalContentAlignment=VerticalAlignment.Center});
 var fps=Add(line,new ComboBox{ItemsSource=new[]{"15 FPS","24 FPS","30 FPS","60 FPS"},SelectedIndex=pref.rate,Width=145,Height=32,VerticalContentAlignment=VerticalAlignment.Center},10);
 fps.IsEnabled=res.SelectedIndex!=0;res.SelectionChanged+=delegate{fps.IsEnabled=res.SelectedIndex!=0;};
 var hint=Add(box,Label("Original mantém a resolução. Se o Windows não ler o codec, o app cria uma cópia compatível e preserva o arquivo da Steam.",12,dim),0,10);hint.TextWrapping=TextWrapping.Wrap;
 var auto=Toggle(box,"Pausar em jogos e janelas maximizadas",eco.IsChecked==true);
 var battery=Toggle(box,"Pausar ao usar bateria",pref.battery);
 Add(box,Label("SOM DO VÍDEO",11,accent),0,22);
 var row=Add(box,Row(),0,10);
 var slider=Add(row,new Slider{Minimum=0,Maximum=100,Width=310,Value=pref.volume,TickFrequency=1,IsSnapToTickEnabled=true});
 var level=Add(row,Label(pref.volume+"%",14,"#FFFFFF"),14);
 var mute=Toggle(box,"Sem som",pref.mute);
 var quiet=Toggle(box,"Silenciar com uma janela maximizada",pref.quiet);
 var avail=Add(box,Label(target!=null&&target.kind!="Vídeo"?"O enquadramento será salvo para este wallpaper.":player==null?"Ajuste o som e a reprodução do vídeo.":player.HasAudio?"Faixa de áudio detectada.":"Sem faixa de áudio neste arquivo.",12,dim),0,12);
 slider.ValueChanged+=delegate{pref.volume=(int)slider.Value;level.Text=pref.volume+"%";pref.mute=pref.volume==0;mute.IsChecked=pref.mute;Volume();};
 mute.Click+=delegate{pref.mute=mute.IsChecked==true;Volume();};
 quiet.Click+=delegate{pref.quiet=quiet.IsChecked==true;Volume();};
 w.Closed+=delegate{Save();};
 Add(box,Button("Salvar e aplicar",()=>{
 if(busy){avail.Text="Aguarde o fim da conversão.";return;}
 pref.profile=res.SelectedIndex;pref.rate=fps.SelectedIndex;pref.battery=battery.IsChecked==true;pref.eco=auto.IsChecked==true;eco.IsChecked=pref.eco;
 if(canFit){
 var framing=StyleFor(target);framing.fit=mode.SelectedIndex;
 if(framing.fit!=0){framing.zoom=100;framing.depth=0;}
 }
 Save();w.Close();
 if(canFit){
 SelectItem(target);still.IsChecked=false;Apply();
 }else status.Text="Preferências salvas. Aplique um vídeo para usar o perfil.";
 },true),0,18);
 w.Push();
 }
 int HeightLimit {get{return new[]{0,540,720,1080,1440,2160}[pref.profile];}}
 int Rate {get{return new[]{15,24,30,60}[pref.rate];}}
 class Listing {
 public string id,name,url,localCover;public Item localItem;
 public int width,height;
 public string Size {get{return width==0?"Não informada":width+" × "+height;}}
 public void ReadSize(string tag){
 var m=Regex.Match(tag,@"(\d{3,5})\s*[x×]\s*(\d{3,5})");
 if(m.Success){width=int.Parse(m.Groups[1].Value);height=int.Parse(m.Groups[2].Value);}
 }
 public bool Matches(int group){
 if(group==0)return true;
 if(width<=0||height<=0)return group==8;
 double aspect=(double)width/height;
 switch(group){
 case 1:return aspect>1;
 case 2:return Math.Abs(aspect-16.0/9)<.012||Math.Abs(aspect-1.6)<.012;
 case 3:return Math.Abs(aspect-16.0/9)<.012;
 case 4:return aspect>1.9;
 case 5:return aspect>1&&aspect<1.5;
 case 6:return width==height;
 case 7:return width<height;
 case 8:return false;
 default:return group>=9&&group<9+sizes.Length&&sizes[group-9]==Size;
 }
 }
 }
 static readonly string[] sizes={"1920 × 1080","2560 × 1440","3840 × 2160","1280 × 720","1366 × 768","2560 × 1080","3440 × 1440","3840 × 1080","5120 × 1440","7680 × 2160","4096 × 768","5760 × 1080","7680 × 1440","1520 × 2160","720 × 1280","1080 × 1920","1440 × 2560","2160 × 3840","1920 × 1200","2560 × 1600","1024 × 768","1600 × 1200","1080 × 1080","2160 × 2160"};
 static Dictionary<string,string> ReadResolutions(string html){
 var result=new Dictionary<string,string>();
 string json=html.Replace("\\\"","\"");
 var records=Regex.Split(json,@"\{""publishedfileid"":""");
 for(int i=1;i<records.Length;i++){
 string id=Regex.Match(records[i],@"^\d+").Value;
 var size=Regex.Match(records[i],@"""tag"":""(\d{3,5} x \d{3,5})""");
 if(id!=""&&size.Success)result[id]=size.Groups[1].Value;
 }
 return result;
 }
 static byte[] Download(string url,int max){
 Uri parsed;
 if(!Uri.TryCreate(url,UriKind.Absolute,out parsed)||parsed.Scheme!="https"||!parsed.IsDefaultPort||
 (parsed.Host!="steamcommunity.com"&&parsed.Host!="images.steamusercontent.com"))throw new Exception("Endereço inválido.");
 var exe=Path.Combine(Environment.SystemDirectory,"curl.exe");
 var start=new ProcessStartInfo(exe,"-q -gfLs --proto =https --max-redirs 3 --max-time 14 --max-filesize "+max+" --url \""+parsed.AbsoluteUri+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
 using(var proc=Process.Start(start))using(var mem=new MemoryStream()){
 var stream=proc.StandardOutput.BaseStream;var buf=new byte[32768];int n;
 while((n=stream.Read(buf,0,buf.Length))>0){if(mem.Length+n>max){proc.Kill();throw new Exception("Arquivo grande demais.");}mem.Write(buf,0,n);}
 proc.WaitForExit();if(proc.ExitCode!=0)throw new Exception("A Steam não respondeu. Código "+proc.ExitCode+".");
 return mem.ToArray();}
 }
 static Listing Lookup(string key){
 string html=System.Text.Encoding.UTF8.GetString(Download("https://steamcommunity.com/sharedfiles/filedetails/?id="+key+"&l=english",6000000));
 if(!html.Contains("appid=431960")&&!html.Contains("/app/431960"))throw new Exception("Verifique se o item pertence à Oficina de wallpapers.");
 var title=Regex.Match(html,"property=\"og:title\" content=\"([^\"]+)\"");
 var cover=Regex.Match(html,"property=\"og:image\" content=\"(https://images\\.steamusercontent\\.com/[^\"]+)\"");
 if(!title.Success||!cover.Success)throw new Exception("Este item não tem uma prévia pública.");
 var entry=new Listing{id=key,name=WebUtility.HtmlDecode(title.Groups[1].Value).Split(new[]{"::"},StringSplitOptions.None).Last(),url=WebUtility.HtmlDecode(cover.Groups[1].Value)};
 entry.ReadSize(Regex.Match(Regex.Replace(html,"<[^>]+>",""),@"Resolution:(?:&nbsp;|\s)*(\d+\s*x\s*\d+)").Groups[1].Value);
 return entry;}
 static List<Listing> Fetch(string query,int index,int group,string custom){
 var url="https://steamcommunity.com/workshop/browse/?appid=431960&browsesort=trend&searchtext="+Uri.EscapeDataString(query)+"&p="+index;
 var exact=group>=9?sizes[group-9]:custom;
 if(exact!=null)url+="&requiredtags%5B%5D="+Uri.EscapeDataString(exact.Replace("×","x"));
 var html=System.Text.Encoding.UTF8.GetString(Download(url+"&l=english",6000000));
 var dimensions=ReadResolutions(html);
 var result=new List<Listing>();
 foreach(Match m in Regex.Matches(html,@"sharedfiles/filedetails/\?id=(\d+)""[^>]*>\s*<img[^>]*src=""(https://images\.steamusercontent\.com/[^""]+)""[^>]*alt=""([^""]*)""")){
 var entry=new Listing{id=m.Groups[1].Value,url=WebUtility.HtmlDecode(m.Groups[2].Value),name=WebUtility.HtmlDecode(m.Groups[3].Value)};
 string size;if(dimensions.TryGetValue(entry.id,out size))entry.ReadSize(size);
 if((exact==null?entry.Matches(group):entry.Size==exact)&&!result.Any(r=>r.id==entry.id))result.Add(entry);}
 return result;
 }
 static BitmapSource Preview(string url,int width=464){
 try{using(var stream=new MemoryStream(Download(url,4000000))){
 var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=width;b.StreamSource=stream;b.EndInit();b.Freeze();return b;}}catch{return null;}}
 sealed class PreviewPane {
 public readonly Grid host=new Grid{Background=Brushes.Black,ClipToBounds=true};
 readonly Image picture=new Image{Stretch=Stretch.Uniform};
 readonly TextBlock info=Label("",13,"#72FFDA");
 readonly ProgressBar busyBar=LoadingBar();

 MediaElement movie;Action gif;int seq;
 readonly Aura app;
 public readonly Border panel;
 public PreviewPane(Aura aura){
 app=aura;
 var stack=new StackPanel();
 host.Height=390;stack.Children.Add(host);host.Children.Add(picture);
 info.Margin=new Thickness(12,9,8,9);stack.Children.Add(info);stack.Children.Add(busyBar);
 panel=new Border{Child=stack,Background=Paint("#171420"),BorderBrush=Paint("#795BFF"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(7),Width=490,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false,Visibility=Visibility.Collapsed};
 RenderOptions.SetBitmapScalingMode(picture,BitmapScalingMode.HighQuality);
 }
 public void Clear(){
 seq++;panel.Visibility=Visibility.Collapsed;
 if(gif!=null){gif();gif=null;}
 if(movie!=null){var old=movie;movie=null;host.Children.Remove(old);old.Close();}
 picture.Source=null;picture.Visibility=Visibility.Visible;
 }
 public async void Enter(Listing entry,Image thumb,FrameworkElement card,Grid area){
 Clear();int token=seq;
 try{
 await Task.Delay(225);
 if(seq!=token||!card.IsMouseOver||!card.IsVisible)return;
 var x=card.TranslatePoint(new Point(card.ActualWidth/2,0),area).X;
 panel.HorizontalAlignment=x<area.ActualWidth/2?HorizontalAlignment.Right:HorizontalAlignment.Left;
 panel.Margin=new Thickness(0,0,22,0);
 panel.Visibility=Visibility.Visible;busyBar.Visibility=Visibility.Visible;picture.Source=thumb.Source;info.Text="Carregando prévia…";
 var it=app.ById(entry.id);
 if(it!=null&&it.kind=="Vídeo"&&File.Exists(it.file)){
 info.Text="Carregando vídeo…";var video=movie=new MediaElement{IsMuted=true,Volume=0,Stretch=Stretch.Uniform,LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Manual};
 host.Children.Add(video);
 video.MediaOpened+=delegate{if(seq!=token)return;busyBar.Visibility=Visibility.Collapsed;picture.Visibility=Visibility.Hidden;info.Text=PlaybackLabel(video)+"  ·  "+video.NaturalVideoWidth+" × "+video.NaturalVideoHeight+"  ·  Sem som";};
 video.MediaEnded+=delegate{if(seq==token){video.Position=TimeSpan.Zero;video.Play();}};
 video.MediaFailed+=delegate{if(seq!=token)return;busyBar.Visibility=Visibility.Collapsed;video.Visibility=Visibility.Collapsed;picture.Visibility=Visibility.Visible;info.Text="Prévia em quadro fixo · abra para reproduzir";};
 video.Source=new Uri(PlaybackPath(it));video.Play();return;
 }
 if(it!=null&&it.kind=="Cena"){
 var background=await Task.Run(()=>SceneImage(it));if(seq!=token)return;
 busyBar.Visibility=Visibility.Collapsed;picture.Source=background;info.Text=background==null?"Cena incompatível no Aura Desk":"Prévia estática  ·  "+background.PixelWidth+" × "+background.PixelHeight;return;
 }
 bool local=it!=null&&File.Exists(it.cover);
 bool original=local&&(it.kind=="Foto"||it.kind=="GIF");
 var bytes=await Task.Run(()=>local?File.ReadAllBytes(it.cover):Download(entry.url.Split('?')[0],16000000));
 if(seq!=token)return;
 var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=new MemoryStream(bytes);img.EndInit();
 busyBar.Visibility=Visibility.Collapsed;picture.Source=img;gif=Animated(picture,bytes);
 info.Text=(original?"Arquivo original":gif!=null?"Prévia animada":"Capa")+"  ·  "+img.PixelWidth+" × "+img.PixelHeight+(original||entry.width==0?"":"     /     Projeto  "+entry.Size);
 }catch{if(seq==token){busyBar.Visibility=Visibility.Collapsed;info.Text="Prévia indisponível  ·  Clique para ver detalhes";}}
 }
 }
 bool openedFromCommand;
 void Shop(){Shop(null);}
 void Shop(string target){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 StackPanel box;var win=Dialog("Loja  /  Oficina Steam",1040,700,out box);
 var nav=Add(box,Row(),0,13);
 var query=Add(nav,new TextBox{Width=300,Height=36,Padding=new Thickness(10,0,0,0),VerticalContentAlignment=VerticalAlignment.Center,Background=Paint(panel),Foreground=Brushes.White,CaretBrush=Brushes.White,BorderThickness=new Thickness(0)});
 int index=1,seq=0;Action load=null;
 Add(nav,Button("Buscar",()=>{index=1;load();},true),8);
 foreach(string tag in new[]{"Espaço","Anime","Natureza","Jogos"}){
 string word=tag=="Espaço"?"space":tag=="Natureza"?"nature":tag=="Jogos"?"games":"anime";
 Add(nav,Button(tag,()=>{query.Text=word;index=1;load();}),6);}
 Add(nav,Button("‹",()=>{index=Math.Max(1,index-1);load();}),10);
 Add(nav,Button("›",()=>{index++;load();}),5);


 var filters=Add(box,Row(),0,10);
 Add(filters,Label("Resolução",13,"#FFFFFF"));
 var format=Add(filters,new ComboBox{IsEditable=true,IsTextSearchEnabled=false,MaxDropDownHeight=390,ToolTip="Escolha um formato ou digite uma resolução, por exemplo 5120 x 2160, e pressione Enter.",Width=274,Height=32,VerticalContentAlignment=VerticalAlignment.Center,ItemsSource=new[]{"Todos os formatos","Todas as paisagens","Paisagem · 16:9 e 16:10","Somente 16:9","Ultrawide e panorâmicos","4:3 e paisagens estreitas","Quadrados","Verticais","Sem resolução informada"}.Concat(sizes).ToArray(),SelectedIndex=2},10);
 Add(filters,Button("Filtrar",()=>{index=1;load();}),8);
 var info=Add(filters,Label("",13,accent),14);info.Width=490;
 var cards=new WrapPanel{Width=968};
 var pageProgress=Add(box,LoadingBar(),0,7);
 var area=Add(box,new Grid{Height=435},0,5);
 var peek=new PreviewPane(this);
 var view=Add(area,new ScrollViewer{Content=cards,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
 area.Children.Add(peek.panel);
 area.Unloaded+=delegate{peek.Clear();};
 view.ScrollChanged+=(o,e)=>{if(e.VerticalChange!=0)peek.Clear();};
 var bottom=Add(box,Row(),0,12);
 var installed=Toggle(bottom,"Somente instalados",false);
 installed.Click+=delegate{format.IsEnabled=installed.IsChecked!=true;index=1;load();};
 Add(bottom,Button("Atualizar instalados",()=>{Scan();index=1;load();},true),10);
 Add(bottom,Button("Adicionar pasta",()=>{
 using(var dlg=new Forms.FolderBrowserDialog{Description="Selecione Steam, SteamLibrary, steamapps, a pasta da Oficina ou um projeto com project.json.",ShowNewFolderButton=false}){
 if(dlg.ShowDialog()!=Forms.DialogResult.OK)return;
 string folder=ResolveWorkshopFolder(dlg.SelectedPath);
 if(string.IsNullOrEmpty(folder)||(!folder.EndsWith("431960")&&!Directory.EnumerateDirectories(folder).Any(d=>File.Exists(Path.Combine(d,"project.json"))))){info.Text="Nenhum projeto com project.json nesta pasta.";return;}
 if(!WorkshopRoots().Contains(folder,StringComparer.OrdinalIgnoreCase))pref.workshopFolders.Add(folder);
 Save();Scan();query.Clear();installed.IsChecked=true;format.IsEnabled=false;index=1;load();
 }
 }),8);
 Add(bottom,Button("Pendentes",PendingPage),8);
 win.Closed+=delegate{seq++;peek.Clear();Scan();};
 bool first=true;
 string initial=Environment.GetCommandLineArgs().FirstOrDefault(x=>Regex.IsMatch(x,@"^/item:\d{5,18}$"));
 if(openedFromCommand)initial=null;openedFromCommand=true;if(target!=null)initial="/item:"+target;if(initial!=null)query.Text=initial.Substring(6);
 load=async delegate{
 peek.Clear();int group=format.SelectedIndex;int ticket=++seq;string custom=null;
 if(group<0&&installed.IsChecked!=true){
 var dims=Regex.Match(format.Text,@"^\s*([1-9]\d{1,4})\s*[xX×]\s*([1-9]\d{1,4})\s*$");
 if(!dims.Success){info.Text="Digite largura × altura, por exemplo 1920 × 1080.";return;}
 custom=dims.Groups[1].Value+" × "+dims.Groups[2].Value;
 }
 string term=query.Text.Trim();int p=index;cards.Children.Clear();view.ScrollToTop();pageProgress.IsIndeterminate=true;pageProgress.Value=0;pageProgress.Visibility=Visibility.Visible;info.Text="Buscando na Oficina…";
 try{
 var id=Regex.Match(term,@"^(?:https://steamcommunity\.com/sharedfiles/filedetails/\?id=)?(\d{5,18})(?:&.*)?$");
 string key=id.Groups[1].Value;
 bool offline=installed.IsChecked==true;
 if(id.Success||offline)Scan();
 var saved=items.Where(x=>x.project!=null&&File.Exists(x.file))
 .Where(x=>id.Success?WorkshopId(x)==key:x.name.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)
 .GroupBy(WorkshopId).Select(g=>g.First()).OrderByDescending(x=>x.added).Select(x=>new Listing{id=WorkshopId(x),name=x.name,url="",localCover=x.cover}).ToList();
 bool fromDisk=offline||id.Success&&saved.Count>0;
 if(fromDisk){p=index=Math.Min(p,Math.Max(1,(saved.Count+27)/28));}
 var list=fromDisk?saved.Skip((p-1)*28).Take(28).ToList():await Task.Run(()=>id.Success?new List<Listing>{Lookup(key)}:Fetch(term,p,group,custom));
 if(ticket!=seq)return;
 info.Text=fromDisk?"Página "+p+" · "+saved.Count+" originais locais · todos os formatos":list.Count==0?"Sem resultados nesta página.":"Página "+p+"    /    "+list.Count+" resultados    •    Resolução do projeto";
 var caption=info.Text;pageProgress.IsIndeterminate=false;var targets=new List<Image>();
 foreach(var entry in list){
 var card=Add(cards,new StackPanel{Width=232,Height=283,Background=Paint(panel),Cursor=System.Windows.Input.Cursors.Hand});
 card.Margin=new Thickness(0,0,9,9);
 targets.Add(Add(card,new Image{Width=232,Height=232,Stretch=Stretch.Uniform,ClipToBounds=true}));
 Add(card,Label(entry.name,13,"#FFFFFF"),8,4).Width=216;
 var found=ById(entry.id);entry.localItem=found;
 Add(card,Label((fromDisk&&found!=null?found.kind=="Cena"?"Fundo da cena":found.kind+" original":entry.Size)+(found!=null?"   ·   Abrir":"   ·   Ver original"),12,accent),8,2).Width=216;
 var coverImage=targets.Last();
 card.MouseEnter+=delegate{card.Background=Paint("#332940");peek.Enter(entry,coverImage,card,area);};
 card.MouseLeave+=delegate{card.Background=Paint(panel);peek.Clear();};
 card.MouseLeftButtonUp+=delegate{peek.Clear();Safe(()=>Details(win,entry,coverImage));};}
 if(first&&initial!=null&&list.Count==1){first=false;Details(win,list[0],targets[0]);if(ticket!=seq)return;}
 for(int j=0;j<list.Count&&ticket==seq;j+=4){
 info.Text="Carregando prévias · "+j+" de "+list.Count;var batch=list.Skip(j).Take(4).Select((it,offset)=>it.localItem!=null?TileAsync(it.localItem,targets[j+offset]):Task.Run(()=>Preview(it.url.Split('?')[0]+"?imw=464&imh=464&ima=fit&impolicy=Letterbox"))).ToArray();
 var images=await Task.WhenAll(batch);if(ticket!=seq)return;
 for(int k=0;k<images.Length;k++)targets[j+k].Source=images[k];pageProgress.Value=100.0*(j+images.Length)/list.Count;}
 if(ticket==seq)info.Text=caption;
 }catch(Exception e){if(ticket==seq)info.Text="Oficina indisponível. "+e.Message;}
 finally{if(ticket==seq){pageProgress.IsIndeterminate=false;pageProgress.Visibility=Visibility.Hidden;}}
 };
 format.KeyDown+=(sender,e)=>{if(e.Key==System.Windows.Input.Key.Enter){index=1;load();e.Handled=true;}};
 format.SelectionChanged+=delegate{
 if(format.SelectedIndex<0)return;
 if(Regex.IsMatch(query.Text.Trim(),@"^(?:https://steamcommunity\.com/sharedfiles/filedetails/\?id=)?\d{5,18}(?:&.*)?$"))query.Clear();
 index=1;load();};
 query.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){index=1;load();}};
 win.Loaded+=delegate{query.Focus();load();};win.Push();
 }
}
