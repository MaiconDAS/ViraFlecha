using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

// Simulações determinísticas, independentes do desempenho de um jogador.
class Analyze {
 static string Measure(int idx){
 int mode=idx<2000?0:1+(idx-2000)/1500;
 int id=mode==0?idx+1:1+(idx-2000)%1500;
 var b=new Board(id,mode);b.Equip(mode==0?Board.Tier(id):1);var a=b.a;int n=a.Count;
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
 int success=0,decisions=0,steps=0,ambiguous=0;
 var rng=new Random(64381+idx);
 for(int trial=0;trial<32;trial++){
 var left=(int[])blocks.Clone();var ready=new List<int>();
 for(int i=0;i<n;i++)if(left[i]==0)ready.Add(i);
 Action<int> take=k=>{
 a[k].gone=true;ready.Remove(k);
 left[k]=-1;foreach(int v in next[k])if(left[v]>0&&--left[v]==0)ready.Add(v);};
 int moves=0,credits=0;bool boost=false;
 var passes=Enumerable.Range(0,n).Where(k=>a[k].power==4||a[k].power==6).ToArray();
 foreach(var q in a)q.gone=false;
 while(ready.Count!=0&&moves<n-b.goal+credits){
 foreach(int k in passes)if(left[k]>0&&left[k]<=6&&b.Hit(a[k],boost)==0)ready.Add(k);
 int chosen=ready[rng.Next(ready.Count)];
 // Na segunda metade, adia poderes para medir o custo de perder oportunidades.
 if(trial>=16&&a[chosen].special){
 int start=rng.Next(ready.Count);
 for(int j=0;j<ready.Count;j++){int alt=ready[(start+j)%ready.Count];if(!a[alt].special){chosen=alt;break;}}}
 if(ready.Count>1){
 int lo=int.MaxValue,hi=0;
 foreach(int j in ready){
 int gain=0;foreach(int k in next[j])if(left[k]==1)gain++;
 if(a[j].special)gain+=5;
 if(a[j].power==2)gain+=2;
 if(a[j].power==4)gain+=left[j];
 lo=Math.Min(lo,gain);hi=Math.Max(hi,gain);}
 if(hi>lo)decisions++;else ambiguous++;}
 foreach(int k in passes)if(left[k]>0)ready.Remove(k);
 take(chosen);moves++;steps++;
 int mult=boost?2:1;
 if(a[chosen].power==2)credits+=2*mult;
 if(a[chosen].power==4)foreach(var q in b.Extras(a[chosen],boost))take(index[q]);
 if(a[chosen].special||a[chosen].power!=0)boost=a[chosen].power==5;
 if(a[chosen].special){
 int taken=0,limit=8*mult;foreach(int k in targets[chosen]){
 if(left[k]<0)continue;
 if(taken<8&&b.Distance(a[chosen],a[k])>b.radius2)limit=Math.Min(limit,Math.Max(5,taken)*mult);
 if(taken>=limit)break;
 take(k);if(++taken==limit)break;}
 }}
 if(ready.Count==0)success++;
 }
 double pressure=b.goal/(8.0*(n/51));
 int score=(int)Math.Round(100*(.31*(1-success/32.0)+.24*pressure+.18*Math.Min(1,layers/155.0)+.17*decisions/steps+.10*ambiguous/steps));
 return string.Join(";",mode,id,score,layers,b.goal,success,100*decisions/steps,100*ambiguous/steps,n);
 }
 static void Main(){
 string[] lines=new string[6501];lines[0]="mode;id;score;layers;required;wins32;decisionsPct;tiesPct;arrows";
 Parallel.For(0,6500,new ParallelOptions{MaxDegreeOfParallelism=8},i=>lines[i+1]=Measure(i));
 File.WriteAllLines("assets/Strategy.csv",lines);
 }}