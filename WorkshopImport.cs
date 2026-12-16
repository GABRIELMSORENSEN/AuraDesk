using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Media.Imaging;
using System.Web.Script.Serialization;

partial class Aura {
 static string MediaDigest(string path,CancellationToken ct){
  using(var stream=File.OpenRead(path))
  using(var sha=SHA256.Create()){
   var buf=new byte[262144];int n;
   while((n=stream.Read(buf,0,buf.Length))!=0){
    ct.ThrowIfCancellationRequested();
    sha.TransformBlock(buf,0,n,buf,0);
   }
   sha.TransformFinalBlock(buf,0,0);
   return BitConverter.ToString(sha.Hash).Replace("-","").ToLowerInvariant();
  }
 }
 static void VerifyVideo(string file){
  using(var reader=new BinaryReader(File.OpenRead(file))){
   var stream=reader.BaseStream;
   var header=reader.ReadBytes(16);
   if(header.Length<16)throw new IOException("Vídeo truncado.");
   var sig=System.Text.Encoding.ASCII.GetString(header);
   var ext=Path.GetExtension(file).ToLowerInvariant();
   if(ext==".avi"&&sig.StartsWith("RIFF")&&sig.Substring(8,4)=="AVI "&&BitConverter.ToUInt32(header,4)+8L<=stream.Length)return;
   if(ext==".wmv"&&BitConverter.ToUInt32(header,0)==0x75B22630&&stream.Length>64)return;
   stream.Position=0;
   bool media=false,index=false;
   while(stream.Position<stream.Length){
    long start=stream.Position;
    if(stream.Length-start<8)throw new IOException("Vídeo incompleto.");
    long size=(uint)System.Net.IPAddress.NetworkToHostOrder(reader.ReadInt32());
    var name=System.Text.Encoding.ASCII.GetString(reader.ReadBytes(4));
    if(size==1)size=System.Net.IPAddress.NetworkToHostOrder(reader.ReadInt64());
    else if(size==0)size=stream.Length-start;
    if(size<stream.Position-start||size>stream.Length-start)throw new IOException("Tamanho de vídeo inválido.");
    if(name=="moov"&&size>16)index=true;
    if(name=="mdat"&&size>16)media=true;
    stream.Position=start+size;
   }
   if(!media||!index)throw new IOException("Vídeo sem mídia ou índice.");
  }
 }
 static void IndexOriginal(string folder,string id,string title,CancellationToken ct){
  var project=Path.Combine(folder,"project.json");
  var serializer=new JavaScriptSerializer();
  var data=serializer.Deserialize<Dictionary<string,object>>(File.ReadAllText(project));
  object declared;
  if(data.TryGetValue("workshopid",out declared)&&ValidId(Convert.ToString(declared))&&Convert.ToString(declared)!=id)
   throw new IOException("Workshop ID divergente no projeto.");
  var it=ReadWorkshopItem(folder);
  if(it==null)throw new IOException("Arquivo principal ausente ou incompatível.");
  ct.ThrowIfCancellationRequested();
  if(it.kind=="Vídeo")VerifyVideo(it.file);
  if((it.kind=="Foto"||it.kind=="GIF")&&Thumb(it.file,128)==null)throw new IOException("Imagem corrompida.");
  if(it.kind=="Vídeo"&&Thumb(it.cover,128)==null){
   var image=OriginalTile(it);
   if(image!=null){
    var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
    string name="aura-"+Guid.NewGuid().ToString("N")+".png";
    using(var dest=File.Create(Path.Combine(folder,name)))encoder.Save(dest);
    data["preview"]=name;
   }
  }
  if(it.kind=="Foto"||it.kind=="GIF")data["auraThumbnail"]=data["file"];
  if(string.IsNullOrWhiteSpace(it.name))data["title"]=title;
  data["workshopid"]=id;
  data["auraAppId"]=431960;
  data["auraImportedUtc"]=DateTime.UtcNow.ToString("o");
  data["auraFormat"]=it.kind;
  if(it.kind=="Vídeo"||it.kind=="Foto"||it.kind=="GIF"){
   data["auraBytes"]=new FileInfo(it.file).Length;
   data["auraSHA256"]=MediaDigest(it.file,ct);
  }
  ct.ThrowIfCancellationRequested();
  File.WriteAllText(project,serializer.Serialize(data));
 }
 static Item ImportInstalled(Item it,string title,Action<int> report,CancellationToken ct){
  string id=WorkshopId(it);
  if(!ValidId(id))throw new IOException("ID de instalação inválido.");
  string destination=Path.Combine(OriginalRoot,id);
  var existing=CompletedItem(destination);
  if(existing!=null)return existing;
  if(Directory.Exists(destination))throw new IOException("Já existe uma pasta local incompleta. Original preservado.");
  var root=new DirectoryInfo(Path.GetDirectoryName(it.project));
  var files=ProjectFiles(root).ToArray();
  long total=files.Sum(f=>f.Length),done=0;
  if(new DriveInfo(Path.GetPathRoot(home)).AvailableFreeSpace<total+10485760)throw new IOException("Espaço insuficiente para a biblioteca.");
  var stage=Path.Combine(home,"copia-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(stage);
  try{
   int last=-1;
   foreach(var file in files){
    ct.ThrowIfCancellationRequested();
    var to=Path.Combine(stage,file.FullName.Substring(root.FullName.Length+1));
    Directory.CreateDirectory(Path.GetDirectoryName(to));
    var modified=file.LastWriteTimeUtc;long length=file.Length;
    using(var input=File.OpenRead(file.FullName))
    using(var output=new FileStream(to,FileMode.CreateNew,FileAccess.Write)){
     var buf=new byte[262144];int n;
     while((n=input.Read(buf,0,buf.Length))>0){
      ct.ThrowIfCancellationRequested();
      output.Write(buf,0,n);done+=n;
      int value=(int)(done*95.0/Math.Max(1,total));
      if(value!=last){report(value);last=value;}
     }
    }
    file.Refresh();
    if(file.Length!=length||file.LastWriteTimeUtc!=modified||new FileInfo(to).Length!=length||MediaDigest(file.FullName,ct)!=MediaDigest(to,ct))
     throw new IOException("Arquivos alterados durante a importação.");
   }
   if(ProjectFiles(root).Count()!=files.Length)throw new IOException("A Steam está atualizando o projeto.");
   var json=Path.Combine(stage,"project.json");
   if(!File.Exists(json)){
    var standalone=Path.GetFileName(it.file);
    File.WriteAllText(json,new JavaScriptSerializer().Serialize(new {title=title,file=standalone,type=Video(standalone)?"video":"image"}));
   }
   IndexOriginal(stage,id,title,ct);
   ct.ThrowIfCancellationRequested();
   Directory.Move(stage,destination);
   var local=CompletedItem(destination);
   if(local==null)throw new IOException("Falha ao reabrir a cópia local.");
   return local;
  }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
 }
}
