using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Diagnostics;
class Arrow {
 public List<int> p=new List<int>(); // head first
 public int depth;public int d; public bool special; public bool gone,red; public double start=-100; public int hit;
 public bool firstHit,absorbed;
 public double Approach {get{return .048+Math.Min(.065,hit*.004);}}
 public double Recoil {get{return Approach+.082;}}
 public float Travel(double age){
 if(age<=0||age>=Recoil)return 0;
 double t=(age-Approach)/.082;
 double progress=t<0?age/Approach:(1-t)*(1-t)*(1+2*t);
 return (float)((hit-.59)*progress);
 }
}
class Board {
 public int w,h,n; public List<Arrow> a=new List<Arrow>(); public Arrow[] grid;
 public int Step(int i,int d){
 if(d==1 && i%w==w-1 || d==-1 && i%w==0)return -1;
 i+=d;return i<0||i>=n?-1:i;}
 public int Block(Arrow b){
 int k=1;
 for(int j=Step(b.p[0],b.d);j>=0;j=Step(j,b.d),k++)if(grid[j]!=null&&!grid[j].gone)return k;
 return 0;}
 public int goal;public double radius2;
 public Arrow[] Targets(Arrow b){
 // O raio só determina o tamanho do bônus. A busca alcança todo o mapa.
 var near=a.Where(q=>!q.gone&&!q.red&&!q.special).OrderBy(q=>Distance(b,q)).Take(8).ToArray();
 int count=Math.Max(5,near.Count(q=>Distance(b,q)<=radius2));
 return near.Take(count).ToArray();}
 public int Distance(Arrow b,Arrow q){
 int x=b.p[0]%w-q.p[0]%w,y=b.p[0]/w-q.p[0]/w;return x*x+y*y;}
 public Board(int level){
 int tierLevel=level<=5100?level:5100+(level-5100)/10;double reach=15-((tierLevel-1)/10+((tierLevel-1)/100)*3)/155.0;radius2=reach*reach;
 using(var r=new BinaryReader(typeof(Board).Assembly.GetManifestResourceStream("Fases"))){
 r.BaseStream.Position=(level-1)*4;
 int begin=r.ReadInt32(),end=r.ReadInt32();r.BaseStream.Position=begin;
 w=r.ReadByte();h=r.ReadByte();goal=r.ReadByte();n=w*h;grid=new Arrow[n];
 int filled=0;int[] directions={1,-1,w,-w};
 while(r.BaseStream.Position<end){
 Arrow q=new Arrow();int j=r.ReadUInt16(),flags=r.ReadByte(),len=flags&127;
 q.special=(flags&128)!=0;int bits=0;
 for(int i=0;i<len;i++){
 if(i>0){
 if((i-1)%4==0)bits=r.ReadByte();
 j=Step(j,directions[bits&3]);bits>>=2;}
 if(j<0||grid[j]!=null)throw new InvalidDataException();
 grid[j]=q;q.p.Add(j);filled++;}
 q.d=q.p[0]-q.p[1];a.Add(q);}
 if(r.BaseStream.Position!=end||filled!=n||a.Count(q=>q.special)!=a.Count/51)throw new InvalidDataException();
 }}
}
class Fluxo:Form{
 const int Total=10000;
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [STAThread] static void Main(){SetProcessDPIAware();Application.EnableVisualStyles();Application.Run(new Fluxo());}
 string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Fluxo-campanha100.txt");
 Board board;int level=1,lives,removed,moves;
 bool drag,failed,menu=true;
 Arrow pressed;double pressedAt;
 bool holding{get{return pressed!=null&&!drag&&Now-pressedAt>=.23;}}
 byte[] checkpoint;
 int savedMoves,savedRemoved;
 bool savedRed;
 bool choosing{get{return lives==0&&checkpoint!=null;}}
 Rectangle ContinueBox{get{return new Rectangle(W/2+6,H/2+36,222,50);}}
 Rectangle FreshBox{get{return new Rectangle(W/2-228,H/2+36,222,50);}}
 void MarkHalf(){
 if(checkpoint!=null||removed*2<board.a.Count||modal)return;
 Sound(4);savedMoves=moves;savedRemoved=removed;
 checkpoint=board.a.Select(q=>(byte)(q.gone?1:q.red?2:0)).ToArray();
 savedRed=checkpoint.Contains((byte)2);
 }
 void ResumeHalf(){ClearLayer();
 for(int i=0;i<board.a.Count;i++){
 Arrow q=board.a[i];q.gone=checkpoint[i]==1;q.red=checkpoint[i]==2;q.start=-100;q.hit=0;q.absorbed=false;}
 lives=6;moves=savedMoves;removed=savedRemoved;
 hover=pressed=null;down=Point.Empty;finish=-10;born=Now;
 zoom=1;px=py=0;LayoutBoard();Cursor=Cursors.Default;Wake(.6);}
 void DrawChoice(){
 int x=W/2,y=H/2;
 Box(x-260,y-127,520,254,panel,23);
 Label("Sem vidas",x,y-81,29,headline,true);
 Label("De onde quer continuar com 6 vidas?",x,y-36,17,ink,true,false);
 Label("Checkpoint de 50%   •   "+(board.a.Count-savedRemoved)+" setas   •   "+(board.a.Count-board.goal-savedMoves)+" jogadas",x,y-4,14,muted,true,false);
 Box(FreshBox.X,FreshBox.Y,222,50,subtle,13);
 Box(ContinueBox.X,ContinueBox.Y,222,50,mint,13);
 Label("Começar do zero",x-117,y+61,16,headline,true);
 Label("Voltar ao checkpoint",x+117,y+61,16,BackColor,true);}
 void Init(bool read){
 checkpoint=null;savedRed=false;Cursor=Cursors.Default;
 if(read)try{int v=int.Parse(File.ReadAllText(path));if(v>=1&&v<=Total)level=v;}catch{}
 board=new Board(level);ProfileMap();lives=6;removed=moves=0;finish=-10;
 zoom=1;px=py=0;hover=pressed=null;down=Point.Empty;born=Now;LayoutBoard();Wake(.6);}
 void Advance(bool exit=false){
 bool final=won&&level==Total;
 if(won)level=final?1:level+1;
 menu=exit;Init(false);}
 void Save(){
 try{File.WriteAllText(path,(level==Total?1:level+1).ToString());failed=false;}catch{failed=true;}}
 float zoom=1,px,py,s,ox,oy; Point down; float oldx,oldy;
 Arrow hover,hint; double until,born,finish=-10;
 Stopwatch clock=Stopwatch.StartNew();double Now{get{return clock.Elapsed.TotalSeconds;}}
 Timer timer=new Timer{Interval=8};
 int W{get{return ClientSize.Width;}}int H{get{return ClientSize.Height;}}
 bool won{get{return removed==board.a.Count;}}
 bool modal{get{return won||lives==0||exhausted;}}
 Color mint=Color.FromArgb(81,235,195),ink=Color.FromArgb(189,204,244),muted=Color.FromArgb(143,162,195),panel=Color.FromArgb(28,39,62);
 void Wake(double seconds){until=Math.Max(until,Now+seconds);timer.Start();Invalidate();}
 public Fluxo(){
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="ViraFlecha   •   10.000 fases";MinimumSize=new Size(940,600);WindowState=FormWindowState.Maximized;
 DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.FromArgb(13,20,36);
 timer.Tick+=(o,e)=>{PlayImpacts();if(modal&&!won&&!choosing&&Now-finish>2.65)Advance();Invalidate();if(Now>until)timer.Stop();};
 ReadPrefs();Init(true);
 }
 void LayoutBoard(){
 s=Math.Min((W-58f)/board.w,(H-142f)/board.h)*zoom;
 float mx=Math.Max(0,(board.w*s-W+58)/2),my=Math.Max(0,(board.h*s-H+142)/2);
 px=Math.Max(-mx,Math.Min(mx,px));py=Math.Max(-my,Math.Min(my,py));
 ox=W/2f+px-(board.w-1)*s/2;oy=H/2f+20+py-(board.h-1)*s/2;
 }
 PointF P(int i){return new PointF(ox+i%board.w*s,oy+i/board.w*s);}
 int budget{get{return board.a.Count-board.goal-moves;}}
 bool impossible{get{return board.goal>0&&board.a.Count-removed-budget>8*board.a.Count(q=>q.special&&!q.gone)+board.a.Count(q=>q.red&&!q.gone)+Math.Max(0,lives-1);}}
 bool exhausted{get{return !won&&(budget<=0||impossible);}}
 Arrow previewSource;
 int previewRemoved=-1;
 HashSet<Arrow> preview=new HashSet<Arrow>();
 Color Danger{get{return light?Color.FromArgb(198,36,66):Color.FromArgb(255,100,121);}}
 Color orange=Color.FromArgb(255,153,65);
 readonly Effects fx=new Effects();
 int volume=45;
 bool silent,sliding;
 void Sound(int id){if(Visible)fx.Play(id);}
 void ApplyVolume(){fx.Volume(silent?0:volume);}
 Rectangle Slider{get{return new Rectangle(W/2-198,H/2+21,396,38);}}
 Rectangle MuteBox{get{return new Rectangle(W/2-205,H/2+67,410,46);}}
 void SetVolume(int x){
 volume=Math.Min(100,Math.Max(0,(int)Math.Round((x-Slider.Left)*100.0/Slider.Width)));
 if(volume>0)silent=false;
 ApplyVolume();Invalidate();}
 void EndSlide(){
 if(!sliding)return;
 sliding=false;Capture=false;WritePrefs();Sound(0);Invalidate();}
 void DrawSettings(int x,int y){
 Box(x-247,y-223,494,446,subtle,25);Box(x-246,y-222,492,444,paper,24);
 Label("Configurações",x,y-181,25,headline,true);
 Label("Tema do jogo",x-205,y-141,15,muted);
 Button(LightBox,light?"✓  Claro":"Claro",light);Button(DarkBox,light?"Escuro":"✓  Escuro",!light);
 Box(x-205,y-43,410,1,subtle,0);
 Label("Volume dos efeitos",x-205,y-11,16,headline);
 Label(volume+"%",x+178,y-11,16,silent?ink:mint,true);
 int pos=Slider.Left+(int)Math.Round(volume*Slider.Width/100.0);
 Box(Slider.Left,y+36,Slider.Width,8,subtle,4);
 if(pos>Slider.Left)Box(Slider.Left,y+36,pos-Slider.Left,8,silent?ink:mint,4);
 Box(pos-11,y+29,22,22,silent?ink:mint,11);
 Box(pos-5,y+35,10,10,paper,5);
 Label("Silenciar",x-205,y+90,16,headline);
 Box(x+149,y+76,54,28,silent?mint:subtle,14);
 Box(x+(silent?178:153),y+80,20,20,silent?BackColor:headline,10);
 Button(BackBox,"Voltar",false);}
 bool light,settings;
 Color paper,subtle,dots,headline;
 int wins,perfect,totalArrows,bestCombo,roundBest,errors;
 int layers,turns,longest,openings;
 string prefs{get{return path+".viraflecha";}}
 void ReadPrefs(){
 try{var v=File.ReadAllLines(prefs).Select(int.Parse).ToArray();
 if(v.Length>=8)gridOn=v[7]!=0;if(v.Length>=7){volume=Math.Max(0,Math.Min(100,v[5]));silent=v[6]!=0;}if(v.Length>=5){light=v[0]==1;wins=v[1];perfect=v[2];totalArrows=v[3];bestCombo=v[4];}}catch{}
 ApplyVolume();Palette();}
 void WritePrefs(){
 try{File.WriteAllLines(prefs,new[]{light?1:0,wins,perfect,totalArrows,bestCombo,volume,silent?1:0,gridOn?1:0}.Select(v=>v.ToString()));}catch{failed=true;}}
 void Palette(){
 ClearLayer();
 BackColor=light?Color.FromArgb(244,248,250):Color.FromArgb(13,20,36);
 paper=light?Color.White:Color.FromArgb(17,29,48);
 panel=light?Color.FromArgb(229,239,244):Color.FromArgb(28,43,66);
 subtle=light?Color.FromArgb(204,220,230):Color.FromArgb(48,67,93);
 dots=light?Color.FromArgb(189,206,218):Color.FromArgb(51,66,94);
 ink=light?Color.FromArgb(40,66,103):Color.FromArgb(189,204,244);
 headline=light?Color.FromArgb(15,35,60):Color.White;
 mint=light?Color.FromArgb(0,116,98):Color.FromArgb(85,237,198);
 orange=light?Color.FromArgb(185,74,0):Color.FromArgb(255,155,75);
 muted=light?Color.FromArgb(76,99,123):Color.FromArgb(157,176,207);
 Invalidate();}
 void ProfileMap(){
 roundBest=errors=layers=turns=longest=openings=0;
 foreach(var q in board.a){
 int depth=1;
 for(int i=board.Step(q.p[0],q.d);i>=0;i=board.Step(i,q.d))depth=Math.Max(depth,1+board.grid[i].depth);
 q.depth=depth;if(depth==1)openings++;
 layers=Math.Max(layers,depth);longest=Math.Max(longest,q.p.Count);
 for(int i=2;i<q.p.Count;i++)if(q.p[i]-q.p[i-1]!=q.p[i-1]-q.p[i-2])turns++;
 }}
 Rectangle StartBox{get{return new Rectangle(W/2-329,H/2+130,295,56);}}
 Rectangle Options{get{return new Rectangle(W/2+151,H/2-195,176,42);}}
 Rectangle LightBox{get{return new Rectangle(W/2-205,H/2-116,195,54);}}
 Rectangle DarkBox{get{return new Rectangle(W/2+10,H/2-116,195,54);}}
 Rectangle BackBox{get{return new Rectangle(W/2-104,H/2+146,208,43);}}
 void StartGame(){menu=false;born=Now;hover=null;Cursor=Cursors.Default;Wake(.55);}
 void Button(Rectangle r,string title,bool primary){
 bool hot=r.Contains(PointToClient(MousePosition));
 Color c=primary?mint:panel;
 if(hot){r.Offset(0,-1);c=primary?(light?Color.FromArgb(0,94,83):Color.FromArgb(135,255,216)):subtle;}
 if(primary)Box(r.Left,r.Top+3,r.Width,r.Height,Color.FromArgb(54,mint),14);
 else Box(r.Left-1,r.Top-1,r.Width+2,r.Height+2,hot?mint:subtle,14);
 Box(r.Left,r.Top,r.Width,r.Height,c,13);
 Label(title,r.Left+r.Width/2,r.Top+r.Height/2,primary?18:15,primary?BackColor:headline,true);}
 void MenuClick(Point p){
 if(settings&&Slider.Contains(p)){sliding=true;Capture=true;SetVolume(p.X);return;}
 if(settings&&MuteBox.Contains(p)){silent=!silent;ApplyVolume();WritePrefs();Sound(3);Invalidate();return;}
 if(settings?BackBox.Contains(p)||LightBox.Contains(p)||DarkBox.Contains(p):Options.Contains(p)||StartBox.Contains(p))Sound(3);
 if(settings){
 if(BackBox.Contains(p))settings=false;
 else if(LightBox.Contains(p)||DarkBox.Contains(p)){light=LightBox.Contains(p);Palette();WritePrefs();}
 }else if(Options.Contains(p))settings=true;
 else if(StartBox.Contains(p))StartGame();
 Invalidate();}
 void Stat(int x,int y,string value,string caption){
 Label(value,x,y,22,headline);Label(caption,x,y+24,13,muted,false,false);}
 void DrawMenu(){
 int x=W/2,y=H/2;
 Box(0,0,W,H,Color.FromArgb(218,BackColor),0);
 if(settings){
 DrawSettings(x,y);return;}
 for(int i=18;i>0;i-=3)Box(x-368-i,y-226-i,736+2*i,462+2*i,Color.FromArgb(light?5:12,0,10,25),27+i);
 Box(x-368,y-231,736,462,subtle,27);Box(x-367,y-230,734,460,paper,26);
 Brand.Mark(g,x-335,y-204,58,mint,orange);
 Label("ViraFlecha",x-266,y-176,32,headline);
 Button(Options,"Configurações",false);
 Box(x-329,y-128,656,1,subtle,0);
 Label("CAMPANHA    /    10.000 FASES",x-329,y-95,12,mint);
 Label("Fase "+level,x-331,y-51,39,headline);
 Label(board.w+" × "+board.h+"    •    "+board.a.Count+" setas    •    "+board.a.Count(q=>q.special)+" especiais",x-329,y-7,16,ink);
 Label("Limite de "+budget+" jogadas",x-329,y+31,18,headline);
 Label("Laranja   •   5 a 8 brancas próximas",x-329,y+61,14,orange);
 Label("Segure uma seta para ver a trajetória.",x-329,y+93,14,muted,false,false);
 Button(StartBox,"Iniciar   →",true);
 Box(x-5,y-100,1,285,subtle,0);
 int a=x+24;
 Box(a-12,y-113,334,128,Color.FromArgb(110,panel),16);
 Box(a-12,y+31,334,169,Color.FromArgb(110,panel),16);
 Label("NESTE MAPA",a,y-95,12,mint);
 Stat(a,y-60,turns.ToString(),"curvas");Stat(a+158,y-60,layers.ToString(),"camadas");
 Label( "Maior seta   "+longest+" casas   •   "+openings+(openings==1?" saída livre":" saídas livres"),a,y+1,14,ink,false,false);
 Label("SEU HISTÓRICO",a,y+51,12,mint);
 Stat(a,y+82,wins.ToString(),"vitórias");Stat(a+158,y+82,perfect.ToString(),"sem erros");
 Stat(a,y+147,totalArrows.ToString("N0"),"setas nas vitórias");Stat(a+158,y+147,bestCombo.ToString(),"maior combo");
 }
 void Victory(){
 int x=W/2,y=H/2;
 Box(x-260,y-133,520,266,paper,24);
 Label(level==Total?"Campanha concluída!":"Fase "+level+" concluída!",x,y-83,28,mint,true);
 Label(moves+" jogadas   •   "+errors+(errors==1?" erro":" erros")+"   •   Combo máximo de "+roundBest,x,y-29,16,ink,true);
 Label(level==Total?"Próximo ciclo a partir da fase 1":"Fase "+(level+1)+" desbloqueada",x,y+4,15,muted,true,false);
 Button(FreshBox,"Sair",false);Button(ContinueBox,"Próximo   →",true);}
 Arrow At(Point p){
 if(p.Y<84||p.Y>H-44)return null;
 float x=(p.X-ox)/s,y=(p.Y-oy)/s;
 Arrow result=null;double best=.61*.61,second=10;
 // Todo segmento liga células adjacentes. Só os quatro cantos podem atingir o cursor.
 int left=(int)Math.Floor(x),top=(int)Math.Floor(y);
 for(int row=Math.Max(0,top);row<=Math.Min(board.h-1,top+1);row++)
 for(int col=Math.Max(0,left);col<=Math.Min(board.w-1,left+1);col++){
 var b=board.grid[row*board.w+col];
 if(b.gone||b==result)continue;
 double dist=10;
 for(int i=1;i<b.p.Count;i++){
 int u=b.p[i-1],v=b.p[i],w=board.w;
 double dx=x-Math.Max(Math.Min(u%w,v%w),Math.Min(x,Math.Max(u%w,v%w)));
 double dy=y-Math.Max(Math.Min(u/w,v/w),Math.Min(y,Math.Max(u/w,v/w)));
 dist=Math.Min(dist,dx*dx+dy*dy);}
 if(dist<best){second=result==null?10:best;best=dist;result=b;}
 else second=Math.Min(second,dist);
 }
 return second-best<.028?null:result;
 }

 void Release(Arrow source){
 // Uma jogada pode destravar várias setas que já custaram uma vida.
 moves++;
 double time=source.start;
 int batch=0;
 while(source!=null){
 var group=new List<Arrow>{source};
 if(source.special)Sound(2);else if(batch==0)Sound(0);
 if(source.special)group.AddRange(board.Targets(source));
 int k=0;
 foreach(var q in group){
 q.absorbed=q!=source;q.gone=true;q.hit=0;q.start=time-.012+.104*batch+.045*k++;removed++;
 Wake(q.start-time+(q.absorbed?.19:.48));
 }
 batch++;
 source=lives==6&&!savedRed?null:board.a.FirstOrDefault(q=>q.red&&!q.gone&&board.Block(q)==0);
 }}
 struct Impact { public double due; public bool lost,last; }
 readonly List<Impact> impacts=new List<Impact>();
 void PlayImpacts(){
 for(int i=impacts.Count-1;i>=0;i--){
 var impact=impacts[i];if(Now<impact.due)continue;
 Sound(1);if(impact.lost)Sound(6);if(impact.last)Sound(7);
 impacts.RemoveAt(i);
 }}
 void Play(Arrow b){
 if(menu||b==null||b.gone||modal||(Now-b.start<b.Recoil&&board.Block(b)>0))return;
 hint=hover=null;b.hit=board.Block(b);b.start=Now;
 if(b.hit>0){
 b.firstHit=!b.red;
 if(b.firstHit){errors++;lives--;b.red=true;}
 impacts.Add(new Impact{lost=b.firstHit,last=lives==0,due=b.start+b.Approach-.023});
 }
 else {int before=removed;Release(b);roundBest=Math.Max(roundBest,removed-before);MarkHalf();}
 if(won||lives==0||exhausted)finish=Now;
 if(won){Sound(5);Save();wins++;if(errors==0)perfect++;totalArrows+=removed;bestCombo=Math.Max(bestCombo,roundBest);WritePrefs();}Wake(modal?2.8:b.special?.54:b.hit==0?.48:.21);
 }
 bool gridOn,gridKey;
 Rectangle GridBox{get{return new Rectangle(W-151,H-39,134,32);}}
 void ToggleGrid(){
 gridOn=!gridOn;ClearLayer();WritePrefs();Sound(3);Invalidate();}
 protected override void OnKeyDown(KeyEventArgs e){
 if(e.KeyCode==Keys.G&&!e.Control&&!e.Alt&&!menu&&!modal&&!gridKey){gridKey=true;ToggleGrid();e.Handled=true;}
 base.OnKeyDown(e);}
 protected override void OnKeyUp(KeyEventArgs e){
 if(e.KeyCode==Keys.G)gridKey=false;base.OnKeyUp(e);}
 protected override void OnActivated(EventArgs e){base.OnActivated(e);fx.Focus(true);}
 protected override void OnDeactivate(EventArgs e){fx.Focus(false);gridKey=false;base.OnDeactivate(e);}
 void DrawGridSwitch(){
 var q=GridBox;
 Box(q.Left,q.Top,q.Width,q.Height,panel,11);
 Label("Grade  G",q.Left+12,q.Top+16,13,gridOn?mint:ink);
 Box(q.Right-51,q.Top+6,40,20,gridOn?mint:subtle,10);
 Box(q.Right-(gridOn?28:48),q.Top+9,14,14,gridOn?BackColor:headline,7);}
 void GridLines(){
 if(!gridOn)return;
 using(var pen=new Pen(Color.FromArgb(light?43:49,ink),Math.Max(1,s*.026f))){
 for(int col=0;col<board.w;col++)g.DrawLine(pen,P(col),P(board.n-board.w+col));
 for(int row=0;row<board.n;row+=board.w)g.DrawLine(pen,P(row),P(row+board.w-1));
 }}
 protected override void OnMouseDown(MouseEventArgs e){
 if(e.Button!=MouseButtons.Left)return;
 if(won&&Now-finish>1.12){
 if(ContinueBox.Contains(e.Location))Advance();else if(FreshBox.Contains(e.Location))Advance(true);
 return;}
 if(choosing&&Now-finish>1.12){
 if(ContinueBox.Contains(e.Location))ResumeHalf();
 else if(FreshBox.Contains(e.Location))Init(false);
 return;}
 if(modal)return;
 if(menu){MenuClick(e.Location);return;}
 if(GridBox.Contains(e.Location)){ToggleGrid();return;}
 if(e.Y<84||e.Y>H-44)return;
 down=e.Location;oldx=px;oldy=py;drag=false;pressed=hover=At(down);pressedAt=Now;Capture=true;Wake(.25);}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);if(pressed==null&&hover!=null){hover=null;Invalidate();}}
 protected override void OnMouseMove(MouseEventArgs e){
 if(sliding){SetVolume(e.X);return;}
 if(menu){var p=e.Location;bool hot=settings?(Slider.Contains(p)||MuteBox.Contains(p)||LightBox.Contains(p)||DarkBox.Contains(p)||BackBox.Contains(p)):(StartBox.Contains(p)||Options.Contains(p));Cursor=hot?Cursors.Hand:Cursors.Default;Invalidate();return;}
 if(choosing||won){Invalidate();Cursor=ContinueBox.Contains(e.Location)||FreshBox.Contains(e.Location)?Cursors.Hand:Cursors.Default;return;}
 if(board==null||modal)return;
 if(!down.IsEmpty){
 int x=e.X-down.X,y=e.Y-down.Y;
 if(drag||(zoom>1&&!holding&&x*x+y*y>196)){drag=true;px=oldx+x;py=oldy+y;pressed=hover=null;Invalidate();}
 return;}
 var b=At(e.Location);if(b!=hover){hover=b;Invalidate();}
 Cursor=b==null&&!GridBox.Contains(e.Location)?Cursors.Default:Cursors.Hand;}
 protected override void OnMouseCaptureChanged(EventArgs e){
 base.OnMouseCaptureChanged(e);if(!Capture){EndSlide();pressed=null;down=Point.Empty;Invalidate();}}
 protected override void OnMouseUp(MouseEventArgs e){
 if(e.Button!=MouseButtons.Left)return;
 if(sliding){SetVolume(e.X);EndSlide();return;}
 Arrow b=pressed;bool fire=b!=null&&!holding&&!drag&&ClientRectangle.Contains(e.Location);
 pressed=null;down=Point.Empty;Capture=false;Invalidate();if(fire){Play(b);Update();}}
 void Guide(){
 var b=pressed;int hit=board.Block(b),j=b.p[0],end=j;
 while((j=board.Step(j,b.d))>=0)end=j;
 PointF from=P(b.p[0]),to=P(end);
 to.X+=Math.Sign(b.d==1||b.d==-1?b.d:0)*s*.8f;
 to.Y+=Math.Sign(Math.Abs(b.d)==board.w?b.d:0)*s*.8f;
 Color c=hit==0?mint:Color.FromArgb(255,95,114);
 using(var dark=new Pen(Color.FromArgb(195,BackColor),Math.Max(5,s*.32f)))
 using(var line=new Pen(c,Math.Max(2,s*.12f))){
 g.DrawLine(dark,from,to);line.DashStyle=DashStyle.Dash;g.DrawLine(line,from,to);
 if(hit!=0){
 PointF target=P(b.p[0]+hit*b.d);line.DashStyle=DashStyle.Solid;
 g.DrawLine(line,from,target);float r=s*.45f;
 g.DrawEllipse(line,target.X-r,target.Y-r,r*2,r*2);}
 }}
 protected override void OnMouseWheel(MouseEventArgs e){
 if(menu||modal||!down.IsEmpty)return;
 float z=Math.Min(5,Math.Max(1,zoom*(float)Math.Pow(1.18,e.Delta/120.0)));
 px+=(e.X-W/2f-px)*(1-z/zoom);py+=(e.Y-H/2f-20-py)*(1-z/zoom);zoom=z;hover=null;LayoutBoard();Invalidate();}
 Graphics g;
 void Box(int x,int y,int w,int h,Color c,int r=12){
 if(w<=0)return;r=Math.Min(r,Math.Min(w,h)/2);
 using(var brush=new SolidBrush(c))using(var p=new GraphicsPath()){
 if(r==0){g.FillRectangle(brush,x,y,w,h);return;}
 int d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();g.FillPath(brush,p);}}
 void Label(string str,float x,float y,float size,Color c,bool center=false,bool bold=true){
 using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
 using(var b=new SolidBrush(c))using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center})
 g.DrawString(str,f,b,x,y,fmt);}
 void Shaft(Pen pen,List<PointF> points){
 using(var line=new GraphicsPath()){
 PointF prev=points[0];
 for(int i=1;i<points.Count-1;i++){
 var a=points[i-1];var b=points[i];var c=points[i+1];
 float ux=a.X-b.X,uy=a.Y-b.Y,vx=c.X-b.X,vy=c.Y-b.Y;
 if(ux*vy==uy*vx)continue;
 float u=Math.Abs(ux)+Math.Abs(uy),v=Math.Abs(vx)+Math.Abs(vy);
 float r=Math.Min(.315f*s,Math.Min(u,v)*.48f);
 PointF start=new PointF(b.X+r*ux/u,b.Y+r*uy/u),end=new PointF(b.X+r*vx/v,b.Y+r*vy/v);
 line.AddLine(prev,start);
 line.AddBezier(start,new PointF(b.X+.448f*r*ux/u,b.Y+.448f*r*uy/u),new PointF(b.X+.448f*r*vx/v,b.Y+.448f*r*vy/v),end);
 prev=end;}
 line.AddLine(prev,points[points.Count-1]);g.DrawPath(pen,line);}}
 void Tip(Brush brush,PointF h,float dx,float dy){
 using(var shape=new GraphicsPath()){
 // Coordenadas locais em unidades de célula. A ponta tem três cantos arredondados.
 shape.AddBezier(.29f,-.076f,.354f,-.04f,.354f,.04f,.29f,.076f);
 shape.AddLine(.29f,.076f,-.17f,.285f);
 shape.AddBezier(-.17f,.285f,-.245f,.32f,-.30f,.28f,-.28f,.195f);
 shape.AddBezier(-.28f,.195f,-.24f,.04f,-.24f,-.04f,-.28f,-.195f);
 shape.AddBezier(-.28f,-.195f,-.30f,-.28f,-.245f,-.32f,-.17f,-.285f);
 shape.CloseFigure();
 using(var m=new Matrix(s*dx,s*dy,-s*dy,s*dx,h.X,h.Y)){shape.Transform(m);g.FillPath(brush,shape);}
 }}
 void DrawArrow(Arrow b,double now){
 double age=now-b.start;
 if(b.gone&&age>=(b.absorbed?.17:.46))return;
 if(b.special&&b.gone&&age>=0){var center=P(b.p[0]);float radius=(float)(s*(.5+age*10));using(var ring=new Pen(Color.FromArgb((int)(200*(1-age/.46)),orange),3))g.DrawEllipse(ring,center.X-radius,center.Y-radius,2*radius,2*radius);}
 int n=b.p.Count-1;float dx=b.d==1?1:b.d==-1?-1:0,dy=b.d==board.w?1:b.d==-board.w?-1:0;
 PointF head=P(b.p[0]);
 float shift=0;
 Color color=b==hint?Color.FromArgb(255,195,84):b==hover?mint:b.red?Color.FromArgb(255,105,125):ink;
 if(preview.Contains(b))color=light?Color.FromArgb(174,95,0):Color.FromArgb(255,211,119);
 if(b.special&&b!=hover&&b!=hint)color=b.red?Color.FromArgb(255,98,65):orange;
 if(b.absorbed&&b.gone&&age>=0){
 color=Color.FromArgb((int)(255*(1-age/.17)),orange);}
 else if(b.gone&&age>=0){
 float dist=dx>0?W-head.X:dx<0?head.X:dy>0?H-head.Y:head.Y;
 shift=(float)((dist/s+n+2)*(.84+.16*age/.46)*age/.46);color=b.special?orange:mint;}
 else if(age<0)color=b.red?Color.Salmon:orange;
 else if(b.hit>0&&age<b.Recoil){
 shift=b.Travel(age);
 bool approaching=age<b.Approach;
 color=approaching&&b.firstHit?(b.special?orange:ink):Danger;
 if(!approaching){
 float t=(float)((age-b.Approach)/.082);
 float r=s*(.22f+.34f*t);
 using(var pulse=new Pen(Color.FromArgb((int)(195*(1-t)),Danger),Math.Max(1,s*.075f)))
 g.DrawEllipse(pulse,head.X+dx*(b.hit-.39f)*s-r,head.Y+dy*(b.hit-.39f)*s-r,2*r,2*r);
 }}
 else if(b.red)color=Danger;
 var pts=new List<PointF>();
 if(shift<n){
 int index=n-(int)shift;float frac=shift-(int)shift;
 PointF t=P(b.p[index]),q=P(b.p[index-1]);
 pts.Add(new PointF(t.X+(q.X-t.X)*frac,t.Y+(q.Y-t.Y)*frac));
 for(int i=index-1;i>=0;i--)pts.Add(P(b.p[i]));
 }else pts.Add(new PointF(head.X+(shift-n)*dx*s,head.Y+(shift-n)*dy*s));
 head.X+=shift*dx*s;head.Y+=shift*dy*s;
 pts.Add(head);
 bool hot=b==hover&&!b.gone;
 if(hot){
 using(var halo=new Pen(Color.FromArgb(44,color),s*.46f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})Shaft(halo,pts);}
 using(var pen=new Pen(color,Math.Max(1.55f,s*(hot?.216f:.178f))){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
 using(var brush=new SolidBrush(color)){
 if(b.special&&!b.gone&&age>=b.Recoil&&b!=hover&&b!=hint){
 PointF tail=pts[0];
 using(var gradient=new LinearGradientBrush(tail,head,b.red?Color.Crimson:Color.FromArgb(255,82,132),color)){
 pen.Brush=gradient;Shaft(pen,pts);}
 }else Shaft(pen,pts);
 Tip(brush,head,dx,dy);
 }} // Mantém o tabuleiro imóvel em memória. Só as peças alteradas são redesenhadas.
 Bitmap background;
 Board cachedBoard;
 float cachedX,cachedY,cachedS;
 HashSet<Arrow> dynamicArrows=new HashSet<Arrow>();
 void ClearLayer(){
 if(background!=null)background.Dispose();
 background=null;cachedBoard=null;dynamicArrows.Clear();}
 protected override void Dispose(bool disposing){
 if(disposing){fx.Dispose();ClearLayer();timer.Dispose();}base.Dispose(disposing);}
 void PaintBoard(double now){
 Graphics output=g;
 bool rebuild=background==null||W!=background.Width||H!=background.Height||cachedBoard!=board||cachedS!=s||cachedX!=ox||cachedY!=oy;
 if(rebuild){
 ClearLayer();cachedBoard=board;cachedX=ox;cachedY=oy;cachedS=s;
 background=new Bitmap(W,H,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 using(var layer=Graphics.FromImage(background)){
 g=layer;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
 if(gridOn)using(var brush=new SolidBrush(dots)){
 float r=Math.Max(1,s*.055f);
 for(int i=0;i<board.n;i++){
 var p=P(i);if(p.X<0||p.X>W||p.Y<80||p.Y>H)continue;
 g.FillEllipse(brush,p.X-r,p.Y-r,r*2,r*2);}}
 var selected=hover;hover=null;preview.Clear();previewSource=null;
 foreach(var b in board.a){
 if(b.red||b.gone){dynamicArrows.Add(b);continue;}
 DrawArrow(b,now);}
 hover=selected;g=output;
 }}
 foreach(var b in board.a){
 if(!(b.red||b.gone)||!dynamicArrows.Add(b))continue;
 using(var layer=Graphics.FromImage(background))
 using(var erase=new Pen(BackColor,Math.Max(8,s*.91f)){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
 using(var dot=new SolidBrush(dots)){
 layer.SmoothingMode=SmoothingMode.AntiAlias;
 var points=b.p.Select(P).ToArray();layer.DrawLines(erase,points);
 float r=Math.Max(1,s*.055f);
 if(gridOn)foreach(var p in points)layer.FillEllipse(dot,p.X-r,p.Y-r,r*2,r*2);
 }}
 g.CompositingMode=CompositingMode.SourceCopy;
 g.DrawImageUnscaled(background,0,0);
 g.CompositingMode=CompositingMode.SourceOver;GridLines();
 var candidate=!menu&&!modal&&hover!=null&&hover.special?hover:null;
 if(previewSource!=candidate||previewRemoved!=removed){
 previewSource=candidate;previewRemoved=removed;preview.Clear();
 if(candidate!=null&&board.Block(candidate)==0)preview.UnionWith(board.Targets(candidate));}
 foreach(var b in board.a)if(b.red||b.gone||b==hover||preview.Contains(b))DrawArrow(b,now);
 }
 protected override void OnPaint(PaintEventArgs e){
 if(board==null)return;
 g=e.Graphics;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.SmoothingMode=SmoothingMode.AntiAlias;LayoutBoard();double now=Now;
 g.SetClip(new Rectangle(0,84,W,H-128));
    PaintBoard(now);
   if(menu){g.ResetClip();DrawMenu();return;}
 double fade=Math.Max(0,1-(now-born)/.44);
 if(fade>0)Box(0,84,W,H-128,Color.FromArgb((int)(255*fade*fade*(3-2*fade)),BackColor),0);
   if(holding)Guide();
   g.ResetClip();
   Box(0,0,W,80,paper,0);
   Brand.Mark(g,16,17,45,mint,orange);Label("ViraFlecha",65,38,21,headline);
   Box(188,21,146,38,panel,12);
   Label("Fase "+level.ToString("N0"),261,40,17,headline,true);
   for(int i=0;i<6;i++)Label("♥",W/2-75+30*i,39,26,i<lives?Danger:subtle,true);
   Label(budget.ToString(),W-213,29,22,headline,true);
   Label("JOGADAS",W-213,55,11,muted,true);
   Box(W-153,21,1,38,subtle,0);
   Label((board.a.Count-removed).ToString(),W-91,29,22,mint,true);
   Label("SETAS",W-91,55,11,muted,true);
   Box(0,H-44,W,44,paper,0);
   Box(0,80,W,4,panel,0);Box(0,80,W*removed/board.a.Count,4,mint,0);
   string status=holding?(board.Block(pressed)==0?"Caminho livre":"Bloqueio no círculo vermelho"):"Clique para liberar    •    Segure para ver a rota";
   if(checkpoint!=null&&!holding)status="✓  Checkpoint de 50%    •    Segure para ver o caminho";
   Label(status,24,H-23,14,holding&&board.Block(pressed)>0?Danger:holding||checkpoint!=null?mint:ink);
   string bonus=hover!=null&&hover.special?"Bônus agora   +"+preview.Count:"Bônus necessários   "+Math.Max(0,board.a.Count-removed-budget);
   Label(bonus,W-370,H-23,14,orange,true);
   Label(failed?"Erro ao salvar":((int)(zoom*100))+"%",W-215,H-23,14,muted,true);DrawGridSwitch();
   if(modal&&now-finish>1.12){
   int x=W/2,y=H/2;
   Box(0,0,W,H,Color.FromArgb(195,6,11,23),0);
   if(won){Victory();return;}if(choosing){DrawChoice();return;}
   Box(x-245,y-83,490,166,panel,23);
   Label(won?(level==Total?"10.000 fases concluídas!":"Fase "+level+" concluída!"):lives==0?"Sem vidas":"Bônus insuficientes",x,y-21,27,won?mint:orange,true);
   Label(won?(level==Total?"Campanha completa":"A seguir, fase "+(level+1)):"Nova tentativa com seis vidas",x,y+27,17,ink,true);
   }
 }
}




static class Brand {
 public static void Mark(Graphics g,float x,float y,float size,Color color,Color ember){
 var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/100,size/100);
 g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var pen=new Pen(color,12){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round}){
 g.DrawLines(pen,new[]{new Point(16,32),new Point(39,77),new Point(81,21)});
 g.DrawLines(pen,new[]{new Point(53,21),new Point(81,21),new Point(81,49)});}
 using(var brush=new SolidBrush(ember))g.FillEllipse(brush,65,65,17,17);
 g.Restore(state);}
}





