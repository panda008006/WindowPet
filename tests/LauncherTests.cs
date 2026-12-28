using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using WindowPet;

internal static class LauncherTests {
    const string New="1.5.0", Old="0.1.2", Other="1.5.1";
    static string scratch;
    static int cases;

    static void Require(bool ok,string label){if(!ok)throw new Exception(label);}
    static string Fixture(string active=New,string previous=Old){
        string root=Path.Combine(scratch,Guid.NewGuid().ToString("N"));
        foreach(string version in new[]{New,Old,Other}){
            string bin=Path.Combine(root,"versions",version);
            Directory.CreateDirectory(bin);
            File.WriteAllText(Path.Combine(bin,"WindowPet.App.exe"),"Synthetic invalid PE.");
        }
        if(active!=null)Point(root,"active",active);
        if(previous!=null)Point(root,"previous",previous);
        return root;
    }
    static void Point(string root,string name,string version){File.WriteAllText(Path.Combine(root,name+".txt"),version);}
    static void Pointers(string root,string active,string previous){
        Require(Updates.ReadPointer(root,"active")==active && Updates.ReadPointer(root,"previous")==previous,"unexpected pointer mutation");
    }
    static void Pass(string label){cases++;Console.WriteLine("PASS "+label);}
    static void FailRun(Action action){
        try {action();} catch(InvalidDataException){return;}
        throw new Exception("expected failed session");
    }
    static double Clock(){return 0;}
    static int FailLaunch(string root,string version,string arg){return 1;}

    static void Main(string[] args){
        scratch=args[0]; Directory.CreateDirectory(scratch);
        string root=Fixture();
        var calls=new List<string>();
        int probes=0;
        Func<string,bool> pass=exe=>{probes++;return true;};
        int result=Launcher.RunSession(root,false,false,"fixture.wpet",
            (r,v,a)=>{calls.Add(v+"|"+a);return v==New?1:0;},pass,Clock);
        Require(result==0 && probes==1 && calls.Count==2 && calls[0]==New+"|fixture.wpet" && calls[1]==Old+"|","rollback once and consumed file argument");
        Pointers(root,Old,New); Pass("short failed launch falls back once after prior probe");

        root=Fixture(); probes=0; calls.Clear();
        FailRun(()=>Launcher.RunSession(root,false,false,"",
            (r,v,a)=>{calls.Add(v);return 1;},pass,Clock));
        Require(probes==1 && calls.Count==2,"second failure repeated fallback");
        Pointers(root,Old,New); Pass("failed restored launch never rolls back again");

        foreach(string prior in new[]{null,New,"0.0.9"}){
            root=Fixture(New,prior); probes=0;
            FailRun(()=>Launcher.RunSession(root,false,false,"",FailLaunch,pass,Clock));
            Require(probes==0,"probed invalid prior");
            Pointers(root,New,prior);
        }
        Pass("missing, same-version and missing-executable prior");

        root=Fixture(); probes=0;
        FailRun(()=>Launcher.RunSession(root,false,false,"",
            (r,v,a)=>{Point(r,"active",Other);return 1;},pass,Clock));
        Require(probes==0,"probed after active changed");
        Pointers(root,Other,Old);
        root=Fixture(); probes=0;
        FailRun(()=>Launcher.RunSession(root,false,false,"",FailLaunch,
            exe=>{probes++;Point(root,"active",Other);return true;},Clock));
        Require(probes==1,"did not probe before pointer change");
        Pointers(root,Other,Old);
        root=Fixture();
        FailRun(()=>Launcher.RunSession(root,false,false,"",FailLaunch,
            exe=>{Point(root,"previous",Other);return true;},Clock));
        Pointers(root,New,Other); Pass("changed active or prior pointer cannot activate fallback");

        root=Fixture();
        FailRun(()=>Launcher.RunSession(root,false,false,"",FailLaunch,exe=>false,Clock));
        Pointers(root,New,Old);
        FailRun(()=>Launcher.RunSession(root,false,false,"",FailLaunch,exe=>{throw new Win32Exception(193);},Clock));
        Pointers(root,New,Old);
        FailRun(()=>Launcher.RunSession(root,false,false,"",FailLaunch,Updates.Probe,Clock));
        Pointers(root,New,Old); Pass("probe rejection and Process.Start Win32Exception preserve pointers");

        root=Fixture(); probes=0; double seconds=0;
        FailRun(()=>Launcher.RunSession(root,false,false,"",FailLaunch,pass,()=>{double n=seconds;seconds=55;return n;}));
        Require(probes==0,"fell back outside window");
        Pointers(root,New,Old); Pass("55-second boundary excludes fallback");

        root=Fixture(); probes=0; calls.Clear();
        result=Launcher.RunSession(root,true,false,"ignored",
            (r,v,a)=>{calls.Add(a);return 1;},pass,Clock);
        Require(result==1 && probes==0 && calls.Count==1 && calls[0]=="--check","changed check mode");
        Pointers(root,New,Old);
        result=Launcher.RunSession(root,false,false,"",(r,v,a)=>0,pass,Clock);
        Require(result==0 && probes==0,"success triggered fallback");
        Pointers(root,New,Old); Pass("check and success leave pointers alone");

        root=Fixture(); probes=0; calls.Clear();
        result=Launcher.RunSession(root,false,false,"",(r,v,a)=>{
            calls.Add(v);
            if(v==New){Point(r,"active",Other);return Updates.Restart;}
            return 0;
        },pass,Clock);
        Require(result==0 && probes==0 && calls.Count==2 && calls[1]==Other,"exit 42 lost restart");
        Pointers(root,Other,Old); Pass("exit 42 follows updated active pointer");

        root=Fixture(); probes=0; calls.Clear();
        result=Launcher.RunSession(root,false,true,"",(r,v,a)=>{calls.Add(v);return 0;},pass,Clock);
        Require(result==0 && probes==1 && calls.Count==1 && calls[0]==Old,"manual rollback behavior changed");
        Pointers(root,Old,New); Pass("explicit rollback probes and starts the prior version");
        Console.WriteLine("LAUNCHER_CASES="+cases);
    }
}
