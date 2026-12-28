using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("WindowPet")]
[assembly: AssemblyProduct("WindowPet 离线桌宠")]
[assembly: AssemblyVersion("1.5.0.0")]
[assembly: AssemblyFileVersion("1.5.0.0")]
[assembly: AssemblyInformationalVersion("1.5")]

namespace WindowPet {
    internal sealed partial class Pet : Form {
        readonly Art art = new Art();
        readonly Motion motion = new Motion();
        readonly Timer timer = new Timer { Interval=32 };
        readonly Stopwatch watch = new Stopwatch();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly NotifyIcon tray;
        readonly Options options;
        readonly string settings;
        readonly bool testing;
        readonly string initialImport;
        Layer layer;
        Point pos, press, anchor;
        Rectangle area;
        bool down,dragging;
        int taps;
        Bitmap last;
        ToolStripMenuItem visibility;
        ToolStripLabel title;
        static readonly string[] Names={"大肥鱼","Claude 娘","GPT 白龙娘"};
        static readonly int[] widths={120,160,220};
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams {
            get {
                var p=base.CreateParams;
                p.ExStyle |= 0x80000 | 0x80; // WS_EX_LAYERED, WS_EX_TOOLWINDOW
                return p;
            }
        }
        internal Pet(bool test) : this(test,null) {}
        internal Pet(bool test,string initialImport) {
            testing=test;
            this.initialImport=initialImport;
            if(!test && !studioTest){
                var parent=Path.GetDirectoryName(Community.Root);
                Community.ImportPrevious(Path.Combine(parent,"v7.5"));
                RegisterWpetAssociation();
            }
            Community.Load();
            settings=Path.Combine(Community.Root,"desktop.txt");
            options=test||studioTest ? new Options() : Options.Read(settings);
            if(!options.Placed) options.Character=Motion.Kitten;
            motion.Select(options.Character);
            ShowInTaskbar=false;
            AllowDrop=!testing && !studioTest;
            Cursor=Cursors.Hand;
            FormBorderStyle=FormBorderStyle.None;
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.Manual;
            TopMost=options.Top;
            motion.Roam=options.Roam;
            area=Screen.PrimaryScreen.WorkingArea;
            if(options.Placed) {
                Point saved=new Point(options.X,options.Y);
                area=Screen.FromPoint(saved).WorkingArea;
                pos=options.Clamp(saved,area);
            } else Home();
            Bounds=new Rectangle(pos,new Size(options.Width,options.Height));
            layer=new Layer(options);
            BuildMenu();
            tray=new NotifyIcon { Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),
                Text="WindowPet", ContextMenuStrip=menu, Visible=!testing && !studioTest };
            RefreshPet();
            tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left) Toggle();};
            timer.Tick+=(s,e)=>Advance();
            Community.ReleaseInstalledFile=art.ReleaseFile;
            SystemEventsHook(true);
        }
        void SystemEventsHook(bool attach) {
            if(attach) Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=OnDisplay;
            else Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=OnDisplay;
        }
        void OnDisplay(object sender, EventArgs e) {
            if(IsHandleCreated && !IsDisposed) BeginInvoke((Action)(()=>{ Home(); PaintNow(); }));
        }
        void Home() {
            area=Screen.PrimaryScreen.WorkingArea;
            DismissActions();
            pos=options.Clamp(new Point(area.Right-options.Width-12,area.Bottom-options.Height-10),area);
            motion.Play(Act.Wave);
        }
        protected override void OnShown(EventArgs e) {
            base.OnShown(e);
            PaintNow();
            if(testing) { BeginInvoke((Action)TestWindow); return; }
            if(studioTest) { CaptureQuietProof(); OpenPage("gallery"); return; }
            else if(options.StudioOnStart) OpenStudio();
            if(!String.IsNullOrEmpty(initialImport)) {
                string firstFile=initialImport;
                BeginInvoke((Action)(()=>ImportExternalFile(firstFile)));
            }
            watch.Restart();
            timer.Start();
        }
        static bool IsSupportedImportFile(string path){
            if(String.IsNullOrWhiteSpace(path))return false;
            string ext=(Path.GetExtension(path)??"").ToLowerInvariant();
            return ext==".wpet" || ext==".zip" || ext==".png" || ext==".jpg" || ext==".jpeg" || ext==".webp" || ext==".gif" || ext==".mp4" || ext==".webm";
        }
        static void RegisterWpetAssociation(){
            try {
                string root=Updates.Root();
                string targetExe=root!=null ? Path.Combine(root,"WindowPet.exe") : Application.ExecutablePath;
                if(String.IsNullOrEmpty(targetExe) || !File.Exists(targetExe))return;
                using(var kExt=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Classes\.wpet")){
                    if(kExt!=null)kExt.SetValue("","WindowPet.Package");
                }
                using(var kCls=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Classes\WindowPet.Package")){
                    if(kCls!=null)kCls.SetValue("","WindowPet 角色包");
                }
                using(var kIcon=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Classes\WindowPet.Package\DefaultIcon")){
                    if(kIcon!=null)kIcon.SetValue("",targetExe+",0");
                }
                using(var kCmd=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Classes\WindowPet.Package\shell\open\command")){
                    if(kCmd!=null)kCmd.SetValue("","\""+targetExe+"\" \"%1\"");
                }
            } catch(Exception){}
        }
        protected override void OnDragEnter(DragEventArgs e){
            base.OnDragEnter(e);
            if(testing || studioTest)return;
            if(e.Data!=null && e.Data.GetDataPresent(DataFormats.FileDrop)){
                string[] files=e.Data.GetData(DataFormats.FileDrop) as string[];
                if(files!=null && files.Length==1 && IsSupportedImportFile(files[0])){
                    e.Effect=DragDropEffects.Copy;return;
                }
            }
            e.Effect=DragDropEffects.None;
        }
        protected override void OnDragDrop(DragEventArgs e){
            base.OnDragDrop(e);
            if(testing || studioTest || e.Data==null || !e.Data.GetDataPresent(DataFormats.FileDrop))return;
            string[] files=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(files!=null && files.Length==1 && IsSupportedImportFile(files[0])){
                string target=files[0];
                BeginInvoke((Action)(()=>ImportExternalFile(target)));
            }
        }
        void HandleWakeSignal(){
            string inbox=Path.Combine(Community.Root,"inbox");
            bool handled=false;
            if(Directory.Exists(inbox)){
                foreach(string ticket in Directory.GetFiles(inbox,"*.path")){
                    string path=null;
                    try {
                        path=File.ReadAllText(ticket,System.Text.Encoding.UTF8).Trim();
                        File.Delete(ticket);
                    } catch(Exception){}
                    if(!String.IsNullOrEmpty(path)){
                        handled=true;
                        ImportExternalFile(path);
                    }
                }
            }
            if(!handled)OpenStudio();
        }
        void ImportExternalFile(string path){
            try {
                if(!IsSupportedImportFile(path) || !File.Exists(path))return;
                long len=new FileInfo(path).Length;
                string ext=(Path.GetExtension(path)??"").ToLowerInvariant();
                bool isPack=ext==".wpet" || ext==".zip";
                bool isVideo=ext==".mp4" || ext==".webm";
                long limit=isPack ? 120L*1024*1024 : isVideo ? 30L*1024*1024 : 12L*1024*1024;
                if(len>limit)
                    throw new InvalidDataException(isPack ? "角色包不能超过 120 MB。" : isVideo ? "视频不能超过 30 MB。" : "单张图片不能超过 12 MB。");
                byte[] raw=File.ReadAllBytes(path);
                string fallback=Path.GetFileNameWithoutExtension(path);
                int newId=-1;
                bool importedNative=false;
                if(ext==".png"){
                    try {
                        using(var ms=new MemoryStream(raw))
                        using(var probe=new Bitmap(ms)){
                            double ar=(double)probe.Width/Math.Max(1,probe.Height);
                            if(!(probe.Width>=600 && ar>=1.75 && ar<=2.25))
                                importedNative=Community.TryImportNativePng(raw,fallback,out newId);
                        }
                    } catch(InvalidDataException){ importedNative=false; }
                }
                else if(isPack) importedNative=Community.TryImportNativeWpet(raw,fallback,out newId);
                if(importedNative && newId>=3){
                    SelectPet(newId);Wake();SyncStudio();
                    string msg=Community.Library[newId].name+" 已导入";
                    if(web!=null && !web.IsDisposed && web.CoreWebView2!=null) Post(new {toast=msg});
                    if(!testing && !studioTest) tray.ShowBalloonTip(2500,"WindowPet",msg,ToolTipIcon.None);
                    return;
                }
                pendingExternalPath=path;
                bool ready=web!=null && !web.IsDisposed && web.CoreWebView2!=null;
                OpenPage("upload");
                if(ready) Post(new {externalImport=true});
            } catch(Exception ex){
                string err=ex is InvalidDataException ? ex.Message : "无法导入该文件，请确认格式正确。";
                if(web!=null && !web.IsDisposed && web.CoreWebView2!=null) Post(new {toast=err});
                else if(!testing && !studioTest) tray.ShowBalloonTip(3000,"WindowPet",err,ToolTipIcon.Warning);
            }
        }
        void SavePosition() {
            if(testing||studioTest) return;
            options.X=pos.X; options.Y=pos.Y;
            options.Top=TopMost; options.Roam=motion.Roam;
            options.Save(settings);
        }
        void PaintNow() {
            last=art.Get(motion);
            layer.Show(Handle,pos,last,motion.Action==Act.Run && motion.Direction>0,actions);
        }
        void Advance() {
            double dt=Math.Min(.12,watch.Elapsed.TotalSeconds);
            watch.Restart();
            if(menu.Visible || (down && !dragging) || pressedButton>=0) return;
            bool changed=!testing && !studioTest && !dragging && PollActions();
            int before=motion.Offset;
            if(!actions.Visible || motion.Action!=Act.Run)
                motion.Tick(dt,pos.X-area.Left,area.Right-pos.X-options.Width,options.Size);
            int step=motion.Offset-before;
            pos.X+=step;
            if(changed || step!=0 || last!=art.Get(motion)) PaintNow();
            int interval=motion.IsRichPet ? 20 : motion.Action==Act.Run ? 24 : 32;
            if(timer.Interval!=interval) timer.Interval=interval;
        }
        void Wake() {
            if(!Visible) { Show(); watch.Restart(); if(!testing) timer.Start(); }
            PaintNow();
        }
        void Toggle() {
            if(Visible) { DismissActions(); timer.Stop(); Hide(); }
            else { motion.Play(Act.Wave); Wake(); }
            SyncStudio();
        }
        void Play(Act action) {
            motion.Play(action); Wake();
        }
        void FitPet(int previousWidth,int previousHeight) {
            DismissActions();
            pos=options.Clamp(new Point(pos.X+(previousWidth-options.ContentWidth)/2,pos.Y+previousHeight-options.Height),area);
            Bounds=new Rectangle(pos,new Size(options.Width,options.Height));
            layer.Dispose(); layer=new Layer(options);
        }
        void ResizePet(int side) {
            int width=options.ContentWidth, height=options.Height;
            options.Size=side;
            FitPet(width,height);
            if(Visible)PaintNow();
            SavePosition();SyncStudio();
        }
        void Press(Point p) {
            press=p; anchor=pos; down=true;
        }
        void MoveTo(Point p) {
            if(!down) return;
            int dx=p.X-press.X,dy=p.Y-press.Y;
            if(!dragging) {
                if(Math.Abs(dx)<5 && Math.Abs(dy)<5) return;
                DismissActions(); dragging=true; motion.Play(Act.Lift);
            }
            area=Screen.FromPoint(p).WorkingArea;
            pos=options.Clamp(new Point(anchor.X+dx,anchor.Y+dy),area);
            PaintNow();
        }
        void Release(bool cancel) {
            if(!down) return;
            down=false;
            if(dragging) {
                dragging=false;
                SavePosition(); Play(Act.Jump);
            } else if(!cancel) {
                if(motion.IsRichPet) {
                    if(motion.Sleeping) { Play(Act.WakeUp); return; }
                    if(motion.CanSurprise) {
                        Act[] richReplies={Act.Jump,Act.Wave,Act.Signature};
                        Play(richReplies[taps++%richReplies.Length]);
                        return;
                    }
                    Play(taps++%2==0 ? Act.Jump : Act.Wave);
                    return;
                }
                if(options.Character>=3 && Community.IsCustomMulti(options.Character)) {
                    int n=Community.Library[options.Character].counts.Length;
                    var customReplies=new System.Collections.Generic.List<Act>();
                    customReplies.Add(Act.Wave);
                    for(int s=3;s<n && s<Community.CustomActs.Length;s++) customReplies.Add(Community.CustomActs[s]);
                    Play(customReplies[taps++%customReplies.Count]);
                    return;
                }
                Act[] replies={Act.Wave,Act.Bubble,Act.Jump};
                Play(replies[taps++%replies.Length]);
            }
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if(e.Button==MouseButtons.Left) {
                pressedButton=actions.Hit(e.Location);
                if(pressedButton<0) Press(Cursor.Position);
                Capture=true;
            }
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            MoveTo(Cursor.Position);
        }
        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e);
            if(e.Button==MouseButtons.Left) {
                int selected=pressedButton; pressedButton=-1;
                Release(false); Capture=false;
                if(selected>=0 && actions.Hit(e.Location)==selected) RouteAction(selected);
            } else if(e.Button==MouseButtons.Right && !down) {
                DismissActions(); PaintNow(); menu.Show(Cursor.Position);
            }
        }
        protected override void OnMouseCaptureChanged(EventArgs e) {
            base.OnMouseCaptureChanged(e);
            if(!Capture) { pressedButton=-1; Release(true); }
        }
        ToolStripMenuItem Add(string label, Action callback) {
            var item=new ToolStripMenuItem(label,null,(s,e)=>callback());
            item.Padding=new Padding(6,5,12,5);
            menu.Items.Add(item);
            return item;
        }
        const string KittenName="奶糖 · 小布偶";
        readonly System.Collections.Generic.List<ToolStripItem> dynamicItems=new System.Collections.Generic.List<ToolStripItem>();
        void RefreshPet() {
            int id=options.Character;
            string name=motion.IsKitten ? KittenName : id<3?Names[id]:Community.Library[id].name; if(name.Length>25)name=name.Substring(0,25);
            Text="WindowPet 1.5 · "+name;
            tray.Text=name+" · 单击显示或隐藏，右键互动或打开工作台";
            title.Text=name;
        }
        void SelectPet(int id) {
            down=dragging=false; Capture=false; taps=0;
            int width=options.ContentWidth,height=options.Height;
            motion.Select(id); options.Character=id;
            if(width!=options.ContentWidth || height!=options.Height)FitPet(width,height);
            else DismissActions();
            RefreshPet();
            Play(Act.Wave);
            SavePosition();
            SyncStudio();
        }
        void DeleteManagedPet(int id) {
            Community.DeletePet(id,art.ReleaseFile);
            if(options.Character==id)SelectPet(Motion.Kitten);
            else SyncStudio();
        }
        void RenameManagedPet(int id, string name, string group) {
            Community.RenamePet(id, name, group, p => art.ReleaseFile(p));
            if(options.Character==id) {
                RefreshPet();
                PaintNow();
            }
            SyncStudio();
        }
        void SetPreference(string key,int value) {
            if(key=="size" && Array.IndexOf(widths,value)>=0) { ResizePet(value); return; }
            if(value!=0 && value!=1)throw new InvalidDataException("无效的设置值");
            bool enabled=value==1;
            if(key=="roam" && options.Character<3){
                motion.Roam=enabled;
                if(!enabled && motion.Action==Act.Run) {motion.Play(Act.Idle);if(Visible)PaintNow();}
            } else if(key=="pin")TopMost=enabled;
            else if(key=="startup")options.StudioOnStart=enabled;
            else throw new InvalidDataException("当前角色不支持此设置");
            SavePosition();SyncStudio();
        }
        ToolStripMenuItem MakeActionItem(string label, Action callback) {
            var item=new ToolStripMenuItem(label,null,(s,e)=>callback());
            item.Padding=new Padding(6,5,12,5);
            return item;
        }
        void RebuildDynamicMenu() {
            foreach(var old in dynamicItems) {
                menu.Items.Remove(old);
                old.Dispose();
            }
            dynamicItems.Clear();
            int insertAt=3; // title, sep, 打开工作台
            Action<ToolStripItem> push=item=>{
                menu.Items.Insert(insertAt++,item);
                dynamicItems.Add(item);
            };
            int id=options.Character;
            if(motion.IsKitten) {
                push(MakeActionItem("摸摸头",()=>Play(Act.Jump)));
                push(MakeActionItem("打招呼",()=>Play(Act.Wave)));
                var more=new ToolStripMenuItem("其他动作"){ Padding=new Padding(6,5,12,5) };
                more.DropDownItems.Add(MakeActionItem("东张西望",()=>Play(Act.Look)));
                more.DropDownItems.Add(MakeActionItem(motion.Sleeping ? "叫醒它" : "打个盹",()=>Play(motion.Sleeping ? Act.WakeUp : Act.LieDown)));
                push(more);
                push(new ToolStripSeparator());
            } else if(id>=3 && Community.HasSleep(id)) {
                push(MakeActionItem("摸摸头",()=>Play(Act.Jump)));
                push(MakeActionItem("打招呼",()=>Play(Act.Wave)));
                var more=new ToolStripMenuItem("其他动作"){ Padding=new Padding(6,5,12,5) };
                more.DropDownItems.Add(MakeActionItem("惊喜彩蛋",()=>Play(Act.Signature)));
                more.DropDownItems.Add(MakeActionItem("东张西望",()=>Play(Act.Look)));
                more.DropDownItems.Add(MakeActionItem(motion.Sleeping ? "叫醒它" : "打个盹",()=>Play(motion.Sleeping ? Act.WakeUp : Act.LieDown)));
                push(more);
                push(new ToolStripSeparator());
            } else if(id>=3 && Community.IsRich(id)) {
                push(MakeActionItem("摸摸头",()=>Play(Act.Jump)));
                push(MakeActionItem("打招呼",()=>Play(Act.Wave)));
                var more=new ToolStripMenuItem("其他动作"){ Padding=new Padding(6,5,12,5) };
                more.DropDownItems.Add(MakeActionItem("思考观察",()=>Play(Act.Look)));
                push(more);
                push(new ToolStripSeparator());
            } else if(id==1 || id==2) {
                push(MakeActionItem("打招呼",()=>Play(Act.Wave)));
                push(MakeActionItem(id==1 ? "书灵现世" : "白龙现世",()=>Play(Act.Signature)));
                var more=new ToolStripMenuItem("其他动作"){ Padding=new Padding(6,5,12,5) };
                more.DropDownItems.Add(MakeActionItem("跳一跳",()=>Play(Act.Jump)));
                more.DropDownItems.Add(MakeActionItem(id==2 ? "龙息吐泡泡" : "吹泡泡",()=>Play(Act.Bubble)));
                more.DropDownItems.Add(MakeActionItem("喂一块西瓜",()=>Play(Act.Snack)));
                more.DropDownItems.Add(MakeActionItem("伸个懒腰",()=>Play(Act.Stretch)));
                more.DropDownItems.Add(MakeActionItem(id==1 ? "书页打节拍" : "龙尾拍地",()=>Play(Act.Rhythm)));
                more.DropDownItems.Add(MakeActionItem("打个盹",()=>Play(Act.Nap)));
                more.DropDownItems.Add(MakeActionItem("跑两步",()=>{motion.Walk(pos.X-area.Left,area.Right-pos.X-options.Width,options.Size);Wake();}));
                push(more);
                push(new ToolStripSeparator());
            } else if(id==0) {
                push(MakeActionItem("打招呼",()=>Play(Act.Wave)));
                push(MakeActionItem("吹泡泡",()=>Play(Act.Bubble)));
                var more=new ToolStripMenuItem("其他动作"){ Padding=new Padding(6,5,12,5) };
                more.DropDownItems.Add(MakeActionItem("跳一跳",()=>Play(Act.Jump)));
                more.DropDownItems.Add(MakeActionItem("喂一块西瓜",()=>Play(Act.Snack)));
                more.DropDownItems.Add(MakeActionItem("伸个懒腰",()=>Play(Act.Stretch)));
                more.DropDownItems.Add(MakeActionItem("东张西望",()=>Play(Act.Look)));
                more.DropDownItems.Add(MakeActionItem("跑两步",()=>{motion.Walk(pos.X-area.Left,area.Right-pos.X-options.Width,options.Size);Wake();}));
                push(more);
                push(new ToolStripSeparator());
            } else if(id>=3 && Community.Library.ContainsKey(id)) {
                int count=Community.Library[id].counts.Length;
                var clickable=new System.Collections.Generic.List<int>();
                if(count>=2) clickable.Add(1);
                for(int s=3;s<count && s<Community.CustomActs.Length;s++) clickable.Add(s);
                if(clickable.Count>0) {
                    int directCount=Math.Min(2,clickable.Count);
                    for(int i=0;i<directCount;i++) {
                        int slot=clickable[i];
                        Act act=Community.CustomActs[slot];
                        push(MakeActionItem(Community.ActionLabel(id,slot),()=>Play(act)));
                    }
                    if(clickable.Count>2) {
                        var more=new ToolStripMenuItem("其他动作"){ Padding=new Padding(6,5,12,5) };
                        for(int i=2;i<clickable.Count;i++) {
                            int slot=clickable[i];
                            Act act=Community.CustomActs[slot];
                            more.DropDownItems.Add(MakeActionItem(Community.ActionLabel(id,slot),()=>Play(act)));
                        }
                        push(more);
                    }
                    push(new ToolStripSeparator());
                }
            }
        }
        void BuildMenu() {
            menu.Font=new Font("Microsoft YaHei UI",10);
            menu.RenderMode=ToolStripRenderMode.System;
            title=new ToolStripLabel("WindowPet");
            title.ForeColor=Color.FromArgb(89,72,156);
            title.Padding=new Padding(8,7,12,6);
            menu.Items.Add(title);
            menu.Items.Add(new ToolStripSeparator());
            var openItem=Add("打开工作台",OpenStudio);
            openItem.Font=new Font(menu.Font,FontStyle.Bold);
            Add("回到主屏",()=>{Home();Wake();SavePosition();SyncStudio();});
            visibility=Add("隐藏到托盘",Toggle);
            menu.Items.Add(new ToolStripSeparator());
            Add("退出桌宠",Close);
            menu.Opening+=(s,e)=>{
                visibility.Text=Visible ? "隐藏到托盘" : "显示桌宠";
                RebuildDynamicMenu();
            };
        }
        protected override void OnFormClosing(FormClosingEventArgs e) {
            if(updating && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;return;}
            base.OnFormClosing(e);
        }
        protected override void OnFormClosed(FormClosedEventArgs e) {
            if(studio!=null)studio.Close();
            timer.Stop(); SystemEventsHook(false); SavePosition();
            Community.ReleaseInstalledFile=null;
            timer.Dispose(); tray.Visible=false; tray.Icon.Dispose(); tray.Dispose();
            menu.Dispose(); layer.Dispose(); art.Dispose();
            base.OnFormClosed(e);
        }

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [STAThread]
        static int Main(string[] args) {
            studioTest=args.Length==1 && args[0]=="--studio-check";
            bool check=args.Length==1 && args[0]=="--check";
            string scratch=null;
            try {
                if(check || studioTest) {
                    Console.SetError(new StreamWriter(Console.OpenStandardError(),System.Text.Encoding.UTF8){AutoFlush=true});
                    Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),System.Text.Encoding.UTF8){AutoFlush=true});
                }
                System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
                System.Net.ServicePointManager.DefaultConnectionLimit=8;
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                bool first;
                string openFile=(args.Length==1 && !check && !studioTest && IsSupportedImportFile(args[0]) && File.Exists(args[0])) ? Path.GetFullPath(args[0]) : null;
                using(var guard=new System.Threading.Mutex(true,check||studioTest ? null : @"Local\WindowPet_v01",out first)) {
                    if(!first) {
                        if(openFile!=null){
                            try {
                                string inbox=Path.Combine(Community.Root,"inbox");
                                Directory.CreateDirectory(inbox);
                                File.WriteAllText(Path.Combine(inbox,Guid.NewGuid().ToString("N")+".path"),openFile,System.Text.Encoding.UTF8);
                            } catch(Exception){}
                        }
                        System.Threading.EventWaitHandle show;
                        for(int i=0;i<30;i++){
                            if(System.Threading.EventWaitHandle.TryOpenExisting(@"Local\WP01Studio",out show)){
                                using(show)show.Set();
                                break;
                            }
                            System.Threading.Thread.Sleep(40);
                        }
                        return 0;
                    }
                    if(check || studioTest) Community.Root=scratch=Path.Combine(Path.GetTempPath(),"WindowPetTest-"+Guid.NewGuid().ToString("N"));
                    using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,check||studioTest?null:@"Local\WP01Studio"))
                    using(var pet=new Pet(check,openFile)) {
                        var handler=System.Threading.ThreadPool.RegisterWaitForSingleObject(signal,(o,t)=>{if(pet.IsHandleCreated)pet.BeginInvoke((Action)pet.HandleWakeSignal);},null,-1,false);
                        Application.Run(pet);handler.Unregister(null);
                    }
                }
                return Environment.ExitCode;
            } catch(Exception ex) {
                if(check || studioTest) Console.Error.WriteLine(ex);
                else MessageBox.Show("桌宠无法继续运行。\n"+ex.Message,"WindowPet",MessageBoxButtons.OK,MessageBoxIcon.Error);
                return 1;
            } finally {
                if(scratch!=null && Path.GetDirectoryName(scratch)==Path.GetTempPath().TrimEnd('\\') && Directory.Exists(scratch)){
                    try{Directory.Delete(scratch,true);}catch(IOException){}catch(UnauthorizedAccessException){}
                }
            }
        }
    }
}