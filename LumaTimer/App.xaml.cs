using System;
using System.IO;
using System.Windows;
namespace LumaTimer;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if(e.Args.Length==2&&e.Args[0]=="--smoke-test"){string d=e.Args[1];Directory.CreateDirectory(d);DispatcherUnhandledException+=(_,ex)=>{File.WriteAllText(Path.Combine(d,"startup-error.txt"),ex.Exception.ToString());ex.Handled=true;Shutdown(1);};AppDomain.CurrentDomain.UnhandledException+=(_,ex)=>File.WriteAllText(Path.Combine(d,"startup-error.txt"),ex.ExceptionObject.ToString());}
        bool preview=e.Args.Length==1 && e.Args[0]=="--preview";
        var window=new MainWindow(preview || (e.Args.Length==2&&e.Args[0]=="--smoke-test")); MainWindow=window;
        if(preview){window.Title="Luma Timer r5 preview";window.Loaded+=(_,_)=>{var a=SystemParameters.WorkArea;window.Left=a.Left+(a.Width-window.Width)*.36;window.Top=a.Top+(a.Height-window.Height)*.37;};}
        if(e.Args.Length==2&&e.Args[0]=="--smoke-test") {
            var destination=e.Args[1];
            window.Loaded+=async (_,_)=>{
                try {await System.Threading.Tasks.Task.Delay(250);await window.SmokeTest(destination);}
                catch(Exception ex){Directory.CreateDirectory(destination);File.WriteAllText(Path.Combine(destination,"smoke-error.txt"),ex.ToString());Shutdown(1);}
            };
        }
        window.Show();
    }
}
