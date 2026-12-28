using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Windows.Forms;

namespace WindowPet {
    internal class Entry {
        public string key, name, by, info, url, digest, group, source, coverUrl;
        public int id;
        public int[] counts, rates;
        public string[] labels;
        public bool rich;
        public long bytes;
        internal string file;
        internal Entry Copy(){return (Entry)MemberwiseClone();}
    }
    internal sealed class ZipPack {
        public string[][] clips {get;set;}
        public string[] labels {get;set;}
        public int[] rates {get;set;}
        public bool rich {get;set;}
        public string name {get;set;}
    }
    internal static class Community {
        public static readonly string[] Sources={"chubby","westie","sugarglider","munchkin","gecko","xiaowang","dadeepseek"};
        public static readonly string[] Titles={"橘圆圆","高西地","糯米飞飞","芝士小短腿","柠萌笑笑","小汪生","大DeepSeek"};
        static readonly string[] slots={"idle","click","drag"};
        static readonly string[] RichSlots9={"idle","micro_idle","click_01","click_02","surprise","drag","trans_idle_to_sleep","sleep","trans_sleep_to_idle"};
        static readonly string[] RichSlots5={"idle","micro_idle","click_01","click_02","drag"};
        static readonly Dictionary<string,string> V75Map=new Dictionary<string,string>{
            {"chubby","chubby"},{"munchkin","munchkin"},{"westie","westie"},{"xiaowang","xiaowang"},
            {"sugarglider","sugarglider"},{"gecko","gecko"},{"dadeepseek","dadeepseek"},
            {"site-jokebear","jokebear"},{"site-jiyi","jiyi"},{"site-nuonuo","nuonuo"},{"site-fox","fox"}
        };
        static readonly Dictionary<string,string> V75Digests=new Dictionary<string,string>{
            {"chubby","a8ca799421e8b7b08e9ba7cb46e67823f26af149d4f9d991ff7749dd7b4133da"},
            {"munchkin","2e26f30f3070067b97abcfbb163cb001d4a293f74991ae34227fb70b63109c8b"},
            {"westie","861b464f2ba4be0b267e37c02b5280a00d5c327b0ab2da3d0c259efe654173d8"},
            {"xiaowang","c9e540f896836d3c1a99262b809b23a67d62103023dd6f1dac852883e6f23751"},
            {"sugarglider","0e58d71e5d5b1202e6f55b25c23ebd6d4a583ad0bf6bb1961074404dd3230338"},
            {"gecko","d12434d079bad73251d8ebb6fd20b4e8dd52e3a412b2ab8846ce94291f0124a0"},
            {"dadeepseek","bb767df46c6554b8acfa23abb4d6705a1432c79b19c1aa01ff6b7edd9fbdffd3"},
            {"jokebear","8755e391a144a334b5b40f575823575eaf8b5164aa6db6277d41d173b2b224e5"},
            {"jiyi","4d96ef1abdd9e53a013d410a8ac50c703ef8547a54871cf59a1b0449ba56b924"},
            {"nuonuo","0968af1ca7fd43d8987b420b104eeede5fa4de1ce77c4ed46a9dff6c452f900d"},
            {"fox","1a0860c8279c913dea88bc244c21b05406cf60abd997892ae446ae1b816a873a"}
        };
        const int MB=1024*1024;
        const string Host="https://windowpet.cn";
        internal static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WindowPet","v0.1");
        internal static Dictionary<int,Entry> Library=new Dictionary<int,Entry>();
        internal static readonly Dictionary<string,Entry> Online=new Dictionary<string,Entry>();
        internal static JavaScriptSerializer Json {get{return new JavaScriptSerializer{MaxJsonLength=190*MB,RecursionLimit=24};}}
        static readonly HttpClient net=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(180)};
        internal static readonly Act[] CustomActs={Act.Idle,Act.Wave,Act.Lift,Act.Jump,Act.Look,Act.Snack,Act.Bubble,Act.Stretch,Act.Signature};
        static readonly string[] DefaultLabels={"待机","打招呼","拖拽","动作 4","动作 5","动作 6","动作 7","动作 8","动作 9"};
        static readonly HashSet<string> ValidGroups=new HashSet<string>(StringComparer.Ordinal){"pet","cartoon","ai","anime","meme","custom"};
        internal static string NormalizeGroup(string g){
            string s=(g??"").Trim().ToLowerInvariant();
            return ValidGroups.Contains(s)?s:"";
        }
        internal static bool Personal(Entry entry){return entry.key.StartsWith("local-",StringComparison.Ordinal);}
        internal static string InferSource(Entry entry){
            if(!String.IsNullOrEmpty(entry.source))return entry.source;
            if(Personal(entry))return "local";
            if(entry.key!=null && entry.key.StartsWith("submission-",StringComparison.Ordinal))return "community";
            return "official";
        }
        internal static bool IsRich(int id){Entry e;return Library.TryGetValue(id,out e) && (e.rich || (e.labels==null && (e.counts.Length==5 || e.counts.Length==9)));}
        internal static bool HasSleep(int id){Entry e;return Library.TryGetValue(id,out e) && IsRich(id) && e.counts.Length==9;}
        internal static bool HasSurprise(int id){Entry e;return Library.TryGetValue(id,out e) && IsRich(id) && e.counts.Length==9;}
        internal static bool IsCustomMulti(int id){Entry e;return Library.TryGetValue(id,out e) && !IsRich(id) && e.counts.Length>=2;}
        internal static bool ValidCountLen(Entry e){int n=e.counts==null?0:e.counts.Length;return n>=1 && n<=9;}
        internal static string ActionLabel(int id,int slot){
            Entry e;
            if(Library.TryGetValue(id,out e) && e.labels!=null && slot>=0 && slot<e.labels.Length && !String.IsNullOrWhiteSpace(e.labels[slot]))
                return e.labels[slot];
            return slot>=0 && slot<DefaultLabels.Length ? DefaultLabels[slot] : "动作 "+(slot+1);
        }
        static string FriendlyActionLabel(string key,int index){
            switch((key??"").ToLowerInvariant()){
                case "idle": return "待机";
                case "click": case "click_01": return "打招呼";
                case "drag": return "拖拽";
                case "wave": case "click_02": return "挥挥手";
                case "micro_idle": case "look": return "东张西望";
                case "jump": return "开心跳跳";
                case "surprise": case "signature": return "惊喜彩蛋";
                case "sleep": case "nap": return "打个盹";
                case "stretch": return "伸懒腰";
                case "snack": return "吃零食";
                case "bubble": return "吐泡泡";
                case "habit1": return "动作 4";
                case "habit2": return "动作 5";
                default:
                    string clean=(key??"").Trim();
                    return clean.Length>0 ? (clean.Length>16?clean.Substring(0,16):clean) : "动作 "+(index+1);
            }
        }
        internal static int Slot(int id,Act action){
            var e=Library[id];
            if(e.counts.Length==1)return 0;
            if(IsRich(id)){
                if(e.counts.Length==9){
                    switch(action){
                        case Act.Idle: return 0;
                        case Act.Look: return 1;
                        case Act.Jump: return 2;
                        case Act.Wave: return 3;
                        case Act.Signature: return 4;
                        case Act.Lift: return 5;
                        case Act.LieDown: return 6;
                        case Act.Nap: return 7;
                        case Act.WakeUp: return 8;
                        default: return 2;
                    }
                }
                if(e.counts.Length==5){
                    switch(action){
                        case Act.Idle: return 0;
                        case Act.Look: return 1;
                        case Act.Jump: return 2;
                        case Act.Wave: return 3;
                        case Act.Lift: return 4;
                        default: return 2;
                    }
                }
            }
            int idx=Array.IndexOf(CustomActs,action);
            if(idx>=0 && idx<e.counts.Length)return idx;
            return action==Act.Idle ? 0 : (action==Act.Lift && e.counts.Length>=3 ? 2 : 1);
        }
        internal static string Preview(int id){
            using(var z=new ZipArchive(File.OpenRead(Library[id].file),ZipArchiveMode.Read)){
                return Convert.ToBase64String(Read(z.GetEntry("0/0.png"),MB));
            }
        }
        internal static void ImportPrevious(string previous){
            if(Directory.Exists(Root) || !Directory.Exists(previous))return;
            Directory.CreateDirectory(Root);
            foreach(var path in Directory.GetFiles(previous,"*.wp62")){
                if(!File.Exists(path))continue;
                // Skip stale 3-clip caches for characters rebuilt as 5/9-action v7.5 packs.
                try {
                    using(var z=new ZipArchive(File.OpenRead(path),ZipArchiveMode.Read)){
                        var meta=z.GetEntry("pet.json");
                        if(meta!=null && meta.Length<=4096){
                            var e=Json.Deserialize<Entry>(Encoding.UTF8.GetString(Read(meta,4096)));
                            if(e!=null && e.key!=null && e.counts!=null && V75Map.ContainsKey(e.key) && e.counts.Length<5) continue;
                        }
                    }
                }catch(Exception){}
                string target=Path.Combine(Root,Path.GetFileName(path));
                try {File.Copy(path,target,false);}
                catch(IOException){} catch(UnauthorizedAccessException){}
            }
        }
        public static void Load(){
            Library.Clear();
            Directory.CreateDirectory(Root);
            foreach(var file in Directory.GetFiles(Root,"*.wp62")){
                try{
                    using(var z=new ZipArchive(File.OpenRead(file),ZipArchiveMode.Read)){
                        var e=Json.Deserialize<Entry>(Encoding.UTF8.GetString(Read(z.GetEntry("pet.json"),8192)));
                        if(e.id<3 || e.id>=10000 || e.name.Length>80 || !Regex.IsMatch(e.key,"^[a-z0-9-]{1,90}$") ||
                           !ValidCountLen(e) || e.rates.Length!=e.counts.Length || (e.labels!=null && e.labels.Length!=e.counts.Length) || z.Entries.Count!=1+e.counts.Sum()) continue;
                        for(int j=0;j<e.counts.Length;j++){
                            if(e.counts[j]<1 || e.counts[j]>180 || e.rates[j]<1 || e.rates[j]>30) throw new InvalidDataException();
                            for(int i=0;i<e.counts[j];i++){
                                var part=z.GetEntry(j+"/"+i+".png");
                                if(part==null || part.Length>MB) throw new InvalidDataException();
                            }
                        }
                        e.group=NormalizeGroup(e.group);
                        e.source=InferSource(e);
                        e.bytes=new FileInfo(file).Length;
                        e.file=file;Library.Add(e.id,e);
                    }
                }catch(Exception){continue;}
            }
        }
        static byte[] Read(ZipArchiveEntry piece,int limit){
            if(piece==null || piece.Length>limit)throw new InvalidDataException("角色包不完整或文件过大。");
            using(var stream=piece.Open())
            using(var reader=new BinaryReader(stream)){
                byte[] raw=reader.ReadBytes((int)piece.Length);
                if(raw.Length!=piece.Length)throw new InvalidDataException();
                return raw;
            }
        }
        static void Put(ZipArchive z,string key,byte[] b){
            var item=z.CreateEntry(key,CompressionLevel.NoCompression);
            item.LastWriteTime=new DateTimeOffset(2000,1,1,0,0,0,TimeSpan.Zero);
            using(var output=item.Open())output.Write(b,0,b.Length);
        }
        static async Task<byte[]> Fetch(string path,int max){
            using(var cts=new System.Threading.CancellationTokenSource(120000))
            using(var r=await net.GetAsync(Host+path,HttpCompletionOption.ResponseHeadersRead,cts.Token).ConfigureAwait(false)){
                r.EnsureSuccessStatusCode();
                if(r.Content.Headers.ContentLength>max) throw new InvalidDataException("文件过大。");
                using(var s=await r.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using(var ms=new MemoryStream()){
                    var buf=new byte[65536];int n;
                    while((n=await s.ReadAsync(buf,0,buf.Length,cts.Token).ConfigureAwait(false))>0){
                        if(ms.Length+n>max)throw new InvalidDataException("文件超过限制。");
                        ms.Write(buf,0,n);
                    }
                    return ms.ToArray();
                }
            }
        }
        static string Digest(byte[] data){
            using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(data)).Replace("-","").ToLowerInvariant();
        }
        public static async Task<Entry[]> Catalog(){
            byte[] bytes=await Fetch("/pet-api/api/store/packages",3*MB);
            dynamic content=Json.DeserializeObject(Encoding.UTF8.GetString(bytes));
            Online.Clear();
            foreach(Dictionary<string,object> d in content["packages"]){
                if(!d.ContainsKey("sourceType") || Convert.ToString(d["sourceType"])!="creator" ||
                   !d.ContainsKey("validationStatus") || Convert.ToString(d["validationStatus"])!="passed" ||
                   !d.ContainsKey("delivery") || !d.ContainsKey("reviewStatus"))continue;
                var delivery=d["delivery"] as Dictionary<string,object>;
                string rev=Convert.ToString(d["reviewStatus"]);
                if((rev!="approved" && rev!="auto_published") || delivery==null || !true.Equals(delivery["available"]))continue;
                if(!delivery.ContainsKey("sha256") || !Regex.IsMatch(Convert.ToString(delivery["sha256"]),@"\A[a-fA-F0-9]{64}\z") ||
                   !delivery.ContainsKey("downloadUrl"))continue;
                string url=Convert.ToString(delivery["downloadUrl"]);
                if(!Regex.IsMatch(url,@"^/api/submissions/submission-[a-zA-Z0-9-]+/package$"))continue;
                string key=url.Split('/')[3];
                string coverUrl=d.ContainsKey("coverUrl") && !String.IsNullOrWhiteSpace(Convert.ToString(d["coverUrl"]))
                    ? Convert.ToString(d["coverUrl"])
                    : "/api/submissions/"+key+"/cover";
                if(!coverUrl.StartsWith("/pet-api",StringComparison.Ordinal))coverUrl="/pet-api"+coverUrl;
                Online[key]=new Entry{key=key,url="/pet-api"+url,coverUrl=Host+coverUrl,name=(string)d["displayName"],by=(string)d["owner"],info=Convert.ToString(d.ContainsKey("description")?d["description"]:""),digest=Convert.ToString(delivery["sha256"])};
            }
            return Online.Values.ToArray();
        }
        static readonly Dictionary<string,string[]> SiteFiles = new Dictionary<string,string[]> {
            {"site-jokebear",new string[]{"jokebear-animated.webp","jokebear-action-waving.webp","jokebear-action-coffee.webp"}},
            {"site-jiyi",new string[]{"jiyi-animated.webp","jiyi-action-shy.webp","jiyi-action-concert.webp"}},
            {"site-nuonuo",new string[]{"dora-animated.webp","dora-action-jump.webp","dora-action-feather.webp"}},
            {"site-fox",new string[]{"fox-animated.webp","fox-action-waving.webp","fox-action-feather.webp"}}
        };
        static readonly Dictionary<string,string> SiteDigests = new Dictionary<string,string> {
            {"jokebear-animated.webp","501982f92b88b2dae3987191e7139ac8e3dc273d000593946d1abc8d8a6d00e6"},
            {"jokebear-action-waving.webp","b8682fcc02b571025a420b53c96dabe6aa78fcc15b3e897c19c6b94be102850f"},
            {"jokebear-action-coffee.webp","1ef4c459d54c174decf770add6cf5e4ee0cffbccfed923c0ef93c1ed629c0c3a"},
            {"jiyi-animated.webp","b85f82451cd81bbae76ae1024c1bb828b61fa3716ab18fe796106f30a34e6390"},
            {"jiyi-action-shy.webp","22b9929bd717b5bfffb7b78606ed826e5c3dcce3a5b333573dd213c8d3f3f74e"},
            {"jiyi-action-concert.webp","31cd5d449f8600ca3ae6662512dd564dc8a0559c80a90aed916961b771ccc686"},
            {"dora-animated.webp","fa49d1df1935ff44163d84817600cfebea9ab75e1a249cfc8c65d7cda2c43620"},
            {"dora-action-jump.webp","75487deb4aad07254acb8f366c03ae9aeccc7d89246c2a22efb4b95d7b6c2363"},
            {"dora-action-feather.webp","7c0f56cc2233b10b5253fd612ec60d763c0f8f637af02c7a5217e4f784f5b743"},
            {"fox-animated.webp","bc77a1e5521e683f414a8b56a6de925a57a72eca4b86d9474dc8e860631a725f"},
            {"fox-action-waving.webp","707bfd9362cced0cbbfe1d852b0afb5a061acfc74e11a1cbc21f038a68c807da"},
            {"fox-action-feather.webp","cea236d703e4f51009180a83a4569945954df92217fb907fec60f496c98c015f"}
        };
        static Entry Find(string key){
            if(key=="site-jokebear")return new Entry{key=key,name="自嘲熊",by="WindowPet"};
            if(key=="site-jiyi")return new Entry{key=key,name="吉伊",by="WindowPet"};
            if(key=="site-nuonuo")return new Entry{key=key,name="糯糯 Dora",by="WindowPet"};
            if(key=="site-fox")return new Entry{key=key,name="灵敏小狐狸",by="WindowPet"};

            int i=Array.IndexOf(Sources,key);
            if(i>=0)return new Entry{key=key,name=Titles[i],by="WindowPet"};
            if(!Online.ContainsKey(key))throw new InvalidDataException("请重新刷新角色列表。");
            return Online[key].Copy();
        }
        public static async Task<ZipPack> DownloadPack(string key){
            var entry=Find(key);
            string v75Id;
            if(V75Map.TryGetValue(key,out v75Id)){
                string localPack=Path.Combine(Application.StartupPath,"packs_v75",v75Id+".wpet");
                if(!File.Exists(localPack))localPack=Path.Combine(Application.StartupPath,"site_export",v75Id,v75Id+".wpet");
                if(File.Exists(localPack))return ReadZipPack(File.ReadAllBytes(localPack),false);
                try{
                    byte[] remoteV75=await Fetch("/pets/v75/"+v75Id+".wpet",60*MB);
                    string expectedDigest;
                    if(!V75Digests.TryGetValue(v75Id,out expectedDigest) || Digest(remoteV75)!=expectedDigest)
                        throw new InvalidDataException("官网角色包校验未通过，请等待更新。");
                    return ReadZipPack(remoteV75,false);
                }catch(HttpRequestException){
                    throw new InvalidDataException("暂时无法下载角色包，请检查网络后重试。");
                }
            }
            if(SiteFiles.ContainsKey(key)){
                var data=await Task.WhenAll(SiteFiles[key].Select(async name=>{
                    byte[] bytes=await Fetch("/pets/"+name,6*MB);
                    if(Digest(bytes)!=SiteDigests[name])throw new InvalidDataException("官网动作素材已变化，请等待校验更新。");
                    return new[]{Convert.ToBase64String(bytes)};
                }));
                return new ZipPack{clips=data,labels=null,rich=false,name=entry.name};
            }
            if(entry.url==null){
                string path="/pets/"+key+(key=="xiaowang"?"-":"-transparent-");
                var clips=await Task.WhenAll(slots.Select(x=>{
                    // Only known first-party keys reach this branch. Keep alternate
                    // takes for the old website clips with clipped or baked-in frames.
                    string local=Path.Combine(Application.StartupPath,"ui",key+"-"+x+".webp");
                    return File.Exists(local)?Task.FromResult(File.ReadAllBytes(local)):Fetch(path+x+".webp",6*MB);
                }));
                if(clips.Any(x=>x.Length<20 || Encoding.ASCII.GetString(x,8,4)!="WEBP"))throw new InvalidDataException("未取得可播放的角色素材。");
                return new ZipPack{clips=clips.Select(x=>new[]{Convert.ToBase64String(x)}).ToArray(),labels=null,rich=false,name=entry.name};
            }
            if(String.IsNullOrEmpty(entry.digest))throw new InvalidDataException("缺少角色包校验值。");
            byte[] raw=await Fetch(entry.url,120*MB);
            if(Digest(raw)!=entry.digest.ToLowerInvariant())throw new InvalidDataException("角色文件校验失败。");
            return ReadZipPack(raw,false);
        }
        public static async Task<object> Download(string key){
            return (await DownloadPack(key).ConfigureAwait(false)).clips;
        }
        internal static ZipPack ReadZipPack(byte[] raw,bool personal){
            using(var zip=new ZipArchive(new MemoryStream(raw),ZipArchiveMode.Read)){
                if(zip.Entries.Count>2000)throw new InvalidDataException("文件过多。");
                var metas=zip.Entries.Where(e=>e.FullName=="asset.json"||e.FullName.EndsWith("/asset.json")).ToArray();
                if(metas.Length!=1)throw new InvalidDataException("角色包内必须包含唯一的 asset.json。");
                var meta=metas[0];
                string prefix=meta.FullName.Substring(0,meta.FullName.Length-10);
                var doc=Json.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(Read(meta,256*1024)));
                if(doc==null)throw new InvalidDataException("asset.json 无法读取。");
                string packName=doc.ContainsKey("name") ? Convert.ToString(doc["name"]) : null;
                long size=0;
                if(doc.ContainsKey("clips")){
                    var clips=(Dictionary<string,object>)doc["clips"];
                    string[] order=RichSlots9.All(s=>clips.ContainsKey(s)) ? RichSlots9 :
                                   RichSlots5.All(s=>clips.ContainsKey(s)) ? RichSlots5 : null;
                    if(order==null)throw new InvalidDataException("多动作角色包缺少必要动作槽位。");
                    var multi=new string[order.Length][];
                    for(int i=0;i<order.Length;i++){
                        var c=(Dictionary<string,object>)clips[order[i]];
                        string n=Convert.ToString(c["file"]);
                        if(!Regex.IsMatch(n,@"\.(webp|png)$",RegexOptions.IgnoreCase))throw new InvalidDataException("仅支持透明 WebP 或 PNG 动作。");
                        byte[] b=Read(zip.GetEntry(prefix+n),12*MB);
                        if((size+=b.Length)>108*MB)throw new InvalidDataException("解码素材总量超过 108 MB。");
                        multi[i]=new[]{Convert.ToBase64String(b)};
                    }
                    return new ZipPack{clips=multi,labels=null,rich=true,name=packName};
                }
                if(!doc.ContainsKey("animations"))throw new InvalidDataException("角色包缺少 animations 动作配置。");
                var animations=(Dictionary<string,object>)doc["animations"];
                bool richAnim=doc.ContainsKey("rich") && true.Equals(doc["rich"]);
                var orderedKeys=new List<string>();
                if(richAnim && RichSlots9.All(s=>animations.ContainsKey(s))){
                    orderedKeys.AddRange(RichSlots9);
                } else if(richAnim && RichSlots5.All(s=>animations.ContainsKey(s))){
                    orderedKeys.AddRange(RichSlots5);
                } else {
                    richAnim=false;
                    if(!personal){
                        if(!animations.ContainsKey("idle"))throw new InvalidDataException("角色包必须包含 idle 待机动作。");
                        foreach(string core in slots){
                            if(animations.ContainsKey(core))orderedKeys.Add(core);
                        }
                    } else {
                        foreach(string core in slots){
                            if(animations.ContainsKey(core))orderedKeys.Add(core);
                        }
                    }
                    foreach(string k in animations.Keys){
                        if(!orderedKeys.Contains(k))orderedKeys.Add(k);
                    }
                }
                if(orderedKeys.Count==0)throw new InvalidDataException("角色包中没有可读取的动作。");
                var seenTargets=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var output=new List<string[]>();
                var labels=new List<string>();
                var rates=new List<int>();
                foreach(string k in orderedKeys){
                    var a=animations[k] as Dictionary<string,object>;
                    if(a==null)continue;
                    string[] names=a.ContainsKey("frames") && a["frames"] is object[]
                        ? ((object[])a["frames"]).Select(x=>Convert.ToString(x)).ToArray()
                        : a.ContainsKey("frames") && a["frames"] is System.Collections.ArrayList
                            ? ((System.Collections.ArrayList)a["frames"]).Cast<object>().Select(x=>Convert.ToString(x)).ToArray()
                            : a.ContainsKey("video") ? new[]{Convert.ToString(a["video"])} : new string[0];
                    if(names.Length==0)continue;
                    if(names.Length>180)throw new InvalidDataException("每组动作最多 180 帧。");
                    string sig=String.Join("|",names);
                    if(!seenTargets.Add(sig))continue;
                    if(output.Count>=9){
                        if(!personal)throw new InvalidDataException("单个角色包最多支持 9 组动作。");
                        break;
                    }
                    var clipBytes=new string[names.Length];
                    for(int i=0;i<names.Length;i++){
                        string n=names[i];
                        if(!Regex.IsMatch(n,@"\.(webp|png)$",RegexOptions.IgnoreCase))throw new InvalidDataException("桌面版支持透明 WebP 或 PNG 序列帧。");
                        byte[] b=Read(zip.GetEntry(prefix+n),12*MB);
                        if((size+=b.Length)>108*MB)throw new InvalidDataException("解码素材总量超过 108 MB。");
                        clipBytes[i]=Convert.ToBase64String(b);
                    }
                    int fps=0;
                    if(a.ContainsKey("fps") && a["fps"]!=null){
                        int parsed;
                        if(Int32.TryParse(Convert.ToString(a["fps"]),out parsed) && parsed>=1 && parsed<=30) fps=parsed;
                    }
                    string rawLabel=a.ContainsKey("label") ? Convert.ToString(a["label"]) : null;
                    string label=!String.IsNullOrWhiteSpace(rawLabel) ? rawLabel.Trim() : FriendlyActionLabel(k,output.Count);
                    if(label.Length>24)label=label.Substring(0,24);
                    output.Add(clipBytes);
                    labels.Add(label);
                    rates.Add(fps);
                }
                if(output.Count==0)throw new InvalidDataException("角色包中没有有效动作素材。");
                return new ZipPack{clips=output.ToArray(),labels=richAnim?null:labels.ToArray(),rates=rates.ToArray(),rich=richAnim,name=packName};
            }
        }
        static string CleanName(string raw){
            string s=(raw??"").Trim();
            var sb=new StringBuilder();
            foreach(char c in s){
                if(!Char.IsControl(c)) sb.Append(c);
                if(sb.Length>=20)break;
            }
            string res=sb.ToString().Trim();
            return res.Length>0 ? res : "我的桌宠";
        }
        static bool IsPngBytes(byte[] b){
            return b!=null && b.Length>=32 && BitConverter.ToUInt32(b,0)==0x474e5089;
        }
        static void CheckBitmapAlpha(Bitmap bmp){
            int w=bmp.Width, h=bmp.Height;
            var data=bmp.LockBits(new Rectangle(0,0,w,h),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try {
                var row=new byte[w*4];
                int clear=0,solid=0,minClear=w*h/100,minSolid=w*h/400;
                for(int y=0;y<h;y++){
                    System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                    for(int x=0;x<w;x++){
                        byte a=row[x*4+3];
                        if(a<16)clear++;
                        if(a>140)solid++;
                    }
                    if(clear>=minClear && solid>=minSolid)return;
                }
                throw new InvalidDataException("图片需要透明背景和清晰可见的角色。");
            } finally {
                bmp.UnlockBits(data);
            }
        }
        static byte[] NormalizePngFrame(byte[] raw,bool checkAlpha){
            if(!IsPngBytes(raw))throw new InvalidDataException("仅支持有效的透明 PNG 图片。");
            using(var ms=new MemoryStream(raw))
            using(var bmp=new Bitmap(ms)){
                if((long)bmp.Width*bmp.Height>4096000)throw new InvalidDataException("图片尺寸过大，请缩小到 400 万像素以内。");
                if(bmp.Width<=480 && bmp.Height<=360 && raw.Length<=MB && raw[16]+raw[17]+raw[20]+raw[21]==0){
                    if(checkAlpha){
                        using(var argb=new Bitmap(bmp.Width,bmp.Height,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
                            using(var g=Graphics.FromImage(argb)){
                                g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                                g.DrawImageUnscaled(bmp,0,0);
                            }
                            CheckBitmapAlpha(argb);
                        }
                    }
                    return raw;
                }
                double ratio=Math.Min(1.0,Math.Min(480.0/bmp.Width,360.0/bmp.Height));
                int nw=Math.Max(1,(int)Math.Round(bmp.Width*ratio));
                int nh=Math.Max(1,(int)Math.Round(bmp.Height*ratio));
                using(var scaled=new Bitmap(nw,nh,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
                    using(var g=Graphics.FromImage(scaled)){
                        g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                        g.DrawImage(bmp,0,0,nw,nh);
                    }
                    if(checkAlpha)CheckBitmapAlpha(scaled);
                    using(var outMs=new MemoryStream()){
                        scaled.Save(outMs,System.Drawing.Imaging.ImageFormat.Png);
                        byte[] encoded=outMs.ToArray();
                        if(encoded.Length>MB)throw new InvalidDataException("图片压缩后仍超过 1 MB。");
                        return encoded;
                    }
                }
            }
        }
        internal static bool TryImportNativePng(byte[] raw,string fallbackName,out int petId){
            byte[] png=NormalizePngFrame(raw,true);
            var frames=new Frames{
                images=new[]{new[]{Convert.ToBase64String(png)}},
                rates=new[]{12},
                labels=null,
                rich=false
            };
            petId=ImportLocal(CleanName(fallbackName),frames);
            return true;
        }
        internal static bool TryImportNativeWpet(byte[] raw,string fallbackName,out int petId){
            var zp=ReadZipPack(raw,true);
            if(zp.clips==null || zp.clips.Length==0)throw new InvalidDataException("角色包中没有有效动作素材。");
            for(int j=0;j<zp.clips.Length;j++){
                for(int i=0;i<zp.clips[j].Length;i++){
                    byte[] b=Convert.FromBase64String(zp.clips[j][i]);
                    if(!IsPngBytes(b)){petId=-1;return false;}
                }
            }
            var images=new string[zp.clips.Length][];
            var rates=new int[zp.clips.Length];
            for(int j=0;j<zp.clips.Length;j++){
                var clip=new string[zp.clips[j].Length];
                for(int i=0;i<zp.clips[j].Length;i++){
                    byte[] b=Convert.FromBase64String(zp.clips[j][i]);
                    byte[] norm=NormalizePngFrame(b,i==0);
                    clip[i]=Convert.ToBase64String(norm);
                }
                images[j]=clip;
                rates[j]=(zp.rates!=null && j<zp.rates.Length && zp.rates[j]>=1 && zp.rates[j]<=30) ? zp.rates[j] : 12;
            }
            var frames=new Frames{
                images=images,
                rates=rates,
                labels=zp.rich ? null : zp.labels,
                rich=zp.rich
            };
            petId=ImportLocal(CleanName(!String.IsNullOrWhiteSpace(zp.name)?zp.name:fallbackName),frames);
            return true;
        }
        public static byte[] ExportWpetBytes(int id){
            if(id<3 || id>=10000 || !Library.ContainsKey(id))throw new InvalidDataException("当前角色不支持导出。");
            var e=Library[id];
            string v75Id;
            if(V75Map.TryGetValue(e.key,out v75Id)){
                string localPack=Path.Combine(Application.StartupPath,"packs_v75",v75Id+".wpet");
                if(!File.Exists(localPack))localPack=Path.Combine(Application.StartupPath,"site_export",v75Id,v75Id+".wpet");
                if(File.Exists(localPack))return File.ReadAllBytes(localPack);
            }
            bool rich=IsRich(id);
            using(var ms=new MemoryStream()){
                using(var src=new ZipArchive(File.OpenRead(e.file),ZipArchiveMode.Read))
                using(var dst=new ZipArchive(ms,ZipArchiveMode.Create,true)){
                    byte[] cover=Read(src.GetEntry("0/0.png"),MB);
                    Put(dst,"pet/preview.png",cover);
                    Put(dst,"pet/static.png",cover);
                    var actions=new Dictionary<string,object>();
                    for(int j=0;j<e.counts.Length;j++){
                        string slotKey;
                        if(rich && e.counts.Length==9) slotKey=RichSlots9[j];
                        else if(rich && e.counts.Length==5) slotKey=RichSlots5[j];
                        else slotKey=j<3 ? slots[j] : "action_"+(j+1);
                        var frameNames=new string[e.counts[j]];
                        for(int i=0;i<e.counts[j];i++){
                            string rel=j+"/"+i+".png";
                            Put(dst,"pet/"+rel,Read(src.GetEntry(rel),MB));
                            frameNames[i]=rel;
                        }
                        int fps=(e.rates!=null && j<e.rates.Length && e.rates[j]>=1 && e.rates[j]<=30) ? e.rates[j] : 12;
                        actions[slotKey]=new {
                            frames=frameNames,
                            fps=fps,
                            loop=(slotKey=="idle" || slotKey=="drag" || slotKey=="sleep"),
                            label=ActionLabel(id,j)
                        };
                    }
                    var meta=new {
                        format_version=2,
                        type="creator_package",
                        name=e.name,
                        author=String.IsNullOrWhiteSpace(e.by)?"WindowPet":e.by,
                        character_id="pet",
                        preview="preview.png",
                        static_cover="static.png",
                        rich=rich,
                        animations=actions
                    };
                    Put(dst,"pet/asset.json",Encoding.UTF8.GetBytes(Json.Serialize(meta)));
                }
                return ms.ToArray();
            }
        }
        public static void ExportWpet(int id,string outPath){
            if(String.IsNullOrWhiteSpace(outPath))throw new InvalidDataException("导出路径无效。");
            byte[] data=ExportWpetBytes(id);
            string dir=Path.GetDirectoryName(Path.GetFullPath(outPath));
            if(!String.IsNullOrEmpty(dir))Directory.CreateDirectory(dir);
            string temp=outPath+".part";
            try {
                File.WriteAllBytes(temp,data);
                if(File.Exists(outPath))File.Replace(temp,outPath,null);
                else File.Move(temp,outPath);
            } finally {
                if(File.Exists(temp))try{File.Delete(temp);}catch(IOException){}
            }
        }
        internal static string[][] FromZip(byte[] raw){
            return ReadZipPack(raw,false).clips;
        }
        internal class Frames {
            public string[][] images {get;set;}
            public int[] rates {get;set;}
            public string[] labels {get;set;}
            public bool rich {get;set;}
        }
        public static int Install(string key,Frames input){
            var entry=Find(key);
            entry.labels=input!=null ? input.labels : null;
            entry.rich=input!=null && input.rich;
            entry.source=key.StartsWith("submission-",StringComparison.Ordinal)?"community":"official";
            return Store(entry,input);
        }
        // Personal imports never enter the public submission or networking code.
        public static int ImportLocal(string name, Frames input, string group=null) {
            name=(name??"").Trim();
            if(name.Length<1 || name.Length>40 || name.Any(Char.IsControl))
                throw new InvalidDataException("请使用 1 到 40 个字的角色名。");
            if(input==null || input.images==null || input.images.Length<1 || input.images.Length>9 ||
               input.images.Any(clip=>clip==null || clip.Length<1 || clip.Length>180))
                throw new InvalidDataException("请使用透明图片或包含 1 至 9 组动作的 .wpet 角色包（每组不超过 180 帧）。");
            var hashes=new List<string>();
            for(int j=0;j<input.images.Length;j++){
                for(int i=0;i<input.images[j].Length;i++)
                    hashes.Add(Digest(Convert.FromBase64String(input.images[j][i])));
            }
            string key="local-"+Digest(Encoding.UTF8.GetBytes(String.Join("",hashes)));
            var entry=new Entry{key=key,name=name,by="自制",group=NormalizeGroup(group),source="local",labels=input.images.Length>1?input.labels:null,rich=input.rich};
            return Store(entry,input);
        }
        internal static Action<string> ReleaseInstalledFile {get;set;}
        static string StagingPath(){return Path.Combine(Root,"wp-staging-"+Guid.NewGuid().ToString("N")+".part");}
        static void RemoveTempFile(string file){
            try{File.Delete(file);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
        static int Store(Entry e,Frames input) {
            var existing=Library.Values.FirstOrDefault(x=>x.key==e.key);
            if(existing!=null && existing.counts.Length>=input.images.Length)return existing.id;
            bool personal=Personal(e);
            bool community=!personal && e.source=="community";
            e.id=existing!=null ? existing.id : Enumerable.Range(3,9997).First(x=>!Library.ContainsKey(x));
            e.counts=input.images.Select(x=>x.Length).ToArray(); e.rates=input.rates;
            e.group=NormalizeGroup(e.group);
            e.source=InferSource(e);
            if(e.labels!=null){
                if(e.labels.Length!=e.counts.Length) e.labels=null;
                else e.labels=e.labels.Select((x,idx)=>{string t=(x??"").Trim();return t.Length==0?("动作 "+(idx+1)):(t.Length>24?t.Substring(0,24):t);}).ToArray();
            }
            if(!ValidCountLen(e) || e.rates.Length!=e.counts.Length || e.counts.Any(x=>x<1 || x>180) || e.rates.Any(x=>x<1 || x>30))throw new InvalidDataException("动作帧数或速度无效。");
            var file=existing!=null ? existing.file : Path.Combine(Root,Guid.NewGuid().ToString("N")+".wp62");
            var temp=StagingPath();
            try {
                using(var z=new ZipArchive(File.Create(temp),ZipArchiveMode.Create)){
                    var all=new HashSet<string>();
                    for(int j=0;j<e.counts.Length;j++){
                        var fingerprints=new List<string>();
                        for(int i=0;i<e.counts[j];i++){
                            var b=Convert.FromBase64String(input.images[j][i]);
                            if(b.Length<32 || b.Length>MB || BitConverter.ToUInt32(b,0)!=0x474e5089 ||
                               b[16]+b[17]+b[20]+b[21]!=0 || b[18]*256+b[19]>480 || b[22]*256+b[23]>360) throw new InvalidDataException("无效帧。");
                            fingerprints.Add(Digest(b)); Put(z,j+"/"+i+".png",b);
                        }
                        if(community && !all.Add(String.Concat(fingerprints)))
                            throw new InvalidDataException("不同动作的动画素材不能完全重复。");
                        if(!personal && !community && e.counts.Length>1){
                            var unique=new HashSet<string>(fingerprints);
                            if(unique.Count<2 || !all.Add(String.Concat(unique)))
                                throw new InvalidDataException("发现静止或重复的动作，请更换素材。");
                        }
                    }
                    Put(z,"pet.json",Encoding.UTF8.GetBytes(Json.Serialize(new {e.id,e.key,e.name,e.by,e.group,e.source,e.counts,e.rates,e.labels,e.rich})));
                }
                long finalBytes=new FileInfo(temp).Length;
                if(personal && finalBytes>30L*MB)throw new InvalidDataException("本地角色包不能超过 30 MB，请减少帧数后重试。");
                if(existing==null)File.Move(temp,file);
                else {
                    if(ReleaseInstalledFile!=null)ReleaseInstalledFile(file);
                    File.Replace(temp,file,null);
                }
                e.bytes=finalBytes; e.file=file; Library[e.id]=e;return e.id;
            } finally {RemoveTempFile(temp);}
        }
        public static bool DeletePet(int id, Action<string> releaseFile){
            Entry e;
            if(id<3 || id>=10000 || !Library.TryGetValue(id,out e))throw new InvalidDataException("内置角色不可删除。");
            if(releaseFile!=null)releaseFile(e.file);
            if(!String.IsNullOrEmpty(e.file))File.Delete(e.file);
            Library.Remove(id);
            return true;
        }
        public static Entry RenamePet(int id, string newName, string newGroup, Action<string> releaseFile){
            Entry e;
            if(id<3 || id>=10000 || !Library.TryGetValue(id,out e))throw new InvalidDataException("内置角色不可编辑。");
            string name=(newName??"").Trim();
            if(name.Length<1 || name.Length>40 || name.Any(Char.IsControl))
                throw new InvalidDataException("请使用 1 到 40 个字的角色名。");
            string group=NormalizeGroup(newGroup);
            string oldFile=e.file;
            string temp=StagingPath();
            try {
                using(var src=new ZipArchive(File.OpenRead(oldFile),ZipArchiveMode.Read))
                using(var dst=new ZipArchive(File.Create(temp),ZipArchiveMode.Create)){
                    foreach(var part in src.Entries){
                        if(part.FullName=="pet.json")continue;
                        Put(dst,part.FullName,Read(part,MB));
                    }
                    Put(dst,"pet.json",Encoding.UTF8.GetBytes(Json.Serialize(new {e.id,e.key,name,e.by,group,source=InferSource(e),e.counts,e.rates,e.labels,e.rich})));
                }
                long bytes=new FileInfo(temp).Length;
                if(releaseFile!=null)releaseFile(oldFile);
                File.Replace(temp,oldFile,null);
                e.name=name; e.group=group; e.bytes=bytes;
                return e;
            } finally {RemoveTempFile(temp);}
        }
        public static long LocalStorageBytes(){
            if(!Directory.Exists(Root))return 0;
            long total=0;
            try {
                foreach(var f in Directory.GetFiles(Root,"*.wp62")) total+=new FileInfo(f).Length;
                foreach(var f in Directory.GetFiles(Root,"*.part")) total+=new FileInfo(f).Length;
                foreach(var f in Directory.GetFiles(Root,"*.tmp")) total+=new FileInfo(f).Length;
            } catch(Exception){}
            return total;
        }
        public static long CleanUnusedCache(){
            if(!Directory.Exists(Root))return 0;
            long freed=0;
            DateTime cutoff=DateTime.UtcNow.AddDays(-1);
            foreach(var path in Directory.GetFiles(Root,"wp-staging-*.part")){
                if(!Regex.IsMatch(Path.GetFileName(path),@"\Awp-staging-[a-f0-9]{32}\.part\z"))continue;
                try {
                    var file=new FileInfo(path);
                    if((file.Attributes&FileAttributes.ReparsePoint)!=0 || file.LastWriteTimeUtc>=cutoff)continue;
                    long bytes;
                    using(var handle=new FileStream(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None,4096,FileOptions.DeleteOnClose)){
                        bytes=handle.Length;
                    }
                    freed+=bytes;
                } catch(IOException){}catch(UnauthorizedAccessException){}
            }
            return freed;
        }
        public static byte[] Bundle(string name,string author,string[] data,string cover){
            return Bundle(name,author,data,slots,new[]{"待机","点击","拖拽"},cover);
        }
        public static byte[] Bundle(string name,string author,string[] data,string[] keys,string[] labels,string cover){
            if(data==null || data.Length<1 || data.Length>9 || data.Distinct().Count()!=data.Length)
                throw new InvalidDataException("请提供 1 到 9 段互不重复的动态 WebP 或 PNG 动画。");
            using(var ms=new MemoryStream()){
                using(var z=new ZipArchive(ms,ZipArchiveMode.Create,true)){
                    var actions=new Dictionary<string,object>();
                    var usedKeys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for(int i=0;i<data.Length;i++){
                        string rawKey=(keys!=null && i<keys.Length && !String.IsNullOrWhiteSpace(keys[i])) ? keys[i].Trim().ToLowerInvariant() : (i<3?slots[i]:"action_"+(i+1));
                        string key=i==0 ? "idle" : (i<3 && (rawKey=="click"||rawKey=="drag") ? rawKey : Regex.Replace(rawKey,@"[^a-z0-9_-]+","_").Trim('_'));
                        if(String.IsNullOrEmpty(key) || key.Length>24 || !usedKeys.Add(key)) key="action_"+(i+1);
                        usedKeys.Add(key);
                        string label=(labels!=null && i<labels.Length && !String.IsNullOrWhiteSpace(labels[i])) ? labels[i].Trim() : FriendlyActionLabel(key,i);
                        if(label.Length>24)label=label.Substring(0,24);
                        byte[] raw=Convert.FromBase64String(data[i]);
                        bool isWebp=raw.Length>=20 && Encoding.ASCII.GetString(raw,8,4)=="WEBP";
                        bool isPng=IsPngBytes(raw);
                        if(raw.Length>12*MB || (!isWebp && !isPng))throw new InvalidDataException("请使用透明 WebP 或 PNG 文件。");
                        string ext=isWebp ? ".webp" : ".png";
                        string path=key+ext;
                        Put(z,"pet/"+path,raw);
                        if(isWebp) actions[key]=new {video=path,loop=(key=="idle"||key=="drag"),label=label};
                        else actions[key]=new {frames=new[]{path},fps=12,loop=(key=="idle"||key=="drag"),label=label};
                    }
                    var preview=Convert.FromBase64String(cover);
                    Put(z,"pet/preview.png",preview);Put(z,"pet/static.png",preview);
                    Put(z,"pet/asset.json",Encoding.UTF8.GetBytes(Json.Serialize(new {format_version=2,type="creator_package",name=name,author=author,character_id="pet",preview="preview.png",static_cover="static.png",animations=actions})));
                }
                return ms.ToArray();
            }
        }
        sealed class SubmissionAttempt {
            internal readonly string Key=Guid.NewGuid().ToString("N");
            internal TaskCompletionSource<SubmissionResult> InFlight {get;set;}
        }
        sealed class CompletedSubmission {
            internal string Fingerprint {get;set;}
            internal long Through {get;set;}
            internal SubmissionResult Result {get;set;}
        }
        static long submissionSequence;
        static readonly SortedSet<long> ActiveSubmissions=new SortedSet<long>();
        static readonly Dictionary<string,SubmissionAttempt> PendingSubmissions=new Dictionary<string,SubmissionAttempt>(StringComparer.Ordinal);
        static readonly List<CompletedSubmission> CompletedSubmissions=new List<CompletedSubmission>();
        static string ReceiptPath {get{return Path.Combine(Root,"submissions.jsonl");}}
        static readonly object ReceiptLock=new object();
        static readonly HashSet<string> ConfirmedWithdrawals=new HashSet<string>(StringComparer.Ordinal);
        static readonly Regex SubmissionIdPattern=new Regex(@"\Asubmission-[0-9a-f-]{36}\z");
        static readonly Regex TrackingPattern=new Regex(@"\A[A-Za-z0-9_-]{20,128}\z");
        sealed class SubmissionReceipt {
            public string id {get;set;}
            public string name {get;set;}
            public string token {get;set;}
        }
        internal sealed class SubmissionResult {
            public string id {get;set;}
            public string status {get;set;}
        }
        static string[] ReadReceiptLines(){return File.Exists(ReceiptPath)?File.ReadAllLines(ReceiptPath):new string[0];}
        static SubmissionReceipt ReadReceipt(string line){
            if(String.IsNullOrWhiteSpace(line) || line.Length>4096)return null;
            try{return Json.Deserialize<SubmissionReceipt>(line);}
            catch(ArgumentException){return null;}catch(InvalidOperationException){return null;}
        }
        static void WriteReceiptLines(IEnumerable<string> lines){
            string path=ReceiptPath;
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.WriteAllLines(temp,lines);
                if(File.Exists(path))File.Replace(temp,path,null);
                else File.Move(temp,path);
            } finally {RemoveTempFile(temp);}
        }
        internal static bool HasReceipt {get{lock(ReceiptLock)return ReadReceiptLines().Any(x=>!String.IsNullOrWhiteSpace(x));}}
        internal static object[] ListReceipts(){
            lock(ReceiptLock){
                var seen=new HashSet<string>(StringComparer.Ordinal);
                return ReadReceiptLines().Reverse().Select(ReadReceipt)
                    .Where(x=>x!=null && !String.IsNullOrEmpty(x.id) && seen.Add(x.id))
                    .Select(x=>(object)new {x.id,x.name}).ToArray();
            }
        }
        static Dictionary<string,object> ReadResponse(string json){
            try{return Json.Deserialize<Dictionary<string,object>>(json);}
            catch(ArgumentException){return null;}catch(InvalidOperationException){return null;}
        }
        static object Field(Dictionary<string,object> item,string key){
            object value;
            return item!=null && item.TryGetValue(key,out value)?value:null;
        }
        static string Fingerprint(Stream video,string fields,byte[] pack) {
            using(var h=SHA256.Create()){
                string clip="";
                if(video!=null){
                    clip=Convert.ToBase64String(h.ComputeHash(video));
                    video.Position=0;
                }
                return Digest(Encoding.UTF8.GetBytes(fields+"|"+Digest(pack)+"|"+clip));
            }
        }
        public static async Task<string> LatestStatus(){
            SubmissionReceipt saved;
            lock(ReceiptLock)saved=ReadReceiptLines().Reverse().Select(ReadReceipt).FirstOrDefault(x=>x!=null && !String.IsNullOrEmpty(x.id));
            if(saved==null)throw new InvalidDataException("暂时没有分享记录。");
            string id=saved.id,token=saved.token;
            if(!SubmissionIdPattern.IsMatch(id) || !TrackingPattern.IsMatch(token??""))
                throw new InvalidDataException("分享凭证不完整。");
            using(var request=new HttpRequestMessage(HttpMethod.Get,Host+"/pet-api/api/submissions/"+id)) {
                request.Headers.Add("X-WindowPet-Tracking-Token",token);
                using(var r=await net.SendAsync(request)){
                    if(!r.IsSuccessStatusCode)throw new InvalidDataException("暂时无法查询，请稍后重试。");
                    dynamic body=Json.DeserializeObject(await r.Content.ReadAsStringAsync());
                    var item=body["submission"];
                    if((string)item["id"]!=id)throw new InvalidDataException("记录不符。");
                    string status=item["status"];
                    string label=status=="auto_published"||status=="approved"?"已上线，可在角色广场下载":
                        status=="hidden"?"已暂时隐藏":status=="deleted"?"已撤回":
                        status=="pending_review"?"待检查":status=="changes_requested"?"需补充材料":
                        status=="rejected"?"未通过":"状态待核对";
                    string note=Convert.ToString(item["reviewNote"]);
                    return "「"+(string)item["displayName"]+"」"+label+(String.IsNullOrWhiteSpace(note)?"":" · "+note);
                }
            }
        }
        static void CommitWithdrawal(string id,string token,string confirmation){
            const string retry="服务器已确认撤回，本地回执暂时无法更新，请在当前工作台重试。";
            try {
                var lines=ReadReceiptLines();
                var kept=lines.Where(line=>{
                    var saved=ReadReceipt(line);
                    return saved==null || saved.id!=id || saved.token!=token;
                }).ToArray();
                if(kept.Length!=lines.Length)WriteReceiptLines(kept);
            } catch(IOException ex){throw new InvalidDataException(retry,ex);}
              catch(UnauthorizedAccessException ex){throw new InvalidDataException(retry,ex);}
            ConfirmedWithdrawals.Remove(confirmation);
        }
        public static async Task<bool> WithdrawSubmission(string id){
            string token,confirmation;
            lock(ReceiptLock){
                if(!SubmissionIdPattern.IsMatch(id??""))throw new InvalidDataException("未找到该角色的本地撤回凭证。");
                var receipt=ReadReceiptLines().Reverse().Select(ReadReceipt)
                    .FirstOrDefault(x=>x!=null && x.id==id && TrackingPattern.IsMatch(x.token??""));
                if(receipt==null)throw new InvalidDataException("未找到该角色的本地撤回凭证。");
                token=receipt.token;
                confirmation=ReceiptPath+"|"+id+"|"+token;
                if(ConfirmedWithdrawals.Contains(confirmation)){
                    CommitWithdrawal(id,token,confirmation);
                    return true;
                }
            }
            using(var request=new HttpRequestMessage(HttpMethod.Delete,Host+"/pet-api/api/submissions/"+Uri.EscapeDataString(id))){
                request.Headers.Add("X-WindowPet-Tracking-Token",token);
                using(var r=await net.SendAsync(request)){
                    var body=ReadResponse(await r.Content.ReadAsStringAsync());
                    if(!r.IsSuccessStatusCode || !true.Equals(Field(body,"deleted")) || (Field(body,"id") as string)!=id){
                        const string fallback="未收到撤回确认，已保留分享凭证。";
                        throw new InvalidDataException((int)r.StatusCode==404 ? fallback : Field(body,"error") as string ?? fallback);
                    }
                }
            }
            lock(ReceiptLock){
                ConfirmedWithdrawals.Add(confirmation);
                CommitWithdrawal(id,token,confirmation);
            }
            return true;
        }
        public static async Task<object> ReportSubmission(string id,string reason){
            if(String.IsNullOrWhiteSpace(id) || !Regex.IsMatch(id,@"\Asubmission-[a-zA-Z0-9-]+\z"))
                throw new InvalidDataException("角色标识无效。");
            string cleanReason=(reason??"违规内容").Trim();
            if(cleanReason.Length>200)cleanReason=cleanReason.Substring(0,200);
            using(var request=new HttpRequestMessage(HttpMethod.Post,Host+"/pet-api/api/submissions/"+Uri.EscapeDataString(id)+"/report")){
                request.Content=new StringContent(Json.Serialize(new {reason=cleanReason}),Encoding.UTF8,"application/json");
                using(var r=await net.SendAsync(request)){
                    dynamic body=Json.DeserializeObject(await r.Content.ReadAsStringAsync());
                    if(!r.IsSuccessStatusCode)throw new InvalidDataException(body!=null && body["error"]!=null ? Convert.ToString(body["error"]) : "举报失败，请稍后重试。");
                    return new {reported=true,hidden=body!=null && body.ContainsKey("hidden") && true.Equals(body["hidden"])};
                }
            }
        }
        public static async Task<SubmissionResult> Submit(string name,string author,string email,string description,byte[] pack,string video=null){
            if(pack==null || pack.Length==0)throw new InvalidDataException("角色包不能为空。");
            if(pack.Length>12*MB)throw new InvalidDataException("社区分享角色包不能超过 12 MB。");
            bool hasVideo=!String.IsNullOrWhiteSpace(video);
            if(hasVideo && (!File.Exists(video) || new FileInfo(video).Length>100*MB))throw new InvalidDataException("请重新选择 100 MB 以内的 MP4。");
            long call;
            lock(ReceiptLock)ActiveSubmissions.Add(call=++submissionSequence);
            try {
                using(var form=new MultipartFormDataContent())
                using(var clip=hasVideo?File.OpenRead(video):null){
                    string fields=Json.Serialize(new[]{name,author,email??"",description});
                    string fingerprint=ReceiptPath+"|"+(await Task.Run(()=>Fingerprint(clip,fields,pack)));
                    SubmissionAttempt attempt;
                    TaskCompletionSource<SubmissionResult> completion;
                    bool send;
                    lock(ReceiptLock){
                        // A call that was still preparing its fingerprint at commit belongs to that completed attempt.
                        var done=CompletedSubmissions.FirstOrDefault(x=>x.Fingerprint==fingerprint && call<=x.Through);
                        if(done!=null)return done.Result;
                        if(!PendingSubmissions.TryGetValue(fingerprint,out attempt)){
                            attempt=new SubmissionAttempt();
                            PendingSubmissions.Add(fingerprint,attempt);
                        }
                        send=attempt.InFlight==null;
                        if(send)attempt.InFlight=new TaskCompletionSource<SubmissionResult>(TaskCreationOptions.RunContinuationsAsynchronously);
                        completion=attempt.InFlight;
                    }
                    if(send)await SendSubmission(form,clip,name,author,email,description,pack,fingerprint,attempt,completion);
                    return await completion.Task;
                }
            } finally {
                lock(ReceiptLock){
                    ActiveSubmissions.Remove(call);
                    long oldest=ActiveSubmissions.Count==0?long.MaxValue:ActiveSubmissions.Min;
                    CompletedSubmissions.RemoveAll(x=>x.Through<oldest);
                }
            }
        }
        static async Task SendSubmission(MultipartFormDataContent form,FileStream clip,string name,string author,string email,
                                         string description,byte[] pack,string fingerprint,SubmissionAttempt attempt,
                                         TaskCompletionSource<SubmissionResult> completion){
            try {
                form.Add(new StringContent(name),"displayName");form.Add(new StringContent(author),"authorName");
                if(!String.IsNullOrWhiteSpace(email))form.Add(new StringContent(email),"authorEmail");
                form.Add(new StringContent(description),"description");
                form.Add(new StringContent("true"),"licenseAccepted");form.Add(new StringContent("2.0.0"),"version");
                form.Add(new ByteArrayContent(pack),"packageFile","character.wpet");
                if(clip!=null){
                    var demo=new StreamContent(clip);
                    demo.Headers.ContentType=new MediaTypeHeaderValue("video/mp4");form.Add(demo,"demoVideo","demo.mp4");
                }
                foreach(var part in form){
                    var h=part.Headers.ContentDisposition;
                    h.Name="\""+h.Name.Trim('"')+"\"";
                    if(h.FileName!=null)h.FileName="\""+h.FileName.Trim('"')+"\"";
                }
                SubmissionResult result;
                using(var message=new HttpRequestMessage(HttpMethod.Post,Host+"/pet-api/api/submissions")){
                    message.Content=form;
                    message.Headers.Add("X-Submission-Key",attempt.Key);
                    using(var r=await net.SendAsync(message)){
                        var body=ReadResponse(await r.Content.ReadAsStringAsync());
                        if(!r.IsSuccessStatusCode)throw new InvalidDataException(Field(body,"error") as string ?? "分享失败，请稍后重试。");
                        var submission=Field(body,"submission") as Dictionary<string,object>;
                        string id=Field(submission,"id") as string;
                        string token=Field(body,"trackingToken") as string;
                        if(!SubmissionIdPattern.IsMatch(id??"") || !TrackingPattern.IsMatch(token??""))
                            throw new InvalidDataException("分享响应缺少有效凭证，请重试。");
                        var line=Json.Serialize(new {id,name,token});
                        result=new SubmissionResult{id=id,status=Field(submission,"status") as string};
                        lock(ReceiptLock){
                            var lines=ReadReceiptLines();
                            if(!lines.Contains(line,StringComparer.Ordinal))WriteReceiptLines(lines.Concat(new[]{line}));
                            PendingSubmissions.Remove(fingerprint);
                            CompletedSubmissions.Add(new CompletedSubmission{
                                Fingerprint=fingerprint,Through=submissionSequence,Result=result
                            });
                        }
                    }
                }
                completion.SetResult(result);
            } catch(Exception ex){
                lock(ReceiptLock)attempt.InFlight=null;
                completion.SetException(ex);
            }
        }
    }
}