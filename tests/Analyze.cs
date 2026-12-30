using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

// Simulações determinísticas, independentes do desempenho de um jogador.
class Analyze {
 static string Measure(int idx,int density=0){

 int mode=idx<2000?0:1+(idx-2000)/1500;
 int id=mode==0?idx+1:1+(idx-2000)%1500;
 var b=new Board(id,mode);b.Equip(mode==0?Board.Tier(id):1);var a=b.a;int n=a.Count;
 int original=b.goal,guaranteed=n;
 if(density>0){
  var oranges=a.Where(q=>q.special).ToArray();
  int count=Math.Min(oranges.Length,density==51?oranges.Length:Math.Min(14,n/density));
  for(int k=0;k<oranges.Length;k++)oranges[k].special=(k+1)*count/oranges.Length!=k*count/oranges.Length;
  // Limite seguro observado em uma rota por saída.
  foreach(var first in a.Where(q=>b.Block(q)==0).ToArray()){
   int cost=1;first.gone=true;bool golden=false;
   foreach(var q in a){
    if(q.gone)continue;
    if(b.Block(q)!=0)throw new InvalidDataException();
    cost++;
    if(q.special)foreach(var t in b.Targets(q,golden))t.gone=true;
    if(q.power==4)foreach(var t in a.Where(Board.White).Take(golden?6:3))t.gone=true;
    if(q.special||q.power>0)golden=q.power==5;
    q.gone=true;
   }
   guaranteed=Math.Min(guaranteed,n-cost);
   foreach(var q in a)q.gone=false;
  }
 }
 var next=new List<int>[n];var blocks=new int[n];
 var index=new Dictionary<Arrow,int>();
 var targets=new int[n][];int layers=0;
 for(int i=0;i<n;i++){next[i]=new List<int>();index[a[i]]=i;}
 for(int i=0;i<n;i++){
 var q=a[i];q.depth=1;
 var set=new HashSet<int>();
 for(int j=b.Step(q.p[0],q.d);j>=0;j=b.Step(j,q.d)){
 int k=index[b.grid[j]];
 if(set.Add(k)){next[k].Add(i);blocks[i]++;q.depth=Math.Max(q.depth,a[k].depth+1);}}
 layers=Math.Max(layers,q.depth);
 if(q.special)targets[i]=Enumerable.Range(0,n).Where(k=>!a[k].special&&a[k].power==0).OrderBy(k=>b.Distance(q,a[k])).ToArray();
 }
 int[] saved=new int[density==0?32:64];int silver=0,purple=0;
 int success=0,decisions=0,steps=0,ambiguous=0;
 var rng=new Random(64381+idx);
 for(int trial=0;trial<saved.Length;trial++){
 var left=(int[])blocks.Clone();var ready=new List<int>();
 for(int i=0;i<n;i++)if(left[i]==0)ready.Add(i);
 Action<int> take=k=>{
 a[k].gone=true;ready.Remove(k);
 left[k]=-1;foreach(int v in next[k])if(left[v]>0&&--left[v]==0)ready.Add(v);};
 int moves=0;bool boost=false;
 var passes=Enumerable.Range(0,n).Where(k=>a[k].power==6).ToArray();
 foreach(var q in a)q.gone=false;
 while(ready.Count!=0&&moves<n-(density==0?b.goal:0)){
 foreach(int k in passes)if(left[k]>0&&left[k]<=6&&b.Hit(a[k],boost)==0)ready.Add(k);
 int chosen=ready[rng.Next(ready.Count)];
 // Na segunda metade, adia poderes para medir o custo de perder oportunidades.
 if(trial%32>=16&&a[chosen].special){
 int start=rng.Next(ready.Count);
 for(int j=0;j<ready.Count;j++){int alt=ready[(start+j)%ready.Count];if(!a[alt].special){chosen=alt;break;}}}
 if(ready.Count>1){
 int lo=int.MaxValue,hi=0;
 foreach(int j in ready){
 int gain=0;foreach(int k in next[j])if(left[k]==1)gain++;
 if(a[j].special)gain+=Math.Min(6,ready.Count-1);
 if(a[j].power==4)gain+=3;
 lo=Math.Min(lo,gain);hi=Math.Max(hi,gain);}
 if(hi>lo)decisions++;else ambiguous++;}
 foreach(int k in passes)if(left[k]>0)ready.Remove(k);
 if(a[chosen].power==6&&left[chosen]>0)silver++;
 var eligible=a[chosen].special?new HashSet<int>(ready):null;
 take(chosen);moves++;steps++;
 int mult=boost?2:1;
 if(a[chosen].power==4){
  var white=Enumerable.Range(0,n).Where(k=>Board.White(a[k])).OrderByDescending(k=>next[k].Count(j=>left[j]==1)).Take(3*mult).ToArray();
  purple+=white.Length;foreach(int k in white)take(k);
 }
 if(a[chosen].special||a[chosen].power!=0)boost=a[chosen].power==5;
 if(a[chosen].special){
 int taken=0;foreach(int k in targets[chosen]){
 // A remoção da laranja e dos outros alvos não amplia a seleção.
 if(!eligible.Contains(k))continue;
 take(k);if(++taken==6*mult)break;}
 }}
 saved[trial]=n-moves;
 if(trial==31){purple=0;silver=0;}
 if(ready.Count==0)success++;
 }
 if(density>0){
  int cnt=a.Count(q=>q.special);
  int goal=density==51?original:Math.Min(guaranteed,saved.Take(32).OrderBy(v=>v).ElementAt(10));
  saved=saved.Skip(32).ToArray();
  return string.Join(";",id,n,density,cnt,a.Count(q=>q.power>0)+cnt,goal,guaranteed,saved.Sum(),purple,silver,saved.Take(16).Count(v=>v>=goal),saved.Skip(16).Count(v=>v>=goal),saved.Count(v=>v>=original));
 }
 double pressure=b.goal/(6.0*(n/51));
 int score=(int)Math.Round(100*(.31*(1-success/32.0)+.24*pressure+.18*Math.Min(1,layers/155.0)+.17*decisions/steps+.10*ambiguous/steps));
 return string.Join(";",mode,id,score,layers,b.goal,success,100*decisions/steps,100*ambiguous/steps,n);
 }
 static void Main(string[] args){
 if(args.Contains("--limits")){
  byte[] limits=new byte[33500];
  Parallel.For(0,6500,new ParallelOptions{MaxDegreeOfParallelism=6},idx=>{
   int mode=idx<2000?0:1+(idx-2000)/1500;
   int id=mode==0?idx+1:1+(idx-2000)%1500;
   var b=new Board(id,mode);
   var exits=b.a.Where(q=>b.Block(q)==0).ToArray();
   for(int tier=mode==0?Board.Tier(id):0;tier<=(mode==0?Board.Tier(id):6);tier++){
    b.Equip(tier,true);int goal=b.goal;
    foreach(var first in exits){
     first.gone=true;bool boost=false;int bonus=0;
     foreach(var q in b.a){
      if(q.gone)continue;
      if(b.Block(q)!=0)throw new InvalidDataException();
      if(q.special)foreach(var t in b.Targets(q,boost)){t.gone=true;bonus++;}
      if(q.power==4)foreach(var t in b.a.Where(Board.White).Take(boost?6:3)){t.gone=true;bonus++;}
      if(q.special||q.power>0)boost=q.power==5;
      q.gone=true;
     }
     goal=Math.Min(goal,bonus);
     foreach(var q in b.a)q.gone=false;
    }
    limits[Board.LimitIndex(mode,id,tier)]=(byte)goal;
   }
  });
  File.WriteAllBytes("assets/Limits.bin",limits);return;
 }
 if(args.Contains("--balance")){
  var report=new string[6001];report[0]="fase;setas;densidade;laranjas;especiais;meta;economiaGarantida;somaEconomia32;somaRoxa32;travessias32;vitorias16;adiando16;metaAntiga32";
  Parallel.For(0,6000,new ParallelOptions{MaxDegreeOfParallelism=6},i=>report[i+1]=Measure(i/3,new[]{51,68,85}[i%3]));
  File.WriteAllLines("docs/equilibrio.csv",report);return;
 }
 string[] lines=new string[6501];lines[0]="mode;id;score;layers;required;wins32;decisionsPct;tiesPct;arrows";
 Parallel.For(0,6500,new ParallelOptions{MaxDegreeOfParallelism=8},i=>lines[i+1]=Measure(i));
 File.WriteAllLines("assets/Strategy.csv",lines);
 }}