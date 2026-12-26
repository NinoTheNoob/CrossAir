using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

class SwitchBox:CheckBox {
 Timer motion=new Timer{Interval=15};
 int x;
 public SwitchBox(){
  Cursor=Cursors.Hand;DoubleBuffered=true;
  CheckedChanged+=delegate{if(!Visible)x=Checked?18:0;else motion.Start();Invalidate();};
  motion.Tick+=delegate{x+=Checked?3:-3;x=Math.Max(0,Math.Min(18,x));if(x==(Checked?18:0))motion.Stop();Invalidate();};
 }
 protected override void Dispose(bool disposing){if(disposing)motion.Dispose();base.Dispose(disposing);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
  Theme.Box(g,Checked?Studio.accent:Color.SlateGray,1,Height/2-10,40,20,10);
  g.FillEllipse(Brushes.White,4+x,Height/2-7,14,14);
  TextRenderer.DrawText(g,Text,Font,new Rectangle(49,0,Width-49,Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
  if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
 }
}

partial class Studio {
 public static Color accent=Color.FromArgb(66,255,194);
 Color selectedColor=Color.FromArgb(30,63,62);
 int fps=60;
 string display="";
 bool light,trayMode,testing;
 Timer rgbTimer=new Timer(),toastTimer=new Timer{Interval=2600},slide=new Timer{Interval=15};
 NotifyIcon tray;
 Label toast;
 Control sliding;
 int baseX;
 const string runKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 void PositionOverlay(){
  if(!layer.Visible)return;
  var target=Screen.AllScreens.FirstOrDefault(m=>m.DeviceName==display)??Screen.PrimaryScreen;
  var b=target.Bounds;
  var p=new Point(b.Left+b.Width/2-136+s.dx,b.Top+b.Height/2-136+s.dy);
  if(layer.Location!=p)layer.Location=p;
 }
 void Notice(string text){
  toast.Text=text;toast.Visible=true;toast.BringToFront();toastTimer.Stop();toastTimer.Start();
 }
 void Transition(int n){
  if(sliding!=null){slide.Stop();sliding.Left=baseX;}
  if(testing || !Visible)return;
  sliding=new Control[]{home,library,editor,editor,profilePage,settings}[n];
  baseX=sliding.Left;sliding.Left+=18;slide.Start();
 }
 void RestoreWindow(){
  Show();WindowState=FormWindowState.Normal;Activate();
  if(tray!=null)tray.Visible=false;
 }
 void DragWindow(Control surface){
  Point origin=Point.Empty;
  surface.MouseDown+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left){origin=new Point(Cursor.Position.X-Left,Cursor.Position.Y-Top);surface.Capture=true;}};
  surface.MouseMove+=delegate(object o,MouseEventArgs e){if(surface.Capture && e.Button==MouseButtons.Left)Location=new Point(Cursor.Position.X-origin.X,Cursor.Position.Y-origin.Y);};
 }
 void ApplyPalette(bool bright,Color color){
  Color oldCard=Theme.card,oldMuted=Theme.muted,oldPanel=panel,oldMint=mint,oldBg=BackColor,oldFg=ForeColor,oldSelected=selectedColor;
  light=bright;
  Theme.card=light?Color.White:Color.FromArgb(27,32,43);
  Theme.muted=light?Color.FromArgb(78,92,113):Color.FromArgb(160,172,192);
  panel=light?Color.FromArgb(225,232,244):Color.FromArgb(35,40,52);
  Color bg=light?Color.FromArgb(240,244,251):Color.FromArgb(18,21,29),fg=light?Color.FromArgb(24,33,50):Color.White;
  accent=color;mint=color;
  if(light && color.GetBrightness()>.4)mint=Color.FromArgb(color.R*2/5,color.G*2/5,color.B*2/5);
  if(!light && color.GetBrightness()<.36)mint=ControlPaint.Light(color,.55f);
  selectedColor=Color.FromArgb((Theme.card.R*5+mint.R)/6,(Theme.card.G*5+mint.G)/6,(Theme.card.B*5+mint.B)/6);
  Action<Control> update=null;
  update=delegate(Control c){
   foreach(Control child in c.Controls)update(child);
   if(c==pick || (c is SoftButton && c.Text=="" && ((SoftButton)c).icon==""))return;
   var b=c.BackColor;var f=c.ForeColor;
   if(b==oldCard)c.BackColor=Theme.card;
   else if(b==oldPanel)c.BackColor=panel;
   else if(b==oldBg)c.BackColor=bg;
   else if(b==oldSelected)c.BackColor=selectedColor;
   if(f==oldMuted)c.ForeColor=Theme.muted;
   else if(f==oldMint)c.ForeColor=mint;
   else if(f==oldFg)c.ForeColor=fg;
  };
  update(this);BackColor=bg;ForeColor=fg;
  toggle.BackColor=color;toggle.ForeColor=color.GetBrightness()>.5?Color.Black:Color.White;
  toast.BackColor=panel;toast.ForeColor=mint;hex.ForeColor=fg;
  Invalidate(true);
 }
 void BuildShell(Panel rail,Label title,bool test){
  testing=test;DoubleBuffered=true;
  using(var corners=new GraphicsPath()){
   corners.AddArc(0,0,32,32,180,90);corners.AddArc(Width-32,0,32,32,270,90);
   corners.AddArc(Width-32,Height-32,32,32,0,90);corners.AddArc(0,Height-32,32,32,90,90);
   corners.CloseFigure();Region=new Region(corners);
  }
  host=rail;title.Left=59;title.Width=130;
  var logo=Add(new PictureBox{Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom},18,26,34,34,"");
  DragWindow(this);DragWindow(heading);DragWindow(title);DragWindow(rail);DragWindow(logo);
  host=this;
  ActionButton("−",872,24,38,delegate{WindowState=FormWindowState.Minimized;}).AccessibleName="Minimize";
  ActionButton("×",916,24,38,Close).AccessibleName="Close";
  toast=Caption("",218,599,730);toast.TextAlign=ContentAlignment.MiddleCenter;toast.Visible=false;
  toastTimer.Tick+=delegate{toastTimer.Stop();toast.Visible=false;};
  slide.Tick+=delegate{sliding.Left=Math.Max(baseX,sliding.Left-Math.Max(1,(sliding.Left-baseX)/3));if(sliding.Left==baseX)slide.Stop();};
  bool startup=false;
  if(!test){
   try{
    using(var key=Registry.CurrentUser.OpenSubKey(runKey))startup=key!=null && (string)key.GetValue("crossAir")==StartupCommand();
   }catch(Exception){}
  }
  if(!test || Environment.GetCommandLineArgs().Contains("--layout")){
   tray=new NotifyIcon{Icon=Icon,Text="crossAir",ContextMenuStrip=new ContextMenuStrip()};
   tray.DoubleClick+=delegate{RestoreWindow();};
   tray.ContextMenuStrip.Items.Add("Open crossAir",null,delegate{RestoreWindow();});
   tray.ContextMenuStrip.Items.Add("Toggle overlay",null,delegate{Toggle();});
   tray.ContextMenuStrip.Items.Add("Exit",null,delegate{Close();});
   Resize+=delegate{if(trayMode && WindowState==FormWindowState.Minimized){tray.Visible=true;Hide();}};
  }
  Color chosen=accent;
  try{
   if(File.Exists(file+".ui")){
    var v=File.ReadAllLines(file+".ui");
    display=v[0];trayMode=v[1]=="1";light=v[2]=="1";chosen=Color.FromArgb(int.Parse(v[3]));
    fps=Math.Max(10,Math.Min(120,int.Parse(v[4])));
   }
  }catch(Exception){Notice("Some preferences could not be restored.");}
  host=settings;settings.Height=485;
  Caption("Windows",24,180,250).ForeColor=mint;
  var run=Add(new SwitchBox{Checked=startup},24,214,310,36,"Launch with Windows");
  var minimize=Add(new SwitchBox{Checked=trayMode},361,214,320,36,"Minimize to tray");
  run.Click+=delegate{
   if(test)return;
   try{
    using(var key=Registry.CurrentUser.CreateSubKey(runKey)){
     if(run.Checked)key.SetValue("crossAir",StartupCommand());else key.DeleteValue("crossAir",false);
    }
    Notice(run.Checked?"Launch at sign-in enabled":"Launch at sign-in disabled");
   }catch(Exception ex){run.Checked=!run.Checked;MessageBox.Show(ex.Message,"Startup preference");}
  };
  minimize.CheckedChanged+=delegate{trayMode=minimize.Checked;};
  Caption("Overlay display",24,266,280).ForeColor=mint;
  var displays=Add(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},24,302,306,30,"");
  var screens=Screen.AllScreens;
  foreach(var screen in screens)displays.Items.Add(screen.DeviceName.Split('\\').Last()+"   "+screen.Bounds.Width+" × "+screen.Bounds.Height+(screen.Primary?"   Primary":""));
  int idx=Array.FindIndex(screens,m=>m.DeviceName==display);
  displays.SelectedIndex=idx<0?Array.FindIndex(screens,m=>m.Primary):idx;
  displays.SelectedIndexChanged+=delegate{display=screens[displays.SelectedIndex].DeviceName;PaintCurrent();Notice("Overlay display updated");};
  Caption("Animation limit (FPS)",361,266,280).ForeColor=mint;
  var limit=Add(new NumericUpDown{Minimum=10,Maximum=120,Value=fps},361,302,140,30,"");
  limit.BackColor=panel;limit.ForeColor=ForeColor;
  limit.ValueChanged+=delegate{fps=(int)limit.Value;UpdateRate();};
  Caption("Appearance",24,358,200).ForeColor=mint;
  var mode=Add(new SwitchBox{Checked=light},24,396,220,38,"Light theme");
  mode.CheckedChanged+=delegate{ApplyPalette(mode.Checked,accent);};
  ActionButton("Accent color",361,395,164,delegate{
   using(var picker=new ColorDialog{FullOpen=true,Color=accent})if(picker.ShowDialog(this)==DialogResult.OK)ApplyPalette(light,picker.Color);
  });
  ActionButton("Reset color",540,395,150,delegate{ApplyPalette(light,Color.FromArgb(66,255,194));});
  host=editor;ApplyPalette(light,chosen);
  rgbTimer.Tick+=delegate{if(s.rainbow && !animation.Enabled)PaintCurrent();};
  UpdateRate();if(!test && s.rainbow)rgbTimer.Start();
 }
 string StartupCommand(){return "\""+Application.ExecutablePath+"\"";}
 void UpdateRate(){rgbTimer.Interval=(1000+fps-1)/fps;if(animation.Enabled)Schedule();}
 void CloseShell(){
  slide.Dispose();toastTimer.Dispose();rgbTimer.Dispose();
  if(tray!=null){tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Dispose();}
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(file));
   File.WriteAllLines(file+".ui",new[]{display,trayMode?"1":"0",light?"1":"0",accent.ToArgb().ToString(),fps.ToString()});
  }catch(Exception ex){MessageBox.Show(ex.Message,"Preferences");}
 }
}

