using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Linq;
using System.Runtime.InteropServices;

partial class Sight {
 public int angle, glow, opacity=100;
 public void RestoreEffects(int[] v){
  opacity=v.Length>=10?Math.Max(0,Math.Min(100,v[7])):100;
  angle=v.Length>=10?Math.Max(0,Math.Min(360,v[8])):0;
  glow=v.Length>=10?Math.Max(0,Math.Min(16,v[9])):0;
 }
 // Blur alpha in two dimensions, transposing after each pass.
 static void Blur(int[] src,int[] dst,int n,int radius){
  for(int y=0;y<n;y++){
   int sum=0;
   for(int x=-radius;x<n;x++){
    if(x+radius<n)sum+=src[y*n+x+radius];
    if(x>radius)sum-=src[y*n+x-radius-1];
    if(x>=0)dst[x*n+y]=sum/(2*radius+1);
   }
  }
 }
 public void Draw(Graphics g,int x,int y){
  if(opacity==0)return;
  if(angle%360==0 && glow==0 && opacity==100){Raw(g,x,y);return;}
  int r=art==null?Math.Max(12,Extent*3/2):(int)Math.Ceiling(size*.708)+2;
  r+=glow+2;
  int n=r*2;
  using(var bmp=new Bitmap(n,n,PixelFormat.Format32bppArgb)){
   using(var canvas=Graphics.FromImage(bmp)){
    canvas.TranslateTransform(r,r);
    canvas.RotateTransform(angle);
    if(angle%90!=0)canvas.SmoothingMode=SmoothingMode.AntiAlias;
    Raw(canvas,0,0);
   }
   if(glow>0){
    var rect=new Rectangle(0,0,n,n);
    var data=bmp.LockBits(rect,ImageLockMode.ReadOnly,bmp.PixelFormat);
    int[] mask=new int[n*n],tmp=new int[n*n];
    Marshal.Copy(data.Scan0,mask,0,mask.Length);bmp.UnlockBits(data);
    for(int i=0;i<mask.Length;i++)mask[i]=(int)((uint)mask[i]>>24);
    for(int pass=0;pass<2;pass++){
     int radius=(glow+1)/2;
     Blur(mask,tmp,n,radius);Blur(tmp,mask,n,radius);
    }
    int tint=PaintColor.ToArgb();for(int i=0;i<mask.Length;i++)mask[i]=(Math.Min(230,mask[i]*2)<<24)|(tint&0xffffff);
    using(var halo=new Bitmap(n,n,bmp.PixelFormat)){
     data=halo.LockBits(rect,ImageLockMode.WriteOnly,bmp.PixelFormat);
     Marshal.Copy(mask,0,data.Scan0,mask.Length);halo.UnlockBits(data);
     using(var canvas=Graphics.FromImage(halo))canvas.DrawImageUnscaled(bmp,0,0);
     Composite(g,halo,x-r,y-r);
    }
   }else Composite(g,bmp,x-r,y-r);
  }
 }
 void Composite(Graphics g,Bitmap b,int x,int y){
  using(var attr=new ImageAttributes()){
   attr.SetColorMatrix(new ColorMatrix{Matrix33=opacity/100f});
   g.DrawImage(b,new Rectangle(x,y,b.Width,b.Height),0,0,b.Width,b.Height,GraphicsUnit.Pixel,attr);
  }
 }
}

partial class Studio {
 Panel effects;
 Control[] basic;
 Button pick;
 TextBox hex;
 Slider[] adjust=new Slider[3];
 ComboBox scene;
 void SyncEffects(){
  pick.BackColor=s.ink;
  pick.ForeColor=s.ink.GetBrightness()>.53?Color.Black:Color.White;
  hex.Text="#"+(s.ink.ToArgb()&0xffffff).ToString("X6");
  hex.ForeColor=ForeColor;
  adjust[0].Value=s.opacity;adjust[1].Value=s.angle;adjust[2].Value=s.glow;
 }
 void BuildEffects(){
  scene=Add(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},193,16,154,26,"");
  scene.ForeColor=Color.White;scene.BackColor=panel;scene.AccessibleName="Preview background";
  scene.Items.AddRange(new object[]{"Dark grid","Sky","Grass","Snow","Indoor"});
  scene.SelectedIndex=0;
  scene.SelectedIndexChanged+=delegate{preview.Invalidate();};
  basic=editor.Controls.Cast<Control>().Where(c=>c.Left>=380 && c.Top<400).ToArray();
  effects=Add(new Panel(),398,14,340,380,"");host=effects;
  Caption("Crosshair and glow color",6,0,322).ForeColor=Theme.muted;
  pick=ActionButton("Pick color",6,37,148,delegate{
   using(var dialog=new ColorDialog{FullOpen=true,Color=s.ink}){
    if(dialog.ShowDialog(this)==DialogResult.OK){s.ink=dialog.Color;SyncEffects();Redraw();}
   }
  });
  Caption("HEX",166,43,44).ForeColor=Theme.muted;
  hex=Add(new TextBox{MaxLength=7,BorderStyle=BorderStyle.FixedSingle},216,44,114,26,"");
  hex.BackColor=panel;hex.AccessibleName="Hex color";
  hex.TextChanged+=delegate{
   int rgb;string code=hex.Text.StartsWith("#")?hex.Text.Substring(1):hex.Text;
   if(code.Length!=6 || !int.TryParse(code,System.Globalization.NumberStyles.AllowHexSpecifier,null,out rgb)){
    hex.ForeColor=Color.Salmon;return;
   }
   hex.ForeColor=ForeColor;s.ink=Color.FromArgb(rgb|unchecked((int)0xff000000));
   pick.BackColor=s.ink;pick.ForeColor=s.ink.GetBrightness()>.53?Color.Black:Color.White;Redraw();
  };
  hex.Leave+=delegate{SyncEffects();};
  string[] names={"Opacity","Rotation","Glow radius"},units={"%","°"," px"};
  for(int i=0;i<3;i++){
   int k=i,y=91+i*64;
   Caption(names[i],6,y,180);
   var label=Caption("",232,y,98);label.TextAlign=ContentAlignment.MiddleRight;label.ForeColor=mint;
   var bar=adjust[i]=Add(new Slider{Maximum=new[]{100,360,16}[i],AccessibleName=names[i]},0,y+26,340,30,"");
   bar.ForeColor=mint;
   bar.ValueChanged+=delegate{label.Text=bar.Value+units[k];};
   bar.Scroll+=delegate{s.opacity=adjust[0].Value;s.angle=adjust[1].Value;s.glow=adjust[2].Value;Redraw();};
  }
  Caption("Images keep their original colors.",6,281,332).ForeColor=Theme.muted;
  ActionButton("Reset effects",6,324,158,delegate{s.RestoreEffects(new int[0]);SyncEffects();Redraw();});
  ActionButton("Edit shape",172,324,158,delegate{GeometryView(true);});
  host=editor;effects.Visible=false;
 }
 void PaintScene(Graphics g){
  int mode=scene.SelectedIndex;
  if(mode==0){
   using(var pen=new Pen(Color.FromArgb(45,52,66))){
    for(int i=-5;i<=5;i++){
     g.DrawLine(pen,160+i*32,0,160+i*32,284);
     g.DrawLine(pen,0,142+i*32,320,142+i*32);
    }
    g.DrawEllipse(pen,62,44,196,196);
   }
   return;
  }
  var random=new Random(42);
  Color[] top={Color.Black,Color.SteelBlue,Color.DarkOliveGreen,Color.LightSteelBlue,Color.FromArgb(42,40,52)};
  Color[] bottom={Color.Black,Color.LightCyan,Color.YellowGreen,Color.White,Color.FromArgb(156,122,98)};
  using(var bg=new LinearGradientBrush(new Rectangle(0,0,320,284),top[mode],bottom[mode],90f))g.FillRectangle(bg,0,0,320,284);
  if(mode==1){
   using(var cloud=new SolidBrush(Color.FromArgb(36,Color.White)))
    for(int i=0;i<40;i++)g.FillEllipse(cloud,random.Next(-100,320),random.Next(30,210),120,27);
  }else if(mode==2){
   using(var p=new Pen(Color.FromArgb(75,Color.DarkGreen)))
    for(int i=0;i<4000;i++){
     int x=random.Next(320),y=random.Next(300);
     g.DrawLine(p,x,y,x+random.Next(-6,7),y-random.Next(3,18));
    }
  }else if(mode==3){
   g.FillEllipse(Brushes.AliceBlue,-120,70,480,400);
   g.FillEllipse(Brushes.White,60,117,470,380);
   for(int i=0;i<180;i++)g.FillEllipse(Brushes.White,random.Next(320),random.Next(250),3,3);
  }else{
   g.FillRectangle(Brushes.DimGray,62,55,196,161);
   g.FillRectangle(Brushes.DarkSlateGray,110,93,100,123);
   g.FillRectangle(Brushes.LemonChiffon,115,62,90,6);
   for(int i=-2;i<=2;i++)g.DrawLine(Pens.DimGray,160+i*48,216,160+i*108,284);
  }
 }
}
