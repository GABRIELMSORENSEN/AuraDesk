using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class Aura {
 static string requested;
 static Listing TestLookup(string id){return new Listing{id=id,name="Fixture "+id,url=""};}
 static PublicFile TestDetails(string id){
  return new PublicFile{publishedfileid=id,consumer_app_id=431960,result=1,
   filename="clip.gif",file_url=id=="1234567895"?"https://images.steamusercontent.com/slow.gif":(id=="1234567891"||id.StartsWith("77777"))?"https://images.steamusercontent.com/clip.gif":null,
   file_size=new FileInfo(Path.Combine(home,"clip.gif")).Length.ToString()};
 }
 static IEnumerable<DependencyObject> Children(DependencyObject parent){
  foreach(var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>()){
   yield return child;
   foreach(var nested in Children(child))yield return nested;
  }
 }
 Button FindButton(string title){return Children(this).OfType<Button>().FirstOrDefault(b=>b.IsVisible&&b.IsEnabled&&(string)b.Content==title);}
 static async Task Until(Func<bool> condition,string message){
  for(int n=0;n<400;n++){if(condition())return;await Task.Delay(50);}
  throw new Exception("Timeout "+message);
 }
 async Task Click(string title){
  await Until(()=>FindButton(title)!=null,title);
  var button=FindButton(title);
  button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
 }
 static void AssertTest(bool ok,string message){if(!ok)throw new Exception(message);}
 static void TraceTest(string text){File.AppendAllText(Path.Combine(home,"results.txt"),text+Environment.NewLine);}
 async Task Exercise(string id,string kind){
  requested=null;
  Shop(id);
  await Click("Baixar");
  AssertTest(pref.pendingSteam.ContainsKey(id),"ID");
  if(kind=="Vídeo"){
   await Until(()=>requested==id,"fallback");
   AssertTest(transfers[id].Errors.Contains("Access Denied")&&File.ReadAllText(Path.Combine(home,"oficina.log")).Contains(id),"log");
   await Click("‹  Voltar");
   await Click("‹  Voltar");
   AssertTest(pref.pendingSteam.ContainsKey(id)&&pageTop==null,"sair da Oficina");
   Shop(id);
   await Until(()=>FindButton("Parar de acompanhar")!=null,"retomar fila");
   AssertTest(FindButton("Baixar")==null,"pedido duplicado");
   TraceTest("PASS fila ao voltar à Oficina");
   var folder=Path.Combine(CmdContent,id);
   Directory.CreateDirectory(folder);
   File.Copy(Path.Combine(home,"clip.mp4"),Path.Combine(folder,"clip.mp4"));
   File.WriteAllText(Path.Combine(folder,"project.json"),"{\"type\":\"video\",\"file\":\"clip.mp4\",\"title\":\"video\"}");
   var manifest=Path.Combine(CmdRoot,"steamapps","workshop","appworkshop_431960.acf");
   File.WriteAllText(manifest,"\"WorkshopItemsInstalled\" { } \"WorkshopItemDetails\" { \""+id+"\" {} }");
   Scan();
   AssertTest(ById(id)==null&&FindButton("Aplicar")==null,"importação prematura");
   File.WriteAllText(manifest,"\"WorkshopItemsInstalled\" { \""+id+"\" { \"manifest\" \"123\" } }");
   nextCheck=DateTime.MinValue;CheckPending();
  }
  await Until(()=>FindButton("Aplicar")!=null,"importação "+kind);
  AssertTest(ById(id).kind==kind&&!pref.pendingSteam.ContainsKey(id)&&FindButton("Baixar")==null,"biblioteca");
  var local=ById(id);
  AssertTest(Path.GetDirectoryName(local.file)==Path.Combine(OriginalRoot,id),"cópia local");
  var meta=js.Deserialize<Dictionary<string,object>>(File.ReadAllText(local.project));
  AssertTest((string)meta["workshopid"]==id&&(string)meta["auraSHA256"]==MediaDigest(local.file,System.Threading.CancellationToken.None),"SHA-256");
  AssertTest(Thumb(local.cover,64)!=null,"miniatura");
  if(kind=="Vídeo")File.Move(Path.Combine(CmdContent,id,"clip.mp4"),Path.Combine(CmdContent,id,"offline.mp4"));
  await Click("Aplicar");
  await Until(()=>active!=null&&WorkshopId(active)==id&&wall!=null&&wall.IsVisible&&(kind=="GIF"||player.NaturalVideoWidth==160),"wall "+kind);
  AssertTest(GetParent(hw)==host&&host!=IntPtr.Zero&&pref.last==active.file,"montagem");
  StopMedia();Scan();
  AssertTest(items.Count(x=>WorkshopId(x)==id)==1,"duplicação");
  TraceTest("PASS "+id+" "+kind+" Oficina > Baixar > Importar > Aplicar");
 }
 async Task QueueTests(){
  var ids=Enumerable.Range(0,5).Select(n=>"777770000"+n).ToArray();
  foreach(var id in ids){
   BeginTransfer(id,id,null);
   BeginTransfer(id,id,null);
  }
  AssertTest(transferSlots.CurrentCount==0&&pref.pendingSteam.Count==5,"limite concorrente");
  await Until(()=>ids.All(id=>ById(id)!=null),"fila paralela");
  AssertTest(ids.All(id=>items.Count(x=>WorkshopId(x)==id)==1),"duplicação paralela");
  TraceTest("PASS cinco pedidos, três vagas e IDs duplicados");
  const string restore="7777700011";
  pref.resumeSteam.Add(restore);pref.pendingSteam[restore]="interrompido";Save();
  pref=js.Deserialize<Pref>(File.ReadAllText(state));
  ResumeTransfers();
  await Until(()=>ById(restore)!=null,"recuperação");
  AssertTest(!pref.resumeSteam.Contains(restore)&&!pref.pendingSteam.ContainsKey(restore),"limpeza após recuperação");
  TraceTest("PASS recuperação de um pedido persistido");
  const string bad="7777700022";
  var broken=Directory.CreateDirectory(Path.Combine(home,"simulated",bad)).FullName;
  File.WriteAllText(Path.Combine(broken,"project.json"),"{\"file\":\"bad.mp4\",\"type\":\"video\"}");
  File.WriteAllBytes(Path.Combine(broken,"bad.mp4"),new byte[20]);
  var candidate=CompletedItem(broken);
  pref.pendingSteam[bad]="corrompido";
  AssertTest(!await ImportReady(bad,candidate,GetTransfer(bad))&&!Directory.Exists(Path.Combine(OriginalRoot,bad))&&ById(bad)==null,"arquivo corrompido");
  StopTransfer(bad);
  TraceTest("PASS rejeição de MP4 corrompido antes da publicação local");
 }
 async Task LivePage(){
  const string id="3852490266";
  Shop(id);
  await Click("Baixar");
  for(int n=0;n<2400;n++){
   if(ById(id)!=null||transfers.ContainsKey(id)&&!IsBusyTransfer(id))break;
   await Task.Delay(100);
  }
  if(ById(id)!=null){
   AssertTest(ById(id).kind=="Vídeo"&&ById(id).file.StartsWith(OriginalRoot),"original local");
   await Click("Aplicar");
   await Until(()=>active!=null&&player!=null&&player.NaturalVideoWidth>0&&wall.IsVisible,"reprodução real");
   TraceTest("PASS download e aplicação pela Steam "+id);StopMedia();return;
  }
  var job=transfers[id];
  AssertTest(job.Errors.Contains("Sem URL")&&job.Errors.Contains("SteamCMD")&&job.Message.Contains("Confirme a inscrição"),job.Label);
  AssertTest(FindButton("Aplicar")==null&&pref.pendingSteam.ContainsKey(id),"estado incorreto");
  TraceTest("PASS Steam real "+id+" "+job.Label);
  await Click("Parar de acompanhar");
 }
 static int MagentaPixels(){
  var screen=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
  using(var image=new System.Drawing.Bitmap(screen.Width,1)){
   using(var g=System.Drawing.Graphics.FromImage(image))g.CopyFromScreen(screen.Left,screen.Bottom-6,0,0,image.Size);
   return Enumerable.Range(0,image.Width).Count(x=>{
    var c=image.GetPixel(x,0);return c.R>180&&c.G<80&&c.B>180;
   });
  }
 }
 async Task TestBar(){
  var original=File.ReadAllBytes(ttb);
  File.WriteAllBytes(Path.Combine(home,"bar-backup.json"),original);
  var baseline=File.ReadAllText(ttb).Replace("\"clear\"","\"opaque\"").Replace("#00000000","#FF00FFFF");
  try{
   File.WriteAllText(ttb,baseline);
   await Until(()=>MagentaPixels()>300,"referência opaca");
   int before=MagentaPixels();
   clear.IsChecked=true;
   var elapsed=System.Diagnostics.Stopwatch.StartNew();
   clear.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
   await Until(()=>MagentaPixels()<before/3,"transparência");
   TraceTest("PASS barra transparente em "+elapsed.ElapsedMilliseconds+" ms, pixels de referência "+before+" > "+MagentaPixels());
   AssertTest(active==null&&js.Deserialize<Pref>(File.ReadAllText(state)).clear,"preferência");
   clear.IsChecked=false;
   clear.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
   await Until(()=>MagentaPixels()>300,"restauração");
   AssertTest(File.ReadAllText(ttb)==baseline&&!js.Deserialize<Pref>(File.ReadAllText(state)).clear,"restaurar configuração");
   TraceTest("PASS restauração da barra sem reaplicar wallpaper");
  }finally{File.WriteAllBytes(ttb,original);}
 }
 [STAThread] public static void Main(){
  home=AppDomain.CurrentDomain.BaseDirectory;
  state=Path.Combine(home,"prefs.json");backup=Path.Combine(home,"original.json");
  PrepareLibrary();
  var app=new Application();
  var ui=new Aura(new string[0]);
  ui.timer.Stop();ui.sync.IsChecked=false;
  ui.Loaded+=async delegate{
   try{
    await Task.Delay(100);
    if(Environment.GetCommandLineArgs().Contains("/taskbar")){
     await ui.TestBar();TraceTest("PASS all");return;
    }
    if(Environment.GetCommandLineArgs().Contains("/live")){
     await ui.LivePage();
     TraceTest("PASS all");return;
    }
    await ui.QueueTests();
    await ui.Exercise("1234567891","GIF");
    await ui.Exercise("1234567892","Vídeo");
    await ui.Exercise("1234567893","GIF");
    AssertTest(requested==null,"fallback após sucesso");
    const string slow="1234567895";
    ui.Shop(slow);
    await ui.Click("Baixar");
    await Until(()=>Directory.GetFiles(home,"*.part",SearchOption.AllDirectories).Length!=0,"arquivo parcial");
    await ui.Click("Cancelar download");
    await Until(()=>!Directory.GetDirectories(home,"download-*").Any(),"limpeza de arquivo parcial");
    AssertTest(requested==null&&ui.ById(slow)==null&&!ui.pref.pendingSteam.ContainsKey(slow),"cancelamento de mídia");
    TraceTest("PASS cancelar transferência parcial sem abrir Steam");
    ui.pageTop.Close();ui.pageTop.Close();
    const string canceled="1234567894";
    ui.Shop(canceled);
    await ui.Click("Baixar");
    await Until(()=>requested==canceled,"pedido de teste");
    await ui.Click("Parar de acompanhar");
    await Until(()=>ui.FindButton("Baixar")!=null,"tentar novamente");
    AssertTest(!ui.pref.pendingSteam.ContainsKey(canceled)&&!js.Deserialize<Pref>(File.ReadAllText(state)).pendingSteam.ContainsKey(canceled),"cancelamento");
    TraceTest("PASS parar acompanhamento");
    TraceTest("PASS all");
   }catch(Exception e){
    TraceTest("FAIL "+e+" "+ui.status.Text);
    foreach(var job in ui.transfers.Values)TraceTest(job.Label);
    Environment.ExitCode=1;
   }finally{ui.quitting=true;ui.Close();}
  };
  app.Run(ui);
 }
}
