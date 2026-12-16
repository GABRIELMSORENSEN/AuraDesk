using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

partial class Aura {
 sealed class Transfer {
  public string Message,Errors="";
  public int Percent=-1;
  public bool Busy;
  public CancellationTokenSource Stop=new CancellationTokenSource();
  public string Label { get {return Message+(Errors==""?"":" · "+Errors);} }
 }
 readonly Dictionary<string,Transfer> transfers=new Dictionary<string,Transfer>();
 readonly SemaphoreSlim transferSlots=new SemaphoreSlim(3,3);
 readonly SemaphoreSlim importSlots=new SemaphoreSlim(2,2);
 readonly SemaphoreSlim commandSlot=new SemaphoreSlim(1,1);
 static string CmdRoot {get{return Path.Combine(home,"SteamCMD");}}
 static string CmdContent {get{return Path.Combine(CmdRoot,WorkshopSuffix);}}
 static bool ValidId(string id){ulong n;return id!=null&&Regex.IsMatch(id,@"\A[0-9]{5,18}\z")&&ulong.TryParse(id,out n)&&n!=0;}
 void NotifyTransfers(){if(PendingChanged!=null)PendingChanged();}
 void ReportFailure(string id,Transfer job,string method,Exception ex){
  string error=method+" · "+ex.Message;
  job.Errors+=(job.Errors==""?"":" / ")+error;
  try{File.AppendAllText(Path.Combine(home,"oficina.log"),DateTime.Now.ToString("s")+" "+id+" "+error+Environment.NewLine);}
  catch(IOException){job.Errors+=" / Falha ao gravar histórico.";}
  catch(UnauthorizedAccessException){job.Errors+=" / Histórico sem permissão de escrita.";}
  NotifyTransfers();
 }
 void StopTransfer(string id){
  Transfer job;
  if(transfers.TryGetValue(id,out job))job.Stop.Cancel();
  transfers.Remove(id);pref.resumeSteam.Remove(id);pref.pendingSteam.Remove(id);Save();NotifyTransfers();
 }
 static void CommunityPage(string id){
  if(!ValidId(id))throw new Exception("ID inválido.");
  Process.Start(new ProcessStartInfo("steam://url/CommunityFilePage/"+id){UseShellExecute=true});
 }
 static void FetchWithAccount(string id,CancellationToken token){
  var exe=Path.Combine(CmdRoot,"steamcmd.exe");
  string config=Path.Combine(CmdRoot,"account.txt");
  if(!File.Exists(exe)||!File.Exists(config))throw new IOException("SteamCMD sem configuração.");
  string account=File.ReadAllText(config).Trim();
  if(!Regex.IsMatch(account,@"\A[a-zA-Z0-9_]{2,64}\z")||account.Equals("anonymous",StringComparison.OrdinalIgnoreCase))
   throw new IOException("Nome da conta inválido.");
  var args="+@ShutdownOnFailedCommand 1 +@NoPromptForPassword 1 +login "+account+" +workshop_download_item 431960 "+id+" validate +quit";
  var info=new ProcessStartInfo(exe,args){WorkingDirectory=CmdRoot,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
  token.ThrowIfCancellationRequested();
  using(var p=Process.Start(info))
  using(token.Register(()=>{try{if(!p.HasExited)p.Kill();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}})){
   p.StandardInput.Close();
   var output=p.StandardOutput.ReadToEndAsync();
   var errors=p.StandardError.ReadToEndAsync();
   if(!p.WaitForExit(1800000)){p.Kill();throw new IOException("Tempo esgotado no SteamCMD.");}
   token.ThrowIfCancellationRequested();
   string log=output.Result+"\n"+errors.Result;
   if(log.IndexOf("No cached credentials",StringComparison.OrdinalIgnoreCase)>=0||log.IndexOf("Cached credentials not found",StringComparison.OrdinalIgnoreCase)>=0)
    throw new IOException("SteamCMD precisa do primeiro login. Consulte Pendentes.");
   if(p.ExitCode!=0||!log.Contains("Success. Downloaded item "+id+" ")){
    var reason=Regex.Match(log,@"(?i)Failure|Access Denied|No subscription|Invalid Password|Steam Guard|Not logged on|Timeout|Disk write failure|Missing license");
    throw new IOException("SteamCMD "+(reason.Success?reason.Value:"código "+p.ExitCode+", sem confirmação. Verifique a sessão e a licença."));
   }
   if(!InstalledProject(Path.Combine(CmdContent,id)))throw new IOException("SteamCMD sem projeto compatível concluído.");
  }
 }
 void FinishTransfer(string id,Item found){
  Transfer job;
  if(transfers.TryGetValue(id,out job))job.Stop.Cancel();
  transfers.Remove(id);pref.resumeSteam.Remove(id);pref.pendingSteam.Remove(id);
  items.RemoveAll(x=>WorkshopId(x)==id);items.Insert(0,found);
  Save();Draw();NotifyTransfers();
 }
 bool IsBusyTransfer(string id){
  Transfer job;return transfers.TryGetValue(id,out job)&&job.Busy;
 }
 Transfer GetTransfer(string id){
  Transfer job;
  if(!transfers.TryGetValue(id,out job))transfers[id]=job=new Transfer{Message="Aguardando instalação"};
  return job;
 }
 void ResumeTransfers(){
  foreach(var id in pref.resumeSteam.ToArray()){
   string title;
   if(ValidId(id)&&pref.pendingSteam.TryGetValue(id,out title)&&!IsBusyTransfer(id))
    BeginTransfer(id,title,null,true);
   else pref.resumeSteam.Remove(id);
  }
  nextCheck=DateTime.MinValue;
 }
 async Task<bool> ImportReady(string id,Item it,Transfer job){
  var token=job.Stop.Token;
  job.Busy=true;job.Message="Verificando e importando…";job.Percent=-1;NotifyTransfers();
  try{
   var title=pref.pendingSteam[id];
   await importSlots.WaitAsync(token);
   try{
    var progress=new Progress<int>(value=>{
     if(!token.IsCancellationRequested&&job.Busy){
      job.Percent=value;job.Message="Importando · "+value+"%";NotifyTransfers();
     }
    });
    var local=await Task.Run(()=>ImportInstalled(it,title,((IProgress<int>)progress).Report,token));
    token.ThrowIfCancellationRequested();
    FinishTransfer(id,local);
    return true;
   }finally{importSlots.Release();}
  }catch(OperationCanceledException){}
  catch(Exception ex){
   if(!token.IsCancellationRequested){
    job.Message="Falha na importação";job.Percent=-1;
    if(!job.Errors.Contains(ex.Message))ReportFailure(id,job,"Biblioteca",ex);
   }
  }finally{job.Busy=false;if(!token.IsCancellationRequested)NotifyTransfers();}
  return false;
 }
 async void BeginTransfer(string id,string title,PublicFile source,bool recovering=false){
  if(!ValidId(id)){status.Text="ID inválido.";return;}
  if(IsBusyTransfer(id)||!recovering&&pref.pendingSteam.ContainsKey(id))return;
  var job=new Transfer{Busy=true,Message=recovering?"Recuperando pedido…":"Na fila…"};
  if(!pref.resumeSteam.Contains(id))pref.resumeSteam.Add(id);
  bool entered=false;
  transfers[id]=job;pref.pendingSteam[id]=title;
  var token=job.Stop.Token;
  Action<string> stateChanged=message=>{job.Message=message;job.Percent=-1;NotifyTransfers();};
  try{
   Save();NotifyTransfers();
   await transferSlots.WaitAsync(token);entered=true;
   stateChanged("Verificando instalação…");
   var roots=WorkshopRoots().ToArray();
   Func<Item> find=()=>roots.Select(root=>Path.Combine(root,id)).Select(CompletedItem).FirstOrDefault(it=>it!=null);
   var found=await Task.Run(find);
   token.ThrowIfCancellationRequested();
   if(found==null){
    try{
     stateChanged("Consultando original…");
     if(source==null)source=await Task.Run(()=>PublicOriginal(id));
     token.ThrowIfCancellationRequested();
     if(source.publishedfileid!=id||!source.Direct)throw new IOException("Sem URL de mídia compatível.");
     stateChanged("Baixando original…");
     var progress=new Progress<int>(v=>{
      if(!token.IsCancellationRequested&&job.Percent>=0){job.Percent=v;job.Message="Baixando · "+v+"%";NotifyTransfers();}
     });
     job.Percent=0;NotifyTransfers();
     await Task.Run(()=>ReceiveOriginal(source,title,((IProgress<int>)progress).Report,token));
     token.ThrowIfCancellationRequested();
     stateChanged("Importando…");
     found=await Task.Run(find);
     if(found==null)throw new IOException("Original incompatível.");
    }catch(OperationCanceledException){throw;}
    catch(Exception e){token.ThrowIfCancellationRequested();ReportFailure(id,job,"Steam API",e);}
   }
   token.ThrowIfCancellationRequested();
   if(found==null){
    try{
     stateChanged("Aguardando SteamCMD…");
     await commandSlot.WaitAsync(token);
     try{
      stateChanged("Solicitando ao SteamCMD…");
      var install=Task.Run(()=>FetchWithAccount(id,token));
      while(await Task.WhenAny(install,Task.Delay(1000,token))!=install){
       token.ThrowIfCancellationRequested();
       var temp=Path.Combine(CmdRoot,"steamapps","workshop","downloads","431960",id);
       try{
        if(Directory.Exists(temp)){
         var bytes=ProjectFiles(new DirectoryInfo(temp)).Sum(f=>f.Length);
         if(bytes>0)stateChanged("SteamCMD · "+FormatSize(bytes)+" em disco");
        }
       }catch(IOException){}catch(UnauthorizedAccessException){}
      }
      await install;
     }finally{commandSlot.Release();}
    }catch(OperationCanceledException){throw;}
    catch(Exception e){token.ThrowIfCancellationRequested();ReportFailure(id,job,"Conta",e);}
    token.ThrowIfCancellationRequested();
    stateChanged("Verificando arquivos…");
    found=await Task.Run(find);
   }
   token.ThrowIfCancellationRequested();
   if(found!=null){await ImportReady(id,found,job);return;}
   pref.resumeSteam.Remove(id);Save();
   if(recovering){stateChanged("Aguardando instalação · use Retomar em Pendentes");return;}
   stateChanged("Abrindo item no cliente Steam…");
   CommunityPage(id);
   nextCheck=DateTime.MinValue;
   stateChanged("Confirme a inscrição na Steam · aguardando instalação");
  }catch(OperationCanceledException){}
  catch(Exception e){
   if(token.IsCancellationRequested)return;
   pref.resumeSteam.Remove(id);pref.pendingSteam.Remove(id);
   job.Message="Falha · tente novamente";
   ReportFailure(id,job,"Oficina",e);
   try{Save();}catch(Exception err){status.Text=err.Message;}
  }finally{
   if(entered)transferSlots.Release();
   job.Busy=false;
   if(!token.IsCancellationRequested)NotifyTransfers();
  }
 }
 static Item CompletedItem(string folder){return CompletedItem(folder,null);}
 static Item CompletedItem(string folder,Action<string> issue){
  try{
   if(!Directory.Exists(folder))return null;
   var root=Directory.GetParent(folder);
   if(root==null)return null;
   if(root.Name=="431960"&&root.Parent!=null&&root.Parent.Name=="content"&&root.Parent.Parent!=null&&root.Parent.Parent.Name=="workshop"){
    var manifest=Path.Combine(root.Parent.Parent.FullName,"appworkshop_431960.acf");
    if(!File.Exists(manifest))return null;
    string text=File.ReadAllText(manifest);
    var section=Regex.Match(text,@"""WorkshopItemsInstalled""\s*\{((?:[^{}]|\{[^{}]*\})*)\}");
    if(!section.Success||!Regex.IsMatch(section.Groups[1].Value,"\""+Regex.Escape(Path.GetFileName(folder))+"\"\\s*\\{"))return null;
   }
   var project=ReadWorkshopItem(folder);
   if(project!=null)return project;
   if(!File.Exists(Path.Combine(folder,"project.json"))&&ValidId(Path.GetFileName(folder))){
    var candidates=new DirectoryInfo(folder).EnumerateFiles().Where(f=>
     (f.Attributes&FileAttributes.ReparsePoint)==0&&f.Length>0&&
     !Regex.IsMatch(f.Name,@"^(preview|thumbnail|thumb|cover|capa|poster)([._ -]|$)",RegexOptions.IgnoreCase)&&
     (Video(f.Name)||Photo(f.Name)||f.Extension.Equals(".gif",StringComparison.OrdinalIgnoreCase))).Take(2).ToArray();
    if(candidates.Length==1){
     var media=candidates[0];
     string kind=Video(media.Name)?"Vídeo":Photo(media.Name)?"Foto":"GIF";
     return new Item{file=media.FullName,project=media.FullName,added=media.CreationTimeUtc,name=Path.GetFileNameWithoutExtension(media.Name),kind=kind,cover=kind=="Vídeo"?"":media.FullName};
    }
   }
   if(issue!=null)issue("Pacote instalado sem mídia compatível identificável.");
  }catch(IOException e){if(issue!=null)issue(e.Message);}
  catch(UnauthorizedAccessException e){if(issue!=null)issue(e.Message);}
  return null;
 }
 static bool InstalledProject(string folder){return CompletedItem(folder)!=null;}
}
