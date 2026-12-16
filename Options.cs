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
 void Bar(bool transparent){
 if(!File.Exists(ttb))return;
 string json=File.ReadAllText(ttb),updated=json;
 if(transparent){
 if(!File.Exists(oldBar))File.Copy(ttb,oldBar);
 updated=Regex.Replace(json,@"""accent""\s*:\s*""\w+""","\"accent\": \"clear\"");
 updated=Regex.Replace(updated,@"""show_line""\s*:\s*true","\"show_line\": false");
 updated=Regex.Replace(updated,@"""enabled""\s*:\s*false","\"enabled\": true");
 Put(Theme,"EnableTransparency",1);Put(Theme,"ColorPrevalence",0);
 }else if(File.Exists(oldBar)){updated=File.ReadAllText(oldBar);}
 else return;
 var running=Process.GetProcessesByName("TranslucentTB");
 if(updated!=json){
 foreach(var p in running){p.Kill();p.WaitForExit(1800);}
 File.WriteAllText(ttb,updated);
 }
 if(updated!=json||running.Length==0)Process.Start("explorer.exe",@"shell:AppsFolder\28017CharlesMilette.TranslucentTB_v826wp6bftszj!TranslucentTB");
 if(!transparent&&File.Exists(oldBar))File.Delete(oldBar);
 }
 Window Dialog(string name,int width,int height,out StackPanel content){
 content=new StackPanel{Margin=new Thickness(23)};
 var win=new Window{Title=name,Owner=this,Width=width,Height=height,Background=Paint(bg),WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.CanMinimize,Content=content,FontFamily=FontFamily,FontSize=13};
 Add(content,Label(name,22,"#FFFFFF")).FontWeight=FontWeights.SemiBold;return win;
 }
 void Volume(){if(player!=null){player.Volume=pref.volume/100.0;player.IsMuted=pref.mute||pref.volume==0||pref.quiet&&covered;}}
 bool covered;
 void Settings(){
 StackPanel box;var w=Dialog("Desempenho e áudio",485,530,out box);
 Add(box,Label("REPRODUÇÃO LOCAL",11,accent),0,18);
 var line=Add(box,Row(),0,10);
 var res=Add(line,new ComboBox{ItemsSource=new[]{"Original","540p","720p","1080p","1440p","2160p"},SelectedIndex=pref.profile,Width=184,Height=32,VerticalContentAlignment=VerticalAlignment.Center});
 var fps=Add(line,new ComboBox{ItemsSource=new[]{"15 FPS","24 FPS","30 FPS","60 FPS"},SelectedIndex=pref.rate,Width=145,Height=32,VerticalContentAlignment=VerticalAlignment.Center},10);
 fps.IsEnabled=res.SelectedIndex!=0;res.SelectionChanged+=delegate{fps.IsEnabled=res.SelectedIndex!=0;};
 var hint=Add(box,Label("Original usa o arquivo sem conversão. Os outros perfis criam uma cópia local para vídeos de até 5 minutos.",12,dim),0,10);hint.TextWrapping=TextWrapping.Wrap;
 var auto=Toggle(box,"Pausar em jogos e janelas maximizadas",eco.IsChecked==true);
 var battery=Toggle(box,"Pausar ao usar bateria",pref.battery);
 Add(box,Label("SOM DO VÍDEO",11,accent),0,22);
 var row=Add(box,Row(),0,10);
 var slider=Add(row,new Slider{Minimum=0,Maximum=100,Width=310,Value=pref.volume,TickFrequency=1,IsSnapToTickEnabled=true});
 var level=Add(row,Label(pref.volume+"%",14,"#FFFFFF"),14);
 var mute=Toggle(box,"Sem som",pref.mute);
 var quiet=Toggle(box,"Silenciar com uma janela maximizada",pref.quiet);
 var avail=Add(box,Label(player==null?"Selecione um vídeo local para ajustar a reprodução.":player.HasAudio?"Faixa de áudio detectada.":"Sem faixa de áudio neste arquivo.",12,dim),0,12);
 slider.ValueChanged+=delegate{pref.volume=(int)slider.Value;level.Text=pref.volume+"%";pref.mute=pref.volume==0;mute.IsChecked=pref.mute;Volume();};
 mute.Click+=delegate{pref.mute=mute.IsChecked==true;Volume();};
 quiet.Click+=delegate{pref.quiet=quiet.IsChecked==true;Volume();};
 w.Closed+=delegate{Save();};
 Add(box,Button("Salvar e aplicar ao vídeo",()=>{
 if(busy){avail.Text="Aguarde o fim da conversão.";return;}
 pref.profile=res.SelectedIndex;pref.rate=fps.SelectedIndex;pref.battery=battery.IsChecked==true;pref.eco=auto.IsChecked==true;eco.IsChecked=pref.eco;Save();w.Close();
 if(active!=null&&active.kind=="Vídeo"&&player!=null){
 SelectItem(active);if(pref.profile==0||Cached(active))Apply();else Optimize();
 }else status.Text="Preferências salvas. Aplique um vídeo para usar o perfil.";
 },true),0,18);
 w.ShowDialog();
 }
 int HeightLimit {get{return new[]{0,540,720,1080,1440,2160}[pref.profile];}}
 int Rate {get{return new[]{15,24,30,60}[pref.rate];}}
 class Listing {public string id,name,url;}
 static byte[] Download(string url,int max){
 var req=(HttpWebRequest)WebRequest.Create(url);req.UserAgent="Mozilla/5.0 AuraDesk";req.Timeout=12000;req.ReadWriteTimeout=12000;req.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
 using(var response=req.GetResponse())using(var stream=response.GetResponseStream())using(var mem=new MemoryStream()){
 byte[] buffer=new byte[16384];int n;
 while((n=stream.Read(buffer,0,buffer.Length))>0){if(mem.Length+n>max)throw new Exception("Conteúdo muito grande.");mem.Write(buffer,0,n);}
 return mem.ToArray();}}
 static List<Listing> Fetch(string query,int index){
 var url="https://steamcommunity.com/workshop/browse/?appid=431960&browsesort=trend&searchtext="+Uri.EscapeDataString(query)+"&p="+index;
 var html=System.Text.Encoding.UTF8.GetString(Download(url,6000000));
 var result=new List<Listing>();
 foreach(Match m in Regex.Matches(html,@"sharedfiles/filedetails/\?id=(\d+)""[^>]*>\s*<img[^>]*src=""(https://images\.steamusercontent\.com/[^""]+)""[^>]*alt=""([^""]*)""")){
 result.Add(new Listing{id=m.Groups[1].Value,url=WebUtility.HtmlDecode(m.Groups[2].Value),name=WebUtility.HtmlDecode(m.Groups[3].Value)});}
 return result;
 }
 static BitmapSource Preview(string url){
 try{using(var stream=new MemoryStream(Download(url,4000000))){
 var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=222;b.StreamSource=stream;b.EndInit();b.Freeze();return b;}}catch{return null;}}
 void Shop(){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 StackPanel box;var win=Dialog("Loja  /  Oficina Steam",970,700,out box);
 var nav=Add(box,Row(),0,13);
 var query=Add(nav,new TextBox{Width=300,Height=36,Padding=new Thickness(10,0,0,0),VerticalContentAlignment=VerticalAlignment.Center,Background=Paint(panel),Foreground=Brushes.White,CaretBrush=Brushes.White,BorderThickness=new Thickness(0)});
 int index=1,seq=0;Action load=null;
 Add(nav,Button("Buscar",()=>{index=1;load();},true),8);
 foreach(string tag in new[]{"Espaço","Anime","Natureza","Jogos"}){
 string word=tag=="Espaço"?"space":tag=="Natureza"?"nature":tag=="Jogos"?"games":"anime";
 Add(nav,Button(tag,()=>{query.Text=word;index=1;load();}),6);}
 Add(nav,Button("‹",()=>{index=Math.Max(1,index-1);load();}),10);
 Add(nav,Button("›",()=>{index++;load();}),5);
 var info=Add(box,Label("",13,accent),0,12);
 var cards=new WrapPanel{Width=880};
 var view=Add(box,new ScrollViewer{Height=430,Content=cards,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},0,9);
 var bottom=Add(box,Row(),0,12);
 Add(bottom,Button("Atualizar instalados",()=>{Scan();info.Text="Biblioteca atualizada  ·  "+items.Count+" itens locais";},true));
 Add(bottom,Button("Abrir Oficina  ↗",()=>Process.Start("steam://openurl/https://steamcommunity.com/app/431960/workshop/")),8);
 Add(bottom,Label("Clique na capa e escolha Inscrever-se no Steam.",12,dim),14);
 var refresh=new DispatcherTimer{Interval=TimeSpan.FromSeconds(12)};
 refresh.Tick+=delegate{Safe(()=>{int n=items.Count;Scan();if(items.Count>n)info.Text="Download concluído. Confira sua biblioteca.";});};
 win.Closed+=delegate{seq++;refresh.Stop();Scan();};
 load=async delegate{
 int ticket=++seq;string term=query.Text.Trim();int p=index;cards.Children.Clear();view.ScrollToTop();info.Text="Buscando na Oficina…";
 try{
 var list=await Task.Run(()=>Fetch(term,p));if(ticket!=seq)return;
 info.Text=list.Count==0?"Nenhum resultado. Tente outro termo ou abra a Oficina.":"Página "+p+"    /    "+list.Count+" resultados    •    Downloads pelo Steam";
 var targets=new List<Image>();
 foreach(var entry in list){
 var card=Add(cards,new StackPanel{Width=211,Height=161,Background=Paint(panel),Cursor=System.Windows.Input.Cursors.Hand,ToolTip=entry.name});
 card.Margin=new Thickness(0,0,9,9);
 targets.Add(Add(card,new Image{Width=211,Height=108,Stretch=Stretch.UniformToFill,ClipToBounds=true}));
 Add(card,Label(entry.name,13,"#FFFFFF"),8,4).Width=194;
 var found=items.FirstOrDefault(i=>i.project!=null&&Path.GetFileName(Path.GetDirectoryName(i.project))==entry.id);
 Add(card,Label(found!=null?"Na biblioteca  →":"Inscrever-se no Steam  ↗",11,accent),8,2);
 card.MouseLeftButtonUp+=delegate{Safe(()=>{
 if(found!=null){win.Close();search.Clear();filter.SelectedIndex=0;var match=items.FirstOrDefault(i=>i.file==found.file);if(match!=null){page=items.IndexOf(match)/8;SelectItem(match);}return;}
 Process.Start("steam://openurl/https://steamcommunity.com/sharedfiles/filedetails/?id="+entry.id);refresh.Start();});};}
 for(int j=0;j<list.Count&&ticket==seq;j+=4){
 var batch=list.Skip(j).Take(4).Select(it=>Task.Run(()=>Preview(it.url))).ToArray();
 var images=await Task.WhenAll(batch);if(ticket!=seq)return;
 for(int k=0;k<images.Length;k++)targets[j+k].Source=images[k];}
 }catch(Exception e){if(ticket==seq)info.Text="Oficina indisponível. "+e.Message;}
 };
 query.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){index=1;load();}};
 win.Loaded+=delegate{query.Focus();load();};win.ShowDialog();
 }
}