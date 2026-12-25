using System;
using System.IO;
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
        internal bool sent=false;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
            if(request.RequestUri.AbsolutePath!="/pet-api/api/submissions")throw new Exception("URL");
            byte[] bytes=await request.Content.ReadAsByteArrayAsync();
            string raw=Encoding.UTF8.GetString(bytes);
            foreach(var key in new[]{"displayName","authorName","authorEmail","description","licenseAccepted","packageFile","demoVideo"})
                if(!raw.Contains("name=\""+key+"\""))throw new Exception("field "+key);
            if(!raw.Contains("filename=\"character.wpet\"")||!raw.Contains("filename=\"demo.mp4\""))throw new Exception("file headers");
            sent=true;
            return new HttpResponseMessage(HttpStatusCode.Created){Content=new StringContent("{\"submission\":{\"id\":\"demo-01\"},\"trackingToken\":\"sample-only\"}")};
        }
    }
    internal class PackageTest {
        static void Main(){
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
            var rich=Community.FromZip(File.ReadAllBytes("site_export/chubby/chubby.wpet"));
            if(rich.Length!=9)throw new Exception("expected 9 clips, got "+rich.Length);
            var richPack=Community.ReadZipPack(File.ReadAllBytes("site_export/chubby/chubby.wpet"),false);
            if(!richPack.rich)throw new Exception("expected v7.5 pack rich=true");
            for(int i=0;i<9;i++){
                byte[] wb=Convert.FromBase64String(rich[i][0]);
                if(wb.Length<20 || Encoding.ASCII.GetString(wb,8,4)!="WEBP")throw new Exception("bad webp clip "+i);
            }
            // Multi-action creator bundle round-trip (5 distinct actions with custom labels)
            var fiveData=new[]{actions[0],actions[1],actions[2],rich[0][0],rich[1][0]};
            var fiveKeys=new[]{"idle","click","drag","wave","surprise"};
            var fiveLabels=new[]{"待机","摸摸头","拎起来","挥挥手","惊喜彩蛋"};
            byte[] zip5=Community.Bundle("五动作小狗","示例",fiveData,fiveKeys,fiveLabels,Convert.ToBase64String(File.ReadAllBytes("ui/westie.png")));
            var pack5=Community.ReadZipPack(zip5,false);
            if(pack5.clips.Length!=5 || pack5.rich)throw new Exception("expected 5-action custom pack, got "+pack5.clips.Length+" rich="+pack5.rich);
            if(pack5.labels==null || pack5.labels.Length!=5 || pack5.labels[3]!="挥挥手" || pack5.labels[4]!="惊喜彩蛋")throw new Exception("custom labels mismatch");
            string id=Community.Submit("小狗","示例","sample@example.invalid","测试素材不发布",zip5,video).GetAwaiter().GetResult();
            if(id!="demo-01" || !h.sent || !File.ReadAllText(Path.Combine(Community.Root,"submissions.jsonl")).Contains("demo-01"))throw new Exception("receipt");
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
            Directory.Delete(Community.Root,true);
            Console.WriteLine("PASS 3/5-action bundles, 9-clip v7.5 wpet, export/native-import roundtrips (1/5/9-action + opaque reject), mock upload");
        }
    }
}