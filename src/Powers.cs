using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;

partial class Board {
 public static readonly int[] Unlock={10,20,50,500,900,1400};
 public static readonly int[] Order={1,3,2,4,6,5};
 public static int Lesson(int level){
  int index=Array.IndexOf(Unlock,level);
  return index<0?0:Order[index];
 }
 public static int Tier(int level){return Unlock.Count(n=>n<=level);}
 static class Limits {
  internal static readonly byte[] Data=Read();
  static byte[] Read(){
   using(var input=typeof(Board).Assembly.GetManifestResourceStream("Limits"))
   using(var reader=new System.IO.BinaryReader(input))return reader.ReadBytes(33500);
  }
 }
 public static int LimitIndex(int mode,int id,int powers){
  return mode==0?id-1:2000+((mode-1)*1500+id-1)*7+powers;
 }
 public static int Required(int mode,int id,int powers){
  return powers==0?0:Limits.Data[LimitIndex(mode,id,powers)];
 }
 int mapId,mapMode;
 int baseGoal;
 public int tier;
 public void Equip(int last,bool calibrate=false){
  tier=last;
  goal=last==0?0:calibrate?baseGoal:Required(mapMode,mapId,last);
  foreach(var q in a){q.power=0;q.special=last>0&&q.orangeSlot;}
  // Distribuição estável, sem alterar as saídas iniciais ou os IDs dos mapas.
  for(int p=2;p<=6;p++){
   if(Array.IndexOf(Order,p)>=last)continue;
   int middle=a.Count*(p==5?27:p==2?68:p==3?45:53)/100;
   for(int offset=0;offset<a.Count;offset++){
    int i=middle+(offset%2==0?offset/2:-(offset+1)/2);
    if(i<0||i>=a.Count)continue;
    var q=a[i];if(q.special||q.power!=0||Block(q)==0)continue;
    q.power=p;
    // Preserve o posicionamento dos mapas salvos antes da seleção manual.
    if(p==4?LegacyPlacement(q):Hit(q,false)>0)break;
    q.power=0;
   }
  }
 }
 bool LegacyPlacement(Arrow q){
  var seen=new HashSet<Arrow>();
  for(int j=Step(q.p[0],q.d);j>=0;j=Step(j,q.d)){
   Arrow t=grid[j];
   if(t.special||t.power!=0||seen.Add(t)&&seen.Count>3)return true;
  }
  return false;
 }
 public static bool White(Arrow q){return !q.gone&&!q.red&&!q.special&&q.power==0;}
 public int Hit(Arrow q,bool boost){
  if(q.power!=6)return Block(q);
  var seen=new HashSet<Arrow>();int distance=1;
  for(int j=Step(q.p[0],q.d);j>=0;j=Step(j,q.d),distance++){
   Arrow t=grid[j];
   if(!t.gone&&seen.Add(t)&&seen.Count>(boost?2:1))return distance;
  }
  return 0;
 }
 public List<Arrow> Extras(Arrow q,bool boost){
  var result=new List<Arrow>();
  if(q.special)result.AddRange(Targets(q,boost));
  return result;
 }
}
partial class Fluxo {
 int picks,credits,shield;
 double shieldFlash=-10;
 Color Ice{get{return light?Color.FromArgb(0,104,190):Color.FromArgb(92,201,255);}}
 void DrawShield(double now){
  if(shield==0&&now-shieldFlash>.35)return;
  int x=W/2+109,y=39;
  if(now-shieldFlash<.35){
   float k=(float)((now-shieldFlash)/.35),r=14+10*k;
   using(var pen=new Pen(Color.FromArgb((int)(180*(1-k)),Ice),2))g.DrawEllipse(pen,x-r,y-r,2*r,2*r);
  }
  if(shield==0)return;
  using(var brush=new SolidBrush(Ice))g.FillPolygon(brush,new[]{new Point(x,y-13),new Point(x+11,y-9),new Point(x+10,y+3),new Point(x+7,y+8),new Point(x,y+13),new Point(x-7,y+8),new Point(x-10,y+3),new Point(x-11,y-9)});
  Label(shield.ToString(),x,y-1,13,paper,true);
 }
 Color Violet{get{return light?Color.FromArgb(117,44,183):Color.FromArgb(209,155,255);}}
 bool charged;
 Color PowerColor(Arrow q){
  switch(q.power){
   case 2:return light?Color.FromArgb(0,104,190):Color.FromArgb(68,187,255);
   case 3:return light?Color.FromArgb(21,128,53):Color.FromArgb(114,236,131);
   case 4:return light?Color.FromArgb(119,47,188):Color.FromArgb(204,136,255);
   case 5:return light?Color.FromArgb(150,109,0):Color.FromArgb(255,222,70);
   case 6:return light?Color.FromArgb(94,108,127):Color.White;
   default:return q.special?orange:ink;
  }
 }
 void Activate(Arrow q,List<Arrow> group){
  if(!q.special&&q.power==0)return;
  int factor=charged?2:1;
  group.AddRange(board.Extras(q,charged));
  if(q.special){roundPowers+=factor;roundBonus+=group.Count-1;}
  if(q.power==4)picks=3*factor;
  if(q.power==2){shield=factor;shieldFlash=Now;}
  if(q.power==3)lives=Math.Min(6,lives+factor);
  charged=q.power==5;
 }

 int lesson;
 Rectangle LessonButton{get{return R(-140,76,280,48);}}
 void DismissLesson(){
  lesson=0;sampledAt=born=Now;Cursor=Cursors.Default;
  introEnd=roundStart=born+(Boss?1.2:0);Sound(Boss?8:3);Wake(Boss?1.28:.52);
 }
 void DrawLesson(){
  int x=W/2,y=H/2;
  var q=board.a.First(b=>lesson==1?b.special:b.power==lesson);
  Color c=PowerColor(q);
  Box(0,0,W,H,Color.FromArgb(207,5,12,26),0);
  Box(x-279,y-160,558,320,paper,26);
  Label(T("level",level)+"    /    "+T("newSkill"),x,y-126,14,muted,true,true,502);
  Box(x-94,y-99,188,70,Color.FromArgb(24,c),22);
  float cell=s;s=40;
  var pts=new List<PointF>{new PointF(x-55,y-52),new PointF(x-8,y-52),new PointF(x-8,y-76),new PointF(x+48,y-76)};
  using(var pen=new Pen(c,s*Stroke(style)){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
  using(var brush=new SolidBrush(c)){
   Shaft(pen,pts);Tip(brush,pts[3],1,0);
   if(lesson!=1)g.FillEllipse(brush,x-62,y-59,14,14);
  }
  s=cell;
  Label(T("name"+lesson),x,y+1,26,c,true,true,495);
  Label(T("skill"+lesson),x,y+39,17,headline,true,true,505);
  Button(LessonButton,T("understood")+Forward,true);
 }
}