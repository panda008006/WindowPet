using System;
using System.IO;
using System.Reflection;
using WindowPet;

internal static class LauncherStartFailureTest {
    static int Main(string[] args) {
        string root=args[0];
        string bin=Path.Combine(root,"versions","1.5.0");
        Directory.CreateDirectory(bin);
        File.WriteAllText(Path.Combine(bin,"WindowPet.App.exe"),"Invalid PE test fixture.");
        var run=typeof(Launcher).GetMethod("Run",BindingFlags.Static|BindingFlags.NonPublic);
        try {
            if((int)run.Invoke(null,new object[]{root,"1.5.0",""})==0)return 2;
            Console.WriteLine("PASS Invalid executable enters the failure branch");
            return 0;
        } catch(TargetInvocationException ex) {
            Console.WriteLine("FAIL Unhandled start failure: "+ex.InnerException.GetType().Name);
            return 1;
        }
    }
}
