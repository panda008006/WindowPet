using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace WindowPet {
    internal sealed class Art : IDisposable {
        // Only the current clip stays open. Decode one display frame at a time.
        ZipArchive zip;
        string resource;
        Bitmap current;
        string currentPath;
        static readonly string[] Keys={"fish","claude","gpt"};
        public Bitmap Get(Motion motion) { return ReadFrame(motion, motion.Frame); }
        internal Bitmap ReadFrame(Motion motion,int index) {
            int id=motion.PetId;
            string clip=motion.IsKitten ? "naitang.zip" : id>=3 ? Community.Library[id].file : (id==0 ? "pet" : Keys[id]+"-"+((int)motion.Action).ToString("00"))+".zip";
            string path=motion.IsKitten ? Motion.KittenClip(motion.Action)+"/"+index+".png" : id>=3 ? Community.Slot(id,motion.Action)+"/"+index+".png" : id==0 ? motion.Action.ToString().ToLowerInvariant()+"/"+index.ToString("00")+".png"
                              : index.ToString("000")+".png";
            if(resource==clip && path==currentPath) return current;
            if(resource!=clip) {
                Stream stream=id>=3 && !motion.IsKitten ? (Stream)File.OpenRead(clip) : Assembly.GetExecutingAssembly().GetManifestResourceStream(clip);
                if(stream==null) throw new InvalidDataException(clip);
                ZipArchive next=null;
                try {
                    next=new ZipArchive(stream,ZipArchiveMode.Read);
                    if(motion.IsKitten && next.Entries.Count!=768)throw new InvalidDataException(clip);
                    if(id<3 && next.Entries.Count!=(id==0 ? 194 : 120))throw new InvalidDataException(clip);
                } catch {
                    if(next!=null)next.Dispose();
                    else stream.Dispose();
                    throw;
                }
                if(zip!=null) zip.Dispose();
                zip=next; resource=clip; currentPath=null;
            }
            try {
                var entry=zip.GetEntry(path);
                if(entry==null) throw new InvalidDataException(clip+"/"+path);
                using(var stream=entry.Open())
                using(var original=new Bitmap(stream)) {
                    Size expected=id!=0 ? new Size(384,216) :
                        ((int)motion.Action<2 ? new Size(420,236) : new Size(280,158));
                    if((id<3 && original.Size!=expected) || original.Width>480 || original.Height>360) throw new InvalidDataException(clip+"/"+path);
                    var next=new Bitmap(original.Width,original.Height,PixelFormat.Format32bppPArgb);
                    try {
                        using(var gfx=Graphics.FromImage(next)) {
                            gfx.CompositingMode=CompositingMode.SourceCopy;
                            gfx.DrawImageUnscaled(original,0,0);
                        }
                    } catch {
                        next.Dispose();
                        throw;
                    }
                    if(current!=null) current.Dispose();
                    current=next; currentPath=path; return current;
                }
            } catch {
                ReleaseFile(clip);
                throw;
            }
        }
        public void ReleaseFile(string filePath) {
            if(zip==null) return;
            if(String.IsNullOrEmpty(filePath) || String.Equals(resource,filePath,StringComparison.OrdinalIgnoreCase)) {
                zip.Dispose(); zip=null; resource=null; currentPath=null;
            }
        }
        public void Dispose() {
            if(current!=null) current.Dispose();
            if(zip!=null) zip.Dispose();
        }
    }

    // Reuse one top-down BGRA surface. Transparent pixels pass clicks to the desktop.
    internal sealed class Layer : IDisposable {
        [StructLayout(LayoutKind.Sequential)]
        struct Header {
            public int bytes,width,height;
            public ushort planes,bits;
            public int compression,length,xppm,yppm,colors,important;
        }
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Header info,uint usage,out IntPtr bits,IntPtr section,uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dest,ref Point pos,ref Size size,IntPtr source,ref Point origin,int key,ref uint blend,uint flags);
        readonly IntPtr dc,dib,old;
        readonly Bitmap canvas;
        readonly Graphics g;
        readonly int contentWidth;
        internal Layer(Options options) {
            int side=options.Height, span=options.Width;
            contentWidth=options.ContentWidth;
            var h=new Header{bytes=40,width=span,height=-side,planes=1,bits=32};
            IntPtr bits;
            dc=CreateCompatibleDC(IntPtr.Zero);
            dib=CreateDIBSection(dc,ref h,0,out bits,IntPtr.Zero,0);
            if (dc==IntPtr.Zero || dib==IntPtr.Zero) throw new InvalidOperationException("无法建立透明画布");
            old=SelectObject(dc,dib);
            canvas=new Bitmap(span,side,span*4,PixelFormat.Format32bppPArgb,bits);
            g=Graphics.FromImage(canvas);
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.CompositingMode=CompositingMode.SourceCopy;
        }
        internal void Show(IntPtr window, Point position, Bitmap frame, bool mirror, QuickActions actions=null) {
            int side=canvas.Height;
            int height=Math.Min(side-6,(contentWidth-6)*frame.Height/frame.Width); // breathing room for the leftmost bubble
            int width=(int)Math.Round((double)height*frame.Width/frame.Height);
            g.ResetTransform();
            g.Clear(Color.Transparent);
            if(mirror) { g.TranslateTransform(contentWidth,0); g.ScaleTransform(-1,1); }
            g.DrawImage(frame,new Rectangle((contentWidth-width)/2,side-3-height,width,height),0,0,frame.Width,frame.Height,GraphicsUnit.Pixel);
            g.ResetTransform();
            if(actions!=null && actions.Visible) actions.Draw(g);
            g.Flush(FlushIntention.Sync);
            Point origin=Point.Empty;
            Size size=canvas.Size;
            uint blend=0x01ff0000; // AC_SRC_OVER, 255 opacity, AC_SRC_ALPHA
            if(!UpdateLayeredWindow(window,IntPtr.Zero,ref position,ref size,dc,ref origin,0,ref blend,2))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        internal void Snapshot(string file) { canvas.Save(file,ImageFormat.Png); }
        internal void CheckBackground(string file, Color background) {
            using(var frame=new Bitmap(canvas.Width,canvas.Height))
            using(var ctx=Graphics.FromImage(frame)) {
                ctx.Clear(background);
                ctx.DrawImageUnscaled(canvas,0,0);
                frame.Save(file,ImageFormat.Png);
            }
        }
        internal bool BodyAt(Point p) {
            return p.X>=0 && p.Y>=0 && p.X<contentWidth && p.Y<canvas.Height && canvas.GetPixel(p.X,p.Y).A>=48;
        }
        // Sample the visible outline only once on entry. Keep buttons still while the pet moves.
        internal Rectangle Outline() {
            int r=0,t=canvas.Height,b=0;
            for(int y=1;y<canvas.Height;y+=3)
                for(int x=contentWidth-1;x>=0;x-=3)
                    if(canvas.GetPixel(x,y).A>=64){
                        t=Math.Min(t,y); b=y; r=Math.Max(r,x); break;
                    }
            return Rectangle.FromLTRB(0,t,r,b);
        }
        internal void Verify() {
            int solid=0;
            for(int y=0;y<canvas.Height;y+=4)
                for(int x=0;x<canvas.Width;x+=4) if(canvas.GetPixel(x,y).A>160) solid++;
            int total=contentWidth*canvas.Height/16;
            if(solid<total/22 || solid>total*0.85 || canvas.GetPixel(0,0).A!=0)
                throw new InvalidDataException("透明度或可见面积异常");
        }
        public void Dispose() {
            g.Dispose(); canvas.Dispose();
            SelectObject(dc,old); DeleteObject(dib); DeleteDC(dc);
        }
    }
}