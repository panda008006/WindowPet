using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
namespace WindowPet {
    class FakeEndpoint:HttpMessageHandler {
        internal bool sent=false, sentOpen=false, withdrew=false, reported=false;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
            string path=request.RequestUri.AbsolutePath;
            if(request.Method==HttpMethod.Post && path=="/pet-api/api/submissions"){
                byte[] bytes=await request.Content.ReadAsByteArrayAsync();
                string raw=Encoding.UTF8.GetString(bytes);
                foreach(var key in new[]{"displayName","authorName","description","licenseAccepted","packageFile"})
                    if(!raw.Contains("name=\""+key+"\""))throw new Exception("field "+key);
                if(!raw.Contains("filename=\"character.wpet\""))throw new Exception("file headers");
                if(raw.Contains("name=\"demoVideo\"")){
                    sent=true;
                    return new HttpResponseMessage(HttpStatusCode.Created){Content=new StringContent("{\"submission\":{\"id\":\"submission-00000000-0000-0000-0000-000000000001\",\"status\":\"auto_published\"},\"trackingToken\":\"sample-token-1234567890abcd\"}")};
                }
                sentOpen=true;
                return new HttpResponseMessage(HttpStatusCode.Created){Content=new StringContent("{\"submission\":{\"id\":\"submission-00000000-0000-0000-0000-000000000002\",\"status\":\"auto_published\"},\"trackingToken\":\"open-token-1234567890abcdef\"}")};
            }
            if(request.Method==HttpMethod.Delete && path=="/pet-api/api/submissions/submission-00000000-0000-0000-0000-000000000002"){
                if(!request.Headers.Contains("X-WindowPet-Tracking-Token"))throw new Exception("missing token");
                withdrew=true;
                return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"deleted\":true,\"id\":\"submission-00000000-0000-0000-0000-000000000002\"}")};
            }
            if(request.Method==HttpMethod.Post && path=="/pet-api/api/submissions/submission-00000000-0000-0000-0000-000000000001/report"){
                reported=true;
                return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent("{\"reported\":true,\"hidden\":false}")};
            }
            throw new Exception("Unexpected "+request.Method+" "+path);
        }
    }
    internal class PackageTest {
        // The public checkout excludes character packages. Exercise the original
        // nine-slot archive layout with the three WebP fixtures already in tests.
        static byte[] LegacyClips(string[] actions){
            const string sample="site_export/chubby/chubby.wpet";
            if(File.Exists(sample))return File.ReadAllBytes(sample);
            var keys=new[]{"idle","micro_idle","click_01","click_02","surprise","drag",
                "trans_idle_to_sleep","sleep","trans_sleep_to_idle"};
            using(var output=new MemoryStream()){
                using(var archive=new ZipArchive(output,ZipArchiveMode.Create,true)){
                    var clips=new Dictionary<string,object>();
                    for(int i=0;i<keys.Length;i++){
                        string path=keys[i]+".webp";
                        clips.Add(keys[i],new {file=path});
                        var bytes=Convert.FromBase64String(actions[i%actions.Length]);
                        using(var file=archive.CreateEntry(path).Open())file.Write(bytes,0,bytes.Length);
                    }
                    var json=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new {clips=clips});
                    using(var writer=new StreamWriter(archive.CreateEntry("asset.json").Open(),new UTF8Encoding(false)))
                        writer.Write(json);
                }
                return output.ToArray();
            }
        }
        static int Main(){
            var h=new FakeEndpoint();
            typeof(Community).GetField("net",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,new HttpClient(h));
            Community.Root=Path.Combine(Path.GetTempPath(),"WP62Form-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Community.Root);
            string video=Path.Combine(Community.Root,"demo.mp4");
            File.WriteAllText(video,"ftyp test video");
            var actions=new[]{"idle","click","drag"}.Select(k=>Convert.ToBase64String(File.ReadAllBytes("tests/fixtures/westie-transparent-"+k+".webp"))).ToArray();
            byte[] zip=Community.Bundle("小狗","示例",actions,Convert.ToBase64String(File.ReadAllBytes("ui/westie.png")));
            var result=Community.FromZip(zip);
            for(int i=0;i<3;i++)if(result[i][0]!=actions[i])throw new Exception("action mismatch");
            var legacy=LegacyClips(actions);
            var rich=Community.FromZip(legacy);
            if(rich.Length!=9)throw new Exception("expected 9 clips, got "+rich.Length);
            var richPack=Community.ReadZipPack(legacy,false);
            if(!richPack.rich)throw new Exception("expected v7.5 pack rich=true");
            for(int i=0;i<9;i++){
                byte[] wb=Convert.FromBase64String(rich[i][0]);
                if(wb.Length<20 || Encoding.ASCII.GetString(wb,8,4)!="WEBP")throw new Exception("bad webp clip "+i);
            }
            // Multi-action creator bundle round-trip (5 distinct actions with custom labels)
            var fiveData=new[]{actions[0],actions[1],actions[2],
                Convert.ToBase64String(File.ReadAllBytes("ui/westie.png")),
                Convert.ToBase64String(File.ReadAllBytes("ui/chubby.png"))};
            var fiveKeys=new[]{"idle","click","drag","wave","surprise"};
            var fiveLabels=new[]{"待机","摸摸头","拎起来","挥挥手","惊喜彩蛋"};
            byte[] zip5=Community.Bundle("五动作小狗","示例",fiveData,fiveKeys,fiveLabels,Convert.ToBase64String(File.ReadAllBytes("ui/westie.png")));
            var pack5=Community.ReadZipPack(zip5,false);
            if(pack5.clips.Length!=5 || pack5.rich)throw new Exception("expected 5-action custom pack, got "+pack5.clips.Length+" rich="+pack5.rich);
            if(pack5.labels==null || pack5.labels.Length!=5 || pack5.labels[3]!="挥挥手" || pack5.labels[4]!="惊喜彩蛋")throw new Exception("custom labels mismatch");
            string id=Community.Submit("小狗","示例","sample@example.invalid","测试素材不发布",zip5,video).GetAwaiter().GetResult().id;
            if(id!="submission-00000000-0000-0000-0000-000000000001" || !h.sent || !File.ReadAllText(Path.Combine(Community.Root,"submissions.jsonl")).Contains(id))throw new Exception("receipt");
            // Open zero-friction share (no email, no MP4 video, 1-action pack supported)
            byte[] zip1=Community.Bundle("单动作小狗","示例",new[]{actions[0]},new[]{"idle"},new[]{"待机"},Convert.ToBase64String(File.ReadAllBytes("ui/westie.png")));
            var pack1=Community.ReadZipPack(zip1,false);
            if(pack1.clips.Length!=1)throw new Exception("expected 1-action open pack");
            string openId=Community.Submit("单动作小狗","示例","","豆包生成免审核测试",zip1,null).GetAwaiter().GetResult().id;
            if(openId!="submission-00000000-0000-0000-0000-000000000002" || !h.sentOpen)throw new Exception("open submit");
            // Reject >12 MB community pack
            bool bigRejected=false;
            try { Community.Submit("超大","示例","","超限",new byte[12*1024*1024+16],null).GetAwaiter().GetResult(); }
            catch(InvalidDataException){ bigRejected=true; }
            if(!bigRejected)throw new Exception(">12MB pack not rejected");
            // Report + Withdraw roundtrip
            Community.ReportSubmission(id,"测试举报").GetAwaiter().GetResult();
            if(!h.reported)throw new Exception("report failed");
            Community.WithdrawSubmission(openId).GetAwaiter().GetResult();
            if(!h.withdrew || Community.ListReceipts().Length!=1)throw new Exception("withdraw failed");
            // Export .wpet + native PNG/WPET re-import round-trips
            byte[] transparentPng=File.ReadAllBytes("ui/westie.png");
            int pngPetId;
            if(!Community.TryImportNativePng(transparentPng,"测试小西",out pngPetId) || pngPetId<3)throw new Exception("native png import");
            string exp1=Path.Combine(Community.Root,"exp1.wpet");
            Community.ExportWpet(pngPetId,exp1);
            int rePngId;
            if(!Community.TryImportNativeWpet(File.ReadAllBytes(exp1),"exp1",out rePngId) || rePngId!=pngPetId)throw new Exception("exp1 roundtrip");
            // Opaque PNG rejection
            bool opaqueRejected=false;
            string opPath=Path.Combine(Community.Root,"opaque.png");
            using(var ob=new System.Drawing.Bitmap(120,120,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
                using(var og=System.Drawing.Graphics.FromImage(ob))og.Clear(System.Drawing.Color.White);
                ob.Save(opPath,System.Drawing.Imaging.ImageFormat.Png);
            }
            try{int badId;Community.TryImportNativePng(File.ReadAllBytes(opPath),"opaque",out badId);}catch(InvalidDataException){opaqueRejected=true;}
            if(!opaqueRejected)throw new Exception("opaque png not rejected");
            // 5-action custom pet with custom labels & rates export -> native re-import
            byte[] frameA=File.ReadAllBytes("ui/westie.png");
            byte[] frameB=File.ReadAllBytes("ui/chubby.png");
            string a64=Convert.ToBase64String(frameA), b64=Convert.ToBase64String(frameB);
            var f5=new Community.Frames{
                images=new[]{new[]{a64,b64},new[]{b64,a64},new[]{a64,b64},new[]{b64,a64},new[]{a64,b64}},
                rates=new[]{12,15,10,20,8},
                labels=new[]{"待机","摸摸头","拎起来","跳一下","伸懒腰"},
                rich=false
            };
            int id5=Community.ImportLocal("五动作自定义",f5);
            string exp5=Path.Combine(Community.Root,"exp5.wpet");
            Community.ExportWpet(id5,exp5);
            var zp5=Community.ReadZipPack(File.ReadAllBytes(exp5),true);
            if(zp5.clips.Length!=5 || zp5.rich || zp5.labels[3]!="跳一下" || zp5.rates[1]!=15 || zp5.rates[4]!=8)throw new Exception("exp5 meta mismatch");
            int re5;
            if(!Community.TryImportNativeWpet(File.ReadAllBytes(exp5),"exp5",out re5) || re5!=id5)throw new Exception("exp5 native reimport");
            // 9-action rich pet export -> preserves exact RichSlots9 order, rich=true, rates
            var imgs9=new string[9][];
            var rates9=new int[]{24,20,18,16,15,14,12,10,22};
            for(int s=0;s<9;s++) imgs9[s]=new[]{s%2==0?a64:b64,s%2==0?b64:a64};
            var f9=new Community.Frames{images=imgs9,rates=rates9,labels=null,rich=true};
            int id9=Community.ImportLocal("九动作测试",f9);
            string exp9=Path.Combine(Community.Root,"exp9.wpet");
            Community.ExportWpet(id9,exp9);
            var zp9=Community.ReadZipPack(File.ReadAllBytes(exp9),true);
            if(!zp9.rich || zp9.clips.Length!=9 || zp9.rates[0]!=24 || zp9.rates[8]!=22)throw new Exception("exp9 rich mismatch");
            int re9;
            if(!Community.TryImportNativeWpet(File.ReadAllBytes(exp9),"exp9",out re9) || re9!=id9)throw new Exception("exp9 native reimport");
            // Rename + group persistence + Delete + storage & cache cleanup
            Community.RenamePet(id5,"改名小宠","pet",null);
            Community.Load();
            if(!Community.Library.ContainsKey(id5) || Community.Library[id5].name!="改名小宠" || Community.Library[id5].group!="pet")throw new Exception("rename persist");
            string orphan=Path.Combine(Community.Root,"wp-staging-"+Guid.NewGuid().ToString("N")+".part");
            File.WriteAllBytes(orphan,new byte[2048]);
            File.SetLastWriteTimeUtc(orphan,DateTime.UtcNow.AddDays(-2));
            long freed=Community.CleanUnusedCache();
            if(freed<2048 || File.Exists(orphan))throw new Exception("cache clean");
            string file5=Community.Library[id5].file;
            Community.DeletePet(id5,null);
            if(Community.Library.ContainsKey(id5) || File.Exists(file5))throw new Exception("delete failed");
            string root=Community.Root;
            int failures=RunSafetyChecks(root);
            Directory.Delete(root,true);
            Console.WriteLine("PASS 1/3/5/9-action packs, open no-MP4/no-email share, >12MB guard, report/withdraw, rename/group/delete/cache");
            return failures==0?0:1;
        }

        const string OldId="submission-00000000-0000-4000-8000-000000000015";
        const string NewId="submission-00000000-0000-4000-8000-000000000016";
        const string OtherId="submission-00000000-0000-4000-8000-000000000017";
        const string SampleToken="synthetic-token-fixture-123456";
        const string UnknownLine="{\"future\":true}";
        const string BrokenLine="unknown fixture line";
        sealed class ScriptedEndpoint:HttpMessageHandler {
            internal Func<HttpRequestMessage,Task<HttpResponseMessage>> Reply;
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
                return Reply(request);
            }
        }
        static void Require(bool condition,string scenario){
            if(!condition)throw new Exception(scenario);
        }
        static void ExpectFailure(Action action,string scenario){
            try{action();}
            catch(InvalidDataException){return;}
            catch(IOException){return;}
            throw new Exception(scenario);
        }
        static Task<HttpResponseMessage> Response(HttpStatusCode status,string body){
            return Task.FromResult(new HttpResponseMessage(status){Content=new StringContent(body)});
        }
        static string Receipt(string id){
            return Community.Json.Serialize(new {id,name="Fixture",token=SampleToken});
        }
        static string Submitted(string id,string status,string credential){
            return Community.Json.Serialize(new {submission=new {id,status},trackingToken=credential});
        }
        static string Deleted(string id){
            return Community.Json.Serialize(new {deleted=true,id});
        }
        static string SyntheticPng(int x){
            using(var bmp=new System.Drawing.Bitmap(64,64,System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using(var g=System.Drawing.Graphics.FromImage(bmp))
            using(var ms=new MemoryStream()){
                g.Clear(System.Drawing.Color.Transparent);
                g.FillRectangle(System.Drawing.Brushes.Orange,x,15,24,30);
                bmp.Save(ms,System.Drawing.Imaging.ImageFormat.Png);
                return Convert.ToBase64String(ms.ToArray());
            }
        }
        static Community.Frames StaticFrames(params string[] frames){
            return new Community.Frames{images=frames.Select(f=>new[]{f}).ToArray(),rates=frames.Select(f=>12).ToArray()};
        }
        static int RunSafetyChecks(string root){
            int failures=0;
            Action<string,Action> check=(name,test)=>{
                Community.Root=Path.Combine(root,Guid.NewGuid().ToString("N"));
                Community.Load();
                try{test();Console.WriteLine("PASS "+name);}
                catch(Exception ex){failures++;Console.Error.WriteLine("FAIL "+name+" | "+ex.Message);}
            };
            string first=SyntheticPng(10),second=SyntheticPng(26);
            var handler=new ScriptedEndpoint();
            using(var client=new HttpClient(handler)){
                typeof(Community).GetField("net",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,client);
                check("cache cleanup preserves pets, inbox, unknown and active files",()=>{
                    int id=Community.ImportLocal("Fixture",StaticFrames(first));
                    string active=Community.Library[id].file;
                    string unindexed=Path.Combine(Community.Root,"unindexed.wp62");
                    File.Copy(active,unindexed);
                    Directory.CreateDirectory(Path.Combine(Community.Root,"inbox"));
                    string queued=Path.Combine(Community.Root,"inbox","queued.path");
                    string unknown=Path.Combine(Community.Root,"unknown.part");
                    string expired=Path.Combine(Community.Root,"wp-staging-"+Guid.NewGuid().ToString("N")+".part");
                    string locked=Path.Combine(Community.Root,"wp-staging-"+Guid.NewGuid().ToString("N")+".part");
                    string recent=Path.Combine(Community.Root,"wp-staging-"+Guid.NewGuid().ToString("N")+".part");
                    foreach(var file in new[]{queued,unknown,expired,locked,recent})File.WriteAllText(file,"fixture");
                    foreach(var file in new[]{unknown,expired,locked})File.SetLastWriteTimeUtc(file,DateTime.UtcNow.AddDays(-2));
                    string settings=Path.Combine(Community.Root,"desktop.txt");
                    string receipt=Path.Combine(Community.Root,"submissions.jsonl");
                    File.WriteAllText(settings,"fixture settings");File.WriteAllText(receipt,Receipt(OldId));
                    using(File.Open(locked,FileMode.Open,FileAccess.Read,FileShare.Read)){
                        Require(Community.CleanUnusedCache()==7,"only the proven expired staging file should be cleaned");
                        Require(!File.Exists(expired) && new[]{active,unindexed,queued,unknown,locked,recent,settings,receipt}.All(File.Exists),"cleanup removed user or active data");
                    }
                });
                check("locked rename leaves one original id and supports retry",()=>{
                    int id=Community.ImportLocal("Original",StaticFrames(first));
                    string path=Community.Library[id].file;
                    using(File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                        ExpectFailure(()=>Community.RenamePet(id,"Updated","pet",null),"locked rename reported success");
                        Require(Community.Library[id].name=="Original" && File.Exists(path),"failed rename changed the live entry");
                        Require(Directory.GetFiles(Community.Root,"*.wp62").Length==1,"duplicate role files");
                        Community.Load();
                        Require(Community.Library[id].name=="Original","failed rename changed data on reload");
                    }
                    Community.RenamePet(id,"Updated","pet",null);
                    Community.Load();
                    Require(Community.Library[id].name=="Updated" && Community.Library[id].group=="pet" &&
                        Directory.GetFiles(Community.Root,"*.wp62").Length==1,"rename retry failed");
                });
                check("locked delete preserves identity until a successful retry",()=>{
                    int id=Community.ImportLocal("Original",StaticFrames(first));
                    string path=Community.Library[id].file;
                    using(File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                        ExpectFailure(()=>Community.DeletePet(id,null),"locked delete reported success");
                        Require(Community.Library.ContainsKey(id) && File.Exists(path),"failed delete lost the live entry");
                        Community.Load();
                        Require(Community.Library.ContainsKey(id),"failed delete lost role on reload");
                    }
                    Community.DeletePet(id,null);
                    Require(!Community.Library.ContainsKey(id) && !File.Exists(path),"delete retry did not remove role");
                });
                check("withdraw rejects 404 403 500 malformed wrong-id and unconfirmed responses",()=>{
                    string path=Path.Combine(Community.Root,"submissions.jsonl");
                    string receipt=Receipt(OldId);
                    foreach(var answer in new[]{
                        Tuple.Create(HttpStatusCode.NotFound,"{\"error\":\"Not found\"}"),
                        Tuple.Create(HttpStatusCode.Forbidden,"{\"error\":\"Denied\"}"),
                        Tuple.Create(HttpStatusCode.InternalServerError,"{\"error\":\"Unavailable\"}"),
                        Tuple.Create(HttpStatusCode.OK,"not-json"),
                        Tuple.Create(HttpStatusCode.OK,Deleted(NewId)),
                        Tuple.Create(HttpStatusCode.OK,"{\"deleted\":false}"),
                        Tuple.Create(HttpStatusCode.OK,"{\"deleted\":true}")
                    }){
                        File.WriteAllText(path,receipt);
                        handler.Reply=request=>Response(answer.Item1,answer.Item2);
                        ExpectFailure(()=>Community.WithdrawSubmission(OldId).GetAwaiter().GetResult(),"accepted "+answer.Item1+" "+answer.Item2);
                        Require(File.ReadAllText(path)==receipt,"receipt was lost");
                    }
                });
                check("two withdrawals preserve concurrent pending receipt and original unknown lines",()=>{
                    string path=Path.Combine(Community.Root,"submissions.jsonl");
                    File.WriteAllLines(path,new[]{Receipt(OldId),UnknownLine,Receipt(OtherId),BrokenLine});
                    var waitingA=new TaskCompletionSource<HttpResponseMessage>();
                    var waitingB=new TaskCompletionSource<HttpResponseMessage>();
                    handler.Reply=request=>request.Method==HttpMethod.Delete
                        ? (request.RequestUri.AbsolutePath.EndsWith(OldId)?waitingA.Task:waitingB.Task)
                        : Response(HttpStatusCode.Created,Submitted(NewId,"pending_review",SampleToken));
                    var withdrawA=Community.WithdrawSubmission(OldId);
                    var withdrawB=Community.WithdrawSubmission(OtherId);
                    object returned=Community.Submit("Fixture","Fixture",null,"Fixture",new byte[]{1}).GetAwaiter().GetResult();
                    waitingB.SetResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(Deleted(OtherId))});
                    Require(withdrawB.GetAwaiter().GetResult(),"second withdrawal failed");
                    waitingA.SetResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(Deleted(OldId))});
                    Require(withdrawA.GetAwaiter().GetResult(),"first withdrawal failed");
                    var lines=File.ReadAllLines(path);
                    Require(lines.Length==3 && lines[0]==UnknownLine && lines[1]==BrokenLine && lines[2].Contains(NewId),"withdrawal rewrote other receipt lines");
                    Require(Community.Json.Serialize(returned).Contains("pending_review"),"pending status missing from submit result");
                });
                check("withdraw local-write failure preserves receipt and supports retry",()=>{
                    string path=Path.Combine(Community.Root,"submissions.jsonl");
                    string receipt=Receipt(OldId);
                    File.WriteAllText(path,receipt);
                    int requests=0;
                    handler.Reply=request=>{
                        requests++;
                        return requests==1?Response(HttpStatusCode.OK,Deleted(OldId)):Response(HttpStatusCode.NotFound,"{\"error\":\"Not found\"}");
                    };
                    using(File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                        ExpectFailure(()=>Community.WithdrawSubmission(OldId).GetAwaiter().GetResult(),"locked receipt returned false success");
                        Require(File.ReadAllText(path)==receipt,"locked receipt was rewritten");
                    }
                    Require(Community.WithdrawSubmission(OldId).GetAwaiter().GetResult() &&
                        !Community.HasReceipt && requests==1,"confirmed withdrawal could not retry local commit");
                });
                check("submit rejects missing credential and preserves prior receipt",()=>{
                    string path=Path.Combine(Community.Root,"submissions.jsonl");
                    string receipt=Receipt(OldId);
                    File.WriteAllText(path,receipt);
                    handler.Reply=request=>Response(HttpStatusCode.Created,Submitted(NewId,"auto_published",null));
                    ExpectFailure(()=>Community.Submit("Fixture","Fixture",null,"Fixture",new byte[]{1}).GetAwaiter().GetResult(),"posted receipt without credential");
                    Require(File.ReadAllText(path)==receipt,"existing receipt changed");
                });
                check("same content can be submitted again after withdrawal",()=>{
                    var accepted=new Dictionary<string,string>();
                    handler.Reply=request=>{
                        if(request.Method==HttpMethod.Delete)return Response(HttpStatusCode.OK,Deleted(OldId));
                        string key=request.Headers.GetValues("X-Submission-Key").Single();
                        string id;
                        if(!accepted.TryGetValue(key,out id))accepted.Add(key,id=accepted.Count==0?OldId:NewId);
                        return Response(HttpStatusCode.Created,Submitted(id,"auto_published",SampleToken));
                    };
                    Func<Task<Community.SubmissionResult>> send=()=>Community.Submit("Again","Fixture",null,"Fixture",new byte[]{1});
                    Require(send().GetAwaiter().GetResult().id==OldId && Community.HasReceipt,"first submission did not save");
                    Require(Community.WithdrawSubmission(OldId).GetAwaiter().GetResult() && !Community.HasReceipt,"first withdrawal did not commit");
                    Require(send().GetAwaiter().GetResult().id==NewId && accepted.Count==2 &&
                        File.ReadAllText(Path.Combine(Community.Root,"submissions.jsonl")).Contains(NewId),"resubmission replayed withdrawn result");
                });
                check("concurrent same-content submissions share one request and receipt",()=>{
                    var waiting=new TaskCompletionSource<HttpResponseMessage>();
                    var received=new TaskCompletionSource<bool>();
                    int requests=0;
                    handler.Reply=request=>{
                        Interlocked.Increment(ref requests);
                        received.TrySetResult(true);
                        return waiting.Task;
                    };
                    Func<Task<Community.SubmissionResult>> send=()=>Community.Submit("Concurrent","Fixture",null,"Fixture",new byte[]{1});
                    var firstCall=send();
                    Require(received.Task.Wait(5000),"fixture never received the first request");
                    var secondCall=send();
                    waiting.SetResult(new HttpResponseMessage(HttpStatusCode.Created){Content=new StringContent(Submitted(OldId,"auto_published",SampleToken))});
                    Require(firstCall.GetAwaiter().GetResult().id==OldId && secondCall.GetAwaiter().GetResult().id==OldId && requests==1,
                        "overlapping submits issued separate requests");
                    Require(File.ReadAllLines(Path.Combine(Community.Root,"submissions.jsonl")).Length==1,"duplicate local receipts");
                });
                check("disconnect, lost reply and local receipt failure each retry original key",()=>{
                    var keys=new List<string>();
                    var accepted=new Dictionary<string,string>();
                    string path=Path.Combine(Community.Root,"submissions.jsonl");
                    File.WriteAllText(path,Receipt(OtherId));
                    handler.Reply=request=>{
                        string key=request.Headers.GetValues("X-Submission-Key").Single();
                        keys.Add(key);
                        if(keys.Count==1)throw new HttpRequestException("fixture disconnected before acceptance");
                        string id;
                        if(!accepted.TryGetValue(key,out id))accepted.Add(key,id=NewId);
                        if(keys.Count==2)throw new HttpRequestException("fixture accepted but lost reply");
                        return Response(HttpStatusCode.Created,Submitted(id,"auto_published",SampleToken));
                    };
                    Func<Community.SubmissionResult> send=()=>Community.Submit("Retry","Fixture",null,"Fixture",new byte[]{1}).GetAwaiter().GetResult();
                    for(int i=0;i<2;i++){
                        bool failed=false;
                        try{send();}catch(HttpRequestException){failed=true;}
                        Require(failed && File.ReadAllText(path)==Receipt(OtherId),"transport failure changed receipts");
                    }
                    using(File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                        ExpectFailure(()=>send(),"locked receipt was reported saved");
                        Require(File.ReadAllText(path)==Receipt(OtherId),"locked receipt changed");
                    }
                    Require(send().id==NewId && keys.Count==4 && keys.Distinct().Count()==1 && accepted.Count==1,"retry created a second server record");
                    var lines=File.ReadAllLines(path);
                    Require(lines.Length==2 && lines[0]==Receipt(OtherId) && lines[1].Contains(NewId),"retry lost older receipt or omitted the new one");
                });
                check("community installs distinct still slots and protects official rules",()=>{
                    var pack=Community.Bundle("Fixture","Fixture",new[]{first,second},first);
                    string digest;
                    using(var sha=System.Security.Cryptography.SHA256.Create())
                        digest=BitConverter.ToString(sha.ComputeHash(pack)).Replace("-","").ToLowerInvariant();
                    handler.Reply=request=>{
                        if(request.RequestUri.AbsolutePath.EndsWith("/package"))
                            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(pack)});
                        return Response(HttpStatusCode.OK,Community.Json.Serialize(new {packages=new[]{
                            new {sourceType="creator",validationStatus="passed",reviewStatus="auto_published",
                                 delivery=new {available=true,sha256=digest,downloadUrl="/api/submissions/"+OldId+"/package"},
                                 displayName="Fixture",owner="Fixture"}
                        }}));
                    };
                    Community.Catalog().GetAwaiter().GetResult();
                    var encoded=Community.DownloadPack(OldId).GetAwaiter().GetResult();
                    ExpectFailure(()=>Community.Install(OldId,StaticFrames(first,first)),"duplicate static community actions accepted");
                    ExpectFailure(()=>Community.Install("chubby",StaticFrames(first,second)),"official verified action check weakened");
                    var data=new Community.Frames{images=encoded.clips,rates=new[]{12,12},labels=encoded.labels};
                    int id=Community.Install(OldId,data);
                    Community.Load();
                    Require(Community.Library[id].counts.SequenceEqual(new[]{1,1}),"distinct static slots lost on reload");
                    var mixed=new Community.Frames{images=new[]{new[]{first},new[]{second,first},new[]{first,second}},rates=new[]{12,12,12}};
                    string file=Community.Library[id].file;
                    using(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                        ExpectFailure(()=>Community.Install(OldId,mixed),"locked replacement returned success");
                        Require(Community.Library[id].counts.Length==2 && Directory.GetFiles(Community.Root,"*.wp62").Length==1,"failed replacement changed role or left duplicate");
                    }
                    Require(Community.Install(OldId,mixed)==id,"replacement changed ID");
                    Community.Load();
                    Require(Community.Library[id].counts.SequenceEqual(new[]{1,2,2}) && Directory.GetFiles(Community.Root,"*.wp62").Length==1,"mixed slots and replacement failed");
                });
            }
            return failures;
        }
    }
}
