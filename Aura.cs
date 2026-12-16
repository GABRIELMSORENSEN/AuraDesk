using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using Forms=System.Windows.Forms;
using D=System.Drawing;
using SW=System.Windows.Window;
using Path=System.IO.Path;
using B=System.Windows.Controls.Button;

[assembly: System.Reflection.AssemblyTitle("Aura Desk")]
[assembly: System.Reflection.AssemblyProduct("Aura Desk")]
[assembly: System.Reflection.AssemblyVersion("1.4.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.4.0.0")]
partial class Aura:SW {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string c,string n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p,IntPtr after,string c,string n);
 [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr h,IntPtr p);
 [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int i);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int i,int value);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,int flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h,int m,IntPtr w,string s,int flags,int timeout,out IntPtr result);
 [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h,int m,int w,int l,int flags,int timeout,out IntPtr result);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool SystemParametersInfo(int a,int b,string c,int d);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RectI rect);
 [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 struct RectI {public int l,t,r,b;}
 [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h,uint key,byte opacity,int flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex,string cls,string text,int style,int x,int y,int width,int height,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr param);
 [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
 IntPtr host;
 static IntPtr zero=IntPtr.Zero;
 static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AuraDesk");
 static string state=Path.Combine(home,"prefs.json"), backup=Path.Combine(home,"original.json");
 static JavaScriptSerializer js=new JavaScriptSerializer();
 public class Pref { public Dictionary<string,Scene> styles=new Dictionary<string,Scene>();public List<string> favorites=new List<string>(),queue=new List<string>(),urls=new List<string>();public bool shuffle=false,rotate=false;public int minutes=15;public string apps=""; public int profile=0,rate=2,volume=15;public bool mute=false,quiet=true,battery=true;public string last="";public bool sync=true,eco=true,start=false,clear=true,still=false;public List<string> files=new List<string>(); }
 Pref pref=new Pref();
 class Item {public string name,file,cover,kind,project;public bool Engine {get{return kind=="Cena"||kind=="Web";}}}
 List<Item> items=new List<Item>();
 Item current,active;

 Forms.NotifyIcon tray;
 SW wall;
 MediaElement player;
 bool paused,manual,quitting,boot;
 int page;
 IntPtr desktop,hw;
 TextBlock title,status,count,meta,foot;
 Grid heroFrame;MediaElement homeMovie;Border homeMirror;bool browsing;DispatcherTimer heroDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(140)};
 void ClearHero(){
 heroDelay.Stop();homeMirror.Background=null;
 if(homeMovie!=null){var old=homeMovie;homeMovie=null;heroFrame.Children.Remove(old);old.Close();}}
 void QueueHero(){
 if(homeMirror==null)return;ClearHero();
 if(current==null||!IsVisible||WindowState==WindowState.Minimized||browsing||quitting)return;
 if(active!=null&&current.file==active.file&&wall!=null&&web==null&&(current.kind!="Vídeo"||player!=null&&!Cached(current))){
 var content=wall.Content as FrameworkElement;
 if(content!=null){homeMirror.Background=new VisualBrush(content){Stretch=Stretch.Uniform};return;}}
 if(current.kind=="Vídeo")heroDelay.Start();}
 void StartHero(){
 heroDelay.Stop();if(current==null||current.kind!="Vídeo"||!IsVisible||browsing||WindowState==WindowState.Minimized)return;
 var it=current;
 var movie=homeMovie=new MediaElement{Stretch=Stretch.Uniform,IsMuted=true,Volume=0,LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Manual};
 heroFrame.Children.Insert(2,movie);
 movie.MediaOpened+=delegate{if(movie==homeMovie)meta.Text="VÍDEO    /    ORIGINAL    "+movie.NaturalVideoWidth+" × "+movie.NaturalVideoHeight;};
 movie.MediaEnded+=delegate{if(movie==homeMovie){movie.Position=TimeSpan.Zero;movie.Play();}};
 movie.MediaFailed+=delegate{if(movie==homeMovie){ClearHero();meta.Text="CAPA    /    VÍDEO INCOMPATÍVEL";}};
 movie.Source=new Uri(it.file);movie.Play();}
 Image hero;
 TextBox search;
 StackPanel library,palette;
 CheckBox sync,eco,start,clear,still;
 ComboBox filter;
 B apply,pause;
 DispatcherTimer timer=new DispatcherTimer();
 const string accent="#FF739D",dim="#ABB1BB",panel="#1C1924",bg="#101014";
 static SolidColorBrush Paint(string hex){return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));}
 static TextBlock Label(string s,double size,string col){return new TextBlock{Text=s,FontSize=size,Foreground=Paint(col),VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};}
 static B Button(string text,Action action,bool primary=false){
 var b=new B{Content=text,Height=36,Background=primary?(Brush)new LinearGradientBrush(Paint("#FF4FA3").Color,Paint("#FFB347").Color,0):Paint("#2A2634"),Foreground=Paint(primary?"#10170C":"#F0F2F5"),FontWeight=FontWeights.SemiBold,Padding=new Thickness(15,0,15,0),BorderThickness=new Thickness(0),Cursor=System.Windows.Input.Cursors.Hand};
 var t=new ControlTemplate(typeof(B));var box=new FrameworkElementFactory(typeof(Border));box.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));box.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(B.BackgroundProperty));box.SetValue(Border.PaddingProperty,new TemplateBindingExtension(B.PaddingProperty));
 var c=new FrameworkElementFactory(typeof(ContentPresenter));c.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);c.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);box.AppendChild(c);t.VisualTree=box;b.Template=t;
 b.MouseEnter+=delegate{b.Opacity=.78;}; b.MouseLeave+=delegate{b.Opacity=1;};b.Click+=delegate{Safe(action);};return b;}
 static void Safe(Action a){try{a();}catch(Exception e){MessageBox.Show(e.Message,"Aura Desk");}}
 static StackPanel Row(){return new StackPanel{Orientation=Orientation.Horizontal};}
 static T Add<T>(Panel p,T el,double x=0,double y=0) where T:FrameworkElement {el.Margin=new Thickness(x,y,0,0);p.Children.Add(el);return el;}
 static CheckBox Toggle(Panel p,string name,bool on){return Add(p,new CheckBox{Content=name,Foreground=Paint("#EAEDF1"),IsChecked=on,FontSize=13,VerticalContentAlignment=VerticalAlignment.Center},0,12);}
 void Save(){File.WriteAllText(state,js.Serialize(pref));}
 [STAThread] static void Main(string[] args){
 Directory.CreateDirectory(home);
 using(var mutex=new System.Threading.Mutex(false,"Local\\AuraDeskDesktop")){
 if(!mutex.WaitOne(0)){File.WriteAllText(Path.Combine(home,"show"),"");return;}
 try{var app=new Application();app.Run(new Aura(args));}catch(Exception e){File.WriteAllText(Path.Combine(home,"error.txt"),e.ToString());MessageBox.Show(e.Message,"Aura Desk");}
 }}
 Aura(string[] args){
 if(File.Exists(state))try{pref=js.Deserialize<Pref>(File.ReadAllText(state));}catch{}
 boot=args.Contains("/tray");
 Title="Aura Desk";Width=1070;Height=748;ResizeMode=ResizeMode.CanMinimize;WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=Paint(bg);FontFamily=new FontFamily("Segoe UI");FontSize=13;
 var main=new StackPanel{Margin=new Thickness(26,19,26,12)};Content=new Viewbox{Child=main,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly};
 var head=Add(main,new Grid{Width=998,Height=42});
 var logo=D.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath);
 Icon=Imaging.CreateBitmapSourceFromHIcon(logo.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
 var brand=Add(head,Row());Add(brand,new Image{Source=Icon,Width=36,Height=36});Add(brand,Label("AURA",22,"#FFFFFF"),10).FontWeight=FontWeights.Bold;var desk=Add(brand,Label("DESK",22,accent),5);desk.FontWeight=FontWeights.Bold;desk.Foreground=new LinearGradientBrush(new GradientStopCollection{new GradientStop(Paint("#957AFF").Color,0),new GradientStop(Paint("#FF4FA3").Color,.5),new GradientStop(Paint("#FFB347").Color,1)},0);
 var actions=Add(head,Row());actions.HorizontalAlignment=HorizontalAlignment.Right;
 Add(actions,Button("Widgets",Widgets));Add(actions,Button("Estúdio",Editor),7);Add(actions,Button("Playlist e Web",Manager),7);Add(actions,Button("Oficina Steam",Shop),7);
 Add(actions,Button("Downloads",Downloads),8);Add(actions,Button("Wallpaper local",LocalWallpaper,true),8);
 var layout=Add(main,Row(),0,19);
 var left=Add(layout,new StackPanel{Width=641});
 var screen=Add(left,new Grid{Width=641,Height=326,ClipToBounds=true,Background=Paint(panel)});
 heroFrame=screen;screen.Background=Brushes.Black;
 hero=Add(screen,new Image{Stretch=Stretch.Uniform});
 homeMirror=Add(screen,new Border());
 RenderOptions.SetBitmapScalingMode(hero,BitmapScalingMode.HighQuality);
 heroDelay.Tick+=delegate{StartHero();};IsVisibleChanged+=delegate{QueueHero();};StateChanged+=delegate{QueueHero();};
 var shade=Add(screen,new Border{Height=119,VerticalAlignment=VerticalAlignment.Bottom,Background=new LinearGradientBrush(Colors.Transparent,Color.FromArgb(240,8,10,14),90)});
 var info=Add(screen,new StackPanel{VerticalAlignment=VerticalAlignment.Bottom});info.Margin=new Thickness(20,0,20,17);
 meta=Add(info,Label("",12,accent));meta.FontWeight=FontWeights.Bold;
 title=Add(info,Label("",24,"#FFFFFF"),0,3);title.FontWeight=FontWeights.SemiBold;
 var tools=Add(left,new Grid{Height=42},0,15);
 count=Add(tools,Label("",16,"#FFFFFF"));count.FontWeight=FontWeights.SemiBold;
 var controls=Add(tools,Row());controls.HorizontalAlignment=HorizontalAlignment.Right;
 Add(controls,Label("Buscar",12,dim));search=Add(controls,new TextBox{Width=112,Height=31,Background=Paint(panel),Foreground=Paint("#FFFFFF"),CaretBrush=Brushes.White,VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(9,0,0,0),BorderThickness=new Thickness(0),ToolTip="Buscar por nome"},6);
 filter=Add(controls,new ComboBox{Width=94,Height=31,ItemsSource=new[]{"Todos","Favoritos","Aura","Vídeo","Foto","GIF","HTML","Web","Cena","Locais"},SelectedIndex=0,VerticalContentAlignment=VerticalAlignment.Center},7);
 Add(controls,Button("‹",()=>{page=Math.Max(0,page-1);Draw();}),7);Add(controls,Button("›",()=>{page++;Draw();}),4);
 library=Add(left,new StackPanel{Height=205},0,6);
 var right=Add(layout,new Border{Background=Paint(panel),CornerRadius=new CornerRadius(14),Width=337,Height=594,Padding=new Thickness(21,17,21,14)},20);
 var side=new StackPanel();right.Child=side;
 Add(side,Label("Personalização",21,"#FFFFFF")).FontWeight=FontWeights.SemiBold;
 Add(side,Label("PALETA DO PAPEL DE PAREDE",11,dim),0,18);
 palette=Add(side,Row(),0,9);
 sync=Toggle(side,"Cores do Windows e das janelas",pref.sync);
 clear=Toggle(side,"Barra transparente via TranslucentTB",pref.clear);
 Add(side,new Border{Background=Paint("#353A42"),Height=1},0,18);
 Add(side,Label("Desempenho",17,"#FFFFFF"),0,13).FontWeight=FontWeights.SemiBold;
 eco=Toggle(side,"Pausar em tela cheia ou maximizada",pref.eco);
 still=Toggle(side,"Usar só a imagem de capa",pref.still);
 start=Toggle(side,"Iniciar com o Windows",pref.start);start.Click+=delegate{pref.start=start.IsChecked==true;RunAtLogin();Save();};
 Add(side,Button("Desempenho e áudio   ›",Settings),0,12);
 apply=Add(side,Button("Aplicar ao desktop",Apply,true),0,18);apply.Height=43;
 pause=Add(side,Button("Pausar animação",Pause),0,8);
 Add(side,Button("Restaurar Windows",Restore),0,8);
 status=Add(side,Label("Selecione um item para começar.",13,accent),0,14);status.TextWrapping=TextWrapping.Wrap;status.Height=53;
 foot=Add(main,Label("",12,dim),0,7);
 search.TextChanged+=delegate{page=0;Draw();};filter.SelectionChanged+=delegate{page=0;Draw();};
 still.Click+=delegate{if(current!=null)SelectItem(current);};
 AllowDrop=true;Drop+=delegate(object s,DragEventArgs e){if(e.Data.GetDataPresent(DataFormats.FileDrop))Safe(()=>Include((string[])e.Data.GetData(DataFormats.FileDrop)));};
 tray=new Forms.NotifyIcon{Icon=logo,Text="Aura Desk",Visible=true};
 var menu=new Forms.ContextMenu();menu.MenuItems.Add("Abrir Aura Desk",delegate{Open();});menu.MenuItems.Add("Pausar / continuar",delegate{Safe(Pause);});menu.MenuItems.Add("Restaurar Windows",delegate{Safe(Restore);});menu.MenuItems.Add("Sair",delegate{quitting=true;Close();});tray.ContextMenu=menu;tray.DoubleClick+=delegate{Open();};
 Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e){if(!quitting){e.Cancel=true;Hide();}else{timer.Stop();StopMedia();tray.Dispose();logo.Dispose();}};
 timer.Interval=TimeSpan.FromSeconds(2);timer.Tick+=delegate{Safe(Tick);};timer.Start();
 Loaded+=delegate{Safe(()=>{Scan();if(args.Contains("/demo")){filter.SelectedIndex=2;SelectItem(items[0]);}if(boot||args.Contains("/resume")){if(boot)Hide();if(current!=null&&current.file==pref.last)Apply();}if(args.Contains("/store"))Shop();if(args.Contains("/downloads"))Downloads();if(args.Contains("/widgets"))Widgets();if(args.Contains("/studio"))Editor();});};
 }
 void Open(){Show();WindowState=WindowState.Normal;Activate();SetForegroundWindow(new WindowInteropHelper(this).Handle);}

 static bool Photo(string f){return ".png .jpg .jpeg .bmp .tif .tiff".Split(' ').Contains(Path.GetExtension(f).ToLowerInvariant());}
 static bool Video(string f){return ".mp4 .wmv .m4v .mov .avi".Split(' ').Contains(Path.GetExtension(f).ToLowerInvariant());}
 static string Local(string dir,string file){
 if(string.IsNullOrEmpty(file))return "";
 var p=Path.GetFullPath(Path.Combine(dir,file));return p.StartsWith(dir+"\\",StringComparison.OrdinalIgnoreCase)&&File.Exists(p)?p:"";}
 void Scan(){
 items.Clear();string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
 var dirs=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 if(!string.IsNullOrEmpty(steam)){
 dirs.Add(Path.GetFullPath(steam));string vdf=Path.Combine(steam,@"steamapps\libraryfolders.vdf");
 if(File.Exists(vdf))foreach(string line in File.ReadLines(vdf)){
 var part=line.Split('"');if(part.Length>3&&part[1]=="path")dirs.Add(part[3].Replace(@"\\",@"\"));}}
 foreach(string root in dirs){

 string dir=Path.Combine(root,@"steamapps\workshop\content\431960");if(!Directory.Exists(dir))continue;
 foreach(string sub in Directory.GetDirectories(dir))try{
 string path=Path.Combine(sub,"project.json");if(!File.Exists(path))continue;
 var data=js.Deserialize<Dictionary<string,object>>(File.ReadAllText(path));Func<string,string> read=k=>data.ContainsKey(k)?Convert.ToString(data[k]):"";
 string type=read("type").ToLowerInvariant(),file=Local(sub,read("file")),preview=Local(sub,read("preview"));
 if(type==""&&data.ContainsKey("preset")&&preview!="")type="scene";
 if(type=="video"&&Video(file)||type=="scene"||type=="web"||Photo(file)){
 string kind=type=="video"?"Vídeo":type=="web"?"Web":type=="scene"?"Cena":"Foto";
 if(kind=="Web"&&file=="")continue;items.Add(new Item{name=read("title").Trim(),file=kind=="Cena"?path:file,cover=Photo(file)?file:preview,kind=kind,project=path});}
 }catch{}}
 items=items.OrderBy(i=>i.Engine).ThenBy(i=>i.name).ToList();
 foreach(var f in pref.files.Where(File.Exists))AddFile(f);
 foreach(var url in pref.urls)items.Insert(0,new Item{name=new Uri(url).Host,file=url,kind="Web",cover=""});
 Presets(items);var eclipse=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Eclipse.png");if(File.Exists(eclipse))AddFile(eclipse);
 if(items.Count==0)AddFile(Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop","WallPaper","") as string);
 page=0;Draw();if(items.Count>0){var chosen=items.FirstOrDefault(i=>i.file==(current==null?pref.last:current.file))??items[0];page=filter.SelectedIndex==0?items.IndexOf(chosen)/8:0;SelectItem(chosen);}
 }
 static bool Other(string f){return new[]{".gif",".htm",".html"}.Contains(Path.GetExtension(f).ToLowerInvariant());}
 void AddFile(string f){if(File.Exists(f)&&(Photo(f)||Video(f)||Other(f))&&!items.Any(i=>i.file==f))items.Insert(0,new Item{name=Path.GetFileNameWithoutExtension(f),file=f,cover=Video(f)?"":f,kind=Photo(f)?"Foto":Video(f)?"Vídeo":f.EndsWith(".gif",StringComparison.OrdinalIgnoreCase)?"GIF":"HTML"});}
 void Include(string[] files){
 var valid=files.Where(x=>File.Exists(x)&&(Photo(x)||Video(x)||Other(x))).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
 if(valid.Length==0){MessageBox.Show("Nenhum arquivo compatível encontrado.");return;}
 foreach(var f in valid.Reverse()){pref.files.Remove(f);pref.files.Add(f);}
 Save();search.Clear();filter.SelectedIndex=9;Scan();
 var list=items.Where(i=>pref.files.Contains(i.file)).ToList();
 int index=list.FindIndex(i=>i.file==valid[0]);
 if(index>=0){page=index/8;Draw();SelectItem(list[index]);}
 }
 void LocalWallpaper(){
 StackPanel box;var w=Dialog("Wallpaper local",530,335,out box);
 Add(box,Label("Use uma foto, GIF ou vídeo salvo no computador.",14,dim),0,13);
 Add(box,Button("Escolher arquivos",()=>{w.Close();Import();},true),0,18);
 Add(box,Button("Importar mídia de uma pasta",()=>{
 using(var folder=new Forms.FolderBrowserDialog{Description="Importar fotos, GIFs e vídeos desta pasta",ShowNewFolderButton=false}){
 if(folder.ShowDialog()!=Forms.DialogResult.OK)return;
 var files=Directory.GetFiles(folder.SelectedPath).Where(f=>Photo(f)||Video(f)||f.EndsWith(".gif",StringComparison.OrdinalIgnoreCase)).ToArray();
 w.Close();Include(files);}}),0,9);
 Add(box,Button("Ver wallpapers locais",()=>{w.Close();search.Clear();filter.SelectedIndex=9;page=0;Draw();var first=items.FirstOrDefault(i=>pref.files.Contains(i.file));if(first!=null)SelectItem(first);}),0,9);
 Add(box,Label("Os arquivos ficam no local de origem. Use Aplicar ao desktop para confirmar.",12,dim),0,14);w.ShowDialog();
 }
 void Import(){var dlg=new OpenFileDialog{Multiselect=true,Filter="Mídia|*.jpg;*.jpeg;*.png;*.bmp;*.tif;*.tiff;*.mp4;*.wmv;*.m4v;*.mov;*.avi;*.gif;*.html;*.htm"};if(dlg.ShowDialog()==true)Include(dlg.FileNames);}
 static BitmapSource Thumb(string path,int size){
 try{if(!File.Exists(path))return null;var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=size;b.UriSource=new Uri(path);b.EndInit();b.Freeze();return b;}catch{return null;}}
 void Draw(){
 library.Children.Clear();var list=items.Where(i=>(filter.SelectedIndex==0||filter.SelectedIndex==1&&pref.favorites.Contains(i.file)||filter.SelectedIndex==9&&pref.files.Contains(i.file)||i.kind==(string)filter.SelectedItem)&&i.name.IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0).ToList();
 int pages=Math.Max(1,(list.Count+7)/8);page=Math.Min(page,pages-1);count.Text="Biblioteca   ·   "+list.Count+"     "+(page+1)+"/"+pages;
 StackPanel row=null;int n=0;
 foreach(var it in list.Skip(page*8).Take(8)){
 if(n%4==0)row=Add(library,Row(),0,n==0?0:9);
 var card=Add(row,new Grid{Width=154,Height=94,Background=Paint(panel),Cursor=System.Windows.Input.Cursors.Hand,ToolTip=it.name},n%4==0?0:8);
 Add(card,new Image{Source=Thumb(it.cover,170),Stretch=Stretch.UniformToFill,ClipToBounds=true});
 var strip=Add(card,new Border{Height=25,Background=Paint("#DC11141B"),VerticalAlignment=VerticalAlignment.Bottom,Padding=new Thickness(7,0,6,0)});
 MenuFor(card,it);strip.Child=Label((pref.favorites.Contains(it.file)?"★ ":"")+(it.Engine?"◇ ":it.kind=="Vídeo"?"▶ ":"")+it.name,11,"#FFFFFF");
 Add(card,new Border{BorderBrush=Paint(it==current?accent:"#383C40"),BorderThickness=new Thickness(it==current?2:1)});
 card.MouseLeftButtonUp+=delegate{Safe(()=>SelectItem(it));};n++;}
 foot.Text=items.Count(i=>i.kind=="Vídeo")+" vídeos    /    "+items.Count(i=>i.kind=="Foto")+" fotos    /    "+items.Count(i=>i.kind=="Cena")+" cenas    /    "+items.Count(i=>i.kind=="Web")+" web        •        Arraste arquivos para importar. Fechar mantém o app na bandeja.";
 }
 Color[] colors;
 static Color Mix(Color a,Color b,double f){return Color.FromRgb((byte)(a.R*(1-f)+b.R*f),(byte)(a.G*(1-f)+b.G*f),(byte)(a.B*(1-f)+b.B*f));}
 void Palette(BitmapSource image){
 var key=Color.FromRgb(104,153,226);
 if(image!=null){
 var bmp=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);int w=bmp.PixelWidth,h=bmp.PixelHeight;byte[] data=new byte[w*h*4];bmp.CopyPixels(data,w*4,0);
 var bins=new Dictionary<int,double>();double top=0;
 for(int i=0;i<data.Length;i+=4*Math.Max(1,w/90)){
 int r=data[i+2],g=data[i+1],b=data[i],mx=Math.Max(r,Math.Max(g,b)),mn=Math.Min(r,Math.Min(g,b));if(mx<50||mn>225||data[i+3]<128)continue;
 int bin=(r/32)*64+(g/32)*8+b/32;double val;bins.TryGetValue(bin,out val);
 val+=Math.Pow(1+(mx-mn)/18.0,2)*mx;bins[bin]=val;
 if(val>top){top=val;key=Color.FromRgb((byte)r,(byte)g,(byte)b);}}}
 if(Math.Max(key.R,Math.Max(key.G,key.B))<125)key=Mix(key,Colors.White,.27);
 colors=Enumerable.Range(0,8).Select(i=>Mix(key,i<3?Colors.White:Colors.Black,Math.Abs(i-3)*.21)).ToArray();
 palette.Children.Clear();foreach(Color c in colors.Take(7)){var tile=Add(palette,new Border{Background=new SolidColorBrush(c),Width=38,Height=31,CornerRadius=new CornerRadius(5),ToolTip=c.ToString()},0);tile.Margin=new Thickness(0,0,4,0);}
 }
 void SelectItem(Item it){
 current=it;title.Text=it.name;meta.Text=it.kind.ToUpperInvariant()+(it.project==null?"   /   LOCAL":"   /   OFICINA STEAM");
 hero.Source=Thumb(it.cover,1080);Palette(hero.Source as BitmapSource);QueueHero();
 bool ext=it.kind=="Cena";apply.Content=ext?"Aplicar capa da cena":"Aplicar ao desktop";
 status.Text=ext?"Cena proprietária. Apenas a capa está disponível para efeitos.":it.kind=="Web"||it.kind=="HTML"?"Use apenas páginas de confiança. O navegador usa um perfil isolado.":hero.Source==null?"A prévia será extraída do vídeo ao aplicar.":"Confira a paleta e aplique quando quiser.";Draw();
 }
 const string DesktopKey=@"Control Panel\Desktop",Acc=@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent",Dwm=@"Software\Microsoft\Windows\DWM",Theme=@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
 static string[] keys={DesktopKey+"|WallPaper",DesktopKey+"|WallpaperStyle",DesktopKey+"|TileWallpaper",Acc+"|AccentPalette",Acc+"|AccentColorMenu",Acc+"|StartColorMenu",Dwm+"|AccentColor",Dwm+"|ColorPrevalence",Dwm+"|ColorizationColor",Theme+"|ColorPrevalence",Theme+"|EnableTransparency",Theme+"|SystemUsesLightTheme"};
 static void Put(string key,string name,object val){using(var k=Registry.CurrentUser.CreateSubKey(key)){if(val==null)k.DeleteValue(name,false);else k.SetValue(name,val);}}
 static void Snapshot(){
 if(File.Exists(backup))return;
 var values=new Dictionary<string,string>();foreach(var s in keys){
 var a=s.Split('|');object v=Registry.GetValue("HKEY_CURRENT_USER\\"+a[0],a[1],null);values[s]=v==null?null:v is byte[]?"b"+Convert.ToBase64String((byte[])v):v is int?"i"+v:"s"+v;}
 File.WriteAllText(backup,js.Serialize(values));}
 static void Broadcast(){IntPtr res;SendMessageTimeout((IntPtr)65535,26,zero,"ImmersiveColorSet",2,200,out res);SendMessageTimeout((IntPtr)65535,0x320,(int)Registry.GetValue("HKEY_CURRENT_USER\\"+Dwm,"ColorizationColor",0),1,2,200,out res);}
 static int Packed(Color c){return unchecked((int)0xff000000)|(c.B<<16)|(c.G<<8)|c.R;}
 void Tint(){
 Put(Acc,"AccentPalette",colors.SelectMany(c=>new byte[]{c.R,c.G,c.B,255}).ToArray());
 Put(Acc,"AccentColorMenu",Packed(colors[3]));Put(Acc,"StartColorMenu",Packed(colors[5]));
 Put(Dwm,"AccentColor",Packed(colors[3]));Put(Dwm,"ColorPrevalence",1);
 var c1=colors[3];Put(Dwm,"ColorizationColor",unchecked((int)0xc4000000)|(c1.R<<16)|(c1.G<<8)|c1.B);
 Put(Theme,"SystemUsesLightTheme",0);Put(Theme,"ColorPrevalence",pref.clear?0:1);Broadcast();}
 void Restore(){pref.rotate=false;
 StopMedia();if(File.Exists(backup)){
 var values=js.Deserialize<Dictionary<string,string>>(File.ReadAllText(backup));
 foreach(var pair in values){var a=pair.Key.Split('|');string v=pair.Value;object val=null;
 if(v!=null){if(v[0]=='b')val=Convert.FromBase64String(v.Substring(1));else if(v[0]=='i')val=int.Parse(v.Substring(1));else val=v.Substring(1);}Put(a[0],a[1],val);}
 string old=values[keys[0]]??"s";if(!SystemParametersInfo(20,0,old.Substring(1),3))throw new Exception("Falha ao restaurar o fundo. Backup mantido.");Broadcast();File.Delete(backup);}
 Bar(false);pref.last="";Save();status.Text="Tema restaurado. Configuração anterior da barra recuperada.";}
 void RunAtLogin(){Put(@"Software\Microsoft\Windows\CurrentVersion\Run","AuraDesk",pref.start?"\""+Forms.Application.ExecutablePath+"\" /tray":null);}

 void Apply(){
 if(current==null)return;
 var it=current;bool cover=still.IsChecked==true;
 if(it.kind=="Cena"&&!File.Exists(it.cover))throw new Exception("Cena sem capa acessível.");
 if(cover&&!File.Exists(it.cover)&&it.kind!="Vídeo")throw new Exception("Capa indisponível.");
 Snapshot();ClearHero();StopMedia();active=it;manual=false;paused=false;
 pref.last=it.file;pref.sync=sync.IsChecked==true;pref.eco=eco.IsChecked==true;pref.start=start.IsChecked==true;pref.clear=clear.IsChecked==true;pref.still=cover;
 next=DateTime.Now.AddMinutes(pref.minutes);
 if(!cover&&(it.kind=="HTML"||it.kind=="Web"))Browser(it);
 else if(!cover&&it.kind!="Vídeo"&&(it.kind=="GIF"||StyleFor(it).Enabled)){
 var pic=Thumb(it.cover,Math.Min(3840,Forms.SystemInformation.VirtualScreen.Width));if(pic==null)throw new Exception("Imagem indisponível.");
 Mount(Compose(it,new Image{Source=pic}));status.Text="Cena ativa no desktop.";
 }else if(it.kind!="Vídeo"||cover&&File.Exists(it.cover)){
 var pic=Thumb(it.cover,Math.Min(3840,Forms.SystemInformation.VirtualScreen.Width));if(pic==null)throw new Exception("Imagem indisponível.");
 SetPhoto(pic);
 }else{Play(it);}
 Bar(pref.clear);
 if(pref.sync&&hero.Source!=null)Tint();RunAtLogin();Save();QueueHero();
 }
 void SetPhoto(BitmapSource pic){
 var bmp=new BmpBitmapEncoder();bmp.Frames.Add(BitmapFrame.Create(pic));var path=Path.Combine(home,"desktop.bmp");
 using(var stream=File.Create(path))bmp.Save(stream);
 Put(DesktopKey,"WallpaperStyle","10");Put(DesktopKey,"TileWallpaper","0");
 if(!SystemParametersInfo(20,0,path,3))throw new Exception("O Windows recusou a imagem.");
 status.Text="Imagem aplicada pelo Windows. Nenhum vídeo em execução.";}
 void Attach(){
 var prog=FindWindow("Progman",null);IntPtr res;
 SendMessageTimeout(prog,0x52c,13,0,2,800,out res);SendMessageTimeout(prog,0x52c,13,1,2,800,out res);
 var icons=FindWindowEx(prog,zero,"SHELLDLL_DefView",null);
 var worker=FindWindowEx(prog,zero,"WorkerW",null);
 bool raised=icons!=zero&&worker!=zero;
 desktop=raised?prog:zero;
 if(!raised){
 IntPtr p=zero;while((p=FindWindowEx(zero,p,null,null))!=zero){
 if(FindWindowEx(p,zero,"SHELLDLL_DefView",null)!=zero){desktop=FindWindowEx(zero,p,"WorkerW",null);break;}}}
 if(desktop==zero)throw new Exception("Área de trabalho indisponível. Tente aplicar novamente.");
 hw=new WindowInteropHelper(wall).EnsureHandle();
 SetWindowLong(hw,-16,(GetWindowLong(hw,-16)&0x0fffffff)|0x40000000);
 SetWindowLong(hw,-20,(GetWindowLong(hw,-20)&~0x40000)|0x80000a0);
 var bounds=Forms.SystemInformation.VirtualScreen;
 host=CreateWindowEx(raised?0x80800a0:0x80000a0,"Static","AuraHost",0x42000000,0,0,bounds.Width,bounds.Height,desktop,zero,zero,zero);
 if(host==zero||raised&&!SetLayeredWindowAttributes(host,0,255,2))throw new Exception("Falha no painel de vídeo.");
 SetParent(hw,host);
 if(GetParent(hw)!=host)throw new Exception("Não foi possível colocar o vídeo atrás dos ícones.");
 wall.Show();
 SetWindowPos(hw,zero,0,0,bounds.Width,bounds.Height,0x50);
 SetWindowPos(host,raised?icons:zero,0,0,bounds.Width,bounds.Height,0x50);
 }
 string low=Path.Combine(home,"low.mp4"),stamp=Path.Combine(home,"low.txt");
 string Stamp(Item it){return "audio2|"+HeightLimit+"|"+Rate+"|"+it.file+"|"+File.GetLastWriteTimeUtc(it.file).Ticks;}
 bool Cached(Item it){return pref.profile!=0&&File.Exists(low)&&File.Exists(stamp)&&File.ReadAllText(stamp)==Stamp(it);}
 bool busy;
 void Optimize(){
 if(busy){status.Text="Aguarde a conversão atual.";return;}
 if(current==null||current.kind!="Vídeo"||active!=current||player==null){status.Text="Aplique um vídeo antes de otimizar.";return;}
 
 if(Cached(current)){status.Text="Cópia econômica já em uso.";return;}
 if(!player.NaturalDuration.HasTimeSpan||player.NaturalDuration.TimeSpan.TotalMinutes>5){status.Text="Otimização disponível para vídeos de até 5 minutos.";return;}
 var it=current;string tmp=Path.Combine(home,"building.mp4");
 var ff=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WinGet\Links\ffmpeg.exe");
 var proc=new Process{StartInfo=new ProcessStartInfo(File.Exists(ff)?ff:"ffmpeg.exe",string.Format(@"-nostdin -loglevel error -y -i ""{0}"" -t 300 -c:a aac -b:a 128k -vf ""fps={2},scale=w='min({3},iw)':h='min({4},ih)':force_original_aspect_ratio=decrease:force_divisible_by=2"" -c:v libx264 -threads 3 -preset veryfast -pix_fmt yuv420p -crf 21 -maxrate 6M -bufsize 12M ""{1}""",it.file,tmp,Rate,HeightLimit*16/9,HeightLimit)){CreateNoWindow=true,UseShellExecute=false},EnableRaisingEvents=true};
 proc.Exited+=delegate{Dispatcher.BeginInvoke(new Action(()=>Safe(()=>{
 busy=false;int code=proc.ExitCode;proc.Dispose();
 if(code!=0||!File.Exists(tmp)){status.Text="Falha ao otimizar. Original preservado.";return;}
 if(active!=it||current!=it){File.Delete(tmp);return;}StopMedia();
 if(File.Exists(low))File.Replace(tmp,low,null);else File.Move(tmp,low);
 File.WriteAllText(stamp,Stamp(it));SelectItem(it);Apply();
 })));};
 proc.Start();busy=true;status.Text="Otimizando em segundo plano…";
 }
 void Play(Item it){
 status.Text="Carregando vídeo…";
 player=new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Manual,IsMuted=true,Volume=0,Stretch=Stretch.UniformToFill};
 wall=new SW{Title="Aura Background",ShowActivated=false,ShowInTaskbar=false,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Content=Compose(it,player),Background=Brushes.Black,Width=Forms.SystemInformation.VirtualScreen.Width,Height=Forms.SystemInformation.VirtualScreen.Height};
 var media=player;
 media.MediaEnded+=delegate{if(media==player){media.Position=TimeSpan.Zero;if(!paused)media.Play();}};
 media.MediaFailed+=delegate(object sender,ExceptionRoutedEventArgs e){if(media==player){StopMedia();status.Text="Codec indisponível. Tente MP4 H.264 ou use a capa.";Open();}};
 media.MediaOpened+=delegate{
 if(player!=media)return;
 Volume();
 if(!pref.still&&pref.profile!=0&&!Cached(it)&&it==current&&!busy){Safe(Optimize);}
 else status.Text=(Cached(it)?Rate+" FPS  •  ":"Em reprodução   •   ")+media.NaturalVideoWidth+" × "+media.NaturalVideoHeight;
 var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(720)};
 delay.Tick+=delegate{delay.Stop();if(player!=media)return;Safe(()=>{
 if(!File.Exists(it.cover)){
 int w=pref.still?1920:640,h=Math.Max(1,(int)(w*media.ActualHeight/Math.Max(1,media.ActualWidth)));
 var img=new RenderTargetBitmap(w,h,96*w/Math.Max(1,media.ActualWidth),96*h/Math.Max(1,media.ActualHeight),PixelFormats.Pbgra32);img.Render(media);
 if(it==current){hero.Source=img;Palette(img);if(pref.sync)Tint();}
 if(pref.still){StopMedia();SetPhoto(img);}
 }
 Tick();});};delay.Start();};
 try{Attach();media.Source=new Uri(Cached(it)?low:it.file);media.Play();}catch{StopMedia();throw;}
 }
 void StopMedia(){ClearHero();
 ResetStudio();
 if(player!=null){var prev=player;player=null;prev.Close();}
 if(wall!=null){wall.Close();wall=null;}
 if(host!=zero){DestroyWindow(host);host=zero;}
 active=null;manual=false;paused=false;pause.Content="Pausar animação";
 }
 void Pause(){
 if(wall==null)return;
 manual=!manual;pause.Content=manual?"Continuar animação":"Pausar animação";Tick();}
 void Tick(){
 string request=Path.Combine(home,"show");if(File.Exists(request)){File.Delete(request);Open();}
 if(pref.rotate&&pref.queue.Count>0&&DateTime.Now>=next&&!busy){next=DateTime.Now.AddMinutes(pref.minutes);Next();}
 if(wall==null)return;
 IntPtr fg=GetForegroundWindow();RectI r;bool full=false;
 if(fg!=zero&&fg!=desktop&&fg!=hw&&fg!=FindWindow("Progman",null)&&GetWindowRect(fg,out r)){
 var s=Forms.Screen.FromHandle(fg).Bounds;full=IsZoomed(fg)||(r.l<=s.Left&&r.t<=s.Top&&r.r>=s.Right&&r.b>=s.Bottom);}
 covered=full;Volume();bool stop=manual||Blocked()||pref.eco&&full||pref.battery&&Forms.SystemInformation.PowerStatus.PowerLineStatus==Forms.PowerLineStatus.Offline;
 if(stop==paused)return;paused=stop;if(animation!=null){if(stop)animation.Stop();else animation.Start();}if(player!=null){if(stop)player.Pause();else player.Play();}if(web!=null&&web.CoreWebView2!=null){if(stop){web.CoreWebView2.IsMuted=true;web.CoreWebView2.TrySuspendAsync();}else{web.CoreWebView2.Resume();web.CoreWebView2.IsMuted=pref.mute;}}
 status.Text=paused?(manual?"Pausado.":"Economia ativa. Reprodução pausada."):"Em reprodução   •   "+active.name;
 }
}