using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
[assembly: AssemblyVersion("0.1.2.0")]
[assembly: AssemblyFileVersion("0.1.2.0")]
[assembly: AssemblyTitle("WindowPet")]
namespace WindowPet {
    internal static class Launcher {
        static int Run(string root,string version,string arg){
            var exe=Updates.Executable(root,version);
            if(exe==null)return 1;
            bool check=arg=="--check";
            using(var p=Process.Start(new ProcessStartInfo(exe,arg??""){
                WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,CreateNoWindow=true
            })){
                if(check && !p.WaitForExit(310000)){p.Kill();return 1;}
                p.WaitForExit();
                return p.ExitCode;
            }
        }
        [STAThread]
        static int Main(string[] args){
            bool check=args.Length==1 && args[0]=="--check";
            bool rollback=args.Length==1 && args[0]=="--rollback";
            bool openFile=args.Length==1 && !check && !rollback && !args[0].StartsWith("-",StringComparison.Ordinal) && File.Exists(args[0]);
            if(args.Length!=0 && !check && !rollback && !openFile)return 2;
            try {
                string root=AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
                string active=Updates.ReadPointer(root,"active");
                if(rollback){
                    if(!Updates.Rollback(root,active,Updates.Probe))return 1;
                    active=Updates.ReadPointer(root,"active");
                }
                if(check)return Run(root,active,"--check");
                string firstArg=openFile ? "\""+Path.GetFullPath(args[0]).Replace("\"","")+"\"" : "";
                bool restored=false;
                while(true){
                    var started=Stopwatch.StartNew();
                    int status=Run(root,active,firstArg);
                    firstArg="";
                    if(status==0)return 0;
                    var next=Updates.ReadPointer(root,"active");
                    if(status==Updates.Restart && next!=active && next!=null){active=next;restored=false;continue;}
                    if(!restored && started.Elapsed.TotalSeconds<55 && active!=null && Updates.Rollback(root,active,Updates.Probe)){
                        restored=true;
                        active=Updates.ReadPointer(root,"active");continue;
                    }
                    throw new InvalidDataException();
                }
            } catch(Exception) {
                if(!check)MessageBox.Show("暂时无法打开桌宠。请确认已将整个压缩包解压到可写文件夹，原设置和已下载的角色仍留在本机。","WindowPet",MessageBoxButtons.OK,MessageBoxIcon.Information);
                return 1;
            }
        }
    }
}
