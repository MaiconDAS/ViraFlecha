using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;

partial class Board {
 public static readonly int[] Unlock={1,51,201,501,901,1401};
 public static int Tier(int level){return Unlock.Count(n=>n<=level);}
 public int tier;
 public void Equip(int last){
  tier=last;
  foreach(var q in a)q.power=0;
  // Distribuição estável, sem alterar as saídas iniciais ou os IDs dos mapas.
  for(int p=2;p<=last;p++){
   int middle=a.Count*(p==5?27:p==2?68:p==3?45:53)/100;
   for(int offset=0;offset<a.Count;offset++){
    int i=middle+(offset%2==0?offset/2:-(offset+1)/2);
    if(i<0||i>=a.Count)continue;
    var q=a[i];if(q.special||q.power!=0||Block(q)==0)continue;
    q.power=p;
    if(Hit(q,false)>0)break;
    q.power=0;
   }
  }
 }
 public int Hit(Arrow q,bool boost,List<Arrow> line=null){
  if(q.power!=4&&q.power!=6)return Block(q);
  var seen=new HashSet<Arrow>();
  int limit=(q.power==4?3:1)*(boost?2:1),distance=1;
  for(int j=Step(q.p[0],q.d);j>=0;j=Step(j,q.d),distance++){
   Arrow t=grid[j];if(t.gone||!seen.Add(t))continue;
   if(seen.Count>limit||q.power==4&&(t.special||t.power!=0||t.red))return distance;
   if(line!=null&&q.power==4)line.Add(t);
  }
  return 0;
 }
 public List<Arrow> Extras(Arrow q,bool boost){
  var result=new List<Arrow>();
  if(q.special)result.AddRange(Targets(q,boost));
  if(q.power==4&&Hit(q,boost,result)!=0)result.Clear();
  return result;
 }
}
partial class Fluxo {
 int credits;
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
  if(q.power==2)credits+=2*factor;
  if(q.power==3)lives=Math.Min(6,lives+factor);
  charged=q.power==5;
 }

 int lesson;
 Rectangle LessonButton{get{return R(-140,76,280,48);}}
 void DismissLesson(){
  lesson=0;sampledAt=born=roundStart=Now;Cursor=Cursors.Default;Sound(3);Wake(.52);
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