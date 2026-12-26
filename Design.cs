using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Sight {
 public int shape,dx,dy,speed=100;
 public bool rainbow;
 public int[] arms={-1,-1,-1,-1};
 public int Arm(int i){return arms[i]<0?length:arms[i];}
 public int Extent{get{return Math.Max(length,arms.Max())+gap+width+2;}}
 public Color PaintColor{get{
  if(!rainbow)return ink;
  double t=DateTime.UtcNow.TimeOfDay.TotalSeconds*Math.PI/2;
  return Color.FromArgb((int)(128+127*Math.Sin(t)),(int)(128+127*Math.Sin(t+2.094)),(int)(128+127*Math.Sin(t+4.189)));
 }}
 public void Extra(int[] v){
  bool full=v.Length==19;
  shape=full?v[10]:0;
  for(int i=0;i<4;i++)arms[i]=full?v[11+i]:-1;
  rainbow=full && v[15]==1; speed=full?v[16]:100;
  dx=full?v[17]:0;dy=full?v[18]:0;
 }
 public static bool Valid(int[] v){
  if(v.Length!=19)return v.Length==7 || v.Length==10;
  int[] min={0,-1,-1,-1,-1,0,10,-8192,-8192},max={3,40,40,40,40,1,400,8192,8192};
  for(int i=0;i<9;i++)if(v[i+10]<min[i] || v[i+10]>max[i])return false;
  return true;
 }
 void Ring(Graphics g,int x,int y){
  int radius=Math.Max(1,length+gap);
  var rect=new Rectangle(x-radius,y-radius,radius*2,radius*2);
  var old=g.SmoothingMode;
  if(shape==1)g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  for(int pass=outline?1:0;pass>=0;pass--){
   using(var pen=new Pen(pass==1?Color.Black:PaintColor,width+2*pass))
   using(var brush=new SolidBrush(pen.Color)){
    if(shape==1)g.DrawEllipse(pen,rect);else g.DrawRectangle(pen,rect);
    if(dot>0)g.FillRectangle(brush,x-dot/2-pass,y-dot/2-pass,dot+pass*2,dot+pass*2);
   }
  }
  g.SmoothingMode=old;
 }
}

partial class Studio {
 Panel geometry;
 Button shapeButton,undo,redo,randomize;
 int page=2;
 Random dice=new Random();
 bool syncing,tracking;
 ComboBox formChoice;
 NumericUpDown[] inputs=new NumericUpDown[7];
 CheckBox spectrum;
 class Record {public string values,path;}
 List<Record> history=new List<Record>();
 int cursor=-1;
 Control lastDrag;
 void Remember(){
  if(!tracking || restoring || syncing)return;
  string values=Values();
  if(cursor>=0 && history[cursor].values==values && history[cursor].path==path)return;
  if(cursor+1<history.Count)history.RemoveRange(cursor+1,history.Count-cursor-1);
  Control drag=bars.Cast<Control>().Concat(adjust).FirstOrDefault(c=>c.Capture);
  if(drag!=null && lastDrag==drag && cursor>0){history.RemoveAt(cursor--);}
  lastDrag=drag;
  history.Add(new Record{values=values,path=path});
  if(history.Count>80)history.RemoveAt(0);
  cursor=history.Count-1;
  HistoryButtons();
 }
 void HistoryButtons(){undo.Enabled=cursor>0;redo.Enabled=cursor+1<history.Count;}
 void Travel(int direction){
  int target=cursor+direction;
  if(target<0 || target>=history.Count)return;
  var item=history[target];
  if(item.path!="" && !File.Exists(item.path)){Notice("The original image is no longer available.");return;}
  tracking=false;
  try{
   LoadEntry(item.values.Split(',').Select(int.Parse).ToArray(),item.path);
   if(path==item.path)cursor=target;
   SyncGeometry();SyncEffects();HistoryButtons();
  }finally{tracking=true;rgbTimer.Enabled=!testing && s.rainbow;}
 }
 void SyncGeometry(){
  if(geometry==null)return;
  syncing=true;
  try{
   formChoice.SelectedIndex=s.shape;
   for(int i=0;i<4;i++){
    inputs[i].Value=s.arms[i];
    inputs[i].Enabled=s.shape==0 || (s.shape==3 && i!=2);
   }
   inputs[4].Value=s.speed;inputs[5].Value=s.dx;inputs[6].Value=s.dy;spectrum.Checked=s.rainbow;
  }finally{syncing=false;}
 }
 void GeometryView(bool open){
  foreach(var c in basic)c.Visible=!open && page==2;
  effects.Visible=!open && page==3;
  geometry.Visible=open;shapeButton.Text=open?"Back":"Shape +";
  if(open)SyncGeometry();else if(page==3)SyncEffects();
 }
 void RandomDesign(){
  tracking=false;
  try{
   s.Extra(new int[0]);s.shape=dice.Next(4);s.ink=Color.FromArgb(dice.Next(70,256),dice.Next(90,256),dice.Next(90,256));
   s.opacity=100;s.angle=dice.Next(4)*15;s.glow=dice.Next(10);
   SetValues(dice.Next(4,21),dice.Next(2,9),dice.Next(1,6),dice.Next(0,6));
   SyncGeometry();SyncEffects();
  }finally{tracking=true;rgbTimer.Enabled=!testing && s.rainbow;}
  Remember();
 }
 void BuildGeometry(){
  host=this;
  undo=ActionButton("Undo",360,24,64,delegate{Travel(-1);});
  redo=ActionButton("Redo",428,24,64,delegate{Travel(1);});
  randomize=ActionButton("Random",496,24,90,RandomDesign);
  host=editor;
  geometry=Add(new Panel(),398,14,340,380,"");host=geometry;
  Caption("Shape",6,4,84);
  formChoice=Add(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},118,5,212,26,"");
  formChoice.Items.AddRange(new object[]{"Cross","Circle","Square","T shape"});
  formChoice.SelectedIndexChanged+=delegate{if(!syncing){s.shape=formChoice.SelectedIndex;SyncGeometry();if(s.art!=null)ClearArt();Redraw();}};
  Caption("Arm length     −1 follows the main slider",6,44,330).ForeColor=Theme.muted;
  string[] names={"Left","Right","Top","Bottom","GIF speed (%)","X offset","Y offset"};
  for(int i=0;i<7;i++){
   int k=i,x=i<4?6+i%2*170:i==4?6:(i-5)*170+6,y=i<4?80+i/2*40:i==4?178:260;
   Caption(names[i],x,y,i==4?180:82);
   var field=inputs[i]=Add(new NumericUpDown(),x+(i==4?201:82),y,i==4?120:75,28,"");
   field.AccessibleName=names[i];field.BackColor=panel;field.ForeColor=ForeColor;
   field.Maximum=i<4?40:i==4?400:8192;field.Minimum=i<4?-1:i==4?10:-8192;
   field.ValueChanged+=delegate{
    if(syncing)return;
    int val=(int)field.Value;
    if(k<4)s.arms[k]=val;else if(k==4){s.speed=val;if(animation.Enabled)Schedule();}
    else if(k==5)s.dx=val;else s.dy=val;
    Redraw();
   };
  }
  Caption("Overlay position from screen center",6,224,330).ForeColor=Theme.muted;
  spectrum=Add(new SwitchBox(),6,317,178,38,"Rainbow RGB");
  spectrum.CheckedChanged+=delegate{if(!syncing){s.rainbow=spectrum.Checked;Redraw();}};
  ActionButton("Reset panel",190,317,140,delegate{s.Extra(new int[0]);SyncGeometry();Redraw();});
  host=editor;
  shapeButton=ActionButton("Shape +",632,445,96,delegate{GeometryView(!geometry.Visible);});
  foreach(var slider in bars.Concat(adjust))slider.MouseUp+=delegate{lastDrag=null;};
  status.Width=70;
  GeometryView(false);tracking=true;Remember();
 }
}
