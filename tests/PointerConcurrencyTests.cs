using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using WindowPet;

internal static class PointerConcurrencyTests {
    const string Current="1.5.0", Prior="0.1.2", Next="1.5.1";
    static void Yes(bool ok,string label){if(!ok)throw new Exception(label);}
    static void Put(string root,string name,string value){File.WriteAllText(Path.Combine(root,name),value);}
    static string Fixture(string basePath){
        string root=Path.Combine(basePath,Guid.NewGuid().ToString("N"));
        foreach(string version in new[]{Current,Prior}){
            string bin=Path.Combine(root,"versions",version);
            Directory.CreateDirectory(bin);
            Put(bin,"WindowPet.App.exe","never executed");
        }
        Put(root,"active.txt",Current);Put(root,"previous.txt",Prior);Put(root,"synthetic-settings.txt","untouched");
        return root;
    }
    static void Pointers(string root,string active,string previous){
        Yes(Updates.ReadPointer(root,"active")==active && Updates.ReadPointer(root,"previous")==previous,"unexpected pointers");
        Yes(File.ReadAllText(Path.Combine(root,"synthetic-settings.txt"))=="untouched","settings changed");
    }
    static bool Attempt(string root,Func<string,bool> probe){
        try{return Updates.Rollback(root,Current,probe);}
        catch(InvalidDataException){return false;} catch(IOException){return false;}
    }
    static void WaitFor(string path){
        var timer=Stopwatch.StartNew();
        while(!File.Exists(path) && timer.ElapsedMilliseconds<10000)Thread.Sleep(10);
        Yes(File.Exists(path),"barrier timeout");
    }
    static Process StartChild(string root,string name){
        string executable=Assembly.GetExecutingAssembly().Location;
        return Process.Start(new ProcessStartInfo(executable,"child \""+root+"\" "+name){UseShellExecute=false,CreateNoWindow=true});
    }
    static void FinishChild(Process proc){
        if(!proc.WaitForExit(15000)){proc.Kill();throw new Exception("child timed out");}
        Yes(proc.ExitCode==0,"child fixture failed");
    }
    static void Add(ZipArchive archive,string name,string text){
        using(var writer=new StreamWriter(archive.CreateEntry(name).Open()))writer.Write(text);
    }
    static void Install(string root,Func<string,bool> probe){
        var flags=BindingFlags.Static|BindingFlags.NonPublic;
        string path=Path.Combine(root,"synthetic.zip");
        using(var stream=File.Create(path))
        using(var archive=new ZipArchive(stream,ZipArchiveMode.Create)){
            Add(archive,"WindowPet.exe","never executed");Add(archive,"active.txt",Next);Add(archive,"layout.txt","windowpet-1");
            foreach(string name in (string[])typeof(Updates).GetField("Required",flags).GetValue(null))Add(archive,"versions/"+Next+"/"+name,"never executed");
        }
        string digest;
        using(var stream=File.OpenRead(path))
        using(var sha=SHA256.Create())digest=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
        string url=(string)typeof(Updates).GetMethod("Address",flags).Invoke(null,new object[]{Next});
        Updates.Install(root,Current,new ReleaseAsset(Next,url,digest,new FileInfo(path).Length),path,probe);
    }
    static int Main(string[] args){
        if(args[0]=="child"){
            string root=args[1], name=args[2];
            bool result=Attempt(root,_=>{Put(root,"ready-"+name,"ready");WaitFor(Path.Combine(root,"continue"));return true;});
            Put(root,"result-"+name,result?"yes":"no");
            return 0;
        }
        int failures=0;
        Action<string,Action> check=(label,body)=>{
            try{body();Console.WriteLine("PASS "+label);}
            catch(Exception error){failures++;Console.WriteLine("FAIL "+label+" | "+error.Message);}
        };
        check("same-root race, 12 rounds",()=>{
            int wrong=0;
            for(int i=0;i<12;i++){
                string root=Fixture(args[0]);
                using(var barrier=new Barrier(2)){
                    Func<bool> run=()=>Attempt(root,_=>barrier.SignalAndWait(5000));
                    var a=Task.Factory.StartNew(run,TaskCreationOptions.LongRunning);
                    var b=Task.Factory.StartNew(run,TaskCreationOptions.LongRunning);
                    Task.WaitAll(a,b);
                    if(a.Result==b.Result || Updates.ReadPointer(root,"active")!=Prior || Updates.ReadPointer(root,"previous")!=Current)wrong++;
                    Yes(File.ReadAllText(Path.Combine(root,"synthetic-settings.txt"))=="untouched","fixture settings changed");
                }
            }
            Yes(wrong==0,"bad rounds="+wrong+"/12");
        });
        check("same-root across processes, 12 rounds",()=>{
            int wrong=0;
            for(int i=0;i<12;i++){
                string root=Fixture(args[0]);
                using(var a=StartChild(root,"a"))
                using(var b=StartChild(root,"b")){
                    WaitFor(Path.Combine(root,"ready-a"));WaitFor(Path.Combine(root,"ready-b"));Put(root,"continue","go");
                    FinishChild(a);FinishChild(b);
                    if(File.ReadAllText(Path.Combine(root,"result-a"))==File.ReadAllText(Path.Combine(root,"result-b")) ||
                       Updates.ReadPointer(root,"active")!=Prior || Updates.ReadPointer(root,"previous")!=Current)wrong++;
                    Yes(File.ReadAllText(Path.Combine(root,"synthetic-settings.txt"))=="untouched","fixture settings changed");
                }
            }
            Yes(wrong==0,"bad cross-process rounds="+wrong+"/12");
        });
        check("install wins while rollback probes",()=>{
            string root=Fixture(args[0]);
            Yes(!Attempt(root,_=>{Install(root,exe=>true);return true;}),"stale rollback completed");
            Pointers(root,Next,Current);
        });
        check("rollback wins while install probes",()=>{
            string root=Fixture(args[0]);
            bool stale=false;
            try {Install(root,_=>Attempt(root,exe=>true));}catch(InvalidDataException){stale=true;}
            Yes(stale,"stale install activated");
            Pointers(root,Prior,Current);
        });
        check("failed probe and locked pointers leave original pair",()=>{
            string root=Fixture(args[0]);
            Yes(!Attempt(root,_=>false),"bad probe succeeded");
            foreach(string name in new[]{"active.txt","previous.txt"}){
                using(File.Open(Path.Combine(root,name),FileMode.Open,FileAccess.Read,FileShare.Read)){
                    Yes(!Attempt(root,_=>true),"locked pointer committed: "+name);
                    Pointers(root,Current,Prior);
                }
            }
            Yes(Attempt(root,_=>true),"lock was not released after failed replace");
            Pointers(root,Prior,Current);
        });
        check("lock timeout isolates roots and permits later commit",()=>{
            string root=Fixture(args[0]), other=Fixture(args[0]);
            using(File.Open(Path.Combine(root,".windowpet-pointer.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
                Yes(Attempt(other,_=>true),"other root blocked");
                Pointers(other,Prior,Current);
                Yes(!Attempt(root,_=>true),"contended root committed");
                Pointers(root,Current,Prior);
            }
            Yes(Attempt(root,_=>true),"retry after timeout failed");
            Pointers(root,Prior,Current);
        });
        check("probe target remains stable and exception does not retain lock",()=>{
            string root=Fixture(args[0]);
            bool rejected=false;
            try {
                Attempt(root,exe=>{
                    try{File.WriteAllText(exe,"changed");}catch(IOException){rejected=true;}
                    throw new InvalidOperationException("fixture probe exception");
                });
            } catch(InvalidOperationException){}
            Yes(rejected,"probe target write allowed");
            Pointers(root,Current,Prior);
            Yes(Attempt(root,_=>true),"probe exception retained lock");
            Pointers(root,Prior,Current);
        });
        Console.WriteLine("POINTER_GROUPS=7 FAIL="+failures);
        return failures==0?0:1;
    }
}
