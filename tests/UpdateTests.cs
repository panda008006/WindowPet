using System;
using System.Collections.Generic;
using System.Text;
using System.Net;
using System.Net.Http;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace WindowPet {
    // Unit tests never look up a real release, contact the Internet or execute files from the ZIP.
    internal sealed class Offline : HttpMessageHandler {
        internal Func<Uri,HttpResponseMessage> Reply;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token){
            return Task.FromResult(Reply(req.RequestUri));
        }
    }
    class UpdateTests {
        static int checks;
        static void Yes(bool yes,string why) {if(!yes)throw new Exception(why);checks++;}
        static void Reject(Action action,string why){
            try { action(); }
            catch(InvalidDataException){checks++;return;}
            throw new Exception(why);
        }
        const string Old="6.4.0", New="6.5.0";
        const string URL="https://github.com/panda008006/WindowPet/releases/download/v6.5.0/WindowPet-6.5.0-win-x64.zip";
        const string Feed="https://api.github.com/repos/panda008006/WindowPet/releases/latest";
        static string Metadata(string path){
            string sha;
            using(var h=SHA256.Create())using(var file=File.OpenRead(path))sha=BitConverter.ToString(h.ComputeHash(file)).Replace("-","").ToLowerInvariant();
            return "{\"tag_name\":\"v6.5.0\",\"draft\":false,\"prerelease\":false,\"assets\":[{\"name\":\"WindowPet-6.5.0-win-x64.zip\",\"state\":\"uploaded\",\"browser_download_url\":\""+URL+"\",\"size\":"+new FileInfo(path).Length+",\"digest\":\"sha256:"+sha+"\"}]}";
        }
        static void Put(ZipArchive zip,string name,string text){
            using(var w=new StreamWriter(zip.CreateEntry(name).Open(),new UTF8Encoding(false))) w.Write(text);
        }
        static string Fixture(string root,string extra,string skip) {
            string path=Path.Combine(root,Guid.NewGuid()+".zip");
            using(var file=File.Create(path))using(var zip=new ZipArchive(file,ZipArchiveMode.Create)){
                Put(zip,"active.txt",New);
                Put(zip,"WindowPet.exe","not an executable");
                Put(zip,"layout.txt","windowpet-1");
                foreach(var f in new[]{"WindowPet.App.exe","Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.WinForms.dll","WebView2Loader.dll","ui/app.js","ui/index.html","ui/style.css","ui/preview.png","素材署名.md","vendor/WebView2-LICENSE.txt"})
                    if(f!=skip)Put(zip,"versions/"+New+"/"+f,"fresh-"+f);
                if(extra!=null)Put(zip,extra,"untrusted");
            }
            return path;
        }
        static void Run(string root){
            var zip=Fixture(root,null,null);
            var json=Metadata(zip);
            var target=Updates.Parse(json,Old);
            Yes(target!=null && target.Version==New && target.Url==URL,"valid stable asset");
            Yes(Updates.Parse(json,New)==null,"same");
            Yes(Updates.Parse(json,"7.0.0")==null,"downgrade");
            Yes(Updates.Parse(json.Replace(New,"6.10.0"),"6.9.0")!=null,"numeric comparison");
            foreach(var key in new[]{"sha256:","6.5.0","panda008006","uploaded","https://","\"draft\":false","\"prerelease\":false"}){
                var broken=json.Replace(key,key=="6.5.0"?"6.5.0-beta":"bad");
                Reject(()=>Updates.Parse(broken,Old),"invalid release "+key);
            }
            foreach(var uri in new[]{"http://github.com/file","https://github.com.not-valid.invalid/file","https://github.com@bad.invalid/file","https://github.com:8081/a","file:///x","https://127.0.0.1/x"}){
                Yes(!Updates.Trusted(new Uri(uri)),"reject redirect");
            }
            Yes(Updates.Trusted(new Uri("https://release-assets.githubusercontent.com/github-production-release-asset/x?sig=sample")),"release redirect");
            var payload=Path.Combine(root,"versions",Old);
            Directory.CreateDirectory(payload);
            File.WriteAllText(Path.Combine(payload,"WindowPet.App.exe"),"original");
            var active=Path.Combine(root,"active.txt");
            File.WriteAllText(active,Old);
            File.WriteAllText(Path.Combine(root,"layout.txt"),"windowpet-1");
            var user=Path.Combine(root,"my-settings.txt");
            File.WriteAllText(user,"private");
            foreach(var name in new[]{"../oops","versions/6.5.0/ui/../x","versions/6.5.0/ui/theme.css:stream",
                "versions/6.5.0/ui/ARBITRARY.exe","versions/6.5.0/UI/APP.JS","versions/6.5.0/ui/a.cmd",
                "versions/6.5.0/ui/app.js","versions/6.5.0/secret.env","versions/6.4.0/WindowPet.App.exe",
                "versions/6.5.0/ui/CON.png", @"versions\6.5.0\ui\x.png", null}){
                var bad=Fixture(root,name,name==null?"ui/app.js":null);
                var spec=Updates.Parse(Metadata(bad),Old);
                Reject(()=>Updates.Install(root,Old,spec,bad,f=>true),"unsafe or incomplete archive");
                Yes(File.ReadAllText(active)==Old,"preserve previous pointer");
            }
            var corrupt=Path.Combine(root,"corrupt.zip");
            byte[] bytes=File.ReadAllBytes(zip);
            bytes[7]^=1;
            File.WriteAllBytes(corrupt,bytes);
            Reject(()=>Updates.Install(root,Old,target,corrupt,f=>true),"altered bytes");
            File.AppendAllText(corrupt,"x");
            Reject(()=>Updates.Install(root,Old,target,corrupt,f=>true),"extra bytes");
            Reject(()=>Updates.Install(root,Old,target,zip,f=>false),"self-test failure");
            Yes(File.ReadAllText(active)==Old,"no activation on failure");
            var stub=new Offline();
            using(var client=new HttpClient(stub)){
                stub.Reply=u=>{throw new HttpRequestException("offline");};
                try { Updates.Latest(client,Old).GetAwaiter().GetResult();throw new Exception("offline was accepted"); }
                catch(HttpRequestException){checks++;}
                stub.Reply=u=>{
                    if(u.ToString()==Feed)return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json)};
                    if(u.ToString()==URL)return new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(File.ReadAllBytes(zip))};
                    throw new Exception("unapproved host");
                };
                var latest=Updates.Latest(client,Old).GetAwaiter().GetResult();
                Yes(latest.Version==New,"feed and asset match");
                var staged=Path.Combine(root,"download.zip");
                Updates.Download(client,latest,staged).GetAwaiter().GetResult();
                Yes(File.ReadAllBytes(staged).SequenceEqual(File.ReadAllBytes(zip)),"complete download");
                stub.Reply=u=>{var r=new HttpResponseMessage(HttpStatusCode.Redirect);r.Headers.Location=new Uri("https://example.invalid/");return r;};
                Reject(()=>Updates.Download(client,latest,Path.Combine(root,"reject.zip")).GetAwaiter().GetResult(),"redirect blocked");
                Updates.Install(root,Old,latest,staged,f=>File.ReadAllText(f)=="fresh-WindowPet.App.exe");
            }
            Yes(File.ReadAllText(active)==New,"activate");
            Yes(File.ReadAllText(Path.Combine(root,"previous.txt"))==Old,"backup pointer");
            Yes(!Directory.GetDirectories(root,".stage-*").Any(),"clean staging");
            Yes(Updates.Rollback(root,New,f=>File.Exists(f)) && File.ReadAllText(active)==Old,"restore");
            Updates.Install(root,Old,target,zip,f=>true);
            Yes(File.ReadAllText(active)==New,"reinstall after rollback");
            Yes(File.ReadAllText(user)=="private" && File.ReadAllText(Path.Combine(payload,"WindowPet.App.exe"))=="original","data untouched");
            Yes(!Updates.Rollback(root,New,f=>false) && File.ReadAllText(active)==New,"refuse bad old version");
            Yes(!Updates.Rollback(root,Old,f=>true),"stale caller");
            Console.WriteLine("PASS update "+checks+" checks including offline, wrong ZIP, staging failure, upgrade and rollback");
        }
        static int Main(){
            var path=Path.Combine(Path.GetTempPath(),"WindowPet-update-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            try{Run(path);return 0;}
            catch(Exception err){Console.Error.WriteLine(err.GetType().Name+": "+err.Message+" "+err.StackTrace);return 1;}
            finally {if(Path.GetDirectoryName(path)==Path.GetTempPath().TrimEnd('\\'))Directory.Delete(path,true);}
        }
    }
}