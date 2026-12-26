using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Studio {
 Panel tools;
 TextBox search;
 ComboBox order;
 bool grid;
 Button view;
 static string Star(string meta){return Path.ChangeExtension(meta,".fav");}
 IEnumerable<FileInfo> Entries(bool compact){
  if(!Directory.Exists(folder))return Enumerable.Empty<FileInfo>();
  var entries=new DirectoryInfo(folder).GetFiles("*.txt").OrderByDescending(f=>f.CreationTimeUtc);
  if(compact)return entries;
  if(order.SelectedIndex==1)return entries.OrderBy(f=>File.ReadLines(f.FullName).FirstOrDefault(),StringComparer.CurrentCultureIgnoreCase);
  if(order.SelectedIndex==2)return entries.Where(f=>File.Exists(Star(f.FullName)));
  if(order.SelectedIndex==3)return entries.Reverse();
  return entries;
 }
 void BuildCatalog(){
  host=this;
  tools=Add(new Panel(),220,84,730,50,"");host=tools;
  Caption("Search",0,6,56).ForeColor=Theme.muted;
  search=Add(new TextBox{ForeColor=ForeColor,BackColor=panel,AccessibleName="Search library"},58,8,145,28,"");
  order=Add(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},215,8,124,28,"");
  order.Items.AddRange(new object[]{"Newest","Name","Favorites","Oldest"});order.SelectedIndex=0;
  search.TextChanged+=delegate{ShowLibrary();};order.SelectedIndexChanged+=delegate{ShowLibrary();};
  view=ActionButton("Grid",350,0,74,delegate{grid=!grid;view.Text=grid?"List":"Grid";ShowLibrary();});
  ActionButton("Collection",432,0,124,Collection);
  ActionButton("Import code",565,0,135,ImportCode);
  tools.Visible=false;library.Bounds=new Rectangle(220,140,726,440);
  host=editor;
 }
 string Prompt(string title,string initial,bool large){
  using(var dialog=new Form{Text=title,ClientSize=new Size(460,large?246:114),StartPosition=FormStartPosition.CenterParent,
   FormBorderStyle=FormBorderStyle.FixedDialog,Font=Font,BackColor=Theme.card,ForeColor=ForeColor,MaximizeBox=false,MinimizeBox=false}){
   var prev=host;host=dialog;
   var text=Add(new TextBox{Multiline=large,MaxLength=large?24000000:48,BackColor=panel,ForeColor=ForeColor,ScrollBars=large?ScrollBars.Vertical:ScrollBars.None},18,18,424,large?150:28,initial);
   dialog.CancelButton=ActionButton("Cancel",215,dialog.Height-96,104,dialog.Close);
   dialog.AcceptButton=ActionButton("Confirm",330,dialog.Height-96,112,delegate{dialog.DialogResult=DialogResult.OK;});
   host=prev;text.SelectAll();
   return dialog.ShowDialog(this)==DialogResult.OK?text.Text.Trim():"";
  }
 }
 void Collection(){
  var menu=new ContextMenuStrip();{
   string[] names={"Precision dot","Mint halo","Coral box","Tactical T","Ice prism","Rainbow pulse","Mint Pulse GIF"};
   string[] values={
    "0,0,2,4,-1,1,48,100,0,0","7,2,2,2,-12386366,1,48,100,0,5",
    "8,0,2,2,-47000,1,48,100,0,3","11,4,2,2,-256,1,48,100,0,0",
    "8,2,2,0,-16711681,1,48,100,45,6","12,5,3,2,-1,1,48,100,0,7","12,4,2,2,-12386366,1,48,100,0,0"};
   foreach(string name in names)menu.Items.Add(name);
   menu.ItemClicked+=delegate(object o,ToolStripItemClickedEventArgs e){
    int k=menu.Items.IndexOf(e.ClickedItem);
    var v=(values[k]+","+new[]{0,1,2,3,2,0,0}[k]+",-1,-1,-1,-1,"+(k==5?1:0)+",100,0,0").Split(',').Select(int.Parse).ToArray();
    LoadEntry(v,k==6?Path.Combine(Application.StartupPath,"MintPulse.gif"):"");SelectPage(2);Notice("Loaded "+names[k]);
   };
   menu.Show(Cursor.Position);
   menu.Closed+=delegate{BeginInvoke(new Action(menu.Dispose));};
  }
 }
 static string Code(string values,string ext,byte[] image){
  return "CA1:"+values+":"+ext+":"+(image==null?"":Convert.ToBase64String(image));
 }
 void Decode(string code){
  var fields=code.Split(':');
  if(fields.Length!=4 || fields[0]!="CA1" || fields[1].Length>250 || !new[]{"",".png",".gif"}.Contains(fields[2]))throw new InvalidDataException("Invalid crossAir code.");
  var v=fields[1].Split(',').Select(int.Parse).ToArray();
  if(!Sight.Valid(v) || v[6]<4 || v[6]>160 || Enumerable.Range(0,4).Any(i=>v[i]<bars[i].Minimum || v[i]>bars[i].Maximum))throw new InvalidDataException("Invalid design values.");
  string image="";
  if(fields[2]!=""){
   byte[] raw=Convert.FromBase64String(fields[3]);
   if(raw.Length>16777216)throw new InvalidDataException("Image exceeds 16 MB.");
   string dest=Path.Combine(Path.GetDirectoryName(file),"Imports");
   Directory.CreateDirectory(dest);
   image=Path.Combine(dest,Guid.NewGuid().ToString("N")+fields[2]);
   File.WriteAllBytes(image,raw);
  }
  LoadEntry(v,image);
  if(path!=image){if(image!="")File.Delete(image);return;}
  SelectPage(2);Notice("Code imported. Save to Library to keep a copy.");
 }
 void ImportCode(){
  string text=Prompt("Paste a crossAir share code","",true);
  if(text=="")return;
  try{Decode(text);}catch(Exception ex){MessageBox.Show(ex.Message,"Could not import code");}
 }
 void LibraryActions(string meta,string[] lines,string image,bool tile){
  bool favorite=File.Exists(Star(meta));
  var star=ActionButton(favorite?"★":"☆",tile?12:389,tile?88:28,50,delegate{
   try{if(favorite)File.Delete(Star(meta));else File.WriteAllText(Star(meta),"");ShowLibrary();}
   catch(Exception ex){MessageBox.Show(ex.Message);}
  });
  star.AccessibleName="Favorite";star.ForeColor=favorite?mint:Theme.muted;
  ActionButton("More  ▾",tile?235:572,tile?88:28,100,delegate{
   var menu=new ContextMenuStrip();
   foreach(string action in new[]{"Rename","Duplicate","Copy share code","Delete"}){
    menu.Items.Add(action,null,delegate{
     try{
      if(action=="Copy share code"){
       if(image!="" && MessageBox.Show(this,"This code includes the entire original image file and any embedded metadata. Copy it?","Share image",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
       Clipboard.SetText(Code(lines[1],lines[2],image==""?null:File.ReadAllBytes(image)));
       Notice(image==""?"Share code copied":"Share code copied, including image data");return;
      }
      if(action=="Rename"){
       string name=Prompt("Rename crosshair",lines[0],false);if(name=="")return;
       File.WriteAllLines(meta,new[]{name,lines[1],lines[2]});
      }else if(action=="Duplicate"){
       string id=Path.Combine(folder,Guid.NewGuid().ToString("N"));
       if(image!="")File.Copy(image,id+lines[2]);
       File.WriteAllLines(id+".txt",new[]{lines[0]+" copy",lines[1],lines[2]});
      }else{
       if(MessageBox.Show(this,"Delete "+lines[0]+" from Library?","crossAir",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
       if(image!="" && path==image){
        string active=Path.Combine(Path.GetDirectoryName(file),"active"+lines[2]);
        File.WriteAllBytes(active,bytes.ToArray());path=active;
       }
       File.Delete(meta);File.Delete(Star(meta));if(image!="")File.Delete(image);
      }
      ShowLibrary();Notice("Library updated");
     }catch(Exception ex){MessageBox.Show(ex.Message,"Library");}
    });
   }
   menu.Closed+=delegate{BeginInvoke(new Action(menu.Dispose));};menu.Show(Cursor.Position);
  });
 }
}
