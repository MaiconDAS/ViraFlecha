using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

partial class Fluxo {
 static void Require(bool ok,string test){if(!ok)throw new InvalidDataException(test);}
 static void Routes(int index){
  int mode=index<2000?0:1+(index-2000)/1500;
  int id=mode==0?index+1:1+(index-2000)%1500;
  var b=new Board(id,mode);
  var exits=b.a.Where(q=>b.Block(q)==0).ToArray();
  for(int tier=mode==0?Board.Tier(id):1;tier<=(mode==0?Board.Tier(id):6);tier++){
   b.Equip(tier);
   Require(b.a.Count(q=>q.power>0)==tier-1&&b.a.All(q=>q.power<=tier),"poderes "+index);
   Require(b.a.Count(q=>b.Hit(q,false)==0)==exits.Length,"saídas");
   foreach(var first in exits){
    first.gone=true;
    int left=b.a.Count-b.goal-1;bool boost=false;
    foreach(var q in b.a){
     if(q.gone)continue;
     Require(left-->0&&b.Hit(q,boost)==0,"rota equipada "+index);
     if(q.special||q.power!=0){
      foreach(var t in b.Extras(q,boost))t.gone=true;
      if(q.power==2)left+=boost?4:2;
      boost=q.power==5;
     }
     q.gone=true;
    }
    foreach(var q in b.a)q.gone=false;
   }
  }
 }
 internal static void CheckSkills(string file){
  using(var c=new Fluxo(file)){
   for(int i=0;i<6;i++){
    int id=Board.Unlock[i];c.frontier=c.level=id;c.menu=false;c.Init(false);
    Require(c.lesson==i+1&&c.board.tier==i+1&&Board.Tier(id-1)==i,"estreia");
    c.Play(c.board.a[0]);c.TickTime();Require(c.moves==0&&c.active==0,"pausa");
    c.DismissLesson();c.mode=1;c.map=12;c.Init(false);
    Require(c.board.tier==i+1&&c.lesson==0,"modo livre");c.mode=0;
   }
   var group=new System.Collections.Generic.List<Arrow>();
   c.Activate(new Arrow{power=5},group);c.Activate(new Arrow(),group);
   Require(c.charged,"dourada");c.Activate(new Arrow{power=2},group);
   Require(!c.charged&&c.credits==4,"azul");
   c.lives=5;c.Activate(new Arrow{power=3},group);Require(c.lives==6,"verde");
   var b=c.board;
   var source=b.a.First(q=>q.power==6);
   foreach(var q in b.a)q.gone=q!=source;
   var targets=new System.Collections.Generic.List<Arrow>();
   for(int j=b.Step(source.p[0],source.d);j>=0;j=b.Step(j,source.d)){
    var t=b.grid[j];if(!targets.Contains(t))targets.Add(t);
   }
   targets[0].gone=false;Require(b.Hit(source,false)==0,"prateada");
   targets[1].gone=false;Require(b.Hit(source,false)>0&&b.Hit(source,true)==0,"travessia dupla");
   source.power=4;foreach(var q in targets){q.special=false;q.power=0;}
   Require(b.Extras(source,false).Count==2,"roxa");
  }
  System.Threading.Tasks.Parallel.For(0,6500,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},Routes);
  Console.WriteLine("29.000 combinações de fases e desbloqueios verificadas por todas as saídas.");
 }
 void FinishRoute(){
  introEnd=-1;
  foreach(var q in board.a)if(!q.gone)Play(q);
  Require(won,"rota");
 }
 void ClickControl(Rectangle r){MenuClick(new Point(r.Left+12,r.Top+15));}
 internal static void CheckProgress(string file){
  File.WriteAllText(file,"17");
  File.WriteAllLines(file+".viraflecha",new[]{"0","16","5","2850","9","42","0","1","0","3","1"});
  int red=0,count=0,left=0;
  using(var c=new Fluxo(file)){
   Require(c.level==17&&c.highest==16&&c.style==3&&c.bossWins==1,"migração 2.1");
   c.ClickControl(c.StartBox);
   var blocked=c.board.a.First(q=>c.board.Block(q)>0);
   red=c.board.a.IndexOf(blocked);c.Play(blocked);
   c.charged=true;c.credits=2;c.zoom=2;c.px=97;c.py=-31;c.LayoutBoard();
   c.PauseSave();c.FlushFiles();
   Require(c.stats.miss==1&&c.lives==5,"erro");
   Require(!c.failed,"gravação");
  }
  using(var c=new Fluxo(file)){
   c.RequestStage(0,17,0);Require(c.screen==3,"diálogo");
   c.ClickControl(c.ResumeButton(0));
   Require(c.charged&&c.credits==2&&c.board.a[red].red&&c.lives==5&&c.zoom==2&&Math.Abs(c.px-97)<.01&&Math.Abs(c.py+31)<.01,"retomada");
   while(c.checkpoint==null)c.Play(c.board.a.First(q=>!q.gone));
   count=c.removed;left=c.budget;
   c.Play(c.board.a.First(q=>!q.gone));c.ReturnToMenu();
   c.OpenMap();c.GoChapter(1);c.ClickControl(c.Tile(9));c.ClickControl(c.StartSelected);
   Require(c.replay&&c.level==10&&c.mode==0,"repetição");
   c.FinishRoute();c.Advance();
   Require(c.level==17&&c.bossWins==1&&c.book.ContainsKey(10)&&c.screen==1&&File.ReadAllText(file)=="17","campanha isolada");
   c.ClosePanel();c.RequestStage(0,17,0);c.Launch(1);
   Require(c.removed==count&&c.budget==left&&c.lives==6,"checkpoint");
   c.ReturnToMenu();c.FlushFiles();
  }
  File.Delete(file+".viraflecha.run3.0");
  using(var c=new Fluxo(file)){
   c.RequestStage(0,17,0);Require(c.HasHalf&&!c.HasFull,"checkpoint antigo");
   c.Launch(1);Require(c.removed==count,"migração do checkpoint");
   c.moves=c.board.a.Count-c.board.goal+c.credits-1;c.Play(c.board.a.First(q=>!q.gone));
   Require(c.exhausted&&c.Current==null&&c.CurrentHalf==null,"derrota por limite");c.Advance();
   Require(c.moves==0&&c.lives==6&&c.removed==0,"reinício");
   c.FinishRoute();c.Advance(true);
   Require(c.level==18&&c.stats.course==1&&c.book[17].stars==3,"avanço");
   for(int m=1;m<=3;m++){
    c.RequestStage(m,35,0);c.Play(c.board.a[0]);c.ReturnToMenu();
   }
   c.FlushFiles();Require(!c.failed,"salvar modos");
  }
  using(var c=new Fluxo(file)){
   Require(c.book.Count==2&&c.highest==17&&c.stats.course==1&&c.stats.miss==1,"histórico");c.highest=1400;
   for(int m=1;m<=3;m++){
    c.RequestStage(m,35,0);Require(c.HasFull,"slot");c.Launch(0);
    Require(c.board.tier==1&&c.moves==1&&c.board.a[0].gone,"modo livre");c.ReturnToMenu();
    c.RequestStage(m,35,0);c.Launch(2);Require(c.board.tier==6&&c.moves==0&&c.Current==null,"começar do zero");c.ReturnToMenu();
   }
   c.highest=17;c.OpenMap();c.GoChapter(200);c.ClickControl(c.Tile(9));c.ClickControl(c.StartSelected);
   Require(c.menu&&c.level==18&&!c.CanPlay(2000),"bloqueio");
   Require(c.Forecast()!="—","previsão");
   for(int j=0;j<strategy.Length;j++){
    int[] v=strategy[j];Require(v[2]>=0&&v[2]<=100&&v[5]>=0&&v[5]<=32&&v[6]+v[7]<=100,"métrica");
   }
  }
 }
}
internal static class ProgressTest {
 [STAThread]static void Main(){
  string dir=Path.Combine(Path.GetTempPath(),"ViraFlecha-test-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  try{Fluxo.CheckSkills(Path.Combine(dir,"skills"));Fluxo.CheckProgress(Path.Combine(dir,"save"));Console.WriteLine("Perfis, migração, retomada, mapa, recordes, 6.500 classificações e modo livre OK");}
  finally{foreach(var f in Directory.GetFiles(dir))File.Delete(f);Directory.Delete(dir);}
 }
}