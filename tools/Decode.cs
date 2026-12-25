// Desktop-size playback cache for original WebP tiles. No new frames or retiming.
using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class Decode {
    [STAThread]
    static int Main() {
        try { ProcessAll();return 0; }
        catch(Exception ex) { while(ex!=null) {Console.WriteLine(ex.GetType().Name+" "+ex.Message+" "+ex.StackTrace);ex=ex.InnerException;} return 1; }
    }
    static void ProcessAll() {
        Directory.CreateDirectory("cache");
        var ids = new List<string>();
        foreach(string pet in new[]{"claude","gpt"})
            for(int i=0;i<12;i++) ids.Add(pet+"-"+i.ToString("00"));
        Parallel.ForEach(ids,new ParallelOptions{MaxDegreeOfParallelism=3},DecodeSheet);
        var seen=new HashSet<string>();
        foreach(string name in ids)
            if(!seen.Add(File.ReadAllText("cache/"+name+".digest"))) throw new Exception("Duplicate "+name);
    }
    static void DecodeSheet(string name) {
        string path="packs/"+name+".webp", file="cache/"+name+".zip";
        var hashes=new HashSet<string>();
        int minX=640,maxX=0,minArea=640*360,maxArea=0;
        using(var stream=File.OpenRead(path))
        using(var hash=SHA256.Create())
        using(var target=File.Create(file))
        using(var zip=new ZipArchive(target,ZipArchiveMode.Create)) {
            BitmapSource src=BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
            if(src.PixelWidth!=5120 || src.PixelHeight!=5400) throw new InvalidDataException(name);
            if(src.Format!=PixelFormats.Bgra32) src=new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0);
            byte[] pixels=new byte[640*360*4];
            var digest=new System.Text.StringBuilder();
            for(int i=0;i<120;i++) {
                src.CopyPixels(new Int32Rect(i%8*640,i/8*360,640,360),pixels,2560,0);
                int area=0;
                for(int j=3;j<pixels.Length;j+=4) if(pixels[j]>96) {
                    area++;
                    int x=(j/4)%640;
                    minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);
                }
                minArea=Math.Min(minArea,area);maxArea=Math.Max(maxArea,area);
                if(area<2500 || area>640*360*.85) throw new InvalidDataException(name+" frame "+i+" area "+area);
                string h=Convert.ToBase64String(hash.ComputeHash(pixels));
                hashes.Add(h);digest.Append(h);
                var frame=BitmapSource.Create(640,360,96,96,PixelFormats.Bgra32,null,pixels,2560);
                var png=new PngBitmapEncoder();
                // Resize the playback surface in premultiplied color so fully transparent
                // source pixels cannot bleed green into the edges.
                var premul=new FormatConvertedBitmap(frame,PixelFormats.Pbgra32,null,0);
                var view=new TransformedBitmap(premul,new ScaleTransform(0.60,0.60));
                png.Frames.Add(BitmapFrame.Create(view));
                using(var outStream=zip.CreateEntry(i.ToString("000")+".png",CompressionLevel.NoCompression).Open())
                    using(var buf=new MemoryStream()) { png.Save(buf); buf.WriteTo(outStream); }
            }
            if(hashes.Count<72) throw new InvalidDataException(name+" distinct frames "+hashes.Count);
            File.WriteAllText("cache/"+name+".digest",digest.ToString());
        }
        Console.WriteLine("{0} unique={1} x={2}..{3} area={4}..{5} MB={6:F1}",name,hashes.Count,minX,maxX,minArea,maxArea,new FileInfo(file).Length/1048576.0);
    }
}