using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Linq;
using System.Drawing.Imaging;

[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

partial class Sight {
 public Image art;
 public int size=48;
 public int length=12, gap=4, width=2, dot=2;
 public bool outline=true;
 public Color ink=Color.FromArgb(66,255,194);
 void Raw(Graphics g,int x,int y){
  if(art!=null){
   double scale=(double)size/Math.Max(art.Width,art.Height);
   int aw=Math.Max(1,(int)Math.Round(art.Width*scale)),ah=Math.Max(1,(int)Math.Round(art.Height*scale));
   g.DrawImage(art,new Rectangle(x-aw/2,y-ah/2,aw,ah),0,0,art.Width,art.Height,GraphicsUnit.Pixel);
   return;
  }
  if(shape==1 || shape==2){Ring(g,x,y);return;}
  int w=width,d=gap,a=w/2;
  Rectangle[] parts={
   new Rectangle(x-d-Arm(0),y-a,Arm(0),w),new Rectangle(x+d,y-a,Arm(1),w),
   new Rectangle(x-a,y-d-Arm(2),w,shape==3?0:Arm(2)),new Rectangle(x-a,y+d,w,Arm(3)),
   new Rectangle(x-dot/2,y-dot/2,dot,dot)};
  using(var brush=new SolidBrush(PaintColor)){
   if(outline) foreach(var r in parts) if(r.Width*r.Height>0)
    g.FillRectangle(Brushes.Black,Rectangle.Inflate(r,1,1));
   foreach(var r in parts) g.FillRectangle(brush,r);
  }
 }
}
class Overlay:Form {
 Sight sight;
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{
  var p=base.CreateParams; p.ExStyle|=0x80000|0x20|0x80|0x08000000; return p;
 }}
 public Overlay(Sight s){
  sight=s; FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false;
  TopMost=true;
  StartPosition=FormStartPosition.Manual; DoubleBuffered=true;
  var b=Screen.PrimaryScreen.Bounds;
  Bounds=new Rectangle(b.Left+b.Width/2-136,b.Top+b.Height/2-136,272,272);
 }
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr screen,ref Point dst,ref Size size,IntPtr dc,ref Point src,int key,ref uint blend,int flags);
 public void Render(){
  if(!Visible)return;
  using(var bmp=new Bitmap(272,272,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(bmp)) sight.Draw(g,136,136);
   IntPtr bitmap=bmp.GetHbitmap(Color.FromArgb(0)),dc=CreateCompatibleDC(IntPtr.Zero),old=SelectObject(dc,bitmap);
   try{
    Point dst=Location,src=Point.Empty; Size size=bmp.Size;
    uint blend=0x01ff0000; // source alpha, full opacity
    if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref dst,ref size,dc,ref src,0,ref blend,2))
     throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
   }finally{SelectObject(dc,old);DeleteObject(bitmap);DeleteDC(dc);}
  }
 }
}
partial class Studio:Form {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 Sight s=new Sight();
 Overlay layer;
 Timer animation=new Timer();
 MemoryStream bytes;
 int frame,count;
 byte[] delays;
 string path="";
 Label status;
 NumericUpDown pixels;
 void Redraw(){
  if(tracking && !testing)rgbTimer.Enabled=s.rainbow;
  Remember();PaintCurrent();
 }
 void PaintCurrent(){preview.Invalidate();homePreview.Invalidate();PositionOverlay();layer.Render();}
 void Schedule(){
  int delay=delays!=null && delays.Length>=4*(frame+1)?BitConverter.ToInt32(delays,frame*4):10;
  animation.Interval=Math.Max((1000+fps-1)/fps,(delay<=0?10000:Math.Min(65535,delay)*1000)/s.speed);
  animation.Start();
 }
 void ClearArt(){
  animation.Stop();
  if(s.art!=null)s.art.Dispose();
  if(bytes!=null)bytes.Dispose();
  s.art=null;bytes=null;path="";
  if(status!=null)status.Text="Built-in";
 }
 bool Import(string name){
  MemoryStream data=null;Image next=null;
  try{
   if(new FileInfo(name).Length>16777216)throw new Exception("Choose a file up to 16 MB.");
   data=new MemoryStream(File.ReadAllBytes(name));
   next=Image.FromStream(data,false,true);
   if(next.RawFormat.Guid!=ImageFormat.Png.Guid && next.RawFormat.Guid!=ImageFormat.Gif.Guid)
    throw new Exception("Choose a PNG or GIF.");
   if(Math.Max(next.Width,next.Height)>4096)throw new Exception("Maximum dimension is 4096 px.");
   int frames=ImageAnimator.CanAnimate(next)?next.GetFrameCount(FrameDimension.Time):1;
   byte[] timing=frames>1 && next.PropertyIdList.Contains(0x5100)?next.GetPropertyItem(0x5100).Value:null;
   ClearArt();
   s.art=next;bytes=data;next=null;data=null;
   path=name;status.Text=s.art.RawFormat.Guid==ImageFormat.Gif.Guid?"GIF":"PNG";frame=0;count=frames;delays=timing;
   if(count>1)Schedule();
   Redraw();return true;
  }catch(Exception ex){MessageBox.Show(ex.Message,"crossAir");return false;}
  finally{if(next!=null)next.Dispose();if(data!=null)data.Dispose();}
 }
 Control host;
 Editor editor=new Editor();
 Label heading;
 Button[] nav=new Button[6];
 Panel library=new Panel{AutoScroll=true},settings=new Panel{BackColor=Theme.card};
 Button save,bind;
 Label hint,feedback;
 string folder {get{return Path.Combine(Path.GetDirectoryName(file),"Library");}}
 string Values(){return string.Join(",",new[]{s.length,s.gap,s.width,s.dot,s.ink.ToArgb(),s.outline?1:0,s.size,s.opacity,s.angle,s.glow,s.shape,s.arms[0],s.arms[1],s.arms[2],s.arms[3],s.rainbow?1:0,s.speed,s.dx,s.dy});}
 void SaveEntry(string name){
  Directory.CreateDirectory(folder);
  string id=Path.Combine(folder,Guid.NewGuid().ToString("N"));
  string ext=bytes==null?"":s.art.RawFormat.Guid==ImageFormat.Gif.Guid?".gif":".png";
  if(bytes!=null)File.WriteAllBytes(id+ext,bytes.ToArray());
  File.WriteAllLines(id+".txt",new[]{name,Values(),ext});
 }
 void SaveDialog(){SaveDialog(false);}
 void SaveDialog(bool profile){
  using(var dialog=new Form{Text=profile?"New profile":"Save to Library",BackColor=Theme.card,ForeColor=ForeColor,Font=Font,
   ClientSize=new Size(390,152),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false}){
   host=dialog;
   Caption(profile?"Game or profile name":"Crosshair name",20,10,340).ForeColor=Theme.muted;
   var input=Add(new TextBox{MaxLength=36,ForeColor=ForeColor,BackColor=panel},20,42,350,28,
    profile?"":path==""?"Crosshair "+DateTime.Now.ToString("MMM d, HH-mm-ss"):Path.GetFileNameWithoutExtension(path));
   dialog.CancelButton=ActionButton("Cancel",160,94,100,dialog.Close);
   var ok=ActionButton("Save",270,94,100,delegate{
    if(input.Text.Trim()==""){input.Focus();return;}
    try{if(profile)SaveProfile(input.Text.Trim());else SaveEntry(input.Text.Trim());dialog.DialogResult=DialogResult.OK;}
    catch(Exception ex){MessageBox.Show(dialog,ex.Message,"Could not save");}
   });
   ok.BackColor=mint;ok.ForeColor=BackColor;dialog.AcceptButton=ok;
   host=editor;input.SelectAll();
   if(dialog.ShowDialog(this)==DialogResult.OK){if(!profile){search.Clear();order.SelectedIndex=0;}SelectPage(profile?4:1);Notice("Saved successfully");}
  }
 }
 void LoadEntry(int[] v,string image){
  restoring=true;
  try{
   if(image!="" && !Import(image))return;
   if(image=="")ClearArt();
   s.Extra(v);s.RestoreEffects(v);s.ink=Color.FromArgb(v[4]);edge.Checked=v[5]==1;
   pixels.Value=v[6];SetValues(v);if(animation.Enabled)Schedule();
  }finally{restoring=false;Remember();}
 }
 bool restoring;
 Panel home=new Panel(),recent=new Panel();
 PictureBox homePreview=new PictureBox();
 Label overlayState,details;
 void UpdateState(){
  overlayState.Text=layer.Visible?"Overlay on":"Overlay off";
  overlayState.ForeColor=layer.Visible?mint:Theme.muted;
 }
 void BuildHome(){
  host=Add(home,220,90,726,490,"");
  home.Paint+=delegate(object sender,PaintEventArgs e){
   e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   Theme.Box(e.Graphics,Theme.card,0,0,725,228,20);
  };
  Add(homePreview,20,18,330,192,"").BackColor=Color.FromArgb(20,25,35);
  homePreview.Paint+=delegate(object sender,PaintEventArgs e){
   var g=e.Graphics;
   using(var pen=new Pen(Color.FromArgb(45,52,66))){
    for(int i=-5;i<=5;i++){
     g.DrawLine(pen,165+i*32,0,165+i*32,192);
     g.DrawLine(pen,0,96+i*32,330,96+i*32);
    }
    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    g.DrawEllipse(pen,85,16,160,160);
   }
   s.Draw(g,165,96);
  };
  Add(recent,0,290,726,200,"");
  Caption("Recently saved",0,248,300).ForeColor=mint;
  ActionButton("Open Library",566,240,160,delegate{SelectPage(1);});
  host=Add(new Panel{BackColor=Theme.card},380,18,326,192,"");
  overlayState=Caption("",0,6,300);
  var title=Caption("Current crosshair",0,40,320);
  title.Height=36;title.Font=new Font(Font.FontFamily,15,FontStyle.Bold);
  details=Caption("",0,82,320);details.ForeColor=Theme.muted;
  ActionButton("Customize",0,140,146,delegate{SelectPage(2);}).ForeColor=mint;
  ActionButton("Save to Library",156,140,156,SaveDialog);
  host=this;
 }
 void AddThumbnail(int[] v,string image){
    var thumb=Add(new PictureBox{BackColor=BackColor},12,12,70,70,"");
    var sample=new Sight{length=v[0],gap=v[1],width=v[2],dot=v[3],ink=Color.FromArgb(v[4]),outline=v[5]==1,size=v[6]};
    sample.Extra(v);sample.RestoreEffects(v);var bitmap=new Bitmap(70,70);
    using(var g=Graphics.FromImage(bitmap)){
     g.TranslateTransform(35,35);
     float scale=Math.Min(1f,62f/(2*sample.glow+(image==""?Math.Max(18,2*sample.Extent):v[6]*1.42f)));
     g.ScaleTransform(scale,scale);
     if(image=="")sample.Draw(g,0,0);
     else try{using(sample.art=Image.FromFile(image))sample.Draw(g,0,0);}catch(Exception){g.Clear(panel);}
    }
    thumb.Image=bitmap;thumb.Disposed+=delegate{bitmap.Dispose();};
 }
 void ShowLibrary(bool compact=false){
  Panel list=compact?recent:library;
  while(list.Controls.Count>0)list.Controls[0].Dispose();
  list.AutoScrollPosition=Point.Empty;
  host=list;
  int y=0;
  try{
   foreach(var entry in Entries(compact)){
    if(compact && y>=208)break;
    string meta=entry.FullName;
    var lines=File.ReadAllLines(meta);
    if(lines.Length!=3 || !new[]{"",".gif",".png"}.Contains(lines[2]))continue;
    if(!compact && lines[0].IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)<0)continue;
    int number;
    var v=lines[1].Split(',').Select(x=>int.TryParse(x,out number)?number:int.MinValue).ToArray();
    if(!Sight.Valid(v) || v[6]<4 || v[6]>160 || Enumerable.Range(0,4).Any(i=>v[i]<bars[i].Minimum || v[i]>bars[i].Maximum))continue;
    string image=lines[2]==""?"":Path.ChangeExtension(meta,lines[2]);
    host=list;
    bool tile=!compact && grid;
    int index=list.Controls.Count;
    host=Add(new Panel{BackColor=Theme.card},tile?index%2*356:0,tile?index/2*146:y,compact?725:tile?344:700,tile?136:94,"");y+=104;
    AddThumbnail(v,image);
    var title=Caption(lines[0],102,18,tile?232:compact?460:276);title.AutoEllipsis=true;title.UseMnemonic=false;
    Caption(image==""?"Built-in crosshair":lines[2].Substring(1).ToUpper()+"  /  "+v[6]+" px",102,46,tile?228:260).ForeColor=Theme.muted;
    ActionButton("Use",compact?605:tile?120:452,tile?88:28,102,delegate{LoadEntry(v,image);if(path==image)SelectPage(2);}).ForeColor=mint;
    if(!compact)LibraryActions(meta,lines,image,tile);
   }
   if(y==0)Caption(compact?"Choose Save to Library to add your first crosshair.":"No matching saves. Try Collection or save a design from Customize.",24,25,660).ForeColor=Theme.muted;
  }catch(Exception ex){MessageBox.Show(ex.Message,"Library");}
  finally{host=editor;}
 }
 const Keys defaultKey=Keys.Control|Keys.Shift|Keys.X;
 Keys shortcut=defaultKey;
 int hotId;
 bool listening;
 string KeyName(Keys k){return new KeysConverter().ConvertToString(k).Replace("+"," + ");}
 void Listen(bool active){
  listening=active;bind.Text=active?"Press shortcut...":KeyName(shortcut);
  feedback.Text=active?"Press Esc to cancel.":"";
 }
 void Bind(Keys k,bool persist){
  Listen(false);
  if(hotId!=0 && shortcut==k)return;
  uint mods=0x4000u | ((k&Keys.Control)!=0?2u:0u) | ((k&Keys.Alt)!=0?1u:0u) | ((k&Keys.Shift)!=0?4u:0u);
  int next=hotId==1?2:1;
  if(!RegisterHotKey(Handle,next,mods,(uint)(k&Keys.KeyCode))){
   feedback.Text="Shortcut unavailable. Choose another combination.";
   if(hotId==0)hint.Text="Shortcut unavailable. Choose another in Settings.";
   return;
  }
  if(hotId!=0)UnregisterHotKey(Handle,hotId);
  hotId=next;shortcut=k;Listen(false);
  hint.Text=KeyName(k)+"    Toggle overlay";
  if(persist)try{
   Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file+".key",((int)k).ToString());
   feedback.Text="Shortcut saved.";
  }catch(Exception){feedback.Text="Shortcut active for this session only. Could not save.";}
 }
 protected override bool ProcessCmdKey(ref Message msg,Keys k){
  if(!listening && (page==2 || page==3) && !hex.Focused && (k==(Keys.Control|Keys.Z) || k==(Keys.Control|Keys.Y))){Travel(k==(Keys.Control|Keys.Z)?-1:1);return true;}
  if(!listening)return base.ProcessCmdKey(ref msg,k);
  Keys code=k&Keys.KeyCode;
  if(code==Keys.Escape)Listen(false);
  else if(code!=Keys.ControlKey && code!=Keys.ShiftKey && code!=Keys.Menu){
   if((code>=Keys.F1 && code<=Keys.F24) || ((k&Keys.Modifiers)!=0 && ((code>=Keys.A && code<=Keys.Z)||(code>=Keys.D0 && code<=Keys.D9)||(code>=Keys.NumPad0 && code<=Keys.NumPad9))))Bind(k,true);
   else feedback.Text="Use a modifier with a letter or number, or a function key. Esc cancels.";
  }
  return true;
 }
 void SelectPage(int n){
  page=n;
  if(geometry!=null){geometry.Visible=false;shapeButton.Text="Shape +";undo.Visible=redo.Visible=randomize.Visible=n==2 || n==3;Transition(n);}
  heading.Text=n==5?"Settings":nav[n].Text;
  home.Visible=n==0;
  if(n==0){
   UpdateState();
   details.Text=s.art==null?"Arm "+s.length+" px   /   Gap "+s.gap+" px   /   Dot "+s.dot+" px":
    Path.GetExtension(path).TrimStart('.').ToUpperInvariant()+"   /   "+s.size+" px";
   ShowLibrary(true);
  }
    editor.Visible=n==2 || n==3;
  if(effects!=null){
   foreach(var c in basic)c.Visible=n!=3;
   effects.Visible=n==3;
   if(n==3)SyncEffects();
  }
  save.Visible=n==2 || n==3;library.Visible=n==1;settings.Visible=n==5;
  Listen(false);
  profilePage.Visible=n==4;
  if(n==4)ShowProfiles();
  if(tools!=null)tools.Visible=n==1;
  if(n==1)ShowLibrary();
  for(int j=0;j<nav.Length;j++){
   nav[j].BackColor=j==n?selectedColor:nav[j].Parent.BackColor;
   nav[j].ForeColor=j==n?mint:Theme.muted;
  }
 }
 PictureBox preview;
 Button toggle;
 Slider[] bars=new Slider[4];
 CheckBox edge;
 string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"crossAir","settings.txt");
 Color panel=Color.FromArgb(35,40,52), mint=Color.FromArgb(66,255,194);
 T Add<T>(T c,int x,int y,int w,int h,string t) where T:Control{
  c.Bounds=new Rectangle(x,y,w,h); if(!(c is NumericUpDown))c.Text=t; host.Controls.Add(c); if(host==editor)c.BackColor=Theme.card; return c;
 }
 Label Caption(string t,int x,int y,int w){
  var c=Add(new Label(),x,y,w,26,t); c.TextAlign=ContentAlignment.MiddleLeft; return c;
 }
 Button ActionButton(string t,int x,int y,int w,Action action){
  var b=Add(new SoftButton{Cursor=Cursors.Hand},x,y,w,38,t); b.FlatStyle=FlatStyle.Flat;
  b.FlatAppearance.BorderSize=0; b.BackColor=panel; b.Click+=delegate{action();}; return b;
 }
 void RefreshSight(){
  s.length=bars[0].Value;s.gap=bars[1].Value;s.width=bars[2].Value;s.dot=bars[3].Value;
  if(!restoring && s.art!=null)ClearArt();
  if(geometry!=null && geometry.Visible && !restoring)SyncGeometry();
  s.outline=edge.Checked;Redraw();
 }
 void SetValues(params int[] values){
  for(int i=0;i<4;i++) bars[i].Value=values[i];
  RefreshSight();
 }
 void Toggle(){
  if(layer.Visible) layer.Hide();else {layer.Show();PositionOverlay();layer.Render();}
  UpdateState();
  toggle.Text=layer.Visible?"Hide overlay":"Show overlay";
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312 && hotId!=0 && m.WParam.ToInt32()==hotId){
   if(listening)Listen(false);else Toggle();
  }
  base.WndProc(ref m);
 }
 Studio(string testFile=null){
  if(testFile!=null)file=testFile;
  Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); Text="crossAir"; Font=new Font("Segoe UI",10); BackColor=Color.FromArgb(18,21,29); ForeColor=Color.White;
  FormBorderStyle=FormBorderStyle.None; MaximizeBox=false; ClientSize=new Size(974,636);
  StartPosition=FormStartPosition.CenterScreen;
  layer=new Overlay(s);
  host=this;
  var rail=Add(new Panel(),0,0,190,636,"");rail.BackColor=Theme.card;
  heading=Caption("Customize",220,20,138);heading.Height=44;heading.Font=new Font("Segoe UI",18,FontStyle.Bold);
  toggle=ActionButton("Show overlay",725,24,136,Toggle);toggle.BackColor=mint;toggle.ForeColor=BackColor;
  hint=Caption("",220,601,680);hint.ForeColor=Theme.muted;
  save=ActionButton("Save to Library",590,24,130,SaveDialog);
  BuildHome();
  BuildProfiles();
  Add(library,220,90,726,490,"");
  host=Add(settings,220,90,726,200,"");
  Caption("Toggle overlay",24,18,320).ForeColor=mint;
  Caption("Use Ctrl, Alt or Shift with a letter or number, or press a function key.",24,50,680).ForeColor=Theme.muted;
  bind=ActionButton("",24,90,290,delegate{Listen(!listening);});
  ActionButton("Reset to default",328,90,165,delegate{Bind(defaultKey,true);});
  feedback=Caption("",24,144,680);feedback.ForeColor=mint;
  Deactivate+=delegate{if(listening)Listen(false);};
  host=rail;
  var title=Caption("crossAir",22,20,155);title.Font=new Font("Segoe UI",19,FontStyle.Bold);title.Height=44;title.ForeColor=mint;
  Caption("WORKSPACE",23,92,140).ForeColor=Theme.muted;
  string[] tabs={"Home","Library","Customize","Advanced","Profiles",""};
  string[] icons={"\uE80F","\uE8B7","\uE790","\uE9D9","\uE77B","\uE713"};

  for(int j=0;j<6;j++){
   int index=j;
   var item=(SoftButton)ActionButton(tabs[j],12,j==5?571:128+j*54,j==5?46:166,delegate{SelectPage(index);});
   item.icon=icons[j];item.Height=46;nav[j]=item;
  }
  nav[5].AccessibleName="Settings";
  new ToolTip().SetToolTip(nav[5],"Settings");
  Caption("v1.00",66,581,94).ForeColor=Theme.muted;
  editor.Bounds=new Rectangle(200,81,765,516);Controls.Add(editor);host=editor;
  SelectPage(2);
  Caption("Live preview",28,16,155).ForeColor=Theme.muted;
  Caption("Crosshair",404,16,190).ForeColor=Theme.muted;
  preview=Add(new PictureBox(),27,50,320,284,"");preview.BackColor=Color.FromArgb(20,25,35);
  preview.Paint+=delegate(object o,PaintEventArgs e){ PaintScene(e.Graphics);   s.Draw(e.Graphics,160,142);
  };
  ActionButton("Classic",28,348,100,delegate{s.shape=0;for(int a=0;a<4;a++)s.arms[a]=-1;SetValues(12,4,2,2);});
  ActionButton("Dot",138,348,100,delegate{s.shape=0;for(int a=0;a<4;a++)s.arms[a]=-1;SetValues(0,0,2,5);});
  ActionButton("Compact",248,348,100,delegate{s.shape=0;for(int a=0;a<4;a++)s.arms[a]=-1;SetValues(6,2,2,0);});
  string[] names={"Arm length","Center gap","Thickness","Center dot"};
  int[] max={40,24,12,16};
  for(int i=0;i<4;i++){
   int y=49+i*59;
   Caption(names[i],404,y,190);
   var value=Caption("",665,y,65);value.TextAlign=ContentAlignment.MiddleRight;value.ForeColor=mint;
   var bar=bars[i]=Add(new Slider(),398,y+25,340,30,"");
   bar.ForeColor=mint;bar.AccessibleName=names[i];bar.Maximum=max[i];bar.Minimum=i==2?1:0;
   value.Text=bar.Value+" px";
   bar.ValueChanged+=delegate{value.Text=bar.Value+" px";};
   bar.Scroll+=delegate{RefreshSight();};
  }
  edge=Add(new SwitchBox(),404,293,250,32,"Black outline");edge.Checked=true;
  edge.CheckedChanged+=delegate{RefreshSight();};
  int pos=406;
  foreach(Color color in new[]{mint,Color.White,Color.Cyan,Color.Yellow,Color.OrangeRed,Color.HotPink}){
   Color chosen=color;
   ActionButton("",pos,348,38,delegate{s.ink=chosen;RefreshSight();}).BackColor=color;pos+=57;
  }
  SetValues(12,4,2,2);
  try{
   if(File.Exists(file)){
    var v=File.ReadAllText(file).Split(',').Select(int.Parse).ToArray();
    if((v.Length==6 || Sight.Valid(v)) && Enumerable.Range(0,4).All(i=>v[i]>=bars[i].Minimum && v[i]<=bars[i].Maximum)){
     s.Extra(v);s.RestoreEffects(v);s.ink=Color.FromArgb(v[4]);edge.Checked=v[5]==1;SetValues(v);
    }
   }
  }catch(Exception){Text="crossAir - Could not load settings";}
  animation.Tick+=delegate{
   animation.Stop();frame=(frame+1)%count;
   s.art.SelectActiveFrame(FrameDimension.Time,frame);PaintCurrent();Schedule();
  };
  ActionButton("Import PNG / GIF",28,445,158,delegate{
   using(var dialog=new OpenFileDialog{Filter="Crosshair images|*.png;*.gif"}){
    if(dialog.ShowDialog(this)==DialogResult.OK)Import(dialog.FileName);
   }
  });
  ActionButton("Try GIF",196,445,90,delegate{Import(Path.Combine(Application.StartupPath,"MintPulse.gif"));});
  ActionButton("Reset",296,445,74,delegate{ClearArt();Redraw();});
  Caption("Size (px)",397,451,78);
  pixels=Add(new NumericUpDown(),477,451,68,28,"");
  pixels.ForeColor=Color.White;pixels.Minimum=4;pixels.Maximum=160;pixels.Value=s.size;
  pixels.ValueChanged+=delegate{s.size=(int)pixels.Value;Redraw();};
  status=Caption("Built-in",558,451,170);status.AutoEllipsis=true;status.ForeColor=mint;
  try{
   if(File.Exists(file+".image")){
    string[] saved=File.ReadAllLines(file+".image");
    pixels.Value=int.Parse(saved[0]);
    if(saved.Length>1 && File.Exists(saved[1]))Import(saved[1]);
   }
  }catch(Exception){status.Text="Built-in";}

  BuildEffects();SyncEffects();BuildGeometry();BuildCatalog();BuildShell(rail,title,testFile!=null);
  Shown+=delegate{
   try{if(File.Exists(file+".key"))shortcut=(Keys)int.Parse(File.ReadAllText(file+".key"));}catch(Exception){}
   Bind(shortcut,false);
  };
  FormClosed+=delegate{
   CloseShell();if(hotId!=0)UnregisterHotKey(Handle,hotId);layer.Dispose();string last=path;ClearArt();animation.Dispose();
   try{
    Directory.CreateDirectory(Path.GetDirectoryName(file));
    File.WriteAllLines(file+".image",new[]{s.size.ToString(),last});
    File.WriteAllText(file,Values());
   }catch(Exception ex){MessageBox.Show("Could not save settings. "+ex.Message);}
  };
 }
 [STAThread] static void Main(string[] args){
  SetProcessDPIAware(); Application.EnableVisualStyles();
  if(args.Length>0 && args[0]=="--test"){
   string temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
   try{
    using(var app=new Studio(Path.Combine(temp,"settings.txt"))){
     app.SelectPage(3);
     app.hex.Text="#FF486A";
     app.s.RestoreEffects(new[]{0,0,0,0,0,0,0,70,45,8});
     app.SyncEffects();
     if(app.s.ink.R!=255 || app.adjust[1].Value!=45)Environment.ExitCode=12;
     app.SaveEntry("Classic");
     app.s.RestoreEffects(new int[7]);
     if(app.s.opacity!=100 || app.s.glow!=0 || app.s.angle!=0)Environment.ExitCode=13;
     app.Import(Path.Combine(Application.StartupPath,"MintPulse.gif"));
     app.pixels.Value=93;
     app.SaveEntry("Mint Pulse");
     app.SelectPage(0);
     if(app.recent.Controls.Count!=2 || !app.details.Text.Contains("93 px"))Environment.ExitCode=11;
     app.SetValues(1,2,3,4);
     app.SelectPage(1);
     if(app.library.Controls.Count!=2)Environment.ExitCode=(8);
     foreach(Control row in app.library.Controls){
      string name=row.Controls[1].Text;
      string entry=Directory.GetFiles(app.folder,"*.txt").Single(f=>File.ReadAllLines(f)[0]==name);
      var lines=File.ReadAllLines(entry);
      app.LoadEntry(lines[1].Split(',').Select(int.Parse).ToArray(),lines[2]==""?"":Path.ChangeExtension(entry,lines[2]));
      if(app.Values()!=lines[1] || (name=="Mint Pulse")!=(app.s.art!=null && app.count>1))Environment.ExitCode=(9);
     }
     app.scene.SelectedIndex=2;
     app.SaveProfile("Practice");
     string profile=app.lastProfile;
     app.SelectPage(4);
     if(app.profiles.Controls.Count!=1 || app.library.Controls.Count!=2)Environment.ExitCode=14;
     app.scene.SelectedIndex=0;
     var snapshot=File.ReadAllLines(profile);
     app.SwitchProfile(profile,snapshot[1].Split(',').Select(int.Parse).ToArray(),app.ProfileImage(snapshot[3]),int.Parse(snapshot[2]));
     if(app.scene.SelectedIndex!=2 || app.Values()!=snapshot[1])Environment.ExitCode=15;
     app.scene.SelectedIndex=0;
     app.SaveProfile("Practice",profile);
     if(File.ReadAllLines(profile)[2]!="0")Environment.ExitCode=16;
     string original=Path.Combine(temp,"sample.gif");
     File.Copy(Path.Combine(Application.StartupPath,"MintPulse.gif"),original);
     app.Import(original);
     app.scene.SelectedIndex=1;
     app.SaveProfile("Sky");
     string gifMeta=app.lastProfile;
     File.Move(original,original+".moved");
     app.ClearArt();
     var gifSave=File.ReadAllLines(gifMeta);
     app.SwitchProfile(gifMeta,gifSave[1].Split(',').Select(int.Parse).ToArray(),app.ProfileImage(gifSave[3]),1);
     if(app.count<2 || app.s.art==null || app.path==original)Environment.ExitCode=17;
     app.ClearArt();
     app.scene.SelectedIndex=0;
     app.Remember();
     string before=app.Values();
     app.RandomDesign();string after=app.Values();
     app.Travel(-1);if(app.Values()!=before)Environment.ExitCode=18;
     app.Travel(1);if(app.Values()!=after)Environment.ExitCode=19;
     app.s.shape=3;app.s.arms[0]=23;app.s.speed=200;app.s.dx=24;
     string encoded=app.Values();
     app.Decode(Code(encoded,".gif",File.ReadAllBytes(Path.Combine(Application.StartupPath,"MintPulse.gif"))));
     if(app.count!=24 || app.s.art==null || app.Values()!=encoded)Environment.ExitCode=20;
     app.Decode(Code(before,"",null));
     app.toast.Visible=false;
     app.search.Text="Pulse";
     if(app.library.Controls.Count!=1)Environment.ExitCode=21;
     app.search.Clear();
     var favorite=Directory.GetFiles(app.folder,"*.txt")[0];
     File.WriteAllText(Star(favorite),"");
     app.order.SelectedIndex=2;
     if(app.library.Controls.Count!=1)Environment.ExitCode=22;
     app.order.SelectedIndex=0;
     if(args.Length>1 && args[1]=="--layout"){
      var savedShortcut=Keys.Control|Keys.Shift|Keys.F8;
      File.WriteAllText(app.file+".key",((int)savedShortcut).ToString());
      app.Show();Application.DoEvents();
      if(app.shortcut!=savedShortcut || app.hotId==0)Environment.ExitCode=29;
      foreach(int page in new[]{2,3,1,5,0,4}){
       app.SelectPage(page);Application.DoEvents();
       using(var shot=new Bitmap(app.Width,app.Height)){
        app.DrawToBitmap(shot,new Rectangle(Point.Empty,app.Size));shot.Save("layout"+page+".png",ImageFormat.Png);
       }
      }
      app.SelectPage(2);app.GeometryView(true);
      for(int mode=0;mode<3;mode++){
       if(mode==1){app.ApplyPalette(true,Color.FromArgb(66,255,194));}
       if(mode==2){app.grid=true;app.view.Text="List";app.SelectPage(1);}
       Application.DoEvents();
       using(var shot=new Bitmap(app.Width,app.Height)){
        app.DrawToBitmap(shot,new Rectangle(Point.Empty,app.Size));shot.Save("layout"+(6+mode)+".png",ImageFormat.Png);
       }
      }
      app.ApplyPalette(false,Color.FromArgb(66,255,194));
      app.s.dx=31;app.s.dy=-17;app.Toggle();
      var area=Screen.PrimaryScreen.Bounds;
      if(app.layer.Left+136!=area.Left+area.Width/2+31 || app.layer.Top+136!=area.Top+area.Height/2-17)Environment.ExitCode=23;
      app.Toggle();
      app.trayMode=true;app.WindowState=FormWindowState.Minimized;Application.DoEvents();
      if(app.Visible || !app.tray.Visible)Environment.ExitCode=24;
      app.RestoreWindow();Application.DoEvents();
      if(!app.Visible || app.tray.Visible)Environment.ExitCode=25;
      app.Listen(true);
      Message msg=new Message();
      app.ProcessCmdKey(ref msg,Keys.Control|Keys.Shift|Keys.F9);
      if(app.shortcut!=(Keys.Control|Keys.Shift|Keys.F9) || !File.Exists(app.file+".key"))Environment.ExitCode=10;
      app.Close();
     }else{app.CloseShell();app.animation.Dispose();app.layer.Dispose();}
    }
   }finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
   using(var editor=new Editor{BackColor=Color.FromArgb(18,21,29)})
   using(var button=new SoftButton{Text="Classic",Size=new Size(100,38),BackColor=Color.FromArgb(35,40,52)})
   using(var shot=new Bitmap(100,38)){
    editor.Controls.Add(button);
    button.DrawToBitmap(shot,button.ClientRectangle);
    foreach(int x in new[]{0,99})foreach(int y in new[]{0,37})
     if(shot.GetPixel(x,y).ToArgb()!=Theme.card.ToArgb())Environment.Exit(6);
    if(shot.GetPixel(10,19).ToArgb()!=button.BackColor.ToArgb())Environment.Exit(7);
   }
   using(var bmp=new Bitmap(160,160))using(var g=Graphics.FromImage(bmp)){
    var s=new Sight();s.Draw(g,80,80);
    if(bmp.GetPixel(80,80)!=s.ink || bmp.GetPixel(90,80)!=s.ink || bmp.GetPixel(82,80).A!=0) Environment.Exit(1);
    g.Clear(Color.Transparent);s.length=0;s.dot=5;s.Draw(g,80,80);
    if(bmp.GetPixel(90,80).A!=0 || bmp.GetPixel(80,80)!=s.ink) Environment.Exit(2);
    s=new Sight{shape=3,outline=false};
    g.Clear(Color.Transparent);s.Draw(g,80,80);
    if(bmp.GetPixel(80,70).A!=0 || bmp.GetPixel(80,90).A==0)Environment.ExitCode=26;
    s.shape=0;s.arms[0]=0;
    g.Clear(Color.Transparent);s.Draw(g,80,80);
    if(bmp.GetPixel(70,80).A!=0 || bmp.GetPixel(90,80).A==0)Environment.ExitCode=27;
    for(int shape=1;shape<=2;shape++){
     s.shape=shape;g.Clear(Color.Transparent);s.Draw(g,80,80);
     if(bmp.GetPixel(96,80).A==0 || (bmp.GetPixel(95,95).A!=0)!=(shape==2))Environment.ExitCode=28;
    }
    using(var gif=Image.FromFile(Path.Combine(Application.StartupPath,"MintPulse.gif"))){
     s.art=gif;s.size=gif.Width;
     var hashes=new System.Collections.Generic.HashSet<int>();
     for(int f=0;f<gif.GetFrameCount(FrameDimension.Time);f++){
      gif.SelectActiveFrame(FrameDimension.Time,f);
      g.Clear(Color.Transparent);s.Draw(g,80,80);
      if(bmp.GetPixel(80-gif.Width/2,80-gif.Height/2).A!=0)Environment.Exit(3);
      int hash=0;
      for(int x=0;x<160;x++)for(int y=0;y<160;y++)hash=unchecked(hash*31+bmp.GetPixel(x,y).ToArgb());
      hashes.Add(hash);
     }
     if(gif.GetFrameCount(FrameDimension.Time)!=24 || hashes.Count<8)Environment.Exit(4);
    }
    using(var png=new Bitmap(4,4))using(var stream=new MemoryStream()){
     png.SetPixel(2,2,Color.FromArgb(128,255,0,255));png.Save(stream,ImageFormat.Png);stream.Position=0;
     using(var decoded=Image.FromStream(stream)){
      s.art=decoded;s.size=4;g.Clear(Color.Transparent);s.Draw(g,80,80);
      if(bmp.GetPixel(80,80).A!=128 || bmp.GetPixel(79,79).A!=0)Environment.Exit(5);
     }
    }
   }
   return;
  }
  Application.Run(new Studio());
 }
}













