using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

partial class Fluxo {
 // Slots independentes para campanha, três dificuldades e uma repetição.
 int Slot {get{return replay?4:mode;}}
 int frontier=1,highest;
 bool replay,backgrounded;
 double sampledAt,active;
 sealed class Snapshot {
  public bool charged;public int shield,picks,tier,credits;
  public int id,moves,lives,errors,combo;
  public double elapsed;
  public float zoom,x,y;
  public byte[] cells;
 }
 readonly Snapshot[] snapshots=new Snapshot[5];
 Snapshot Current {get{var v=snapshots[Slot];return v!=null&&v.id==StageId?v:null;}}
 string FullPath(int slot){return prefs+".run3."+slot;}
 string StatsPath{get{return prefs+".stats3";}}
 string BookPath{get{return prefs+".book3";}}
 int SavedMap(int i){return snapshots[i]!=null?snapshots[i].id:slots[i]!=null?slots[i].id:0;}
 static byte[] Encode(Action<BinaryWriter> write){
  using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms)){write(w);w.Flush();return ms.ToArray();}
 }
 // Uma fila curta mantém a gravação de disco fora do evento de clique.
 readonly Dictionary<string,byte[]> pendingWrites=new Dictionary<string,byte[]>();
 bool writing;
 void QueueFile(string file,byte[] bytes){
  lock(pendingWrites){
   pendingWrites[file]=bytes;
   if(writing)return;
   writing=true;System.Threading.ThreadPool.QueueUserWorkItem(Drain);
  }
 }
 void Drain(object ignored){
  while(true){
   KeyValuePair<string,byte[]> job;
   lock(pendingWrites){
    if(pendingWrites.Count==0){writing=false;System.Threading.Monitor.PulseAll(pendingWrites);return;}
    job=pendingWrites.First();pendingWrites.Remove(job.Key);
   }
   try{
    if(job.Value==null){File.Delete(job.Key);continue;}
    string tmp=job.Key+".tmp";
    File.WriteAllBytes(tmp,job.Value);
    if(File.Exists(job.Key))File.Replace(tmp,job.Key,null);else File.Move(tmp,job.Key);
   }catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
  }
 }
 void FlushFiles(){lock(pendingWrites)while(writing)System.Threading.Monitor.Wait(pendingWrites);}
 void ReadData(string file,Action<BinaryReader> read){
  if(!File.Exists(file))return;
  try{using(var r=new BinaryReader(File.OpenRead(file)))read(r);}
  catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
  catch(InvalidDataException){failed=true;}catch(ArgumentException){failed=true;}
 }
 void LoadProgress(){
  frontier=level;highest=level-1;
  LoadBook();LoadStats();
  for(int i=0;i<5;i++){
   ReadData(FullPath(i),r=>{
    int version=r.ReadInt32();if((version!=3&&version!=4)||r.ReadInt32()!=i)throw new InvalidDataException();
    var v=new Snapshot{id=r.ReadInt32(),moves=r.ReadInt32(),lives=r.ReadInt32(),errors=r.ReadInt32(),combo=r.ReadInt32(),elapsed=r.ReadDouble(),zoom=r.ReadSingle(),x=r.ReadSingle(),y=r.ReadSingle(),credits=r.ReadInt32(),charged=r.ReadBoolean(),tier=r.ReadByte()};
    if(v.id<1||v.id>(i==0||i==4?Total:1500)||i==0&&v.id!=frontier||i==4&&v.id>highest)return;
    if(version==4){v.picks=r.ReadByte();v.shield=r.ReadByte();if(v.shield>2)throw new InvalidDataException();}
    if(v.tier>6)throw new InvalidDataException();
    if(version==3){
     v.tier=Board.Tier(i==0||i==4?v.id:Math.Max(frontier,highest+1));
     if(v.tier<6)v.charged=false;
    }
    var b=new Board(v.id,i==4?0:i);b.Equip(v.tier);v.cells=r.ReadBytes(b.a.Count);
    int n=v.cells.Count(k=>k==1);
    if(v.cells.Length!=b.a.Count||v.cells.Any(k=>k>2)||n==b.a.Count||v.moves<0||v.moves>n||v.credits<0||v.credits>4||v.picks>6||v.moves>b.a.Count-b.goal+v.credits||(v.picks==0&&v.moves==b.a.Count-b.goal+v.credits)||
       v.lives<1||v.lives>6||v.errors<0||v.combo<0||v.combo>b.a.Count||
       !(v.elapsed>=0&&v.elapsed<1e9&&v.zoom>=.5&&v.zoom<=5&&Math.Abs(v.x)<1e5&&Math.Abs(v.y)<1e5))throw new InvalidDataException();
    if(v.picks>0){
     if(!b.a.Where((q,k)=>q.power==4&&v.cells[k]==1).Any()||b.a.Where((q,k)=>Board.White(q)&&v.cells[k]==0).Count()<v.picks)throw new InvalidDataException();
    }
    snapshots[i]=v;
   });
  }
 }
 void PersistRun(){
  if(menu||modal||board==null||Intro)return;
  var v=new Snapshot{shield=shield,picks=picks,tier=board.tier,credits=credits,charged=charged,id=StageId,moves=moves,lives=lives,errors=errors,combo=roundBest,elapsed=active,zoom=zoom,x=px/s,y=py/s,
   cells=board.a.Select(a=>(byte)(a.gone?1:a.red?2:0)).ToArray()};
  snapshots[Slot]=v;
  QueueFile(FullPath(Slot),Encode(w=>{
   w.Write(4);w.Write(Slot);w.Write(v.id);w.Write(v.moves);w.Write(v.lives);w.Write(v.errors);w.Write(v.combo);
   w.Write(v.elapsed);w.Write(v.zoom);w.Write(v.x);w.Write(v.y);w.Write(v.credits);w.Write(v.charged);w.Write((byte)v.tier);w.Write((byte)v.picks);w.Write((byte)v.shield);w.Write(v.cells);
  }));
 }
 void ClearRun(){
  if(Current==null)return;
  snapshots[Slot]=null;QueueFile(FullPath(Slot),null);
 }
 void ResumeRun(Snapshot v){
  ClearLayer();introEnd=-1;born=Now;reward=false;
  var half=CurrentHalf;
  if(half!=null){
   checkpoint=half.cells;savedRemoved=checkpoint.Count(k=>k==1);savedMoves=half.moves;
  }
  savedRed=v.cells.Contains((byte)2);removed=v.cells.Count(k=>k==1);
  for(int i=0;i<board.a.Count;i++){var a=board.a[i];a.red=v.cells[i]==2;a.gone=v.cells[i]==1;a.start=-100;a.hit=0;a.absorbed=false;}
  board.Equip(v.tier);shield=v.shield;picks=v.picks;credits=v.credits;charged=v.charged;lives=v.lives;moves=v.moves;errors=v.errors;roundBest=v.combo;
  active=v.elapsed;sampledAt=Now;roundStart=Now-active;
  zoom=v.zoom;LayoutBoard();px=v.x*s;py=v.y*s;LayoutBoard();
 }
 sealed class Medal { public int stars,bestMoves;public double best; }
 readonly Dictionary<int,Medal> book=new Dictionary<int,Medal>();
 void LoadBook(){
  ReadData(BookPath,r=>{
   int top=r.ReadInt32(),n=r.ReadInt32();
   if(top<0||top>Total||n<0||n>Total)throw new InvalidDataException();
   var temp=new Dictionary<int,Medal>();
   for(int i=0;i<n;i++){
    int id=r.ReadInt32();var m=new Medal{stars=r.ReadInt32(),bestMoves=r.ReadInt32(),best=r.ReadDouble()};
    if(id<1||id>Total||m.stars<1||m.stars>3||!(m.best>=0&&m.best<1e9))throw new InvalidDataException();
    temp.Add(id,m);
   }
   highest=Math.Max(highest,top);foreach(var item in temp)book[item.Key]=item.Value;
  });
 }
 int Stars {get{return errors==0?3:errors<3?2:1;}}
 bool record;
 void RecordLevel(){
  record=false;
  if(mode!=0)return;
  if(!replay)highest=Math.Max(highest,level);
  Medal m;
  if(!book.TryGetValue(level,out m))book[level]=m=new Medal{best=double.MaxValue,bestMoves=int.MaxValue};
  record=active<m.best;m.best=Math.Min(m.best,active);m.stars=Math.Max(m.stars,Stars);m.bestMoves=Math.Min(m.bestMoves,moves);
  QueueFile(BookPath,Encode(w=>{
   w.Write(highest);w.Write(book.Count);
   foreach(var p in book){w.Write(p.Key);w.Write(p.Value.stars);w.Write(p.Value.bestMoves);w.Write(p.Value.best);}
  }));
 }
 sealed class Totals {
  public double seconds,winTime,courseTime;
  public int hits,miss,streak,peak,arrows,powers,bonus,clears,course,courseArrows;
  public void Write(BinaryWriter w){
   w.Write(seconds);w.Write(winTime);w.Write(courseTime);
   foreach(int n in new[]{hits,miss,streak,peak,arrows,powers,bonus,clears,course,courseArrows})w.Write(n);
  }
  public static Totals Read(BinaryReader r){
   return new Totals{seconds=r.ReadDouble(),winTime=r.ReadDouble(),courseTime=r.ReadDouble(),hits=r.ReadInt32(),miss=r.ReadInt32(),streak=r.ReadInt32(),peak=r.ReadInt32(),arrows=r.ReadInt32(),powers=r.ReadInt32(),bonus=r.ReadInt32(),clears=r.ReadInt32(),course=r.ReadInt32(),courseArrows=r.ReadInt32()};
  }
 }
 Totals stats=new Totals();
 readonly Dictionary<int,Totals> daily=new Dictionary<int,Totals>();
 int Day {get{return (int)(DateTime.Today.Ticks/TimeSpan.TicksPerDay);}}
 Totals Today {get{int d=Day;if(!daily.ContainsKey(d))daily[d]=new Totals();return daily[d];}}
 void LoadStats(){
  ReadData(StatsPath,r=>{
   var totals=Totals.Read(r);int n=r.ReadInt32();
   if(n<0||n>31)throw new InvalidDataException();
   for(int i=0;i<n;i++)daily[r.ReadInt32()]=Totals.Read(r);
   // Os perfis antigos contavam ativações de até oito alvos.
   if(r.BaseStream.Position==r.BaseStream.Length){
    totals.powers*=8;foreach(var day in daily.Values)day.powers*=8;
   }
   stats=totals;
  });
 }
 void SaveStats(){
  int day=Day;
  foreach(int d in daily.Keys.Where(k=>k<day-27||k>day).ToList())daily.Remove(d);
  QueueFile(StatsPath,Encode(w=>{
   stats.Write(w);w.Write(daily.Count);foreach(var item in daily){w.Write(item.Key);item.Value.Write(w);}w.Write((byte)1);
  }));
 }
 void TickTime(){
  double now=Now;
  if(!menu&&lesson==0&&!backgrounded&&!confirmQuit&&!modal&&board!=null&&sampledAt>0){
   double delta=Math.Max(0,now-Math.Max(sampledAt,introEnd));
   stats.seconds+=delta;Today.seconds+=delta;active+=delta;
  }
  sampledAt=now;
 }
 int roundPowers,roundBonus;
 void Track(int removedBefore,bool valid,bool picking){
  foreach(var t in new[]{stats,Today}){
   if(!picking){if(valid){t.hits++;t.streak++;t.peak=Math.Max(t.peak,t.streak);}
   else{t.miss++;t.streak=0;}}
   t.arrows+=removed-removedBefore;t.powers+=6*roundPowers;t.bonus+=roundBonus;
   if(won){
    t.clears++;t.winTime+=active;
    if(!replay&&mode==0){t.course++;t.courseTime+=active;t.courseArrows+=board.a.Count;}
   }
  }
  if(won)RecordLevel();
  if(modal)ClearRun();else PersistRun();
  SaveStats();
 }
 void PauseSave(){
  if(board==null||menu)return;
  TickTime();PersistRun();SaveStats();
 }
 protected override void OnFormClosing(FormClosingEventArgs e){PauseSave();FlushFiles();base.OnFormClosing(e);}
}