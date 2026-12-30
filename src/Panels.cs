using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Fluxo {
 static readonly int[][] strategy=ReadMetrics();
 static int[][] ReadMetrics(){
  using(var input=new StreamReader(typeof(Fluxo).Assembly.GetManifestResourceStream("Strategy"))){
   input.ReadLine();var result=new int[6500][];
   for(int i=0;i<result.Length;i++){
    var row=input.ReadLine().Split(';').Select(int.Parse).ToArray();
    if(row.Length!=9||MetricIndex(row[0],row[1])!=i)throw new InvalidDataException();
    result[i]=row;
   }
   return result;
  }
 }
 static int MetricIndex(int m,int id){return m==0?id-1:2000+(m-1)*1500+id-1;}
 static int[] Metrics(int m,int id){return strategy[MetricIndex(m,id)];}
 int galleryParent;
 Rectangle TrophyLink{get{return R(-81,-231,313,41);}}
 int screen,chapterIndex,selected,requested,requestMode,parentScreen;
 Rectangle MapButton{get{return new Rectangle(W/2-90,H/2-195,114,42);}}
 Rectangle ProfileButton{get{return new Rectangle(W/2+35,H/2-195,105,42);}}
 Rectangle R(int x,int y,int w,int h){return new Rectangle(W/2+x,H/2+y,w,h);}
 Rectangle Tile(int i){return R(-384+155*(i%5),-111+84*(i/5),146,75);}
 Rectangle Nav(int i){return R(new[]{-384,-325,274,333}[i],-169,51,38);}
 Rectangle Rail {get{return R(-262,-174,524,47);}}
 Rectangle CloseButton{get{return R(246,-230,139,40);}}
 Rectangle StartSelected{get{return R(144,165,240,53);}}
 Rectangle ResumeButton(int i){return R(-182,-40+63*i,364,50);}
 bool CanPlay(int id){return id<=highest||id==frontier;}
 bool HasFull{get{return snapshots[RequestSlot]!=null&&snapshots[RequestSlot].id==requested;}}
 bool HasHalf{get{return slots[RequestSlot]!=null&&slots[RequestSlot].id==requested;}}
 int RequestSlot{get{return requestMode==0&&requested!=frontier?4:requestMode;}}
 string Duration(double t){
  int sec=(int)Math.Max(0,t);
  return (sec>=3600?(sec/3600)+":":"")+(sec/60%60).ToString("00")+":"+(sec%60).ToString("00");
 }
 string StarText(int n){return new string('★',n)+new string('☆',3-n);}
 void OpenMap(){selected=frontier;chapterIndex=(frontier-1)/10+1;screen=1;Sound(3);Invalidate();}
 void GoChapter(int ch){
  ch=Math.Max(1,Math.Min(200,ch));
  chapterIndex=ch;selected=(ch-1)*10+1;
  if((frontier-1)/10+1==ch)selected=frontier;
  Invalidate();
 }
 void RequestStage(int m,int id,int parent){
  requestMode=m;requested=id;parentScreen=parent;
  if(HasFull||HasHalf){screen=3;Invalidate();return;}
  Launch(2);
 }
 void Launch(int action){
  replay=RequestSlot==4;mode=requestMode;
  if(mode==0)level=requested;else map=lastMap[mode]=requested;
  menu=true;picker=false;screen=0;Init(false);
  if(action==2){ForgetHalf();ClearRun();StartGame();return;}
  menu=false;reward=false;
  if(action==0)ResumeRun(Current);
  else{
   var v=CurrentHalf;RestoreStage(v);active=v.elapsed;sampledAt=Now;PersistRun();
  }
  Wake(.55);
 }
 void ClosePanel(){
  if(screen==4)screen=galleryParent;
  else if(screen==3){screen=parentScreen;picker=requestMode!=0;}
  else screen=0;
  Invalidate();
 }
 bool PanelHot(Point p){
  if(screen==2&&IdentityBox.Contains(p))return true;
  if(CloseButton.Contains(p)||screen<=2&&TrophyLink.Contains(p))return true;
  if(screen==3)return (HasFull&&ResumeButton(0).Contains(p))||(HasHalf&&ResumeButton(1).Contains(p))||ResumeButton(2).Contains(p);
  if(screen!=1)return false;
  for(int i=0;i<10;i++)if(Tile(i).Contains(p))return true;
  for(int i=0;i<4;i++)if(Nav(i).Contains(p))return true;
  return Rail.Contains(p)||CanPlay(selected)&&StartSelected.Contains(p);
 }
 void PanelClick(Point p){
  if(!PanelHot(p))return;
  if(screen==2&&IdentityBox.Contains(p)){Identify();return;}
  Sound(3);Invalidate();
  if(CloseButton.Contains(p)){ClosePanel();return;}
  if(screen<=2&&TrophyLink.Contains(p)){galleryParent=screen;screen=4;return;}
  if(screen==3){for(int i=0;i<3;i++)if(ResumeButton(i).Contains(p))Launch(i);return;}
  for(int i=0;i<4;i++)if(Nav(i).Contains(p)){GoChapter(chapterIndex+new[]{-10,-1,1,10}[i]);return;}
  if(Rail.Contains(p)){GoChapter(1+(int)Math.Round(199.0*(p.X-Rail.Left)/(Rail.Width-1)));return;}
  for(int i=0;i<10;i++)if(Tile(i).Contains(p)){selected=(chapterIndex-1)*10+i+1;return;}
  if(CanPlay(selected)&&StartSelected.Contains(p))RequestStage(0,selected,1);
 }
 void DrawPanel(){
  int x=W/2,y=H/2;
  Box(x-416,y-250,832,500,subtle,27);Box(x-415,y-249,830,498,paper,26);
  Button(CloseButton,T("back"),false);
  if(screen==2){
   var id=IdentityBox;
   Box(id.X,id.Y,id.Width,id.Height,id.Contains(PointToClient(MousePosition))?subtle:panel,12);
   Label(player,id.X+14,id.Y+21,20,headline,false,true,227);
   Label("✎",id.Right-24,id.Y+20,21,mint,true);
  }else Label(T(screen==1?"atlas":screen==4?"awards":"continue"),x-384,y-210,26,headline,false,true,307);
  Box(x-384,y-182,768,1,subtle,0);
  if(screen<=2){
   var r=TrophyLink;
   Box(r.X,r.Y,r.Width,r.Height,r.Contains(PointToClient(MousePosition))?subtle:panel,12);
   Crown(r.X+19,r.Y+21,9,orange);
   Label("›",r.Right-16,r.Y+20,21,mint,true);
  }
  if(screen==1)Atlas(x,y);else if(screen==2)Profile(x,y);else if(screen==4)Awards(x,y);else ResumePanel(x,y);
 }
 void Awards(int x,int y){
  Label(T("defeated",bossWins)+"   •   ★ "+book.Values.Sum(m=>m.stars),x+70,y-210,16,mint,true,true,297);
  string[] names={T("wins"),T("perfect"),T("combo"),T("chapters")};
  string[] values={wins.ToString(),perfect.ToString(),bestCombo.ToString(),(highest/10)+" / 200"};
  for(int i=0;i<4;i++){
   int left=x-384+i*194;
   Box(left,y-154,185,84,panel,14);
   Label(values[i],left+15,y-124,24,headline);
   Label(names[i],left+15,y-93,13,ink,false,false,158);
  }
  Label(T("collection")+"   •   "+Unlocked+" / 5",x-381,y-32,17,headline);
  for(int i=0;i<5;i++){
   int left=x-384+i*155;bool got=i<Unlocked;
   Color c=got?Gem(i+10):muted;
   Box(left,y+1,146,169,got?c:subtle,17);Box(left+1,y+2,144,167,paper,16);
   Crown(left+73,y+37,17,c);
   Label(GemName(10+i),left+73,y+79,16,c,true,true,132);
   Label(got?"✓":bossWins+" / "+Milestones[i],left+73,y+115,15,ink,true);
   Box(left+18,y+140,110,6,subtle,3);
   Box(left+18,y+140,Math.Min(110,bossWins*110/Milestones[i]),6,c,3);
  }
  Label(T("settings")+"   /   "+T("style"),x,y+208,14,muted,true);
 }
 void ResumePanel(int x,int y){
  var v=snapshots[RequestSlot];
  var meta=Metrics(requestMode,requested);
  Label(requestMode==0?T("level",requested):ModeName(requestMode)+"  #"+requested,x,y-137,31,mint,true);
  if(HasFull)Label("♥ "+v.lives+"     •     "+T("moves")+"  "+(meta[8]-Board.Required(requestMode,requested,v.tier)-v.moves+v.credits)+"     •     "+T("arrows")+"  "+v.cells.Count(k=>k!=1)+"     •     "+Duration(v.elapsed),x,y-85,16,ink,true,true,714);
  else Label(T("checkpoint"),x,y-85,16,ink,true);
  if(HasFull)Button(ResumeButton(0),T("continue")+Forward,true);
  if(HasHalf)Button(ResumeButton(1),T("restore"),!HasFull);
  Button(ResumeButton(2),T("restart"),false);
  Label(T("resetNote"),x,y+181,14,muted,true,false,734);
 }
 void Atlas(int x,int y){
  int start=(chapterIndex-1)*10;
  int stars=0;
  for(int i=1;i<=10;i++)if(book.ContainsKey(start+i))stars+=book[start+i].stars;
  Label(T("chapter",chapterIndex)+" / 200   •   ★ "+stars+"/30",x+75,y-210,16,mint,true,true,255);
  for(int i=0;i<4;i++)Button(Nav(i),new[]{"−10","‹","›","+10"}[i],false);
  Box(Rail.X,y-152,Rail.Width,5,subtle,2);
  int done=(int)(Rail.Width*highest/2000.0);
  Box(Rail.X,y-152,done,5,mint,2);
  for(int i=0;i<=20;i++)Box(Rail.X+(int)(Rail.Width*i/20.0)-2,y-153,5,7,i*100<=highest?mint:muted,2);
  Box(Rail.X+(int)((chapterIndex-1)*Rail.Width/199.0)-7,y-157,15,15,headline,7);
  for(int i=0;i<10;i++){
   int id=start+i+1;var r=Tile(i);bool on=id==selected,can=CanPlay(id);
   var accent=i==9?orange:mint;
   bool hot=r.Contains(PointToClient(MousePosition));
   Box(r.X,r.Y,r.Width,r.Height,on?accent:hot?ink:subtle,14);
   int inset=on?2:1;
   Box(r.X+inset,r.Y+inset,r.Width-2*inset,r.Height-2*inset,on||hot?panel:BackColor,13);
   Label(id.ToString(),r.X+13,r.Y+23,19,on?accent:can?headline:muted);
   if(i==9)Crown(r.Right-22,r.Y+21,10,orange);
   else if(id==frontier)Box(r.Right-25,r.Y+16,10,10,mint,5);
   Medal m;
   if(book.TryGetValue(id,out m))Label(StarText(m.stars),r.X+13,r.Y+52,18,orange);
   else Label(!can?T("locked"):id==frontier?T("current"):"✓",r.X+13,r.Y+52,13,can?mint:muted,false,true,119);
  }
  var data=Metrics(0,selected);Medal rec;bool played=book.TryGetValue(selected,out rec);
  Box(x-384,y+62,768,86,panel,16);
  string[] labels={T("rating"),T("layers"),T("need"),T("plans"),T("decisions"),T("ties")};
  string[] values={data[2]+"/100",data[3].ToString(),data[4].ToString(),data[5]+"/32",data[6]+"%",data[7]+"%"};
  for(int i=0;i<6;i++){
   int cx=x-320+i*128;
   Label(values[i],cx,y+92,19,i==0?orange:headline,true);
   Label(labels[i],cx,y+121,13,ink,true,false,119);
  }
  Label(T("level",selected)+"   •   "+T("arrows")+" "+data[8],x-384,y+180,17,headline,false,true,505);
  Label(played?T("record")+"  "+Duration(rec.best)+"   •   "+T("moves")+"  "+rec.bestMoves:T("estimate"),x-384,y+207,14,muted,false,false,508);
  if(CanPlay(selected))Button(StartSelected,T(selected==frontier?"continue":"replay")+Forward,true);
  else Label(T("locked"),x+264,y+192,16,muted,true);
 }
 string Percent(int a,int b){return b==0?"—":(100.0*a/b).ToString("0.#")+"%";}
 string Forecast(){
  if(highest>=Total)return "✓";
  if(stats.courseArrows==0)return "—";
  long arrows=0;for(int i=highest;i<Total;i++)arrows+=strategy[i][8];
  double h=stats.courseTime*arrows/stats.courseArrows/3600.0;
  return "≈ "+h.ToString("0.0")+" h";
 }
 void Profile(int x,int y){
  Label(T("defeated",bossWins)+"   •   ★ "+book.Values.Sum(m=>m.stars),x+75,y-210,15,mint,true,true,260);
  string[] labels={T("time"),T("average"),T("accuracy"),T("speed"),T("streak"),T("cleared"),T("efficiency"),T("forecast")};
  string[] values={Duration(stats.seconds),stats.clears==0?"—":Duration(stats.winTime/stats.clears),Percent(stats.hits,stats.hits+stats.miss),stats.seconds<1?"—":(stats.hits*60/stats.seconds).ToString("0.0"),stats.peak.ToString(),stats.arrows.ToString("N0"),Percent(stats.bonus,stats.powers),Forecast()};
  for(int i=0;i<8;i++){
   int left=x-384+i%4*194,top=y-163+i/4*87;
   Box(left,top,185,78,panel,14);
   Label(values[i],left+14,top+26,22,i%4==2?mint:headline,false,true,158);
   Label(labels[i],left+14,top+55,13,ink,false,false,159);
  }
  Label(T("week"),x-381,y+36,16,headline);
  int today=Day;double max=1,week=0,prior=0;int hits=0,miss=0;
  for(int i=0;i<14;i++){Totals d;if(!daily.TryGetValue(today-i,out d))continue;
   if(i<7){max=Math.Max(max,d.seconds);week+=d.seconds;hits+=d.hits;miss+=d.miss;}else prior+=d.seconds;}
  for(int i=0;i<7;i++){
   int cx=x-354+i*67;Totals d;daily.TryGetValue(today-6+i,out d);
   double seconds=d==null?0:d.seconds;int h=(int)(seconds*83/max);
   Box(cx-17,y+85,34,83,subtle,7);Box(cx-17,y+168-h,34,h,i==6?mint:ink,7);
   Label(seconds==0?"—":Duration(seconds),cx,y+69,11,ink,true,true,64);
   Label(DateTime.Today.AddDays(i-6).ToString("ddd",System.Globalization.CultureInfo.GetCultureInfo(Locales[language])),cx,y+186,12,muted,true,true,62);
  }
  Box(x+109,y+23,1,169,subtle,0);
  string[] captions={T("week"),T("previous"),T("accuracy")};
  string[] results={Duration(week),Duration(prior),Percent(hits,hits+miss)};
  for(int i=0;i<3;i++){
   Label(captions[i],x+129,y+48+55*i,13,muted,false,true,143);
   Label(results[i],x+330,y+48+55*i,16,headline,true,true,109);
  }
  Label(T("since"),x,y+220,13,muted,true,false,740);
 }
}
