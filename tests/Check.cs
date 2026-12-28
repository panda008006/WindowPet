using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WindowPet {
    internal sealed partial class Pet {
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr window,int message,IntPtr wParam,IntPtr lParam);
        [StructLayout(LayoutKind.Sequential)]
        struct Box { public int left,top,right,bottom; }
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out Box box);
        Rectangle Actual() {
            Box b;
            Assert(GetWindowRect(Handle,out b),"GetWindowRect");
            return Rectangle.FromLTRB(b.left,b.top,b.right,b.bottom);
        }
        static void Assert(bool ok, string detail) {
            if(!ok) throw new InvalidOperationException(detail);
        }
        void CaptureQuietProof() {
            if(!studioTest)throw new InvalidOperationException("test only");
            string dir=Path.Combine(Application.StartupPath,"testwork");
            Directory.CreateDirectory(dir);
            DismissActions(); Play(Act.Idle);
            layer.Snapshot(Path.Combine(dir,"desktop.png"));
            motion.Play(Act.LieDown);
            var frame=art.ReadFrame(motion,57);
            layer.Show(Handle,pos,frame,false);
            layer.CheckBackground(Path.Combine(dir,"fur-dark.png"),Color.FromArgb(22,23,31));
            layer.CheckBackground(Path.Combine(dir,"fur-light.png"),Color.White);
            Play(Act.Idle);
        }
        void TestWindow() {
            Assert(Visible && IsHandleCreated,"startup");
            Assert(studio==null && !options.StudioOnStart && motion.IsKitten,"quiet kitten startup");
            Assert(Screen.PrimaryScreen.WorkingArea.Contains(Actual()),"primary on first run");
            Assert(!actions.Visible && actions.Hit(new Point(options.Width/2,options.Height/2))<0,"zero hover buttons");
            RebuildDynamicMenu();
            Assert(dynamicItems.Count==4,"kitten dynamic items "+dynamicItems.Count); // 2 direct + 其他动作 + sep
            Assert(((ToolStripMenuItem)dynamicItems[2]).Text=="其他动作" && ((ToolStripMenuItem)dynamicItems[2]).DropDownItems.Count==2,"kitten other actions");
            Assert(menu.Items.Count==11,"kitten menu count "+menu.Items.Count);
            int native=0;
            var clips=new[]{Act.Idle,Act.Lift,Act.Wave,Act.Jump,Act.Look,Act.LieDown,Act.Nap,Act.WakeUp};
            foreach(var act in clips) {
                motion.Play(act);
                for(int i=0;i<motion.Count(act);i++){
                    var img=art.ReadFrame(motion,i); layer.Show(Handle,pos,img,false);
                    layer.Verify();native++;
                    if(act==Act.LieDown && i>=56 && i<=60)
                        Assert(img.GetPixel(297,283).A>=240 && img.GetPixel(343,310).A<10,"cheek alpha "+i);
                }
                motion.Tick(4.01,500,500,160);
                if(act==Act.LieDown)Assert(motion.Action==Act.Nap,"enter sleep");
                if(act==Act.Nap)Assert(motion.Sleeping,"loop sleep");
                if(act==Act.WakeUp)Assert(motion.Action==Act.Idle,"wake");
            }
            Assert(native==768,"kitten frames");
            foreach(var side in widths){
                ResizePet(side); Home(); Play(Act.Idle);
                Assert(Screen.PrimaryScreen.WorkingArea.Contains(Actual()),"safe size");
                Assert(!layer.BodyAt(Point.Empty) && !actions.Visible,"empty space and no hover buttons");
                Assert(options.Width==options.ContentWidth,"no extra hover strip");
                PaintNow();
            }
            ResizePet(160); Home(); Play(Act.Idle);
            Press(pos); Release(false); Assert(motion.Action==Act.Jump,"pet kitten");
            Press(pos); MoveTo(new Point(pos.X-12,pos.Y)); Assert(motion.Action==Act.Lift && !actions.Visible,"kitten drag");
            Release(false); Play(Act.LieDown); Assert(motion.Action==Act.LieDown,"nap action");
            motion.Tick(4.02,500,500,160); Press(pos); Release(false);
            Assert(motion.Action==Act.WakeUp,"tap while sleeping");
            Console.WriteLine("PASS kitten 768 frames, 8 clips, zero hover button, dynamic menu (2 direct + 其他动作) at all sizes");
            int n=0;
            int actionCount=0;
            for(int id=0;id<3;id++) {
                SelectPet(id);
                RebuildDynamicMenu();
                int expectedOther=id==0?5:7;
                Assert(dynamicItems.Count==4 && ((ToolStripMenuItem)dynamicItems[2]).DropDownItems.Count==expectedOther,"builtin menu "+id);
                Assert(options.Character==id && motion.PetId==id,"pet selection");
                Assert(title.Text.Contains(Names[id]),"title identity");
                if(id>0) {
                    Play(Act.Signature); Assert(motion.Action==Act.Signature,"special");
                    Play(Act.Rhythm); Assert(motion.Action==Act.Rhythm,"rhythm");
                    Play(Act.Nap); Assert(motion.Action==Act.Nap,"nap");
                    Play(Act.Snack); motion.Tick(9.97,300,300,160);
                    Assert(motion.Action==Act.Snack && motion.Frame==119,"native 12 fps");
                    motion.Tick(.05,300,300,160);Assert(motion.Action==Act.Idle,"end clip");
                }
                for(int a=0;a<motion.ActionCount;a++) {
                    motion.Play((Act)a); actionCount++;
                    for(int i=0;i<motion.Count((Act)a);i++) {
                        Bitmap img=art.ReadFrame(motion,i);
                        layer.Show(Handle,pos,img,false);layer.Verify();n++;
                    }
                }
                motion.Play(Act.Idle);
                SendMessage(Handle,0x201,(IntPtr)1,(IntPtr)0x00500050);
                SendMessage(Handle,0x202,IntPtr.Zero,(IntPtr)0x00500050);
                Assert(motion.Action==Act.Wave && !down,"click "+id);
                Press(pos); MoveTo(new Point(pos.X-12,pos.Y));
                Assert(motion.Action==Act.Lift,"drag "+id);
                Release(false); Assert(motion.Action==Act.Jump,"drop "+id);
                Home();PaintNow();
            }
            SelectPet(0);
            Assert(n==3074 && actionCount==33,"art count");
            motion.Play(Act.Idle);
            motion.Tick(.20,300,300,160);
            Assert(motion.Frame!=0,"frozen");
            for(int i=0;i<20;i++) {
                int x=i%2==0 ? 0:320;
                motion.Walk(x,320-x,160);
                Assert(motion.Direction==(x==0 ? 1:-1),"edge direction");
                for(int j=0;j<80;j++) {
                    int start=motion.Offset;
                    motion.Tick(.032,x,320-x,160);
                    x+=motion.Offset-start;
                    Assert(x>=0 && x<=320,"out of bounds");
                }
                Assert(motion.Action==Act.Idle && x>0 && x<320,"walk end");
            }
            motion.Roam=false;
            for(int i=0;i<900;i++) {
                motion.Tick(.1,500,500,160);
                Assert(motion.Action!=Act.Run,"roam disabled");
            }
            motion.Play(Act.Idle);
            SendMessage(Handle,0x201,(IntPtr)1,(IntPtr)0x00500050);
            SendMessage(Handle,0x202,IntPtr.Zero,(IntPtr)0x00500050);
            Assert(motion.Action==Act.Wave && !down,"window click");
            var before=pos;
            Press(pos); MoveTo(new Point(pos.X-36,pos.Y-22));
            Assert(motion.Action==Act.Lift && pos.X==before.X-36 && Actual().Location==pos,"drag");
            Release(false);
            Assert(motion.Action==Act.Jump && !dragging,"release");
            Play(Act.Snack);
            Assert(motion.Action==Act.Snack,"feed");
            motion.Tick(3,60,60,160);
            Assert(motion.Action==Act.Idle,"feed completion");
            foreach(var side in widths) {ResizePet(side);layer.Verify();Assert(Actual()==new Rectangle(pos,new Size(options.Width,options.Size)),"resize "+Actual()+" expected "+options.Size);}
            Toggle(); Assert(!Visible,"hide"); Toggle(); Assert(Visible,"restore");
            var screen=new Rectangle(-1920,-100,1920,1080);
            Assert(new Options().Clamp(new Point(8888,-8888),screen)==new Point(-240,-100),"negative monitor bounds");
            pos=new Point(9999,-5000);
            Home();PaintNow();
            Assert(Screen.PrimaryScreen.WorkingArea.Contains(Actual()),"home");
            var originalRoot=Community.Root;
            try{
                var previous=Path.Combine(originalRoot,"old");
                Directory.CreateDirectory(previous);
                File.WriteAllText(Path.Combine(previous,"desktop.txt"),"wp62|15|24|120|0|1|2");
                File.WriteAllText(Path.Combine(previous,"submissions.jsonl"),"private");
                File.WriteAllText(Path.Combine(previous,"archive.wp62"),"test");
                Community.Root=Path.Combine(originalRoot,"new");
                Community.ImportPrevious(previous);
                var prefs=Path.Combine(Community.Root,"desktop.txt");
                Assert(!File.Exists(prefs) && File.Exists(Path.Combine(Community.Root,"archive.wp62")) && !File.Exists(Path.Combine(Community.Root,"submissions.jsonl")),"import scope");
                File.WriteAllText(prefs,"edited");
                Community.ImportPrevious(previous);
                Assert(File.ReadAllText(prefs)=="edited" && Options.Read(Path.Combine(previous,"desktop.txt")).Character==2,"single import");
            }finally{Community.Root=originalRoot;}
            string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".wp6");
            try {
                File.WriteAllText(file,"wp62|200|0|-9|1|0|2");
                Assert(!Options.Read(file).Placed,"invalid size");
                File.WriteAllText(file,"{ \"windows\": [] }");
                Assert(!Options.Read(file).Placed,"old settings");
                File.WriteAllText(file,"wp62|200|0|160|1|0|9");
                Assert(!Options.Read(file).Placed,"retired ID");
                File.WriteAllText(file,"wp62|15|24|120|0|1|2");
                Assert(Options.Read(file).Character==2 && Options.Read(file).StudioOnStart,"legacy preferences");
                SetPreference("pin",0); Assert(!TopMost,"unpin");
                SetPreference("pin",1); Assert(TopMost,"pin");
                SetPreference("roam",0); Assert(!motion.Roam,"stop walking");
                SetPreference("roam",1); Assert(motion.Roam,"roam");
                Toggle();SetPreference("size",120); Assert(!Visible && options.Size==120,"resize hidden");Toggle();
                var opt=new Options{Character=Motion.Kitten,X=-752,Y=120,Size=220,Roam=false,Top=false,StudioOnStart=false};
                opt.Save(file);opt.X=-500;opt.Save(file);
                var loaded=Options.Read(file);
                Assert(loaded.Character==Motion.Kitten && loaded.X==-500 && loaded.Y==120 && loaded.Size==220 && !loaded.Roam && !loaded.Top && !loaded.StudioOnStart,"save/read");
            } finally {File.Delete(file);}
            Console.WriteLine("PASS: {0} rendered frames, 33 actions, 3 pets, movement, click, drag, feed, scale, hide, recovery, settings",n);
            // Verify deleting an active custom .wp62 pet releases ZipArchive handle cleanly with zero IOException.
            int activeDelId;
            Assert(Community.TryImportNativePng(File.ReadAllBytes(Path.Combine(Application.StartupPath,"ui","westie.png")),"待删角色",out activeDelId) && activeDelId>=3,"import active del");
            string activeDelFile=Community.Library[activeDelId].file;
            SelectPet(activeDelId); PaintNow();
            RenameManagedPet(activeDelId,"已改名","cartoon");
            Assert(Community.Library[activeDelId].name=="已改名" && Community.Library[activeDelId].group=="cartoon","rename active");
            activeDelFile=Community.Library[activeDelId].file;
            DeleteManagedPet(activeDelId);
            Assert(options.Character==Motion.Kitten && !Community.Library.ContainsKey(activeDelId) && !File.Exists(activeDelFile),"delete active release handle");
            Console.WriteLine("PASS: active custom pet rename + delete released ZipArchive handle cleanly");
            // Verify progress on real WM_TIMER messages after the deterministic tests.
            int ticks=0;
            SelectPet(2);motion.Roam=true;
            motion.Walk(pos.X-area.Left,area.Right-pos.X-options.Width,options.Size);
            Point origin=pos;
            timer.Tick+=(sender,args)=>{
                ticks++;
                if(motion.Action==Act.Idle) {
                    Assert(ticks>10 && Actual().Location!=origin && Actual().Location==pos,"timer movement");
                    Console.WriteLine("PASS: real Windows timer, {0} ticks, moved {1}px",ticks,Math.Abs(pos.X-origin.X));
                    Close();
                }
            };
            watch.Restart();
            timer.Start();
        }
    }
}