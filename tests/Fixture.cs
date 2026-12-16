using System;
using System.IO;
class Fixture {
 static int Main(string[] args){
  if(args[0].StartsWith("+")){
   if(Array.IndexOf(args,"1234567893")>=0){
    var root=Path.Combine(Environment.CurrentDirectory,"steamapps","workshop");
    var content=Path.Combine(root,"content","431960","1234567893");
    Directory.CreateDirectory(content);
    File.Copy(Path.Combine(Environment.CurrentDirectory,"..","clip.gif"),Path.Combine(content,"animation.gif"));
    File.WriteAllText(Path.Combine(root,"appworkshop_431960.acf"),"\"WorkshopItemsInstalled\" { \"1234567893\" { \"manifest\" \"999\" } }");
    Console.WriteLine("Success. Downloaded item 1234567893 to disk");return 0;
   }
   if(Array.IndexOf(args,"1234567892")<0||Array.IndexOf(args,"431960")<0||Array.IndexOf(args,"fixture_user")<0)return 2;
   Console.WriteLine("Access Denied");return 1;
  }
  if(args[args.Length-1].EndsWith("slow.gif"))System.Threading.Thread.Sleep(5000);
  using(var file=File.OpenRead(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"clip.gif")))file.CopyTo(Console.OpenStandardOutput());
  return 0;
 }
}
