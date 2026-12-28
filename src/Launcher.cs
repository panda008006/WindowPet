using System;
using System.IO;
using System.Diagnostics;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Forms;
[assembly: AssemblyVersion("1.5.0.0")]
[assembly: AssemblyFileVersion("1.5.0.0")]
[assembly: AssemblyInformationalVersion("1.5")]
[assembly: AssemblyTitle("WindowPet")]
namespace WindowPet {
    internal static class Launcher {
        static int Run(string root,string version,string arg){
            var exe=Updates.Executable(root,version);
            if(exe==null)return 1;
            bool check=arg=="--check";
            Process process;
            try {
                process=Process.Start(new ProcessStartInfo(exe,arg??""){
                    WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,CreateNoWindow=true
                });
            } catch(Win32Exception error) {
                Updates.RecordStartFailure(check?"check":"launch",error);
                return 1;
            }
            if(process==null)return 1;
            using(var p=process){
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
                string firstArg=openFile ? "\""+Path.GetFullPath(args[0]).Replace("\"","")+"\"" : "";
                return RunSession(root,check,rollback,firstArg,Run,Updates.Probe,
                    ()=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency);
            } catch(Exception) {
                if(!check)MessageBox.Show("暂时无法打开桌宠。请确认已将整个压缩包解压到可写文件夹，原设置和已下载的角色仍留在本机。","WindowPet",MessageBoxButtons.OK,MessageBoxIcon.Information);
                return 1;
            }
        }
        internal static int RunSession(string root,bool check,bool rollback,string firstArg,
            Func<string,string,string,int> run,Func<string,bool> probe,Func<double> seconds){
            string active=Updates.ReadPointer(root,"active");
            bool restored=false;
            if(rollback){
                if(!Updates.Rollback(root,active,probe))return 1;
                active=Updates.ReadPointer(root,"active");
                restored=true;
            }
            if(check)return run(root,active,"--check");
            while(true){
                double started=seconds();
                int status=run(root,active,firstArg);
                firstArg="";
                if(status==0)return 0;
                var next=Updates.ReadPointer(root,"active");
                if(status==Updates.Restart && next!=null && next!=active){
                    active=next;
                    continue;
                }
                if(!restored && seconds()-started<55 && active!=null && Updates.Rollback(root,active,probe)){
                    restored=true;
                    active=Updates.ReadPointer(root,"active");
                    continue;
                }
                throw new InvalidDataException();
            }
        }
    }
}
