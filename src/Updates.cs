using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.ComponentModel;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace WindowPet {
    internal sealed class ReleaseAsset {
        internal readonly string Version, Url, Hash;
        internal readonly long Size;
        internal ReleaseAsset(string version, string url, string hash, long size) {
            Version=version; Url=url; Hash=hash; Size=size;
        }
    }

    // The website, user input and WebView never supply the update source or an executable path.
    internal static class Updates {
        internal const string Current="1.5.0";
        internal const int Restart=42;
        const int MB=1024*1024;
        const string Feed="https://api.github.com/repos/panda008006/WindowPet/releases/latest";
        const string Repo="https://github.com/panda008006/WindowPet/releases/download/";
        const string ProgramFile="WindowPet.App.exe";
        static readonly string[] Required={ProgramFile,"Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.WinForms.dll",
            "WebView2Loader.dll","ui/index.html","ui/app.js","ui/style.css","素材署名.md","vendor/WebView2-LICENSE.txt"};
        static readonly HttpClient Http=new HttpClient(new HttpClientHandler {AllowAutoRedirect=false,UseCookies=false}){
            Timeout=TimeSpan.FromMinutes(6)
        };
        static InvalidDataException Invalid() {
            return new InvalidDataException("新版信息或文件校验未通过，已保留原版本。");
        }
        internal static bool Number(string s) {
            return s!=null && Regex.IsMatch(s,@"\A(?:0|[1-9][0-9]{0,4})(?:\.(?:0|[1-9][0-9]{0,4})){2}\z");
        }
        static void Require(bool ok){if(!ok)throw Invalid();}
        static string Name(string version){return "WindowPet-"+version+"-win-x64.zip";}
        static string Address(string version){return Repo+"v"+version+"/"+Name(version);}
        internal static bool Trusted(Uri uri) {
            if(!uri.IsAbsoluteUri || uri.Scheme!=Uri.UriSchemeHttps || !uri.IsDefaultPort ||
               uri.UserInfo.Length!=0 || !String.IsNullOrEmpty(uri.Fragment))return false;
            return uri.Host=="github.com" || uri.Host=="release-assets.githubusercontent.com" ||
                   uri.Host=="objects.githubusercontent.com" || uri.Host=="github-releases.githubusercontent.com";
        }
        internal static ReleaseAsset Parse(string text,string current) {
            try {
                Require(Number(current) && text.Length>0 && text.Length<=2*MB);
                var parser=new JavaScriptSerializer{MaxJsonLength=2*MB,RecursionLimit=24};
                var doc=parser.Deserialize<Dictionary<string,object>>(text);
                Require(false.Equals(doc["draft"]) && false.Equals(doc["prerelease"]));
                var tag=(string)doc["tag_name"];
                Require(tag.StartsWith("v",StringComparison.Ordinal) && Number(tag.Substring(1)));
                var version=tag.Substring(1);
                if(new Version(version)<=new Version(current))return null;
                var asset=((System.Collections.IEnumerable)doc["assets"]).Cast<Dictionary<string,object>>()
                    .Single(x=>Convert.ToString(x["name"])==Name(version));
                string digest=(string)asset["digest"];
                Require((string)asset["state"]=="uploaded" && (string)asset["browser_download_url"]==Address(version));
                Require(digest!=null && Regex.IsMatch(digest,@"\Asha256:[0-9a-fA-F]{64}\z"));
                Require(asset["size"] is int || asset["size"] is long);
                long size=Convert.ToInt64(asset["size"]);
                Require(size>0 && size<=384L*MB);
                return new ReleaseAsset(version,Address(version),digest.Substring(7).ToLowerInvariant(),size);
            } catch (InvalidDataException){throw;}
              catch (Exception){throw Invalid();}
        }
        static HttpRequestMessage Get(Uri uri) {
            var req=new HttpRequestMessage(HttpMethod.Get,uri);
            req.Headers.UserAgent.ParseAdd("WindowPet/"+Current);
            req.Headers.Accept.ParseAdd(uri.Host=="api.github.com"?"application/vnd.github+json":"application/octet-stream");
            return req;
        }
        static async Task Transfer(HttpResponseMessage r, Stream output, long max, CancellationToken ct) {
            Require(!r.Content.Headers.ContentLength.HasValue || r.Content.Headers.ContentLength.Value<=max);
            using(var src=await r.Content.ReadAsStreamAsync().ConfigureAwait(false)) {
                var buf=new byte[81920];
                int count; long total=0;
                while((count=await src.ReadAsync(buf,0,buf.Length,ct).ConfigureAwait(false))>0) {
                    ct.ThrowIfCancellationRequested();
                    total+=count;
                    Require(total<=max);
                    await output.WriteAsync(buf,0,count,ct).ConfigureAwait(false);
                }
                Require(total>0);
            }
        }
        internal static async Task<ReleaseAsset> Latest(HttpClient client,string current) {
            using(var timeout=new CancellationTokenSource(12000))
            using(var request=Get(new Uri(Feed)))
            using(var r=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,timeout.Token).ConfigureAwait(false)){
                if(r.StatusCode!=HttpStatusCode.OK)throw new HttpRequestException("暂时无法检查更新。");
                using(var tmp=new MemoryStream()){
                    await Transfer(r,tmp,2*MB,timeout.Token).ConfigureAwait(false);
                    return Parse(Encoding.UTF8.GetString(tmp.ToArray()),current);
                }
            }
        }
        internal static async Task<ReleaseAsset> Check() {
            return await Latest(Http,Current).ConfigureAwait(false);
        }
        internal static async Task Download(HttpClient client,ReleaseAsset asset,string file) {
            Require(Number(asset.Version) && asset.Url==Address(asset.Version));
            Uri uri=new Uri(asset.Url);
            using(var timer=new CancellationTokenSource(TimeSpan.FromMinutes(6))){
                for(int i=0;i<5;i++) {
                    Require(Trusted(uri));
                    using(var req=Get(uri))
                    using(var r=await client.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,timer.Token).ConfigureAwait(false)){
                        int status=(int)r.StatusCode;
                        if(status==301 || status==302 || status==303 || status==307 || status==308){
                            Require(r.Headers.Location!=null);
                            uri=new Uri(uri,r.Headers.Location);continue;
                        }
                        Require(status==200);
                        using(var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true)){
                            await Transfer(r,f,asset.Size,timer.Token).ConfigureAwait(false);
                            Require(f.Length==asset.Size);
                            f.Flush(true);
                        }
                        return;
                    }
                }
            }
            throw Invalid();
        }
        static string Hash(Stream f){
            using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(f)).Replace("-","").ToLowerInvariant();
        }
        static bool Plain(string path) {
            return (Directory.Exists(path) || File.Exists(path)) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;
        }
        internal static string ReadPointer(string root,string name) {
            var path=Path.Combine(root,name+".txt");
            if(!Plain(path) || new FileInfo(path).Length>80)return null;
            var version=File.ReadAllText(path).Trim();
            return Number(version)?version:null;
        }
        static string Folder(string root,string version){
            Require(Number(version));
            return Path.Combine(root,"versions",version);
        }
        internal static string Executable(string root,string version){
            if(!Number(version))return null;
            string dir=Folder(root,version);
            string path=Path.Combine(dir,ProgramFile);
            return Plain(Path.Combine(root,"versions")) && Plain(dir) && Plain(path) && File.Exists(path)?path:null;
        }
        internal static string Root(){
            var app=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            if(app.Name!=Current || app.Parent==null || app.Parent.Name!="versions" || app.Parent.Parent==null)return null;
            string root=app.Parent.Parent.FullName;
            var stamp=Path.Combine(root,"layout.txt");
            return Plain(stamp) && File.ReadAllText(stamp).Trim()=="windowpet-1" &&
                Plain(Path.Combine(root,"WindowPet.exe")) && Executable(root,Current)!=null && ReadPointer(root,"active")==Current ? root : null;
        }
        static FileStream LockPointers(string root){
            // Leave the lock file in place so all processes contend for the same file.
            string path=Path.Combine(root,".windowpet-pointer.lock");
            var wait=Stopwatch.StartNew();
            while(true){
                if(File.Exists(path))Require(Plain(path));
                try {
                    return new FileStream(path,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
                } catch(IOException error) {
                    int code=error.HResult&0xffff;
                    if(code!=32 && code!=33)throw;
                    if(wait.ElapsedMilliseconds>=2000)return null;
                    Thread.Sleep(25);
                }
            }
        }
        static void Activate(string root,string expected,string version){
            Require(Number(version) && expected!=version && ReadPointer(root,"active")==expected && Executable(root,version)!=null);
            string tmp=Path.Combine(root,".new-"+Guid.NewGuid().ToString("N"));
            string previous=Path.Combine(root,"previous.txt");
            if(File.Exists(previous))Require(Plain(previous));
            try {
                using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    var bytes=Encoding.ASCII.GetBytes(version); f.Write(bytes,0,bytes.Length); f.Flush(true);
                }
                File.Replace(tmp,Path.Combine(root,"active.txt"),previous);
            } finally { if(File.Exists(tmp))File.Delete(tmp); }
        }
        internal static bool Rollback(string root,string current,Func<string,bool> probe) {
            if(root==null || current==null || ReadPointer(root,"active")!=current)return false;
            string prior=ReadPointer(root,"previous");
            string exe=Executable(root,prior);
            if(exe==null || prior==current)return false;
            // Keep the probed executable stable across the probe and pointer commit.
            using(var target=File.Open(exe,FileMode.Open,FileAccess.Read,FileShare.Read)){
                try {
                    if(!probe(exe))return false;
                } catch(Win32Exception error) {
                    RecordStartFailure("probe",error);
                    return false;
                }
                using(var commit=LockPointers(root)){
                    if(commit==null || ReadPointer(root,"active")!=current ||
                        ReadPointer(root,"previous")!=prior || Executable(root,prior)!=exe)return false;
                    Activate(root,current,prior);
                    return true;
                }
            }
        }
        static bool Allowed(string path) {
            if(Required.Contains(path) || path=="使用说明.md")return true;
            return Regex.IsMatch(path,@"\Aui/[A-Za-z0-9_-]{1,80}\.(png|webp|svg|woff2)\z") &&
                   !Regex.IsMatch(path,@"\Aui/(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])\.",RegexOptions.IgnoreCase);
        }
        static string Small(ZipArchiveEntry item) {
            Require(item.Length<=96);
            using(var input=new StreamReader(item.Open(),Encoding.UTF8)) return input.ReadToEnd().Trim();
        }
        static void Unpack(Stream source, string output, string version) {
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string prefix="versions/"+version+"/";
            using(var zip=new ZipArchive(source,ZipArchiveMode.Read,true)){
                Require(zip.Entries.Count>0 && zip.Entries.Count<=300);
                long remaining=600L*MB;
                foreach(var entry in zip.Entries){
                    string name=entry.FullName;
                    Require(name.Length>0 && name.Length<=180 && names.Add(name));
                    Require(entry.Length>0 && entry.Length<=320L*MB && (remaining-=entry.Length)>=0);
                    if(name=="active.txt"){Require(Small(entry)==version);continue;}
                    if(name=="layout.txt"){Require(Small(entry)=="windowpet-1");continue;}
                    // The installed launcher is stable. It is never overwritten by a package.
                    if(name=="WindowPet.exe"){Require(entry.Length<=4*MB);continue;}
                    Require(name.StartsWith(prefix,StringComparison.Ordinal));
                    string file=name.Substring(prefix.Length);
                    Require(Allowed(file));
                    string path=Path.GetFullPath(Path.Combine(output,file));
                    Require(path.StartsWith(output+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase));
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using(var input=entry.Open())
                    using(var dest=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        byte[] block=new byte[81920]; int n;
                        while((n=input.Read(block,0,block.Length))!=0){
                            Require(dest.Length+n<=entry.Length);
                            dest.Write(block,0,n);
                        }
                        Require(dest.Length==entry.Length);
                        dest.Flush(true);
                    }
                }
                Require(names.Contains("WindowPet.exe") && names.Contains("active.txt") && names.Contains("layout.txt"));
                Require(Required.All(f=>names.Contains(prefix+f)));
            }
        }
        static void SameTree(string staged, string existing){
            Require(Plain(existing));
            var files=Directory.GetFileSystemEntries(staged);
            Require(Directory.GetFileSystemEntries(existing).Length==files.Length);
            foreach(var f in files){
                string other=Path.Combine(existing,Path.GetFileName(f));
                Require(Plain(other));
                if(Directory.Exists(f)){SameTree(f,other);continue;}
                using(var x=File.OpenRead(f))using(var y=File.OpenRead(other))Require(x.Length==y.Length && Hash(x)==Hash(y));
            }
        }
        internal static void Install(string root,string current,ReleaseAsset asset,string file,Func<string,bool> probe){
            Require(Number(asset.Version) && Number(current) && new Version(asset.Version)>new Version(current));
            Require(asset.Url==Address(asset.Version) && ReadPointer(root,"active")==current && Executable(root,current)!=null);
            string expectedPrevious=ReadPointer(root,"previous");
            string target=Folder(root,asset.Version);
            string stage=Path.GetFullPath(Path.Combine(root,".stage-"+Guid.NewGuid().ToString("N")));
            Require(!Directory.Exists(stage) && Path.GetDirectoryName(stage)==Path.GetFullPath(root).TrimEnd('\\'));
            Directory.CreateDirectory(stage);
            try {
                // Hash and extract the same handle. There is no opportunity to swap the ZIP between those operations.
                using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    Require(stream.Length==asset.Size && Hash(stream)==asset.Hash);
                    stream.Position=0;
                    Unpack(stream,stage,asset.Version);
                }
                string program=Path.Combine(stage,ProgramFile);
                Require(probe(program));
                using(var commit=LockPointers(root)){
                    Require(commit!=null && ReadPointer(root,"active")==current &&
                            ReadPointer(root,"previous")==expectedPrevious && Executable(root,current)!=null);
                    if(Directory.Exists(target))SameTree(stage,target);
                    else Directory.Move(stage,target);
                    Activate(root,current,asset.Version);
                }
            } finally {
                if(Directory.Exists(stage) && Plain(stage))Directory.Delete(stage,true);
            }
        }
        internal static void RecordStartFailure(string phase,Win32Exception error){
            string message="WindowPet "+phase+" could not start (Win32 "+error.NativeErrorCode+").";
            Console.Error.WriteLine(message);
            using(var listener=new DefaultTraceListener())listener.WriteLine(message);
        }
        internal static bool Probe(string exe){
            var start=new ProcessStartInfo(exe,"--check"){UseShellExecute=false,CreateNoWindow=true,
                WorkingDirectory=Path.GetDirectoryName(exe),WindowStyle=ProcessWindowStyle.Hidden};
            Process child;
            try { child=Process.Start(start); }
            catch(Win32Exception error){RecordStartFailure("probe",error);return false;}
            if(child==null)return false;
            using(var process=child){
                if(!process.WaitForExit(300000)){process.Kill();return false;}
                return process.ExitCode==0;
            }
        }
        internal static string Previous(){
            var root=Root();
            if(root==null)return null;
            string prior=ReadPointer(root,"previous");
            return Executable(root,prior)!=null && prior!=Current?prior:null;
        }
        internal static async Task Apply(ReleaseAsset asset){
            var root=Root();
            if(root==null)throw new InvalidDataException("请从解压后的 WindowPet.exe 启动，保留完整文件夹。");
            string file=Path.Combine(root,".download-"+Guid.NewGuid().ToString("N")+".part");
            try{
                await Download(Http,asset,file).ConfigureAwait(false);
                await Task.Run(()=>Install(root,Current,asset,file,exec=>{
                    var info=FileVersionInfo.GetVersionInfo(exec);
                    return info.FileMajorPart+"."+info.FileMinorPart+"."+info.FileBuildPart==asset.Version && Probe(exec);
                })).ConfigureAwait(false);
            }finally{
                try{if(File.Exists(file))File.Delete(file);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
        }
    }
}
