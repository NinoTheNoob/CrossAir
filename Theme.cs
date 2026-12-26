using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Theme {
 public static Color card=Color.FromArgb(27,32,43), muted=Color.FromArgb(160,172,192);
 public static void Box(Graphics g,Color color,int x,int y,int w,int h,int radius){
  using(var path=new GraphicsPath())
  using(var brush=new SolidBrush(color)){
   int d=radius*2;
   path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
   path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
   path.CloseFigure();g.FillPath(brush,path);
  }
 }
}
class SoftButton:Button {
 public string icon="";
 bool hover;
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  // The editor paints cards above its window background.
  g.Clear(Parent is Editor ? Theme.card : Parent.BackColor);
  bool swatch=Text=="" && icon=="";
  Theme.Box(g,hover && !swatch?ControlPaint.Light(BackColor,.18f):BackColor,1,1,Width-2,Height-2,swatch?17:11);
  Color fg=Enabled?ForeColor:Color.FromArgb(112,123,144);
  if(icon!="")using(var font=new Font("Segoe MDL2 Assets",13))
   TextRenderer.DrawText(g,icon,font,new Rectangle(0,0,46,Height),fg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
  TextRenderer.DrawText(g,Text,Font,icon==""?ClientRectangle:new Rectangle(45,0,Width-45,Height),fg,TextFormatFlags.VerticalCenter|(icon==""?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
  if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-5,-5));
 }
}
class Slider:Control {
 public int Minimum,Maximum;
 int current;
 public event EventHandler ValueChanged,Scroll;
 public Slider(){DoubleBuffered=true;Cursor=Cursors.Hand;TabStop=true;}
 public int Value{get{return current;}set{
  current=Math.Max(Minimum,Math.Min(Maximum,value));Invalidate();
  if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);
 }}
 void Change(int v){Value=v;if(Scroll!=null)Scroll(this,EventArgs.Empty);}
 protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){
  if(e.KeyCode==Keys.Left || e.KeyCode==Keys.Right)Change(Value+(e.KeyCode==Keys.Left?-1:1));
 }
 void Drag(int x){Change(Minimum+(int)Math.Round((x-9.0)*(Maximum-Minimum)/(Width-18)));}
 protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Focus();Capture=true;Drag(e.X);}}
 protected override void OnMouseMove(MouseEventArgs e){if(Capture && e.Button==MouseButtons.Left)Drag(e.X);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  int x=9+(Width-18)*(Value-Minimum)/Math.Max(1,Maximum-Minimum);
  Theme.Box(g,Color.FromArgb(57,66,85),7,12,Width-14,6,3);
  if(x>12)Theme.Box(g,ForeColor,7,12,x-6,6,3);
  using(var b=new SolidBrush(ForeColor))g.FillEllipse(b,x-7,8,14,14);
  if(Focused)g.DrawEllipse(Pens.White,x-9,6,18,18);
 }
}
class Editor:Panel {
 public Editor(){DoubleBuffered=true;}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  Theme.Box(g,Theme.card,8,3,358,400,20);
  Theme.Box(g,Theme.card,382,3,372,400,20);
  Theme.Box(g,Theme.card,8,419,746,90,20);
 }
}
