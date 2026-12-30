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
  for(int tier=mode==0?Board.Tier(id):0;tier<=(mode==0?Board.Tier(id):6);tier++){
   b.Equip(tier);
   Require(tier==0?b.a.All(Board.White)&&b.goal==0:b.a.Any(q=>q.special),"laranjas "+index);
   Require(b.a.Count(q=>q.power>0)==Math.Max(0,tier-1)&&b.a.All(q=>q.power==0||Board.Order.Take(tier).Contains(q.power)),"poderes "+index);
   Require(b.a.Count(q=>b.Hit(q,false)==0)==exits.Length,"saídas");
   foreach(var first in exits){
    first.gone=true;
    int left=b.a.Count-b.goal-1;bool boost=false;
    foreach(var q in b.a){
     if(q.gone)continue;
     Require(left-->0&&b.Hit(q,boost)==0,"rota equipada "+index);
     if(q.special||q.power!=0){
      var targets=b.Extras(q,boost);
      if(q.special){
       int count=0;
       foreach(var candidate in b.a)if(Board.White(candidate)&&b.Block(candidate)==0)count++;
       Require(targets.Count==Math.Min(count,boost?12:6),"quantidade de brancas livres");
       foreach(var target in targets)Require(Board.White(target)&&b.Block(target)==0,"alvo bloqueado");
      }
      foreach(var t in targets)t.gone=true;
      if(q.power==4)foreach(var w in b.a.Where(Board.White).Take(boost?6:3))w.gone=true;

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
   c.menu=false;
   c.level=10;c.Init(false);c.DismissLesson();c.introEnd=-1;
   var orange=c.board.a.First(q=>q.special);
   foreach(var q in c.board.a.TakeWhile(q=>q!=orange)){q.gone=true;c.removed++;}
   var free=c.board.a.Where(q=>Board.White(q)&&c.board.Block(q)==0).OrderBy(q=>c.board.Distance(orange,q)).ToArray();
   Require(c.board.Targets(orange).SequenceEqual(free.Take(6))&&c.board.Targets(orange,true).SequenceEqual(free.Take(12)),"alvos mais próximos");
   int before=c.removed;
   c.Play(orange);
   Require(c.removed==before+1+Math.Min(free.Length,6)&&free.Take(6).All(q=>q.gone&&!q.absorbed),"animação normal da laranja");
   for(int id=1;id<10;id++){
    c.level=c.frontier=id;c.Init(false);
    Require(c.lesson==0&&c.board.a.All(Board.White)&&c.budget==c.board.a.Count,"capítulo inicial");
   }
   c.mode=1;c.map=45;c.Init(false);Require(c.board.tier==0,"livre inicial");c.mode=0;
   for(int i=0;i<6;i++){
    int id=Board.Unlock[i];c.frontier=c.level=id;c.menu=false;c.Init(false);
    Require(c.Boss&&c.lesson==new[]{1,3,2,4,6,5}[i]&&c.board.tier==i+1&&Board.Tier(id-1)==i,"estreia");
    c.Play(c.board.a[0]);c.TickTime();Require(c.moves==0&&c.active==0,"pausa");
    c.DismissLesson();Require(c.Intro&&c.lesson==0,"intro do chefe");c.mode=1;c.map=12;c.Init(false);
    Require(c.board.tier==i+1&&c.lesson==0,"modo livre");c.mode=0;
   }
   var group=new System.Collections.Generic.List<Arrow>();
   c.Activate(new Arrow{power=5},group);c.Activate(new Arrow(),group);
   Require(c.charged,"dourada");c.Activate(new Arrow{power=2},group);
   Require(!c.charged&&c.shield==2,"azul");
   foreach(var collision in c.board.a.Where(q=>c.board.Hit(q,false)>0).Take(2)){
    c.Play(collision);Require(!collision.red&&c.lives==6,"escudo duplo");
   }
   Require(c.shield==0,"consumo");c.Activate(new Arrow{power=2},group);
   Require(c.shield==1,"escudo");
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
   Require(b.Hit(source,true)>0&&b.Extras(source,false).Count==0,"roxa bloqueada");
   c.mode=1;c.map=12;c.Init(false);
   var purple=c.board.a.First(q=>q.power==4);
   c.Play(purple);Require(c.picks==0&&c.lives==5&&purple.red,"colisão roxa");
   c.Init(false);purple=c.board.a.First(q=>q.power==4);
   foreach(var q in c.board.a.TakeWhile(q=>q!=purple)){q.gone=true;c.removed++;}
   c.charged=true;c.Play(purple);
   Require(c.picks==6&&!c.charged&&purple.gone,"roxa dupla");
   var blocked=c.board.a.First(q=>Board.White(q)&&c.board.Block(q)>0);
   c.Play(blocked);Require(c.picks==5&&blocked.gone&&c.lives==6&&c.moves==1,"escolha livre");
   c.ReturnToMenu();c.FlushFiles();
  }
  using(var c=new Fluxo(file)){
   c.RequestStage(1,12,0);c.Launch(0);Require(c.picks==5,"retomar escolhas");
   var other=c.board.a.FirstOrDefault(q=>!q.gone&&!Board.White(q));
   if(other!=null){c.Play(other);Require(!other.gone&&c.picks==5,"ignorar especial");}
   while(c.picks>0)c.Play(c.board.a.First(Board.White));
   Require(c.moves==1&&c.lives==6,"seleção sem custo");
   c.Init(false);c.board.Equip(6);
   var purple=c.board.a.First(q=>q.power==4);
   foreach(var q in c.board.a)q.gone=true;
   purple.gone=false;
   foreach(var q in c.board.a.SkipWhile(q=>q!=purple).Where(q=>q.power==0&&!q.special).Take(2))q.gone=false;
   c.removed=c.board.a.Count-3;c.moves=c.board.a.Count-c.board.goal-1;
   c.Play(purple);Require(!c.exhausted&&c.picks==2,"última jogada");
   c.Play(c.board.a.First(Board.White));c.Play(c.board.a.First(Board.White));
   Require(c.won,"vitória com duas brancas");
  }
  System.Threading.Tasks.Parallel.For(0,6500,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},Routes);
  Console.WriteLine("33.500 combinações de fases e desbloqueios verificadas por todas as saídas.");
 }
 void FinishRoute(){
  if(lesson!=0)DismissLesson();
  introEnd=-1;
  foreach(var q in board.a)if(!q.gone)Play(q);
  Require(won,"rota");
 }
 void ClickControl(Rectangle r){MenuClick(new Point(r.Left+12,r.Top+15));}
 internal static void CheckPlayer(string dir){
  string file=Path.Combine(dir,"legacy"),dest=Path.Combine(dir,"dest");
  File.WriteAllText(file,"25");
  File.WriteAllText(file+".viraflecha","0\n5\n2\n150\n9");
  string backup;
  using(var c=new Fluxo(file)){
   Require(c.player==""&&c.level==25&&c.wins==5,"preservar AppData");
   Require(PlayerStore.Clean("   ")==""&&PlayerStore.Clean(new string('a',25))=="","validar nome");
   PlayerStore.SaveName(c.NamePath,"  João 李  ");
   c.RequestStage(0,25,0);while(c.checkpoint==null)c.Play(c.board.a.First(a=>!a.gone));c.ReturnToMenu();
   c.RequestStage(1,72,0);c.Play(c.board.a[0]);c.ReturnToMenu();
   backup=ExportTo(dir,c.CaptureFiles(),false);
  }
  File.WriteAllText(dest,"4");
  using(var c=new Fluxo(dest)){
   int stage;var bytes=ReadBackup(backup);
   Require(PreviewBackup(bytes,out stage)=="João 李"&&stage==25,"prévia");
   c.Restore(bytes,dir);
   Require(c.player=="João 李"&&c.level==25&&c.Current.moves>1&&c.CurrentHalf!=null&&c.snapshots[1].id==72&&c.wins==5,"importação");
   PreviewBackup(ReadBackup(Directory.GetFiles(dir,"ViraFlecha-auto-*").Single()),out stage);
   Require(stage==4,"cópia automática");
   var bad=File.ReadAllBytes(backup);bad[15]^=1;File.WriteAllBytes(backup,bad);
   bool rejected=false;
   try{ReadBackup(backup);}catch(InvalidDataException){rejected=true;}
   Require(rejected&&c.Current.moves>1,"backup inválido");
   PlayerStore.SaveName(c.NamePath,"Lúcia");
  }
  using(var c=new Fluxo(dest))Require(c.player=="Lúcia"&&c.Current.moves>1&&c.level==25,"renomear");
 }
 internal static void CheckProgress(string file){
  File.WriteAllText(file,"17");
  File.WriteAllLines(file+".viraflecha",new[]{"0","16","5","2850","9","42","0","1","0","3","1"});
  int red=0,count=0,left=0;
  using(var c=new Fluxo(file)){
   Require(c.level==17&&c.highest==16&&c.style==3&&c.bossWins==1,"migração 2.1");
   c.ClickControl(c.StartBox);
   var blocked=c.board.a.First(q=>c.board.Block(q)>0);
   red=c.board.a.IndexOf(blocked);c.Play(blocked);
   c.shield=1;c.charged=true;c.credits=2;c.zoom=2;c.px=97;c.py=-31;c.LayoutBoard();
   c.PauseSave();c.FlushFiles();
   Require(c.stats.miss==1&&c.lives==5,"erro");
   Require(!c.failed,"gravação");
  }
  using(var c=new Fluxo(file)){
   c.RequestStage(0,17,0);Require(c.screen==3,"diálogo");
   c.ClickControl(c.ResumeButton(0));
   Require(c.shield==1&&c.charged&&c.credits==2&&c.board.a[red].red&&c.lives==5&&c.zoom==2&&Math.Abs(c.px-97)<.01&&Math.Abs(c.py+31)<.01,"retomada");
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
  try{
   Fluxo.CheckPlayer(dir);
   Fluxo.CheckSkills(Path.Combine(dir,"skills"));
   Fluxo.CheckProgress(Path.Combine(dir,"progress"));Console.WriteLine("Perfis, migração, retomada, mapa, recordes, 6.500 classificações e modo livre OK");}
  finally{foreach(var f in Directory.GetFiles(dir))File.Delete(f);Directory.Delete(dir);}
 }
}
