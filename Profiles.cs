using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Drawing.Imaging;

partial class Studio {
 Panel profiles=new Panel{AutoScroll=true},profilePage=new Panel();
 string profileFolder {get{return Path.Combine(Path.GetDirectoryName(file),"Profiles");}}
 string lastProfile="";
 void BuildProfiles(){
  host=Add(profilePage,220,90,726,490,"");
  ActionButton("+ New profile",550,6,150,delegate{SaveDialog(true);}).ForeColor=mint;
  Caption("Save your current crosshair and preview background for a game.",0,0,540);
  Caption("Switch manually or update a profile with your current setup.",0,28,545).ForeColor=Theme.muted;
  Add(profiles,0,74,726,416,"");
  host=this;
 }
 void SaveProfile(string name,string existing=null){
  Directory.CreateDirectory(profileFolder);
  if(existing==null && Directory.GetFiles(profileFolder,"*.txt").Any(p=>string.Equals(File.ReadLines(p).FirstOrDefault(),name,StringComparison.OrdinalIgnoreCase)))
   throw new InvalidOperationException("That profile already exists. Choose another name or use Update.");
  string meta=existing??Path.Combine(profileFolder,Guid.NewGuid().ToString("N")+".txt");
  string old=existing==null?"":File.ReadAllLines(meta)[3];
  string image=bytes==null?"":Guid.NewGuid().ToString("N")+(s.art.RawFormat.Guid==ImageFormat.Gif.Guid?".gif":".png");
  if(image!="")File.WriteAllBytes(Path.Combine(profileFolder,image),bytes.ToArray());
  File.WriteAllLines(meta+".tmp",new[]{name,Values(),scene.SelectedIndex.ToString(),image});
  if(existing==null)File.Move(meta+".tmp",meta);
  else File.Replace(meta+".tmp",meta,null);
  lastProfile=meta;
  if(old!="")RemoveProfileImage(old);
 }
 string ProfileImage(string name){
  if(name=="")return "";
  Guid id;
  if(name!=Path.GetFileName(name) || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(name),"N",out id) ||
    !new[]{".png",".gif"}.Contains(Path.GetExtension(name)))throw new InvalidDataException("Invalid profile image.");
  return Path.Combine(profileFolder,name);
 }
 void RemoveProfileImage(string name){
  string image=ProfileImage(name);
  if(image=="")return;
  if(path==image){
   string active=Path.Combine(Path.GetDirectoryName(file),"active"+Path.GetExtension(image));
   File.WriteAllBytes(active,bytes.ToArray());path=active;
  }
  File.Delete(image);
 }
 void SwitchProfile(string meta,int[] v,string image,int background){
  LoadEntry(v,image);
  if(path!=image)return;
  scene.SelectedIndex=background;lastProfile=meta;SelectPage(2);
 }
 void ShowProfiles(){
  while(profiles.Controls.Count>0)profiles.Controls[0].Dispose();
  profiles.AutoScrollPosition=Point.Empty;
  host=profiles;
  int y=0;
  try{
   Directory.CreateDirectory(profileFolder);
   foreach(string meta in Directory.GetFiles(profileFolder,"*.txt").OrderByDescending(File.GetLastWriteTimeUtc)){
    var lines=File.ReadAllLines(meta);
    int background,num;
    if(lines.Length!=4 || !int.TryParse(lines[2],out background) || background<0 || background>=scene.Items.Count)continue;
    int[] v=lines[1].Split(',').Select(t=>int.TryParse(t,out num)?num:int.MinValue).ToArray();
    if(!Sight.Valid(v) || v[6]<4 || v[6]>160 || Enumerable.Range(0,4).Any(i=>v[i]<bars[i].Minimum || v[i]>bars[i].Maximum))continue;
    string image=ProfileImage(lines[3]);
    host=profiles;
    host=Add(new Panel{BackColor=Theme.card},0,y,700,94,"");y+=104;
    AddThumbnail(v,image);
    var title=Caption(lines[0],102,18,240);title.AutoEllipsis=true;title.UseMnemonic=false;
    if(meta==lastProfile)title.ForeColor=mint;
    Caption((image==""?"Built-in":Path.GetExtension(image).Substring(1).ToUpper())+"  /  "+scene.Items[background],102,46,242).ForeColor=Theme.muted;
    ActionButton("Switch",358,28,100,delegate{SwitchProfile(meta,v,image,background);}).ForeColor=mint;
    ActionButton("Update",468,28,100,delegate{
     if(MessageBox.Show(this,"Replace "+lines[0]+" with your current setup?","Update profile",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
     try{SaveProfile(lines[0],meta);ShowProfiles();}catch(Exception ex){MessageBox.Show(ex.Message,"Profiles");}
    });
    ActionButton("Delete",578,28,102,delegate{
     if(MessageBox.Show(this,"Delete profile "+lines[0]+"?","Profiles",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
     try{File.Delete(meta);RemoveProfileImage(lines[3]);ShowProfiles();}catch(Exception ex){MessageBox.Show(ex.Message,"Profiles");}
    });
   }
   if(y==0)Caption("Choose New profile to save your first game setup.",24,25,660).ForeColor=Theme.muted;
  }catch(Exception ex){MessageBox.Show(ex.Message,"Profiles");}
  finally{host=editor;}
 }
}
