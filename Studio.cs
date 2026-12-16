using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;
using System.Windows.Interop;
using Forms=System.Windows.Forms;
using NAudio.Wave;
using NAudio.Dsp;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;

partial class Aura {
 public class Scene {
 public int photoProfile=0,wash=0,effect=0,amount=60,visual=0,depth=0,light=100,speed=100,zoom=100,fit=0;
 public bool clock=false,mirror=false,night=false;
 public string tint="#FF4FA3";
 public bool Enabled {get{return wash+effect+visual+depth!=0||clock||night||mirror||speed!=100||zoom!=100||light!=100;}}
 }
 Scene StyleFor(Item it){
 Scene s;if(!pref.styles.TryGetValue(it.file,out s)){
 s=new Scene();if(it.kind=="Foto"||it.kind=="Vídeo"||it.kind=="GIF"||it.kind=="Cena")s.fit=1;if(it.kind=="Aura"){s.clock=true;s.effect=1;s.depth=9;s.tint=it.name.StartsWith("Mar")?"#83E7EA":"#FFB347";}
 pref.styles[it.file]=s;}return s;}
 static readonly string[] titles={"Horizonte âmbar","Mar de vidro","Órbita violeta","Luar de inverno"};
 static void Presets(List<Item> list){
 for(int j=3;j>=0;j--){
 string path=Path.Combine(home,"landscape-"+j+".png");
 if(!File.Exists(path)){
 var visual=new DrawingVisual();
 using(var d=visual.RenderOpen()){
 var sky=new[]{"#361D52","#05283F","#20123D","#121D38"};var glow=new[]{"#FF996F","#38D4CC","#DD7AF9","#819DD8"};
 var sun=new[]{"#FFE2A3","#CBFFF6","#FFBBEC","#EFF8FF"};
 var gradient=new LinearGradientBrush(Paint(sky[j]).Color,Paint(glow[j]).Color,90);gradient.GradientStops.Add(new GradientStop(Paint(glow[j]).Color,.69));
 d.DrawRectangle(gradient,null,new Rect(0,0,1920,1080));
 var rng=new Random(903+j);
 for(int k=0;k<300;k++){double r=.25+rng.NextDouble()*1.6;d.DrawEllipse(Paint("#8AFFFFFF"),null,new Point(rng.Next(1920),rng.Next(600)),r,r);}
 double cx=1150+j*100,cy=470-j*45;
 for(int i=8;i>=1;i--)d.DrawEllipse(Paint("#0BFFF6CA"),null,new Point(cx,cy),145+i*26,145+i*26);
 d.DrawEllipse(Paint(sun[j]),null,new Point(cx,cy),145,145);
 if(j==2){d.PushTransform(new RotateTransform(-19,cx,cy));d.DrawEllipse(null,new Pen(Paint("#AAFFDBF8"),7),new Point(cx,cy),295,39);d.Pop();}
 for(int layer=0;layer<6;layer++){
 var geo=new StreamGeometry();using(var g=geo.Open()){
 g.BeginFigure(new Point(0,1080),true,true);
 double noise=0;
 for(int x=0;x<=1920;x+=3){
 noise=noise*.92+(rng.NextDouble()-.5)*9;
 double y=565+layer*87+Math.Sin(x*.0038+layer*1.8+j)*105+Math.Cos(x*.009-layer)*43+Math.Sin(x*.022+j)*13+noise;
 g.LineTo(new Point(x,y),true,false);}
 g.LineTo(new Point(1920,1080),true,false);}
 d.DrawGeometry(new SolidColorBrush(Mix(Paint(glow[j]).Color,Paint("#080C20").Color,.24+.149*layer)),null,geo);
 }}
 var bmp=new RenderTargetBitmap(1920,1080,96,96,PixelFormats.Pbgra32);bmp.Render(visual);
 var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var stream=File.Create(path))png.Save(stream);}
 list.Insert(0,new Item{file=path,cover=path,name=titles[j],kind="Aura"});}}
 class Effects:FrameworkElement {
 public Scene scene;public double t;public float[] bands=new float[32];public string text="";
 protected override void OnRender(DrawingContext d){
 double w=ActualWidth,h=ActualHeight;if(w<1||h<1||scene==null)return;
 var s=scene;var brush=Paint(s.tint);double dim=1-s.light/100.0;
 if(s.night)dim+=.42*Math.Max(0,Math.Cos(DateTime.Now.TimeOfDay.TotalHours*Math.PI/12));
 if(s.wash>0){d.PushOpacity(Math.Min(1,s.wash*.01));d.DrawRectangle(brush,null,new Rect(0,0,w,h));d.Pop();}
 if(dim!=0){d.PushOpacity(Math.Min(1,Math.Abs(dim)));d.DrawRectangle(dim>0?Brushes.Black:Brushes.White,null,new Rect(0,0,w,h));d.Pop();}
 if(s.effect!=0){
 var rand=new Random(723);var pen=new Pen(brush,1.5);
 for(int i=0;i<s.amount;i++){
 double z=.22+rand.NextDouble()*.78,xx=rand.NextDouble()*w+Math.Sin(t*.6+i)*14;
 double yy=(((rand.NextDouble()+t*z*(s.effect==2?.55:s.effect==3?.084:-.05))%1+1)%1)*h;
 d.PushOpacity(.28+.6*z);if(s.effect==2)d.DrawLine(pen,new Point(xx,yy),new Point(xx-5,yy+z*32));else d.DrawEllipse(s.effect==3?Brushes.White:brush,null,new Point(xx,yy),z*3,z*3);d.Pop();}}
 if(s.clock){
 string label=DateTime.Now.ToString("HH:mm");var culture=new System.Globalization.CultureInfo("pt-BR");
 d.DrawText(new FormattedText(label,culture,FlowDirection.LeftToRight,new Typeface("Segoe UI Light"),h*.117,Brushes.White,1.0),new Point(w*.07,h*.11));
 d.DrawText(new FormattedText(DateTime.Now.ToString("dddd, dd MMMM",culture).ToUpper(culture),culture,FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),h*.019,Brushes.White,1.0),new Point(w*.074,h*.26));}
 if(s.visual>0){
 var pen=new Pen(brush,Math.Max(2,w*.003));pen.StartLineCap=pen.EndLineCap=PenLineCap.Round;
 for(int k=0;k<64;k++){double a=bands[k%32]*h*.14+2;
 if(s.visual==1){double xx=w*(.22+k*.009);d.DrawLine(pen,new Point(xx,h*.89),new Point(xx,h*.89-a));}
 else{double r=h*.16,angle=k*Math.PI/32,x=Math.Cos(angle),y=Math.Sin(angle);
 d.DrawLine(pen,new Point(w*.5+x*r,h*.5+y*r),new Point(w*.5+x*(r+a),h*.5+y*(r+a)));}}}
 }}
 WasapiLoopbackCapture capture;float[] spectrum=new float[32];
 void Listen(){
 try{capture=new WasapiLoopbackCapture();var format=capture.WaveFormat;
 if(format.BitsPerSample!=32)throw new Exception("Use saída de áudio de 32 bits.");
 var fft=new Complex[1024];int n=0;
 capture.DataAvailable+=(s,e)=>{
 for(int i=0;i+format.BlockAlign<=e.BytesRecorded;i+=format.BlockAlign){
 float sample=BitConverter.ToSingle(e.Buffer,i);if(format.Channels>1)sample=(sample+BitConverter.ToSingle(e.Buffer,i+4))*.5f;
 fft[n].X=sample*(float)FastFourierTransform.HannWindow(n,1024);fft[n].Y=0;if(++n<1024)continue;n=0;
 FastFourierTransform.FFT(true,10,fft);
 var values=new float[32];for(int k=1;k<450;k++){int bin=Math.Min(31,(int)(Math.Log(1+k/5.0)*7));values[bin]=Math.Max(values[bin],Math.Min(1f,28*(float)Math.Sqrt(fft[k].X*fft[k].X+fft[k].Y*fft[k].Y)));}
 spectrum=values;}};
 capture.StartRecording();}catch(Exception ex){status.Text="Visualizador indisponível. "+ex.Message;}}
 DispatcherTimer animation;WebView2 web;
 GifReader wallpaperGif;
 void ResetStudio(){
 if(wallpaperGif!=null){wallpaperGif.Dispose();wallpaperGif=null;}
 if(animation!=null){animation.Stop();animation=null;}
 if(capture!=null){capture.StopRecording();capture.Dispose();capture=null;}
 if(web!=null){web.Dispose();web=null;}}
 Grid Compose(Item it,FrameworkElement content){
 var s=StyleFor(it);var grid=new Grid{ClipToBounds=true,Background=Brushes.Black};grid.Children.Add(content);
 var img=content as Image;var vid=content as MediaElement;
 Stretch fit=new[]{Stretch.UniformToFill,Stretch.Uniform,Stretch.Fill}[s.fit];
 if(img!=null)img.Stretch=fit;if(vid!=null){vid.Stretch=fit;vid.SpeedRatio=s.speed*.01;}
 var layer=new Effects{scene=s,IsHitTestVisible=false};grid.Children.Add(layer);
 var transforms=new TransformGroup();double scale=s.zoom*.01+s.depth*.002;
 transforms.Children.Add(new ScaleTransform(s.mirror?-scale:scale,scale));var offset=new TranslateTransform();transforms.Children.Add(offset);content.RenderTransformOrigin=new Point(.5,.5);content.RenderTransform=transforms;
 if(s.visual>0)Listen();
 if(s.depth+s.effect+s.visual>0||s.clock||s.night||it.kind=="GIF"){
 int fps=s.depth+s.effect+s.visual>0||it.kind=="GIF"?Math.Min(60,Rate):1;
 var anim=animation=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1.0/fps)};
 GifReader gif=null;double elapsed=0;int interval=0;
 if(it.kind=="GIF")try{wallpaperGif=gif=new GifReader(File.ReadAllBytes(it.file));interval=gif.Next(img);}catch{gif=null;}
 anim.Tick+=delegate{
 if(paused)return;layer.t+=s.speed*.01/fps;
 if(gif!=null){elapsed+=s.speed*10.0/fps;
 if(elapsed>=interval)try{elapsed-=interval;interval=gif.Next(img);}catch{gif=null;}}
 if(s.depth>0){var point=Forms.Cursor.Position;var rect=Forms.SystemInformation.VirtualScreen;offset.X+=((.5-(point.X-rect.Left)/(double)rect.Width)*s.depth-offset.X)*.17;offset.Y+=((.5-(point.Y-rect.Top)/(double)rect.Height)*s.depth-offset.Y)*.17;}
 for(int k=0;k<32;k++){layer.bands[k]=Math.Max(spectrum[k],layer.bands[k]*.87f);spectrum[k]*=.82f;}
 layer.InvalidateVisual();};anim.Start();}
 return grid;}
 void Mount(FrameworkElement content){
 wall=new Window{Title="Aura Background",ShowActivated=false,ShowInTaskbar=false,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Content=content,Background=Brushes.Black,Width=Forms.SystemInformation.VirtualScreen.Width,Height=Forms.SystemInformation.VirtualScreen.Height};Attach();}
 async void Browser(Item it){
 var view=web=new WebView2();Mount(view);
 try{
 var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(home,"WebProfile"));
 if(web!=view)return;await view.EnsureCoreWebView2Async(env);if(web!=view)return;
 var core=view.CoreWebView2;core.Settings.AreHostObjectsAllowed=false;core.Settings.IsWebMessageEnabled=false;core.Settings.AreDevToolsEnabled=false;
 core.NewWindowRequested+=(s,e)=>e.Handled=true;core.DownloadStarting+=(s,e)=>e.Cancel=true;core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
 core.NavigationStarting+=(s,e)=>{Uri uri;if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out uri)||uri.Scheme!="https"&&!(uri.IsFile&&it.kind=="HTML"&&uri.LocalPath==it.file))e.Cancel=true;};
 core.IsMuted=pref.mute;core.Navigate(new Uri(it.file).AbsoluteUri);status.Text="WebView2 ativo.";if(paused)await core.TrySuspendAsync();
 }catch(Exception ex){if(view==web){StopMedia();status.Text=ex.Message;}}}
 void Editor(){
 if(current==null)return;var it=current;if(it.kind=="Web"||it.kind=="HTML"){status.Text="Páginas web usam seus próprios estilos.";return;}
 var s=js.Deserialize<Scene>(js.Serialize(StyleFor(it)));StackPanel box;var w=Dialog("Estúdio  /  "+it.name,580,765,out box);
 var stage=Add(box,new Grid{Width=512,Height=215,ClipToBounds=true,Background=Paint(bg)},0,12);
 var image=Add(stage,new Image{Source=it.kind=="Cena"?SceneImage(it):Thumb(it.cover,600),Stretch=Stretch.Uniform,RenderTransformOrigin=new Point(.5,.5)});
 var fx=Add(stage,new Effects{scene=s});var pulse=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
 pulse.Tick+=delegate{fx.t+=.05*s.speed/100;fx.InvalidateVisual();image.Stretch=new[]{Stretch.UniformToFill,Stretch.Uniform,Stretch.Fill}[s.fit];image.RenderTransform=new ScaleTransform(s.zoom*.01*(s.mirror?-1:1),s.zoom*.01);};pulse.Start();w.Closed+=delegate{pulse.Stop();};
 var line=Add(box,Row(),0,10);var clock=Toggle(line,"Relógio",s.clock);var night=Toggle(line,"   Escurecer à noite",s.night);var mirror=Toggle(line,"   Espelhar",s.mirror);
 clock.Click+=delegate{s.clock=clock.IsChecked==true;};night.Click+=delegate{s.night=night.IsChecked==true;};mirror.Click+=delegate{s.mirror=mirror.IsChecked==true;};
 var choose=Add(box,Row(),0,15);
 Action<string[],int,Action<int>> combo=(arr,i,set)=>{var c=Add(choose,new ComboBox{Width=164,Height=32,ItemsSource=arr,SelectedIndex=i,VerticalContentAlignment=VerticalAlignment.Center},4);c.SelectionChanged+=delegate{set(c.SelectedIndex);};};
 combo(new[]{"Sem partículas","Faíscas","Chuva","Neve"},s.effect,v=>s.effect=v);combo(new[]{"Sem visualizador","Barras de áudio","Círculo de áudio"},s.visual,v=>s.visual=v);combo(new[]{"Preencher","Ajustar","Esticar"},s.fit,v=>s.fit=v);
 Action<string,int,int,int,Action<int>> slider=(name,val,min,max,set)=>{var row=Add(box,Row(),0,11);Add(row,Label(name,13,dim)).Width=140;var bar=Add(row,new Slider{Minimum=min,Maximum=max,Value=val,Width=310,TickFrequency=1,IsSnapToTickEnabled=true});var label=Add(row,Label(val.ToString(),13,accent),12);bar.ValueChanged+=delegate{set((int)bar.Value);label.Text=((int)bar.Value).ToString();};};
 slider("Quantidade",s.amount,0,200,v=>s.amount=v);slider("Parallax",s.depth,0,55,v=>s.depth=v);slider("Brilho",s.light,20,150,v=>s.light=v);slider("Velocidade (%)",s.speed,25,200,v=>s.speed=v);slider("Escala (%)",s.zoom,60,180,v=>s.zoom=v);
 var sw=Add(box,Row(),0,14);Add(sw,Label("Cor dos efeitos",13,dim)).Width=140;
 foreach(string color in new[]{"#FF4FA3","#FFB347","#83E7EA","#795BFF","#F94978","#FFFFFF"}){var b=Add(sw,Button("",()=>s.tint=color),5);b.Background=Paint(color);b.Width=46;b.Height=25;}
 Add(box,Label("A prévia usa a capa. Áudio do sistema e movimento são ativados no desktop.",12,dim),0,14);
 Add(box,Button("Salvar cena e aplicar",()=>{pref.styles[it.file]=s;still.IsChecked=false;Save();w.Close();Apply();},true),0,14);w.Push();}

 DateTime next=DateTime.MaxValue;Random rng=new Random();
 void Next(){
 var list=pref.queue.Select(f=>items.FirstOrDefault(i=>i.file==f)).Where(i=>i!=null).ToList();
 if(list.Count==0){status.Text="Adicione itens à playlist com o botão direito.";return;}
 int n=list.FindIndex(i=>i.file==pref.last);SelectItem(list[(n+1+(pref.shuffle&&list.Count>1?rng.Next(list.Count-1):0))%list.Count]);Apply();}
 void Manager(){
 StackPanel box;var w=Dialog("Biblioteca e automações",550,600,out box);
 var line=Add(box,Row(),0,13);
 Add(line,Button("＋ Página HTTPS",()=>{
 StackPanel content;var d=Dialog("Endereço HTTPS",485,210,out content);var url=Add(content,new TextBox{Text="https://",Height=32},0,10);
 Add(content,Button("Adicionar à biblioteca",()=>{Uri uri;if(!Uri.TryCreate(url.Text,UriKind.Absolute,out uri)||uri.Scheme!="https"||uri.UserInfo!="")throw new Exception("Use uma URL HTTPS sem credenciais.");if(!pref.urls.Contains(uri.AbsoluteUri))pref.urls.Add(uri.AbsoluteUri);Save();d.Close();w.Close();Scan();SelectItem(items.First(i=>i.file==uri.AbsoluteUri));},true),0,12);d.Push();}));
 Add(line,Button("Próximo",()=>{w.Close();Next();}),8);
 Add(box,Label("Playlist   ·   clique direito nas capas para incluir ou remover",13,dim),0,16);
 var queue=Add(box,new ListBox{Height=123,Background=Paint(panel),Foreground=Brushes.White,ItemsSource=pref.queue.Select(f=>items.FirstOrDefault(i=>i.file==f)).Where(i=>i!=null).Select(i=>i.name).ToArray()},0,8);
 var auto=Toggle(box,"Alternar automaticamente",pref.rotate);var shuffle=Toggle(box,"Ordem aleatória",pref.shuffle);
 var row=Add(box,Row(),0,12);Add(row,Label("Intervalo em minutos",13,dim));var interval=Add(row,new TextBox{Text=pref.minutes.ToString(),Width=60,Height=26},12);
 Add(box,Label("Pausar enquanto um destes processos estiver aberto",13,dim),0,18);
 var apps=Add(box,new TextBox{Height=30,Text=pref.apps},0,7);Add(box,Label("Separe por vírgula. Exemplo  VRChat.exe, vrserver.exe",12,dim),0,8);
 Add(box,Button("Salvar",()=>{int m;if(!int.TryParse(interval.Text,out m)||m<1||m>1440)throw new Exception("Informe de 1 a 1440 minutos.");pref.minutes=m;pref.apps=apps.Text;pref.rotate=auto.IsChecked==true;pref.shuffle=shuffle.IsChecked==true;next=DateTime.Now.AddMinutes(m);Save();w.Close();},true),0,18);w.Push();}
 bool sending=false;
 async void SendPhone(Item it,TextBlock message,bool previews=false){
 var output=message??status;
 if(sending){output.Text="Envio em andamento.";return;}
 string id=it==null?"":Path.GetFileName(Path.GetDirectoryName(it.project));
 if(it!=null&&!System.Text.RegularExpressions.Regex.IsMatch(id,"^[0-9]+$"))return;
 sending=true;
 try{
 var script=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,previews?"Send-Previews.ps1":"Send-Workshop.ps1");
 if(!File.Exists(script))throw new Exception("Extraia o ZIP completo do Aura Desk.");
 output.Text=previews?"Criando e enviando prévias com FFmpeg…":it==null?"Enviando catálogo e capas…":"Enviando vídeo e catálogo…";
 var info=new ProcessStartInfo("powershell.exe","-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \""+script+"\""+(it==null?"":" -VideoId "+id)){CreateNoWindow=true,UseShellExecute=false,RedirectStandardError=true,RedirectStandardOutput=true};
 using(var proc=Process.Start(info)){
 var err=proc.StandardError.ReadToEndAsync();var log=proc.StandardOutput.ReadToEndAsync();
 await System.Threading.Tasks.Task.Run(()=>proc.WaitForExit());await log;
 string error=await err;
 if(proc.ExitCode!=0){output.Text="Falha no envio. Confira a conexão USB.";MessageBox.Show(error,"Envio para Android");return;}
 output.Text="Enviado. No celular, abra Downloads e toque em Atualizar.";}
 }catch(Exception ex){output.Text=ex.Message;}finally{sending=false;}}
 void Downloads(){
 StackPanel box;var w=Dialog("Downloads",1010,682,out box);
 var bar=Add(box,Row(),0,12);
 var q=Add(bar,new TextBox{Width=248,Height=34,VerticalContentAlignment=VerticalAlignment.Center,ToolTip="Buscar por nome ou ID",Background=Paint(panel),Foreground=Brushes.White,CaretBrush=Brushes.White,Padding=new Thickness(8,0,0,0)});
 var kind=Add(bar,new ComboBox{ItemsSource=new[]{"Todos","Vídeo","Cena","Web","Importados","Foto","GIF","Oficina"},SelectedIndex=0,Height=34,Width=119,VerticalContentAlignment=VerticalAlignment.Center},8);
 var layout=Add(box,Row(),0,15);
 var left=Add(layout,new StackPanel{Width=383});
 var countLabel=Add(left,Label("",12,dim));
 var tiles=new StackPanel();
 var list=Add(left,new ScrollViewer{Content=tiles,Height=397,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},0,10);
 var right=Add(layout,new StackPanel{Width=550},19);
 var frame=Add(right,new Grid{Width=550,Height=309,Background=Brushes.Black});
 var poster=Add(frame,new Image{Stretch=Stretch.Uniform});
 var preview=Add(frame,new MediaElement{Stretch=Stretch.Uniform,IsMuted=true,Volume=0,LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Manual});
 var name=Add(right,Label("",18,"#FFFFFF"),0,10);
 var details=Add(right,Label("",13,accent),0,6);
 var actions=Add(right,Row(),0,12);
 var note=Add(box,Label("Clique em uma miniatura para ver a prévia. O envio por USB usa o arquivo original.",13,dim),0,12);
 var bottom=Add(box,Row(),0,12);
 Item selected=null;Border selectedCard=null;bool playing=false;
 Action endGif=null;
 var pausePreview=Add(actions,Button("Pausar",()=>{}));
 pausePreview.Click+=delegate{if(playing)preview.Pause();else preview.Play();playing=!playing;pausePreview.Content=playing?"Pausar":"Reproduzir";};
 var sound=Add(actions,Button("Som desligado",()=>{}),8);
 sound.Click+=delegate{preview.IsMuted=!preview.IsMuted;preview.Volume=preview.IsMuted?0:.24;sound.Content=preview.IsMuted?"Som desligado":"Silenciar";};
 var seek=Add(actions,new Slider{Width=221,Maximum=1,IsMoveToPointEnabled=true,VerticalAlignment=VerticalAlignment.Center},15);
 var tm=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};
 bool updating=false;
 tm.Tick+=delegate{if(playing&&!seek.IsMouseCaptureWithin){updating=true;seek.Value=preview.Position.TotalSeconds;updating=false;}};
 seek.ValueChanged+=delegate{if(!updating&&preview.NaturalDuration.HasTimeSpan)preview.Position=TimeSpan.FromSeconds(seek.Value);};
 preview.MediaOpened+=delegate{
 if(selected==null||preview.Source==null)return;
 poster.Visibility=Visibility.Hidden;seek.Maximum=preview.NaturalDuration.HasTimeSpan?preview.NaturalDuration.TimeSpan.TotalSeconds:1;
 details.Text=String.Format(PlaybackLabel(preview)+"    {0} × {1}    /    {2:00}:{3:00}    /    {4:0.#} MB",preview.NaturalVideoWidth,preview.NaturalVideoHeight,(int)seek.Maximum/60,(int)seek.Maximum%60,new FileInfo(selected.file).Length/1048576.0);tm.Start();};
 preview.MediaFailed+=async delegate{var failed=selected;if(failed!=null&&await Compatible(preview,failed,()=>selected==failed,v=>details.Text=v))return;if(selected==failed){details.Text="Este codec não abriu.";poster.Visibility=Visibility.Visible;actions.Visibility=Visibility.Hidden;tm.Stop();}};
 preview.MediaEnded+=delegate{if(playing){preview.Position=TimeSpan.Zero;preview.Play();}};
 Action clearPreview=()=>{if(endGif!=null){endGif();endGif=null;}tm.Stop();playing=false;preview.Close();preview.Source=null;poster.Visibility=Visibility.Visible;poster.Source=null;actions.Visibility=Visibility.Hidden;details.Text="";name.Text="";selected=null;};
 Action<Item,Border> select=async (it,card)=>{
 clearPreview();if(selectedCard!=null)selectedCard.Background=Paint(panel);selectedCard=card;card.Background=Paint("#344736");
 selected=it;name.Text=it.name;
 if(it.kind=="Cena"){
 details.Text="Lendo fundo do pacote…";var img=await System.Threading.Tasks.Task.Run(()=>SceneImage(it));if(selected!=it)return;
 poster.Source=img;details.Text=img==null?"Cena sem prévia local compatível":"Prévia estática da cena · "+img.PixelWidth+" × "+img.PixelHeight;return;}
 poster.Source=it.kind=="Vídeo"?null:Thumb(it.cover,0);if(it.kind!="Vídeo")endGif=AnimateFile(poster,it.cover);
 if(it.kind=="Vídeo"){actions.Visibility=Visibility.Visible;pausePreview.Content="Pausar";playing=true;details.Text="Abrindo arquivo original…";preview.Source=new Uri(PlaybackPath(it));preview.Play();}
 else {var source=poster.Source as BitmapSource;details.Text=(it.kind=="Cena"?"Cena · prévia do autor":IsWorkshopCover(it.file)?"Capa da Oficina":it.kind+" original")+(source==null?"":"    /    "+source.PixelWidth+" × "+source.PixelHeight);}};
 Action<bool> open=use=>{
 if(selected==null)return;var it=selected;w.Close();ShowInLibrary(it);

 if(use){still.IsChecked=false;if(it.kind=="Vídeo")pref.profile=0;if(it.kind=="Foto")StyleFor(it).photoProfile=0;StyleFor(it).fit=1;StyleFor(it).zoom=100;StyleFor(it).depth=0;Apply();}};
 int generation=0;
 Action refresh=()=>{
 clearPreview();tiles.Children.Clear();list.ScrollToTop();int batch=++generation;
 var found=items.Where(i=>i.kind!="Aura"&&(kind.SelectedIndex==0?true:kind.SelectedIndex==7?i.project!=null:kind.SelectedIndex==4?i.project==null&&!IsWorkshopCover(i.file):kind.SelectedIndex>=5?i.kind==(string)kind.SelectedItem:(i.project!=null||IsWorkshopCover(i.file))&&(kind.SelectedIndex==0||i.kind==(string)kind.SelectedItem))&&(i.name.IndexOf(q.Text,StringComparison.OrdinalIgnoreCase)>=0||i.project!=null&&Path.GetFileName(Path.GetDirectoryName(i.project)).Contains(q.Text))).OrderByDescending(i=>i.added).ThenBy(i=>i.name).ToArray();
 countLabel.Text=found.Length+" itens    /    "+found.Count(i=>i.kind=="Vídeo")+" vídeos    /    "+found.Count(i=>i.kind=="Cena")+" cenas";
 foreach(var it in found){
 var card=Add(tiles,new Border{CornerRadius=new CornerRadius(8),Background=Paint(panel),Padding=new Thickness(7),Cursor=System.Windows.Input.Cursors.Hand},0,4);
 var row=Row();card.Child=row;var pic=Add(row,new Image{Width=103,Height=59,Stretch=Stretch.Uniform,ClipToBounds=true});
 var labels=Add(row,new StackPanel{Width=217},10,6);
 Add(labels,Label(it.name,13,"#FFFFFF")).ToolTip=it.name;
 Add(labels,Label(it.kind=="Vídeo"?"▶  Vídeo original":it.kind=="Cena"?"Cena · projeto original":it.kind,12,it.kind=="Vídeo"?accent:dim),0,6);
 card.MouseLeftButtonUp+=delegate{Safe(()=>select(it,card));};MenuFor(row,it);
 if(tiles.Children.Count==1)select(it,card);
 pic.Loaded+=delegate{if(batch==generation)LoadTile(pic,it);};
 }
 if(found.Length==0)name.Text="Nenhum item encontrado.";};
 q.TextChanged+=delegate{refresh();};kind.SelectionChanged+=delegate{refresh();};
 Add(bar,Button("Atualizar",()=>{Scan();refresh();}),8);
 Add(bar,Button("Salvar arquivo",()=>ExportOriginal(selected)),8);
 Add(bar,Button("Widgets",Widgets),8);
 Add(bar,Button("Pendentes",PendingPage),8);
 Add(bottom,Button("Aplicar no Aura",()=>{open(true);},true));
 Add(bottom,Button("Abrir na biblioteca",()=>open(false)),8);
 Add(bottom,Button("Enviar catálogo ao Android",()=>SendPhone(null,note)),8);
 Add(bottom,Button("Enviar prévias",()=>SendPhone(null,note,true)),8);
 Add(bottom,Button("Enviar vídeo",()=>{if(selected==null||selected.project==null||selected.kind!="Vídeo"){note.Text="Selecione um vídeo da Oficina.";return;}SendPhone(selected,note);}),8);
 browsing=true;ClearHero();w.Closed+=delegate{generation++;clearPreview();browsing=false;QueueHero();};Scan();refresh();w.Push();
 }
 static string RainRoot(){
 string ini=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Rainmeter","Rainmeter.ini");
 if(File.Exists(ini))foreach(var line in File.ReadLines(ini))if(line.StartsWith("SkinPath=",StringComparison.OrdinalIgnoreCase))return Environment.ExpandEnvironmentVariables(line.Substring(9).Trim());
 return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Rainmeter","Skins");}
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
 static BitmapSource WidgetImage(string path,string file,string cfg,bool live){
 string folder=Path.Combine(home,"WidgetPreview");
 Directory.CreateDirectory(folder);
 var cache=Path.Combine(folder,cfg.Replace('\\','_')+"_"+file+".png");
 var hwnd=FindWindow("RainmeterMeterWindow",path);RectI bounds;
 if(live&&hwnd!=zero&&GetWindowRect(hwnd,out bounds)){
 int width=bounds.r-bounds.l,height=bounds.b-bounds.t;
 if(width>0&&height>0&&width<=4096&&height<=4096){
 using(var bmp=new System.Drawing.Bitmap(width,height,System.Drawing.Imaging.PixelFormat.Format24bppRgb)){
 using(var g=System.Drawing.Graphics.FromImage(bmp)){
 IntPtr dc=g.GetHdc();try{PrintWindow(hwnd,dc,2);}finally{g.ReleaseHdc(dc);}}
 bmp.Save(cache,System.Drawing.Imaging.ImageFormat.Png);}}}
 if(File.Exists(cache))return Thumb(cache,510);
 foreach(var f in new[]{"preview.png","preview.jpg",Path.GetFileNameWithoutExtension(file)+".png"}){
 string candidate=Path.Combine(Path.GetDirectoryName(path),f);if(File.Exists(candidate))return Thumb(candidate,510);}
 return null;}
 void Widgets(){
 string exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Rainmeter","Rainmeter.exe");
 var root=RainRoot().TrimEnd('\\');
 if(!Directory.Exists(root)||!File.Exists(exe)){MessageBox.Show("Instale o Rainmeter e os skins de sua escolha em rainmeter.net.","Widgets");return;}
 StackPanel box;var dlg=Dialog("Widgets  /  Rainmeter",960,634,out box);
 var layout=Add(box,Row(),0,15);
 var pane=new StackPanel();Add(layout,new ScrollViewer{Width=346,Height=463,Content=pane,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
 var right=Add(layout,new StackPanel{Width=528},18);
 var name=Add(right,Label("",17,"#FFFFFF"));
 var stage=Add(right,new Grid{Background=Brushes.Black,Height=244},0,12);
 var photo=Add(stage,new Image{Stretch=Stretch.Uniform,MaxHeight=225,MaxWidth=504});
 var missing=Add(stage,Label("",14,dim));missing.HorizontalAlignment=HorizontalAlignment.Center;
 var note=Add(right,Label("",13,accent),0,10);note.Height=34;note.TextWrapping=TextWrapping.Wrap;
 var actions=Add(right,Row(),0,8);var controls=Add(right,Row(),0,9);
 var free=Toggle(right,"Arrastar livremente, sem travas nas bordas",true);
 string cfg="",file="",path="";Image currentIcon=null;
 Action<string> run=args=>Process.Start(new ProcessStartInfo(exe,args){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false});
 Func<bool> live=()=>FindWindow("RainmeterMeterWindow",path)!=zero;
 Action<bool> show=capture=>{
 bool on=live();photo.Source=WidgetImage(path,file,cfg,capture&&on);
 if(currentIcon!=null)currentIcon.Source=photo.Source;
 missing.Text=photo.Source==null?"Ative para gerar uma prévia local.":"";
 note.Text=on?"Ativo   •   Arraste pela parte visível do widget.":photo.Source!=null?"Prévia salva   •   Widget desligado":"Sem imagem no pacote. Nenhum script foi iniciado.";};
 Action unlock=()=>{
 if(!live())return;
 string flag=free.IsChecked==true?"0":"1";
 run("[!Draggable 1 \""+cfg+"\"][!ClickThrough 0 \""+cfg+"\"][!SnapEdges "+flag+" \""+cfg+"\"][!KeepOnScreen "+flag+" \""+cfg+"\"]");};
 free.Click+=delegate{Safe(unlock);};
 Action<bool> toggle=async on=>{try{
 if(path=="")return;string target=path;
 if(!Process.GetProcessesByName("Rainmeter").Any()){
 if(!on){note.Text="Rainmeter já está fechado.";return;}
 Process.Start(new ProcessStartInfo(exe){WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false});
 await System.Threading.Tasks.Task.Delay(1600);
 }
 if(!dlg.IsVisible||target!=path)return;
 if(!on&&live())show(true);
 run(on?"!ActivateConfig \""+cfg+"\" \""+file+"\"":"!DeactivateConfig \""+cfg+"\"");
 await System.Threading.Tasks.Task.Delay(650);
 if(!dlg.IsVisible||target!=path)return;
 if(on)unlock();show(on);
 }catch(Exception ex){note.Text=ex.Message;}};
 Add(actions,Button("Ativar",()=>toggle(true),true));
 Add(actions,Button("Ocultar",()=>toggle(false)),7);
 Add(actions,Button("Atualizar prévia",()=>show(true)),7);
 Add(actions,Button("Centralizar",()=>{if(!live())return;RectI r;GetWindowRect(FindWindow("RainmeterMeterWindow",path),out r);
 var area=Forms.Screen.PrimaryScreen.WorkingArea;
 run("!Move "+(area.Left+(area.Width-r.r+r.l)/2)+" "+(area.Top+(area.Height-r.b+r.t)/2)+" \""+cfg+"\"");}),7);
 Add(controls,Button("Ignorar cliques",()=>{if(live()){run("!ClickThrough 1 \""+cfg+"\"");note.Text="O mouse atravessa o widget. Use Permitir arraste para editar.";}}));
 Add(controls,Button("Permitir arraste",unlock),7);
 Add(controls,Button("Cores",()=>{if(path=="")return;ChooseTint(dlg,path,async ()=>{
 if(!live()){note.Text="Cor salva. Ative o widget para ver.";return;}
 string target=path;run("!Refresh \""+cfg+"\"");await System.Threading.Tasks.Task.Delay(650);
 if(dlg.IsVisible&&path==target)Safe(()=>show(true));
 });}),7);
 var dirs=new Queue<DirectoryInfo>();dirs.Enqueue(new DirectoryInfo(root));
 var entries=new List<FileInfo>();
 while(dirs.Count>0){
 var dir=dirs.Dequeue();foreach(var d in dir.GetDirectories())if(!d.Name.StartsWith("@")&&(d.Attributes&FileAttributes.ReparsePoint)==0)dirs.Enqueue(d);
 if(dir.FullName.Length<=root.Length)continue;
 foreach(var ini in dir.GetFiles("*.ini")){
 if((ini.Attributes&FileAttributes.ReparsePoint)!=0||ini.Length>2000000||!File.ReadLines(ini.FullName).Any(l=>l.Trim().Equals("[Rainmeter]",StringComparison.OrdinalIgnoreCase)))continue;
 if(ini.FullName.IndexOfAny(new[]{'[',']','"','\n','\r'})>=0)continue;entries.Add(ini);}}
 Border selection=null;
 foreach(var entry in entries.OrderByDescending(f=>FindWindow("RainmeterMeterWindow",f.FullName)!=zero).ThenByDescending(f=>f.Name.Contains("Clock")).ThenBy(f=>f.Name)){
 var config=entry.DirectoryName.Substring(root.Length+1);
 var border=Add(pane,new Border{Background=Paint(panel),Padding=new Thickness(7),CornerRadius=new CornerRadius(7),Cursor=System.Windows.Input.Cursors.Hand},0,4);
 var row=Row();border.Child=row;
 var icon=Add(row,new Image{Width=94,Height=58,Stretch=Stretch.Uniform,Source=WidgetImage(entry.FullName,entry.Name,config,false)});
 var labels=Add(row,new StackPanel{Width=190},12,7);Add(labels,Label(Path.GetFileNameWithoutExtension(entry.Name),13,"#FFFFFF"));Add(labels,Label(config.Split('\\')[0],11,dim),0,5);
 Action pick=()=>{if(selection!=null)selection.Background=Paint(panel);selection=border;border.Background=Paint("#443052");
 cfg=config;file=entry.Name;path=entry.FullName;currentIcon=icon;name.Text=config;show(true);};
 border.MouseLeftButtonUp+=delegate{Safe(pick);};if(selection==null)pick();}
 if(entries.Count==0)note.Text="Nenhum widget encontrado.";
 Add(box,Label("A prévia é atualizada ao ativar. Ative apenas widgets de confiança.",12,dim),0,14);
 dlg.Push();}
 void MenuFor(FrameworkElement card,Item it){
 var menu=card.ContextMenu=new ContextMenu();
 Action<string,Action> add=(name,act)=>{var m=new MenuItem{Header=name};m.Click+=delegate{Safe(act);};menu.Items.Add(m);};
 add(pref.favorites.Contains(it.file)?"Remover dos favoritos":"Favoritar",()=>{if(!pref.favorites.Remove(it.file))pref.favorites.Add(it.file);Save();Draw();});
 add(pref.queue.Contains(it.file)?"Remover da playlist":"Adicionar à playlist",()=>{if(!pref.queue.Remove(it.file))pref.queue.Add(it.file);Save();Draw();});
 if(CanKeep(it))add("Guardar no PC",()=>KeepOffline(it,status));
 add("Abrir no estúdio",()=>{SelectItem(it);Editor();});
 if(it.project!=null&&it.kind=="Vídeo")add("Enviar ao Android",()=>SendPhone(it,null));
 if(File.Exists(it.file))add("Abrir pasta",()=>Process.Start("explorer.exe","/select,\""+it.file+"\""));
 if(pref.files.Contains(it.file)||pref.urls.Contains(it.file))add("Remover da biblioteca",()=>{pref.files.Remove(it.file);pref.urls.Remove(it.file);pref.favorites.Remove(it.file);pref.queue.Remove(it.file);Save();Scan();});
 }
 bool Blocked(){
 foreach(string app in pref.apps.Split(',')){string name=app.Trim();if(name.Length==0)continue;if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);if(name.Length>0&&Process.GetProcessesByName(name).Length>0)return true;}return false;}
}
