using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using WindowPet;

namespace WindowPet {
    internal sealed partial class Pet {
        // Compile QuickActions without constructing any part of a Form.
        int KeepFixtureFields(){return pressedButton+actions.Hot;}
    }
}

internal static class NativeResourceTests {
    const int W=101,H=9,Pitch=416,Clear=W*H/100,Solid=W*H/400;
    static readonly BindingFlags Hidden=BindingFlags.Static|BindingFlags.NonPublic;
    static readonly MethodInfo Alpha=typeof(Community).GetMethod("CheckBitmapAlpha",Hidden);
    static readonly MethodInfo Normalize=typeof(Community).GetMethod("NormalizePngFrame",Hidden);
    static void Yes(bool ok,string label){if(!ok)throw new Exception(label);}
    static void Expected(MethodInfo method,object[] fields,bool expected,string label){
        bool accepted=true;
        try{method.Invoke(null,fields);}
        catch(TargetInvocationException e){if(!(e.InnerException is InvalidDataException))throw;accepted=false;}
        Yes(accepted==expected,label);
    }
    static void Padded(bool reverse,int clear,int solid,bool atEnd){
        var memory=Marshal.AllocHGlobal(Pitch*H);
        try {
            int stride=reverse?-Pitch:Pitch;
            IntPtr first=IntPtr.Add(memory,reverse?Pitch*(H-1):0);
            var raw=new byte[Pitch*H];
            for(int i=0;i<raw.Length;i++)raw[i]=255;
            Marshal.Copy(raw,0,memory,raw.Length);
            for(int i=0;i<W*H;i++){
                int pos=atEnd?W*H-1-i:i;
                byte value=(byte)(i<clear?15:i<clear+solid?141:i%2==0?16:140);
                Marshal.WriteByte(first,(pos/W)*stride+(pos%W)*4+3,value);
            }
            using(var bitmap=new Bitmap(W,H,stride,PixelFormat.Format32bppArgb,first)){
                var bits=bitmap.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try{Yes(bits.Stride==stride,"fixture stride was not preserved");}finally{bitmap.UnlockBits(bits);}
                Expected(Alpha,new object[]{bitmap},clear>=Clear && solid>=Solid,"alpha threshold/stride");
            }
        } finally {Marshal.FreeHGlobal(memory);}
    }
    static Bitmap Image(PixelFormat format,Color background){
        var b=new Bitmap(W,H,format);
        using(var g=Graphics.FromImage(b))g.Clear(background);
        return b;
    }
    static byte[] Png(Bitmap bitmap){
        using(var output=new MemoryStream()){
            bitmap.Save(output,ImageFormat.Png);
            return output.ToArray();
        }
    }
    static void PixelFormats(){
        using(var b=Image(PixelFormat.Format32bppArgb,Color.Transparent))
            Expected(Normalize,new object[]{Png(b),true},false,"all transparent");
        using(var b=Image(PixelFormat.Format24bppRgb,Color.Blue))
            Expected(Normalize,new object[]{Png(b),true},false,"24bpp opaque");
        using(var b=Image(PixelFormat.Format32bppPArgb,Color.Transparent)){
            using(var g=Graphics.FromImage(b))g.FillRectangle(Brushes.MediumVioletRed,3,2,6,4);
            Expected(Normalize,new object[]{Png(b),true},true,"PArgb source saved as PNG");
        }
        using(var b=new Bitmap(W,H,PixelFormat.Format8bppIndexed)){
            var palette=b.Palette;palette.Entries[0]=Color.Transparent;palette.Entries[1]=Color.Blue;b.Palette=palette;
            var bits=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format8bppIndexed);
            try{
                var row=new byte[Math.Abs(bits.Stride)];
                for(int y=0;y<H;y++){
                    Array.Clear(row,0,row.Length);
                    if(y>2)for(int x=1;x<8;x++)row[x]=1;
                    Marshal.Copy(row,0,IntPtr.Add(bits.Scan0,y*bits.Stride),row.Length);
                }
            } finally {b.UnlockBits(bits);}
            Expected(Normalize,new object[]{Png(b),true},true,"indexed PNG with transparent palette");
        }
        Console.WriteLine("PASS supported PNG source representations and transparency boundaries");
    }
    static byte[] Package(byte[] pixels){
        using(var output=new MemoryStream()){
            using(var zip=new ZipArchive(output,ZipArchiveMode.Create,true))
            using(var frame=zip.CreateEntry("0/0.png").Open())frame.Write(pixels,0,pixels.Length);
            return output.ToArray();
        }
    }
    static byte[] BrokenIndex(byte[] original){
        var copy=(byte[])original.Clone();
        for(int i=0;i+4<copy.Length;i++){
            if(BitConverter.ToUInt32(copy,i)==0x02014b50){
                // Preserve the record structure and name, but mark the metadata unsupported.
                // The framework can defer central directory validation until lookup.
                copy[i]=0;return copy;
            }
        }
        throw new Exception("ZIP fixture has no central directory");
    }
    static void RejectAndRetry(string root,string label,byte[] damaged,byte[] good){
        string path=Path.Combine(root,label+".wp62"), moved=Path.Combine(root,label+".moved");
        Community.Library[3]=new Entry{id=3,key="local-fixture",file=path,counts=new[]{1},rates=new[]{12}};
        var motion=new Motion();motion.Select(3);
        using(var art=new Art()){
            for(int i=0;i<12;i++){
                File.WriteAllBytes(path,damaged);
                bool rejected=false;
                try{art.ReadFrame(motion,0);}
                catch(InvalidDataException){rejected=true;}
                catch(ArgumentException){rejected=true;}
                catch(OutOfMemoryException){rejected=true;}
                Yes(rejected,label+" did not reject damage");
                File.Move(path,moved);
                File.Delete(moved);
                File.WriteAllBytes(path,good);
                var image=art.ReadFrame(motion,0);
                Yes(image.Width==W && image.Height==H,label+" could not reopen repaired input");
                Yes(object.ReferenceEquals(image,art.ReadFrame(motion,0)),label+" lost same-frame cache");
                art.ReleaseFile(path);
                File.Delete(path);
            }
        }
        Console.WriteLine("PASS "+label+" can move and retry after each of 12 rejects");
    }
    static int Main(string[] args){
        string root=args[0];
        Directory.CreateDirectory(root);
        Community.Root=root;
        int failures=0;
        Action<string,Action> run=(label,test)=>{
            try{test();}
            catch(Exception e){failures++;Console.Error.WriteLine("FAIL "+label+": "+e.GetType().Name+" "+e.Message);}
        };
        run("alpha rows",()=>{
            foreach(bool reverse in new[]{false,true})foreach(bool atEnd in new[]{false,true}){
                Padded(reverse,Clear,Solid,atEnd);
                Padded(reverse,Clear-1,Solid,atEnd);
                Padded(reverse,Clear,Solid-1,atEnd);
            }
            Console.WriteLine("PASS 12 padded positive/negative stride and early/late row cases");
        });
        run("input formats",PixelFormats);
        byte[] good;
        using(var bitmap=Image(PixelFormat.Format32bppArgb,Color.Blue))good=Package(Png(bitmap));
        run("bad-header",()=>RejectAndRetry(root,"bad-header",new byte[]{1,2,3},good));
        var truncated=new byte[good.Length-12];Array.Copy(good,truncated,truncated.Length);
        run("truncated-zip",()=>RejectAndRetry(root,"truncated-zip",truncated,good));
        run("bad-index",()=>RejectAndRetry(root,"bad-index",BrokenIndex(good),good));
        run("bad-frame",()=>RejectAndRetry(root,"bad-frame",Package(new byte[]{1,2,3,4}),good));
        return failures==0?0:1;
    }
}
