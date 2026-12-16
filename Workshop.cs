using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
partial class Aura {
 sealed class PublicFile {
 public string publishedfileid {get;set;}
 public string filename {get;set;}
 public string file_url {get;set;}
 public string preview_url {get;set;}
 public string file_size {get;set;}

 public int result {get;set;}
 public int consumer_app_id {get;set;}
 public int visibility {get;set;}
 public int banned {get;set;}

 public List<Dictionary<string,string>> tags {get;set;}
 public string Kind {
 get{
 if(tags!=null)foreach(var tag in tags){
 string v;if(!tag.TryGetValue("tag",out v))continue;
 if(v=="Scene")return "Cena";if(v=="Web")return "Web";
 }
 string ext=Path.GetExtension(filename??"").ToLowerInvariant();
 if(Photo(filename??""))return "Foto";if(Video(filename??""))return "Vídeo";if(ext==".gif")return "GIF";
 return tags!=null&&tags.Any(t=>t.ContainsKey("tag")&&t["tag"]=="Video")?"Vídeo":"";
 }}
 public bool Direct {
 get{
 Uri u,preview;long size;
 if(!Uri.TryCreate(file_url,UriKind.Absolute,out u)||u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo!=""||
 !(u.Host.EndsWith(".steamusercontent.com",StringComparison.Ordinal)||u.Host.EndsWith(".steamstatic.com",StringComparison.Ordinal)||u.Host=="steamusercontent.com"))return false;
 if(Uri.TryCreate(preview_url,UriKind.Absolute,out preview)&&u.AbsolutePath==preview.AbsolutePath)return false;
 if(!long.TryParse(file_size,out size)||size<=0||result!=1||consumer_app_id!=431960||visibility!=0||banned!=0)return false;
 return Kind=="GIF"||Kind=="Foto"||Kind=="Vídeo"&&Video(filename??"");
 }}
 }
 sealed class FileReply {public FileList response {get;set;}}
 sealed class FileList {public PublicFile[] publishedfiledetails {get;set;}}
 static PublicFile PublicOriginal(string id){
 if(!Regex.IsMatch(id,@"^[0-9]{5,18}$"))throw new Exception("ID inválido.");
 var args="-q -fsS --max-time 15 --max-filesize 2000000 -d itemcount=1&publishedfileids%5B0%5D="+id+" https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/";
 using(var proc=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"curl.exe"),args){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,StandardOutputEncoding=System.Text.Encoding.UTF8})){
 var text=proc.StandardOutput.ReadToEnd();proc.WaitForExit();
 if(proc.ExitCode!=0)throw new Exception("A Oficina não respondeu.");
 var reply=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<FileReply>(text);
 var record=reply.response.publishedfiledetails.FirstOrDefault(x=>x.publishedfileid==id&&x.result==1&&x.consumer_app_id==431960);
 if(record==null)throw new Exception("Item indisponível nesta Oficina.");
 return record;
 }}
 static string OriginalRoot{get{return Path.Combine(home,"Originais");}}
 static void ReceiveOriginal(PublicFile file,string title,Action<int> report,System.Threading.CancellationToken cancel){
 if(!file.Direct||!Regex.IsMatch(file.publishedfileid,@"^\d{5,18}$"))throw new Exception("Original indisponível.");
 long length=long.Parse(file.file_size);
 var destination=Path.Combine(OriginalRoot,file.publishedfileid);
 var folder=Path.Combine(home,"download-"+Guid.NewGuid().ToString("N"));
 var temp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".part");
 var name="original"+Path.GetExtension(file.filename).ToLowerInvariant();
 var final=Path.Combine(folder,name);
 if(new DriveInfo(Path.GetPathRoot(folder)).AvailableFreeSpace<length)throw new Exception("Espaço insuficiente para o original.");
 Directory.CreateDirectory(folder);
 try{
 string args="-q -gfsS --proto =https --connect-timeout 15 --speed-limit 1 --speed-time 45 --max-filesize "+length+" --url \""+new Uri(file.file_url).AbsoluteUri+"\"";
 using(var proc=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"curl.exe"),args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true}))
 using(cancel.Register(()=>{try{if(!proc.HasExited)proc.Kill();}catch{}}))
 using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write)){
 var input=proc.StandardOutput.BaseStream;var buf=new byte[65536];int n,last=-1;
 while((n=input.Read(buf,0,buf.Length))>0){
 cancel.ThrowIfCancellationRequested();
 if(output.Position+n>length){proc.Kill();throw new Exception("Tamanho divergente.");}
 output.Write(buf,0,n);int value=(int)(output.Position*99.0/length);
 if(last!=value){last=value;report(value);}
 }
 proc.WaitForExit();cancel.ThrowIfCancellationRequested();
 if(proc.ExitCode!=0||output.Length!=length)throw new Exception("Arquivo incompleto. Tente novamente.");
 }
 cancel.ThrowIfCancellationRequested();
 if(File.Exists(final))throw new Exception("Já existe um original nesta pasta.");
 File.Move(temp,final);
 File.WriteAllText(Path.Combine(folder,"project.json"),new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new {title=title,file=name,type=file.Kind=="Vídeo"?"video":"image"}));
 cancel.ThrowIfCancellationRequested();
 IndexOriginal(folder,file.publishedfileid,title,cancel);
 cancel.ThrowIfCancellationRequested();
 Directory.Move(folder,destination);
 }finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
 }
 static ProgressBar LoadingBar(){
 return new ProgressBar{Minimum=0,Maximum=100,Height=6,Background=Paint("#302C40"),Foreground=new LinearGradientBrush(Paint("#795BFF").Color,Paint("#FF4FA3").Color,0),BorderThickness=new Thickness(0),IsIndeterminate=true};
 }
 static string MediaName(string kind){
 return kind=="Vídeo"?"vídeo":kind=="Foto"?"imagem":kind=="GIF"?"GIF":kind=="Cena"?"projeto de cena":kind=="Web"?"wallpaper web":"arquivo";
 }
 static string FormatSize(long n){return n<1048576?(n/1024.0).ToString("0.0")+" KB":(n/1048576.0).ToString("0.0")+" MB";}
 static bool CanKeep(Item it){
 if(it==null||it.project==null||!Regex.IsMatch(WorkshopId(it),@"^\d{5,18}$"))return false;
 return Path.GetFileName(it.project).Equals("project.json",StringComparison.OrdinalIgnoreCase)&&File.Exists(it.project)&&!Directory.Exists(Path.Combine(OriginalRoot,WorkshopId(it)));
 }
 static IEnumerable<FileInfo> ProjectFiles(DirectoryInfo dir){
 if((dir.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Pasta vinculada no projeto.");
 foreach(var file in dir.GetFiles()){
 if((file.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Arquivo vinculado no projeto.");
 yield return file;
 }
 foreach(var sub in dir.GetDirectories())foreach(var file in ProjectFiles(sub))yield return file;
 }
 async void KeepOffline(Item it,TextBlock note){
 note.Text="Guardando o projeto completo no PC…";
 try{await Task.Run(()=>ImportInstalled(it,it.name,v=>{},System.Threading.CancellationToken.None));note.Text="Projeto salvo em "+Path.Combine(OriginalRoot,WorkshopId(it));}
 catch(Exception e){note.Text="Não foi possível guardar. "+e.Message;}
 }
 Item ById(string id){return items.Where(i=>WorkshopId(i)==id&&File.Exists(i.file)).OrderBy(i=>i.Engine).FirstOrDefault();}
 DateTime nextCheck=DateTime.MinValue;
 bool checkingSteam;
 event Action PendingChanged;
 const string SteamAccess="O Aura Desk reproduz os arquivos instalados. A Steam controla o acesso aos novos downloads desta Oficina.";
 async void CheckPending(){
 if(checkingSteam||pref.pendingSteam.Count==0||DateTime.UtcNow<nextCheck)return;
 checkingSteam=true;nextCheck=DateTime.UtcNow.AddSeconds(15);
 try{
 var ids=pref.pendingSteam.Keys.Where(id=>ValidId(id)&&!IsBusyTransfer(id)).ToArray();
 var roots=WorkshopRoots().ToArray();
 var issues=new Dictionary<string,string>();
 var ready=await Task.Run(()=>ids.Select(id=>roots.Select(root=>CompletedItem(Path.Combine(root,id),message=>issues[id]=message)).FirstOrDefault(it=>it!=null)).Where(it=>it!=null).ToArray());
 if(quitting)return;
 foreach(var pair in issues){
 if(!pref.pendingSteam.ContainsKey(pair.Key)||ready.Any(x=>WorkshopId(x)==pair.Key))continue;
 Transfer job;
 if(!transfers.TryGetValue(pair.Key,out job))transfers[pair.Key]=job=new Transfer{Message="Aguardando instalação"};
 if(!job.Errors.Contains(pair.Value))ReportFailure(pair.Key,job,"Importação",new IOException(pair.Value));
 }
 int count=0;
 foreach(var it in ready){
 string id=WorkshopId(it);
 if(!pref.pendingSteam.ContainsKey(id)||IsBusyTransfer(id))continue;
 var job=GetTransfer(id);
 if(await ImportReady(id,it,job))count++;
 }
 if(count==0)return;
 tray.ShowBalloonTip(5000,"Aura Desk",count+" projeto(s) instalado(s). Abra Downloads para aplicar.",System.Windows.Forms.ToolTipIcon.Info);
 }catch(Exception ex){status.Text="Falha ao atualizar a fila. "+ex.Message;}
 finally{checkingSteam=false;}
 }
 void PendingPage(){
 StackPanel body;var screen=Dialog("Pedidos da Oficina",915,575,out body);
 var hint=Add(body,Label(SteamLibraries().Any(dir=>File.Exists(Path.Combine(dir,"steam.exe")))?"Steam detectada · "+SteamAccess:"Cliente Steam não detectado. Verifique a instalação.",14,"#FFB347"),0,18);hint.TextWrapping=TextWrapping.Wrap;
 Add(body,Label("O Aura Desk verifica os arquivos a cada 15 segundos enquanto estiver aberto, inclusive na bandeja.",13,dim),0,8);
 var list=new StackPanel();
 Add(body,new ScrollViewer{Content=list,Height=345,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},0,14);
 Action update=null;update=()=>{
 list.Children.Clear();
 if(pref.pendingSteam.Count==0)Add(list,Label("Nenhum pedido pendente.",15,"#FFFFFF"),0,16);
 foreach(var pair in pref.pendingSteam.ToArray()){
 string id=pair.Key;if(!Regex.IsMatch(id,@"^\d{5,18}$"))continue;
 var row=Add(list,Row(),0,10);
 Add(row,Label(pair.Value,14,"#FFFFFF")).Width=265;
 Add(row,Label(id,12,dim),8).Width=116;
 if(!IsBusyTransfer(id))Add(row,Button("Retomar",()=>{StopTransfer(id);BeginTransfer(id,pair.Value,null);}),6);
 Add(row,Button("Ver na Steam",()=>CommunityPage(id)),8);
 Add(row,Button("Parar de acompanhar",()=>StopTransfer(id)),8);
 Transfer job;
 var detail=Add(list,Label(transfers.TryGetValue(id,out job)?job.Label:"Aguardando instalação da Steam",12,dim),0,4);
 detail.TextWrapping=TextWrapping.Wrap;detail.Width=790;
 }
 };
 var controls=Add(body,Row(),0,14);
 Add(controls,Button("Verificar agora",()=>{nextCheck=DateTime.MinValue;CheckPending();update();},true));

 Add(controls,Button("Conectar SteamCMD",()=>{
 hint.Text="Na pasta do AuraDesk, execute .\\Configurar-SteamCMD.ps1 -Login pelo PowerShell. Entre apenas no cliente da Valve. Depois use Retomar.";
 }),8);
 Add(controls,Button("Histórico de erros",()=>{
 var path=Path.Combine(home,"oficina.log");
 if(File.Exists(path))Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+path+"\""){UseShellExecute=false});
 else hint.Text="Nenhum erro registrado.";
 }),8);
 PendingChanged+=update;screen.Closed+=delegate{PendingChanged-=update;};update();screen.Push();
 }
 void Details(ScreenPage shop,Listing entry,Image thumb){
 StackPanel content;var w=Dialog("Oficina Steam",1000,715,out content);
 content.Children.Clear();content.Margin=new Thickness(18);
 var head=Add(content,Row());Add(head,Button("‹  Voltar",()=>w.Close()));
 var title=Add(head,Label(entry.name,19,"#FFFFFF"),16);title.Width=w.Width-190;
 var layout=Add(content,Row(),0,14);
 double width=w.Width-415, height=w.Height-215;
 var frame=Add(layout,new Grid{Width=width,Height=height,Background=Paint("#16141D")});
 var viewport=Add(frame,new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled});
 var surface=new Grid();viewport.Content=surface;
 var picture=Add(surface,new Image{Source=thumb.Source,Stretch=Stretch.Uniform});
 var movie=Add(surface,new MediaElement{Stretch=Stretch.Uniform,LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Manual,IsMuted=true,Visibility=Visibility.Collapsed});
 Action endGif=null;
 var wash=Add(frame,new Border{Opacity=0,IsHitTestVisible=false});
 var settings=new StackPanel{Width=309};
 Add(layout,new ScrollViewer{Width=339,Height=height,Content=settings,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},14);
 var progress=Add(content,LoadingBar(),0,9);
 var note=Add(content,Label("Carregando prévia…",13,"#FFFFFF"),0,6);note.TextWrapping=TextWrapping.Wrap;note.Width=w.Width-72;note.Height=39;
 var buttons=Add(content,Row(),0,3);
 Item item=ById(entry.id);
 Scene style=item==null?new Scene():js.Deserialize<Scene>(js.Serialize(StyleFor(item)));
 bool isScene=item!=null&&item.kind=="Cena",waiting=false,closed=false,typed=item!=null;
 string kind=item==null?"":item.kind;
 var typeText=Add(settings,Label("Verificando formato…",14,accent));
 var mediaInfo=Add(settings,Label("",12,dim),0,6);
 var dims=Add(settings,Label("",12,dim),0,4);
 var zoomButton=Add(settings,Button("Tamanho original  ·  100%",()=>{}),0,8);
 bool zoomed=false;
 Action<bool> zoom=value=>{
 var img=picture.Source as System.Windows.Media.Imaging.BitmapSource;
 bool video=movie.NaturalVideoWidth>0&&movie.Visibility==Visibility.Visible;
 if(value&&!video&&img==null)return;
 zoomed=value;
 var transform=viewport.TransformToAncestor(this);
 var origin=transform.Transform(new Point(0,0));
 var unit=transform.Transform(new Point(1,1));
 var dpi=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
 double scale=Math.Max(.01,(unit.X-origin.X)*dpi.M11);
 surface.Width=value?(video?movie.NaturalVideoWidth:img.PixelWidth)/scale:double.NaN;
 surface.Height=value?(video?movie.NaturalVideoHeight:img.PixelHeight)/scale:double.NaN;
 viewport.HorizontalScrollBarVisibility=viewport.VerticalScrollBarVisibility=value?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled;
 zoomButton.Content=value?"Ajustar à janela":"Tamanho original  ·  100%";
 viewport.ScrollToHome();
 };
 zoomButton.Click+=delegate{zoom(!zoomed);};
 var fit=Add(settings,new ComboBox{ItemsSource=fitNames,SelectedIndex=item==null?1:style.fit,Height=32,VerticalContentAlignment=VerticalAlignment.Center},0,10);
 fit.ToolTip=fitHints[fit.SelectedIndex];fit.SelectionChanged+=delegate{fit.ToolTip=fitHints[fit.SelectedIndex];};
 var pauseMovie=Add(settings,Button("Pausar prévia",()=>{}),0,8);
 pauseMovie.Visibility=Visibility.Collapsed;
 bool playing=true;
 pauseMovie.Click+=delegate{playing=!playing;if(playing)movie.Play();else movie.Pause();pauseMovie.Content=playing?"Pausar prévia":"Continuar prévia";};
 movie.MediaOpened+=delegate{if(closed)return;if(zoomed&&w.IsVisible)zoom(false);picture.Visibility=Visibility.Hidden;pauseMovie.Visibility=Visibility.Visible;mediaInfo.Text=PlaybackLabel(movie)+" · "+movie.NaturalVideoWidth+" × "+movie.NaturalVideoHeight;};
 movie.MediaEnded+=delegate{if(playing){movie.Position=TimeSpan.Zero;movie.Play();}};
 movie.MediaFailed+=async delegate{if(item!=null&&await Compatible(movie,item,()=>!closed,v=>mediaInfo.Text=v))return;if(closed)return;movie.Visibility=Visibility.Collapsed;picture.Visibility=Visibility.Visible;mediaInfo.Text="Codec indisponível";};
 var export=Add(buttons,Button("Salvar arquivo",()=>ExportOriginal(item)),0);
 bool sceneReady=false;Action<bool> installScene=null;
 Action original=async ()=>{
 if(item.kind=="Cena"){
 mediaInfo.Text="Lendo fundo do pacote…";picture.Source=null;
 var img=await Task.Run(()=>SceneImage(item));if(closed)return;
 sceneReady=img!=null;picture.Source=img;
 mediaInfo.Text=sceneReady?"Fundo · "+img.PixelWidth+" × "+img.PixelHeight:"Fundo incompatível";
 installScene(sceneReady);return;
 }
 if(endGif!=null){endGif();endGif=null;}
 if(item.kind=="Vídeo"){
 picture.Source=null;movie.Visibility=Visibility.Visible;movie.Source=new Uri(PlaybackPath(item));movie.Play();mediaInfo.Text="Carregando vídeo original…";return;}
 var image=Thumb(item.cover,0);
 if(image!=null){picture.Source=image;endGif=AnimateFile(picture,item.cover);mediaInfo.Text=(item.kind=="Cena"?"Prévia":item.kind=="Web"?"Capa":"Original")+" · "+image.PixelWidth+" × "+image.PixelHeight;}
 };

 var options=Add(settings,new StackPanel());
 var sound=Toggle(options,"Reproduzir com som",!pref.mute&&pref.volume>0);
 var level=Add(options,new Slider{Minimum=1,Maximum=100,Value=pref.volume>0?pref.volume:25,IsEnabled=sound.IsChecked==true},0,8);
 sound.Click+=delegate{level.IsEnabled=sound.IsChecked==true&&kind!="Web";};
 var qualityLabel=Add(options,Label("Qualidade do vídeo",12,dim),0,8);
 var quality=Add(options,new ComboBox{ItemsSource=new[]{"Original","540p","720p","1080p","1440p","2160p"},SelectedIndex=0,Height=30},0,4);
 var perfLabel=Add(settings,Label("Otimização",12,dim),0,9);
 var perf=Add(settings,new ComboBox{ItemsSource=new[]{"Contínua","Equilibrada · pausa em jogos","Econômica · jogos e bateria"},SelectedIndex=pref.eco?(pref.battery?2:1):0,Height=30},0,4);
 var colors=Add(settings,Row(),0,11);
 Action paint=()=>{wash.Background=Paint(style.tint);wash.Opacity=style.wash/100.0;};
 Add(colors,Button("Cores",()=>ChooseTint(w,null,null,(c,a)=>{style.tint=c;style.wash=a;paint();}),true));
 Add(colors,Button("Sem filtro",()=>{style.wash=0;paint();}),6);paint();
 var help=Add(settings,Label("",12,dim),0,10);help.Width=300;help.TextWrapping=TextWrapping.Wrap;

 PublicFile source=null;

 Action<string> loading=message=>{progress.Visibility=Visibility.Visible;progress.IsIndeterminate=true;note.Text=message;};
 Action<string> done=message=>{progress.IsIndeterminate=false;progress.Value=100;progress.Visibility=Visibility.Visible;note.Text=message;};
 Action start=null;
 var download=Add(buttons,Button("Abrir pasta do projeto",()=>Process.Start("explorer.exe",Path.GetDirectoryName(item.project))));
 var install=Add(buttons,Button("Baixar",()=>start(),true),8);
 if(entry.id=="3855050396"||entry.id=="3852490266"){
 string relatedId=entry.id=="3855050396"?"3852490266":"3855050396";
 string relatedName=relatedId=="3855050396"?"cena 4K":"vídeo 4K";
 Add(settings,Button((ById(relatedId)!=null?"Abrir "+relatedName+" instalado"+(relatedId=="3855050396"?"a":""):"Ver "+relatedName+" · outro item"),async ()=>{
 try{
 var savedVideo=ById(relatedId);var other=savedVideo!=null?new Listing{id=relatedId,name=savedVideo.name,url=""}:await Task.Run(()=>Lookup(relatedId));
 if(closed)return;

 if(other==null){note.Text="Item relacionado indisponível.";return;}
 w.Close();Details(shop,other,new Image());
 }catch(Exception ex){note.Text=ex.Message;}
 }),0,10);
 }
 var keep=Add(buttons,Button("Guardar no PC",()=>KeepOffline(item,note)),5);
 Action render=()=>{
 keep.Visibility=CanKeep(item)?Visibility.Visible:Visibility.Collapsed;
 export.Visibility=item!=null&&(sceneReady||kind=="Vídeo"||kind=="Foto"||kind=="GIF")?Visibility.Visible:Visibility.Collapsed;
 fit.Visibility=colors.Visibility=perf.Visibility=perfLabel.Visibility=isScene&&!sceneReady?Visibility.Collapsed:Visibility.Visible;
 bool available=item!=null||source!=null&&source.Direct;
 install.Visibility=item!=null&&isScene&&!sceneReady?Visibility.Collapsed:Visibility.Visible;
 download.Visibility=item!=null&&isScene?Visibility.Visible:Visibility.Collapsed;
 if(!available)fit.Visibility=colors.Visibility=perf.Visibility=perfLabel.Visibility=Visibility.Collapsed;
 options.Visibility=!available||isScene?Visibility.Collapsed:Visibility.Visible;
 sound.Visibility=level.Visibility=kind=="Foto"||kind=="GIF"?Visibility.Collapsed:Visibility.Visible;
 qualityLabel.Text=kind=="Foto"?"Qualidade da imagem":"Qualidade do vídeo";
 level.IsEnabled=sound.IsChecked==true&&kind!="Web";quality.IsEnabled=kind=="Vídeo"||kind=="Foto"||kind=="";
 colors.IsEnabled=kind!="Web";sound.IsEnabled=kind!="Foto";
 typeText.Text=typed?(isScene?"Cena da Oficina":kind=="Vídeo"?"Vídeo da Oficina":kind):"Verificando formato…";
 help.Text=isScene?(item!=null?"O Aura Desk monta as camadas locais. Efeitos programados podem ficar de fora.":"O autor publicou uma miniatura. A resolução do projeto só se aplica ao pacote instalado."):kind=="Foto"?"Original usa a imagem baixada sem redução. Os demais perfis limitam a resolução.":kind=="Web"?"Projetos web exigem confiança. O volume segue o projeto.":"Original mantém a qualidade. Perfis de vídeo usam FFmpeg em vídeos de até 5 min.";
 install.Content=item==null?(waiting?"Na fila":"Baixar"):isScene?"Aplicar fundo":"Aplicar";
 export.Content=isScene?"Salvar fundo PNG":"Salvar arquivo";
 zoomButton.Visibility=item!=null||sceneReady?Visibility.Visible:Visibility.Collapsed;
 install.IsEnabled=!waiting;
 };

 installScene=ready=>{render();if(!ready)note.Text="O Aura Desk não consegue renderizar este projeto completo.";};
 render();
 if(item==null)loading("Carregando imagem de prévia e informações da Oficina…");
 else done("Instalado · "+MediaName(kind)+" · ID "+entry.id);
 Action applyNow=()=>{
 if(busy)throw new Exception("Aguarde a conversão em andamento.");

 if(isScene&&!sceneReady)return;
 if(kind=="Vídeo"||kind=="Web"){
 pref.mute=sound.IsChecked!=true;pref.volume=(int)level.Value;}
 if(kind=="Foto")style.photoProfile=quality.SelectedIndex;
 if(kind=="Vídeo"){pref.profile=quality.SelectedIndex;pref.rate=perf.SelectedIndex==2?1:perf.SelectedIndex==1?2:3;}
 pref.eco=perf.SelectedIndex>0;pref.battery=perf.SelectedIndex==2;eco.IsChecked=pref.eco;
 style.fit=fit.SelectedIndex;if(style.fit!=0){style.zoom=100;style.depth=0;}pref.styles[item.file]=style;
 ShowInLibrary(item);still.IsChecked=false;Save();
 w.Close();shop.Close();Apply();
 };
 var cancel=Add(buttons,Button("Parar de acompanhar",()=>{StopTransfer(entry.id);note.Text="Acompanhamento interrompido.";note.ToolTip=null;progress.Visibility=Visibility.Hidden;}),8);
 var import=Add(buttons,Button("Importar vídeo ou foto",()=>{
 var dialog=new Microsoft.Win32.OpenFileDialog{Filter="Vídeos, fotos e GIFs|*.mp4;*.wmv;*.m4v;*.mov;*.avi;*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff;*.gif"};
 if(dialog.ShowDialog()!=true)return;
 if(IsWorkshopCover(dialog.FileName)){note.Text="Este arquivo é uma capa da Oficina.";return;}
 w.Close();shop.Close();Include(dialog.FileNames);
 }),8);
 var queue=Add(buttons,Button("Pendentes",PendingPage),8);
 Action update=()=>{
 if(closed||item!=null)return;
 waiting=pref.pendingSteam.ContainsKey(entry.id);
 Transfer job;transfers.TryGetValue(entry.id,out job);
 cancel.Visibility=waiting?Visibility.Visible:Visibility.Collapsed;
 cancel.Content=job!=null&&job.Percent>=0?"Cancelar download":"Parar de acompanhar";
 queue.Visibility=waiting?Visibility.Visible:Visibility.Collapsed;
 import.Visibility=waiting?Visibility.Collapsed:Visibility.Visible;
 item=ById(entry.id);
 if(item!=null){
 waiting=false;kind=item.kind;typed=true;isScene=kind=="Cena";
 cancel.Visibility=queue.Visibility=import.Visibility=Visibility.Collapsed;
 note.Foreground=Brushes.White;note.ToolTip=null;original();render();
 done("Importado · "+MediaName(kind)+" · ID "+entry.id);return;
 }
 render();
 if(waiting||job!=null){
 note.Text="ID "+entry.id+" · "+(job==null?"Aguardando instalação da Steam":job.Label);
 note.ToolTip=note.Text;
 progress.Visibility=waiting?Visibility.Visible:Visibility.Hidden;
 progress.IsIndeterminate=job==null||job.Percent<0;
 if(!progress.IsIndeterminate)progress.Value=job.Percent;
 }
 };
 start=()=>{
 if(item!=null){applyNow();return;}
 if(!waiting)BeginTransfer(entry.id,entry.name,source);
 };
 Action refresh=async ()=>{
 if(item!=null){
 import.Visibility=cancel.Visibility=queue.Visibility=Visibility.Collapsed;
 original();return;
 }
 update();
 if(waiting||transfers.ContainsKey(entry.id))return;
 try{
 var result=await Task.Run(()=>PublicOriginal(entry.id));
 if(closed||waiting||item!=null||transfers.ContainsKey(entry.id))return;
 source=result;kind=source.Kind;typed=kind!="";isScene=kind=="Cena";
 var resolution=source.tags==null?null:source.tags.FirstOrDefault(t=>t.ContainsKey("tag")&&Regex.IsMatch(t["tag"],@"^\d+ x \d+$"));
 if(resolution!=null)dims.Text="Projeto · "+resolution["tag"];
 render();progress.Visibility=Visibility.Hidden;
 long bytes;
 note.Text="ID "+entry.id+(long.TryParse(source.file_size,out bytes)?" · "+FormatSize(bytes):"")+(source.Direct?" · Original disponível":" · O acesso depende da conta Steam.");
 if(!source.Direct)help.Text=SteamAccess;
 }catch(Exception ex){if(!closed&&!waiting&&item==null&&!transfers.ContainsKey(entry.id)){progress.Visibility=Visibility.Hidden;note.Text="Consulta Steam · "+ex.Message;}}
 };
 PendingChanged+=update;
 w.Closed+=delegate{closed=true;PendingChanged-=update;movie.Close();if(endGif!=null)endGif();};
 w.Loaded+=async delegate{
 refresh();
 if(item!=null||closed)return;
 try{
 var data=await Task.Run(()=>Download(entry.url.Split('?')[0],16000000));
 if(closed||item!=null)return;
 var img=new System.Windows.Media.Imaging.BitmapImage();img.BeginInit();img.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;img.StreamSource=new MemoryStream(data);img.EndInit();
 if(zoomed&&w.IsVisible)zoom(false);picture.Source=img;endGif=Animated(picture,data);
 mediaInfo.Text=(endGif!=null?"Prévia animada":"Miniatura do autor")+" · "+img.PixelWidth+" × "+img.PixelHeight;
 }catch{mediaInfo.Text="Prévia indisponível";}
 };
 w.Push();
 }
}
