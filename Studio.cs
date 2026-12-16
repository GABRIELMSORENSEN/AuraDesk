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
 public int effect=0,amount=60,visual=0,depth=0,light=100,speed=100,zoom=100,fit=0;
 public bool clock=false,mirror=false,night=false;
 public string tint="#B7F476";
 public bool Enabled {get{return effect+visual+depth!=0||clock||night||mirror||speed!=100||zoom!=100||light!=100||fit!=0;}}
 }
 Scene StyleFor(Item it){
 Scene s;if(!pref.styles.TryGetValue(it.file,out s)){
 s=new Scene();if(it.kind=="Aura"){s.clock=true;s.effect=1;s.depth=9;s.tint=it.name.StartsWith("Mar")?"#83E7EA":"#FFD7B0";}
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
 void ResetStudio(){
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
 GifBitmapDecoder gif=null;int frame=0,ms=0;
 if(it.kind=="GIF")gif=new GifBitmapDecoder(new Uri(it.file),BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
 anim.Tick+=delegate{
 if(paused)return;layer.t+=s.speed*.01/fps;
 if(gif!=null){var meta=gif.Frames[frame].Metadata as BitmapMetadata;object ticks=meta==null?null:meta.GetQuery("/grctlext/Delay");ms+=s.speed*10/fps;
 if(ms>=Math.Max(20,ticks==null?100:Convert.ToInt32(ticks)*10)){ms=0;frame=(frame+1)%gif.Frames.Count;img.Source=gif.Frames[frame];}}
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
 var image=Add(stage,new Image{Source=Thumb(it.cover,600),Stretch=Stretch.UniformToFill,RenderTransformOrigin=new Point(.5,.5)});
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
 foreach(string color in new[]{"#B7F476","#FFD7B0","#83E7EA","#AD97F9","#F94978","#FFFFFF"}){var b=Add(sw,Button("",()=>s.tint=color),5);b.Background=Paint(color);b.Width=46;b.Height=25;}
 Add(box,Label("A prévia usa a capa. Áudio do sistema e movimento são ativados no desktop.",12,dim),0,14);
 Add(box,Button("Salvar cena e aplicar",()=>{pref.styles[it.file]=s;still.IsChecked=false;Save();w.Close();Apply();},true),0,14);w.ShowDialog();}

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
 Add(content,Button("Adicionar à biblioteca",()=>{Uri uri;if(!Uri.TryCreate(url.Text,UriKind.Absolute,out uri)||uri.Scheme!="https"||uri.UserInfo!="")throw new Exception("Use uma URL HTTPS sem credenciais.");if(!pref.urls.Contains(uri.AbsoluteUri))pref.urls.Add(uri.AbsoluteUri);Save();d.Close();w.Close();Scan();SelectItem(items.First(i=>i.file==uri.AbsoluteUri));},true),0,12);d.ShowDialog();}));
 Add(line,Button("Próximo",()=>{w.Close();Next();}),8);
 Add(box,Label("Playlist   ·   clique direito nas capas para incluir ou remover",13,dim),0,16);
 var queue=Add(box,new ListBox{Height=123,Background=Paint(panel),Foreground=Brushes.White,ItemsSource=pref.queue.Select(f=>items.FirstOrDefault(i=>i.file==f)).Where(i=>i!=null).Select(i=>i.name).ToArray()},0,8);
 var auto=Toggle(box,"Alternar automaticamente",pref.rotate);var shuffle=Toggle(box,"Ordem aleatória",pref.shuffle);
 var row=Add(box,Row(),0,12);Add(row,Label("Intervalo em minutos",13,dim));var interval=Add(row,new TextBox{Text=pref.minutes.ToString(),Width=60,Height=26},12);
 Add(box,Label("Pausar enquanto um destes processos estiver aberto",13,dim),0,18);
 var apps=Add(box,new TextBox{Height=30,Text=pref.apps},0,7);Add(box,Label("Separe por vírgula. Exemplo  VRChat.exe, vrserver.exe",12,dim),0,8);
 Add(box,Button("Salvar",()=>{int m;if(!int.TryParse(interval.Text,out m)||m<1||m>1440)throw new Exception("Informe de 1 a 1440 minutos.");pref.minutes=m;pref.apps=apps.Text;pref.rotate=auto.IsChecked==true;pref.shuffle=shuffle.IsChecked==true;next=DateTime.Now.AddMinutes(m);Save();w.Close();},true),0,18);w.ShowDialog();}
 bool sending=false;
 async void SendPhone(Item it,TextBlock message){
 var output=message??status;
 if(sending){output.Text="Envio em andamento.";return;}
 string id=it==null?"":Path.GetFileName(Path.GetDirectoryName(it.project));
 if(it!=null&&!System.Text.RegularExpressions.Regex.IsMatch(id,"^[0-9]+$"))return;
 sending=true;
 try{
 var script=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Send-Workshop.ps1");
 if(!File.Exists(script))throw new Exception("Extraia o ZIP completo do Aura Desk.");
 output.Text=it==null?"Enviando catálogo e capas…":"Enviando vídeo e catálogo…";
 var info=new ProcessStartInfo("powershell.exe","-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \""+script+"\""+(it==null?"":" -VideoId "+id)){CreateNoWindow=true,UseShellExecute=false,RedirectStandardError=true,RedirectStandardOutput=true};
 using(var proc=Process.Start(info)){
 var err=proc.StandardError.ReadToEndAsync();var log=proc.StandardOutput.ReadToEndAsync();
 await System.Threading.Tasks.Task.Run(()=>proc.WaitForExit());await log;
 string error=await err;
 if(proc.ExitCode!=0){output.Text="Falha no envio. Confira a conexão USB.";MessageBox.Show(error,"Envio para Android");return;}
 output.Text="Enviado. No celular, abra Downloads e toque em Atualizar.";}
 }catch(Exception ex){output.Text=ex.Message;}finally{sending=false;}}
 void Downloads(){
 StackPanel box;var w=Dialog("Downloads",730,620,out box);var bar=Add(box,Row(),0,13);
 var q=Add(bar,new TextBox{Width=240,Height=32,VerticalContentAlignment=VerticalAlignment.Center,ToolTip="Buscar por nome ou ID",Background=Paint(panel),Foreground=Brushes.White,CaretBrush=Brushes.White,Padding=new Thickness(8,0,0,0)});
 var kind=Add(bar,new ComboBox{ItemsSource=new[]{"Oficina","Vídeo","Cena","Web","Importados"},SelectedIndex=0,Height=32,Width=125,VerticalContentAlignment=VerticalAlignment.Center},8);
 var countLabel=Add(box,Label("",13,dim),0,12);
 var list=Add(box,new ListBox{Height=330,DisplayMemberPath="Text",Background=Paint(panel),Foreground=Brushes.White,BorderThickness=new Thickness(0)},0,8);
 var note=Add(box,Label("USB com ADB autorizado. Envie as capas ou selecione um vídeo completo.",13,dim),0,12);note.TextWrapping=TextWrapping.Wrap;
 var row=Add(box,Row(),0,14);
 Func<Item> selected=()=>list.SelectedValue as Item;
 Action open=()=>{var it=selected();if(it==null)return;w.Close();search.Clear();filter.SelectedIndex=0;page=items.IndexOf(it)/8;SelectItem(it);};
 Action refresh=()=>{
 var found=items.Where(i=>i.kind!="Aura"&&(kind.SelectedIndex==4?i.project==null:i.project!=null&&(kind.SelectedIndex==0||i.kind==(string)kind.SelectedItem))&&(i.name.IndexOf(q.Text,StringComparison.OrdinalIgnoreCase)>=0||i.project!=null&&Path.GetFileName(Path.GetDirectoryName(i.project)).Contains(q.Text))).OrderBy(i=>i.kind=="Vídeo"?0:1).ThenBy(i=>i.name).ToArray();
 list.SelectedValuePath="Item";list.ItemsSource=found.Select(i=>new {Item=i,Text="  "+(i.kind=="Cena"?"Capa":i.kind)+"    ·    "+i.name}).ToArray();
 countLabel.Text=found.Length+" itens nesta lista    /    "+items.Count(i=>i.project!=null)+" da Oficina no PC    /    "+items.Count(i=>i.project!=null&&i.kind=="Vídeo")+" vídeos";};
 q.TextChanged+=delegate{refresh();};kind.SelectionChanged+=delegate{refresh();};list.MouseDoubleClick+=delegate{Safe(open);};
 Add(bar,Button("Atualizar",()=>{Scan();refresh();}),8);
 Add(row,Button("Abrir na biblioteca",open,true));Add(row,Button("Enviar catálogo ao Android",()=>SendPhone(null,note)),7);
 Add(row,Button("Enviar vídeo",()=>{var it=selected();if(it==null||it.project==null||it.kind!="Vídeo"){note.Text="Selecione um vídeo da Oficina.";return;}SendPhone(it,note);}),7);
 Scan();refresh();w.ShowDialog();
 }
 void MenuFor(Grid card,Item it){
 var menu=card.ContextMenu=new ContextMenu();
 Action<string,Action> add=(name,act)=>{var m=new MenuItem{Header=name};m.Click+=delegate{Safe(act);};menu.Items.Add(m);};
 add(pref.favorites.Contains(it.file)?"Remover dos favoritos":"Favoritar",()=>{if(!pref.favorites.Remove(it.file))pref.favorites.Add(it.file);Save();Draw();});
 add(pref.queue.Contains(it.file)?"Remover da playlist":"Adicionar à playlist",()=>{if(!pref.queue.Remove(it.file))pref.queue.Add(it.file);Save();Draw();});
 add("Abrir no estúdio",()=>{SelectItem(it);Editor();});
 if(it.project!=null&&it.kind=="Vídeo")add("Enviar ao Android",()=>SendPhone(it,null));
 if(File.Exists(it.file))add("Abrir pasta",()=>Process.Start("explorer.exe","/select,\""+it.file+"\""));
 if(pref.files.Contains(it.file)||pref.urls.Contains(it.file))add("Remover da biblioteca",()=>{pref.files.Remove(it.file);pref.urls.Remove(it.file);pref.favorites.Remove(it.file);pref.queue.Remove(it.file);Save();Scan();});
 }
 bool Blocked(){
 foreach(string app in pref.apps.Split(',')){string name=app.Trim();if(name.Length==0)continue;if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);if(name.Length>0&&Process.GetProcessesByName(name).Length>0)return true;}return false;}
}