using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

static class Setup {
 const string UninstallKey=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\crossAir";
 const string StartupKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static readonly string InstallFolder=Path.Combine(
  Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","crossAir");
 static readonly string Shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"crossAir.lnk");
 static readonly string[] Payload={"crossAir.exe","MintPulse.gif","README.txt"};

 static void Extract(string target){
  Directory.CreateDirectory(target);
  foreach(string name in Payload){
   using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
   using(var file=File.Create(Path.Combine(target,name)))source.CopyTo(file);
  }
 }
 static string Quote(string value){return "\"" + value + "\"";}
 static void Install(){
  Extract(InstallFolder);
  string app=Path.Combine(InstallFolder,"crossAir.exe");
  string remover=Path.Combine(InstallFolder,"Uninstall.exe");
  File.Copy(Application.ExecutablePath,remover,true);
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic link=shell.CreateShortcut(Shortcut);
  link.TargetPath=app;
  link.WorkingDirectory=InstallFolder;
  link.IconLocation=app+",0";
  link.Save();
  using(var key=Registry.CurrentUser.CreateSubKey(UninstallKey)){
   key.SetValue("DisplayName","crossAir");
   key.SetValue("DisplayVersion","1.00");
   key.SetValue("InstallLocation",InstallFolder);
   key.SetValue("DisplayIcon",app);
   key.SetValue("UninstallString",Quote(remover)+" --uninstall");
   key.SetValue("NoModify",1);
   key.SetValue("NoRepair",1);
  }
 }

 static void Uninstall(){
  foreach(string name in Payload)File.Delete(Path.Combine(InstallFolder,name));
  File.Delete(Shortcut);
  using(var key=Registry.CurrentUser.OpenSubKey(StartupKey,true)){
   string app=Quote(Path.Combine(InstallFolder,"crossAir.exe"));
   if(key!=null && string.Equals((string)key.GetValue("crossAir"),app,StringComparison.OrdinalIgnoreCase))
    key.DeleteValue("crossAir",false);
  }
  Registry.CurrentUser.DeleteSubKeyTree(UninstallKey,false);
  // Copy the uninstaller to a temporary path so the installed copy can be deleted.
  File.Delete(Path.Combine(InstallFolder,"Uninstall.exe"));
  if(Directory.GetFileSystemEntries(InstallFolder).Length==0)Directory.Delete(InstallFolder);
 }

 [STAThread] static int Main(string[] args){
  try{
   if(args.Length==2 && args[0]=="--test-extract"){Extract(args[1]);return 0;}
   Application.EnableVisualStyles();
   if(args.Length==2 && args[0]=="--finish-uninstall"){
    try{
     using(var previous=System.Diagnostics.Process.GetProcessById(int.Parse(args[1])))previous.WaitForExit();
    }catch(ArgumentException){}
    Uninstall();
    MessageBox.Show("crossAir was removed. Your settings, Library and Profiles were kept.","crossAir Setup");
    return 0;
   }
   if(args.Length==1 && args[0]=="--uninstall"){
    if(MessageBox.Show("Remove crossAir from this Windows account?","crossAir Setup",MessageBoxButtons.YesNo)!=DialogResult.Yes)return 0;
    string copy=Path.Combine(Path.GetTempPath(),"crossAir-Uninstall-"+Guid.NewGuid().ToString("N")+".exe");
    File.Copy(Application.ExecutablePath,copy);
    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(copy,"--finish-uninstall "+System.Diagnostics.Process.GetCurrentProcess().Id){UseShellExecute=true});
    return 0;
   }
   if(MessageBox.Show("Install crossAir v1.00 for this Windows account?\n\n"+InstallFolder,"crossAir Setup",MessageBoxButtons.YesNo)!=DialogResult.Yes)return 0;
   Install();
   MessageBox.Show("crossAir is installed. Open it from the Start menu.","crossAir Setup");
   return 0;
  }catch(Exception ex){
   if(args.Length==0 || args[0]!="--test-extract")MessageBox.Show(ex.Message+"\n\nClose crossAir if it is running, then try again.","crossAir Setup");
   return 1;
  }
 }
}

