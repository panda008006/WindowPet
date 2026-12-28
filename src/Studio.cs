using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace WindowPet {
    internal sealed partial class Pet {
        internal static bool studioTest;
        Form studio;
        WebView2 web;
        string demo;
        string packagePath;
        string pendingExternalPath;
        ReleaseAsset pendingUpdate;
        bool updating;
        const string page="https://studio.windowpet.invalid/index.html";
        private sealed class Request {
            public string cmd {get;set;} public int request {get;set;}
            public int id {get;set;} public string key {get;set;}
            public Community.Frames frames {get;set;}
            public string name {get;set;} public string author {get;set;}
            public string email {get;set;} public string description {get;set;}
            public string[] data {get;set;} public string[] keys {get;set;}
            public string[] labels {get;set;} public string cover {get;set;}
            public string text {get;set;} public bool usePack {get;set;}
            public string group {get;set;} public string reason {get;set;}
            public string submissionId {get;set;} public int localId {get;set;}
        }
        object State(){
            return new {
                page=requestedPage,active=options.Character,visible=Visible,size=options.Size,pin=TopMost,roam=motion.Roam,startup=options.StudioOnStart,canWalk=options.Character<3,
                items=Community.Library.Values.Select(x=>new {x.key,x.name,x.id,x.by,x.group,source=Community.InferSource(x),x.bytes,actions=x.counts.Length}).ToArray(),
                storageBytes=Community.LocalStorageBytes(),
                receipts=Community.ListReceipts(),
                hasReceipt=Community.HasReceipt,hasExternalImport=pendingExternalPath!=null,version=Updates.Current,displayVersion=Application.ProductVersion,portable=!studioTest && Updates.Root()!=null,previous=studioTest?null:Updates.Previous(),test=studioTest
            };
        }
        void Post(object obj){
            if(web!=null && !web.IsDisposed && web.CoreWebView2!=null)web.CoreWebView2.PostWebMessageAsJson(Community.Json.Serialize(obj));
        }
        void SyncStudio(){ Post(new {update=State()}); }
        string requestedPage="gallery";
        void OpenStudio() { OpenPage(null); }
        async void OpenPage(string destination){
            if(destination!=null) requestedPage=destination;
            if(studio!=null && !studio.IsDisposed){
                studio.Show();if(studio.WindowState==FormWindowState.Minimized)studio.WindowState=FormWindowState.Normal;
                studio.Activate();SyncStudio();
                if(destination!=null) Post(new {navigate=destination});
                return;
            }
            try {
                var wa=Screen.PrimaryScreen.WorkingArea;
                var win=new Form{Text="WindowPet  ·  工作台",BackColor=Color.White,Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),
                    StartPosition=FormStartPosition.Manual,MinimumSize=new Size(Math.Min(800,wa.Width),Math.Min(600,wa.Height)),
                    ClientSize=new Size(Math.Min(1240,wa.Width-64),Math.Min(905,wa.Height-85))};
                win.Location=new Point(wa.Left+(wa.Width-win.Width)/2,wa.Top+(wa.Height-win.Height)/2);
                studio=win;
                var view=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=Color.White};
                web=view;
                win.Controls.Add(view);
                win.FormClosing+=(s,e)=>{if(updating && e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
                win.FormClosed+=(s,e)=>{if(win==studio){web=null;studio=null;demo=null;packagePath=null;requestedPage="gallery";}};
                win.Show();
                var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Community.Root,"WebView"));
                if(win.IsDisposed)return;
                await view.EnsureCoreWebView2Async(env);
                if(win.IsDisposed)return;
                var core=view.CoreWebView2;
                core.SetVirtualHostNameToFolderMapping("studio.windowpet.invalid",Path.Combine(Application.StartupPath,"ui"),CoreWebView2HostResourceAccessKind.Deny);
                core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreDevToolsEnabled=false;
                core.Settings.AreHostObjectsAllowed=false;core.Settings.IsStatusBarEnabled=false;
                core.Settings.IsZoomControlEnabled=false;
                core.NavigationStarting+=(s,e)=>{e.Cancel=e.Uri!=page;};
                core.NewWindowRequested+=(s,e)=>{e.Handled=true;};
                core.PermissionRequested+=(s,e)=>{e.State=CoreWebView2PermissionState.Deny;};
                core.WebMessageReceived+=Receive;
                core.Navigate(page);
            }catch(Exception ex){
                if(studioTest){Console.Error.WriteLine(ex);Environment.Exit(2);}
                if(studio==null || web==null || web.IsDisposed)return;
                studio.Close();
                MessageBox.Show("请确认工作台文件完整，且已安装 Microsoft Edge WebView2 运行时。\n"+ex.Message,"工作台无法启动");
            }
        }
        async void Receive(object sender,CoreWebView2WebMessageReceivedEventArgs args){
            if(args.Source!=page || web==null || sender!=web.CoreWebView2)return;
            var origin=web;
            int seq=0;
            try{
                var req=Community.Json.Deserialize<Request>(args.WebMessageAsJson);
                seq=req.request;object value=null;
                switch(req.cmd){
                    case "state":
                        double target=Math.Min(1.16,Math.Max(0.92,web.ClientSize.Width/1070.0));
                        if(req.id>=320 && web.ClientSize.Width>0)
                            web.ZoomFactor=web.ZoomFactor*target*req.id/web.ClientSize.Width;
                        value=State();break;
                    case "preference": SetPreference(req.key,req.id);value=State();break;
                    case "adopt": SelectPet(req.id);value=State();break;
                    case "toggle": Toggle();value=State();break;
                    case "home": Home();Wake();SavePosition();value=State();break;
                    case "catalog":value=await Community.Catalog();break;
                    case "download":value=await Community.Download(req.key);break;
                    case "downloadPack":value=await Community.DownloadPack(req.key);break;
                    case "preview":
                        if(Community.Library.ContainsKey(req.id))value=Community.Preview(req.id);
                        break;
                    case "importLocal":
                        int localId=Community.ImportLocal(req.name,req.frames,req.group);
                        SelectPet(localId);value=State();break;
                    case "deletePet":
                        DeleteManagedPet(req.id);value=State();break;
                    case "renamePet":
                        RenameManagedPet(req.id,req.name,req.group);value=State();break;
                    case "cleanCache":
                        long freed=Community.CleanUnusedCache();
                        value=new {freed,state=State()};break;
                    case "withdrawSubmission":
                        if(studioTest)throw new InvalidOperationException("测试模式不会访问远端撤回。");
                        await Community.WithdrawSubmission(req.submissionId);
                        value=State();break;
                    case "reportPet":
                        if(studioTest)throw new InvalidOperationException("测试模式不会发送举报。");
                        value=await Community.ReportSubmission(req.submissionId,req.reason);break;
                    case "unpackLocalPack":
                        if(String.IsNullOrEmpty(req.cover))throw new InvalidDataException("角色包为空。");
                        byte[] droppedPack=Convert.FromBase64String(req.cover);
                        if(droppedPack.Length>120*1024*1024)throw new InvalidDataException("角色包不能超过 120 MB。");
                        value=Community.ReadZipPack(droppedPack,true);
                        break;
                    case "pickLocalPack":
                        using(var dialog=new OpenFileDialog{Filter="WindowPet 角色包 (*.wpet;*.zip)|*.wpet;*.zip",CheckFileExists=true}){
                            if(dialog.ShowDialog(studio)==DialogResult.OK){
                                if(new FileInfo(dialog.FileName).Length>120*1024*1024)throw new InvalidDataException("角色包不能超过 120 MB。");
                                var zp=Community.ReadZipPack(File.ReadAllBytes(dialog.FileName),true);
                                if(String.IsNullOrWhiteSpace(zp.name))zp.name=Path.GetFileNameWithoutExtension(dialog.FileName);
                                value=zp;
                            }
                        }break;
                    case "install":
                        int selected=Community.Install(req.key,req.frames);
                        SelectPet(selected);value=State();break;
                    case "group":if(!studioTest)Process.Start("https://qm.qq.com/q/aCrzrRQkqA");break;
                    case "site":if(!studioTest)Process.Start("https://windowpet.cn/#/submit");break;
                    case "github":if(!studioTest)Process.Start("https://github.com/panda008006/WindowPet");break;
                    case "copy":
                        if(!String.IsNullOrWhiteSpace(req.text)) Clipboard.SetText(req.text.Length>16384?req.text.Substring(0,16384):req.text);
                        else Clipboard.SetText("536254840");
                        break;
                    case "demo":
                        using(var dialog=new OpenFileDialog{Filter="演示视频 (*.mp4)|*.mp4",CheckFileExists=true}){
                            if(dialog.ShowDialog(studio)==DialogResult.OK){
                                if(new FileInfo(dialog.FileName).Length>104857600)throw new InvalidDataException("视频不能超过 100 MB。");
                                demo=dialog.FileName;value=Path.GetFileName(demo);
                            }
                        }break;
                    case "pickSubmitPack":
                        using(var dialog=new OpenFileDialog{Filter="WindowPet 角色包 (*.wpet;*.zip)|*.wpet;*.zip",CheckFileExists=true}){
                            if(dialog.ShowDialog(studio)==DialogResult.OK){
                                var info=new FileInfo(dialog.FileName);
                                if(info.Length>120*1024*1024)throw new InvalidDataException("角色包不能超过 120 MB。");
                                var zp=Community.ReadZipPack(File.ReadAllBytes(dialog.FileName),false);
                                packagePath=dialog.FileName;
                                value=new {fileName=info.Name,size=info.Length,count=zp.clips.Length,labels=zp.labels,name=zp.name};
                            }
                        }break;
                    case "clearSubmitPack":
                        packagePath=null;value=true;break;
                    case "exportWpet":
                        if(req.id<3 || req.id>=10000 || !Community.Library.ContainsKey(req.id))
                            throw new InvalidDataException("当前角色不支持导出。");
                        string rawPetName=Community.Library[req.id].name??"windowpet";
                        foreach(char ch in Path.GetInvalidFileNameChars()) rawPetName=rawPetName.Replace(ch,'_');
                        rawPetName=rawPetName.Trim().Trim('.');
                        if(rawPetName.Length==0)rawPetName="windowpet";
                        using(var sfd=new SaveFileDialog{Filter="WindowPet 角色包 (*.wpet)|*.wpet",DefaultExt="wpet",AddExtension=true,FileName=rawPetName+".wpet"}){
                            if(sfd.ShowDialog(studio)==DialogResult.OK){
                                Community.ExportWpet(req.id,sfd.FileName);
                                if(!studioTest){
                                    try{Process.Start("explorer.exe","/select,\""+sfd.FileName+"\"");}catch(Exception){}
                                }
                                value=new {saved=true,fileName=Path.GetFileName(sfd.FileName)};
                            } else {
                                value=new {saved=false};
                            }
                        }break;
                    case "exportWpetTest":
                        if(!studioTest)return;
                        string testOut=Path.Combine(Community.Root,"export-test.wpet");
                        try {
                            Community.ExportWpet(req.id,testOut);
                            byte[] exported=File.ReadAllBytes(testOut);
                            var zp=Community.ReadZipPack(exported,true);
                            int reId;
                            if(!Community.TryImportNativeWpet(exported,Path.GetFileNameWithoutExtension(testOut),out reId))
                                throw new InvalidDataException("导出包未能原生导入。");
                            value=new {ok=true,bytes=exported.Length,clips=zp.clips.Length,reId=reId};
                        } finally {
                            if(File.Exists(testOut))try{File.Delete(testOut);}catch(IOException){}
                        }break;
                    case "consumeExternalImport":
                        string extPath=pendingExternalPath;
                        pendingExternalPath=null;
                        if(String.IsNullOrEmpty(extPath) || !File.Exists(extPath)){value=null;break;}
                        string extName=Path.GetFileNameWithoutExtension(extPath);
                        string extExt=(Path.GetExtension(extPath)??"").ToLowerInvariant();
                        byte[] extBytes=File.ReadAllBytes(extPath);
                        if(extExt==".wpet" || extExt==".zip"){
                            if(extBytes.Length>120*1024*1024)throw new InvalidDataException("角色包不能超过 120 MB。");
                            value=new {kind="pack",name=extName,pack=Community.ReadZipPack(extBytes,true)};
                        } else if(extExt==".mp4" || extExt==".webm"){
                            if(extBytes.Length>30*1024*1024)throw new InvalidDataException("视频素材不能超过 30 MB。");
                            string mime=extExt==".mp4"?"video/mp4":"video/webm";
                            value=new {kind="video",name=extName,mime=mime,data=Convert.ToBase64String(extBytes)};
                        } else {
                            if(extBytes.Length>12*1024*1024)throw new InvalidDataException("单张图片不能超过 12 MB。");
                            string mime=extExt==".png"?"image/png":extExt==".webp"?"image/webp":extExt==".gif"?"image/gif":"image/jpeg";
                            value=new {kind="media",name=extName,mime=mime,data=Convert.ToBase64String(extBytes)};
                        }break;
                    case "updates":
                        if(studioTest || Updates.Root()==null || updating)throw new InvalidDataException("请打开完整的便携版再检查更新。");
                        pendingUpdate=null;
                        try {
                            pendingUpdate=await Updates.Check();
                            if(pendingUpdate!=null)value=new {version=pendingUpdate.Version,size=pendingUpdate.Size};
                        } catch(InvalidDataException){throw;}
                          catch(Exception){throw new InvalidDataException("暂时连不上 GitHub，请稍后再试。");}
                        break;
                    case "installUpdate":
                    case "rollback":
                        bool back=req.cmd=="rollback";
                        if(studioTest || updating || Updates.Root()==null || (!back && pendingUpdate==null))
                            throw new InvalidDataException("请先检查版本。");
                        string version=back?Updates.Previous():pendingUpdate.Version;
                        if(version==null)throw new InvalidDataException("没有可恢复的上一版。");
                        string prompt=back?"恢复到 v"+version+" 并重启？":"从 GitHub 下载 v"+version+"（约 "+Math.Ceiling(pendingUpdate.Size/1048576.0)+" MB），校验通过后重启？";
                        value=false;
                        if(MessageBox.Show(studio,prompt+"\n已下载的角色和设置会保留，请先保存未提交的内容。","WindowPet",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)break;
                        updating=true;
                        try {
                            if(back) {
                                if(!await Task.Run(()=>Updates.Rollback(Updates.Root(),Updates.Current,Updates.Probe)))
                                    throw new InvalidDataException("旧版本未通过校验。");
                            } else await Updates.Apply(pendingUpdate);
                            Environment.ExitCode=Updates.Restart;
                            value=true;
                            BeginInvoke((Action)Close);
                        } catch(InvalidDataException){throw;}
                          catch(Exception){throw new InvalidDataException("更新未完成。请检查网络、文件夹写入权限和可用空间。");}
                        finally {updating=false;}
                        break;
                    case "latestSubmission":value=await Community.LatestStatus();break;
                    case "submit":
                        if(studioTest)throw new InvalidOperationException("测试模式不会发送分享。");
                        byte[] packToShare;
                        if(req.localId>=3 && req.localId<10000 && Community.Library.ContainsKey(req.localId)){
                            packToShare=Community.ExportWpetBytes(req.localId);
                        } else if(req.usePack){
                            if(packagePath==null || !File.Exists(packagePath))throw new InvalidDataException("请先选择有效的 .wpet 或 .zip 角色包。");
                            packToShare=File.ReadAllBytes(packagePath);
                            Community.ReadZipPack(packToShare,false);
                        } else {
                            packToShare=Community.Bundle(req.name,req.author,req.data,req.keys,req.labels,req.cover);
                        }
                        if(packToShare.Length>12*1024*1024)throw new InvalidDataException("社区分享角色包不能超过 12 MB。");
                        value=await Community.Submit(req.name,req.author,req.email,req.description,packToShare,demo);
                        demo=null;packagePath=null;
                        break;
                    case "sampleWebp":
                        if(!studioTest)return;
                        value=Convert.ToBase64String(File.ReadAllBytes(Path.Combine(Application.StartupPath,"ui","chubby-idle.webp")));
                        break;
                    case "routeTest":
                        if(!studioTest)return;
                        break;
                    case "take":
                        if(!studioTest || !new[]{"gallery","gallery-mine","gallery-all","gallery-pet","gallery-ai","custom","upload","public","preview-matte","edit-pet","test","test-bottom","star-card","settings","all","imported"}.Contains(req.key))return;
                        Directory.CreateDirectory(Path.Combine(Application.StartupPath,"testwork"));
                        using(var stream=File.Create(Path.Combine(Application.StartupPath,"testwork",req.key+".png")))
                            await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,stream);
                        break;
                    case "done":
                        if(studioTest){
                            if(req.id==0){
                                int n=Community.Library.Count;
                                Community.Load();
                                if(n==0 || n!=Community.Library.Count)throw new Exception("Cache reload failed");
                                foreach(var id in Community.Library.Keys) {
                                    SelectPet(id);Play(Act.Lift);Play(Act.Idle);Play(Act.Wave);
                                }
                            }
                            Console.WriteLine(req.name);
                            Environment.ExitCode=req.id;
                            BeginInvoke((Action)Close);
                        }
                        break;
                    default:return;
                }
                if(web==origin)Post(new {request=seq,value=value});
            }catch(Exception ex){
                if(studioTest)Console.Error.WriteLine("Request "+seq+": "+ex);
                if(web==origin)Post(new {request=seq,error=ex is InvalidDataException ? ex.Message : "操作未完成，请检查网络或角色包格式后重试。"});
            }
        }
    }
}