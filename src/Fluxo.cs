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
 public int power;public int depth;public int d; public bool special,orangeSlot; public bool gone,red; public double start=-100; public int hit;
 public bool firstHit,absorbed,picked,guarded;
 public double Approach {get{return .048+Math.Min(.065,hit*.004);}}
 public double Recoil {get{return Approach+.082;}}
 public float Travel(double age){
 if(age<=0||age>=Recoil)return 0;
 double t=(age-Approach)/.082;
 double progress=t<0?age/Approach:(1-t)*(1-t)*(1+2*t);
 return (float)((hit-.59)*progress);
 }
}
partial class Board {
 public int w,h,n; public List<Arrow> a=new List<Arrow>(); public Arrow[] grid;
 public int Step(int i,int d){
 if(d==1 && i%w==w-1 || d==-1 && i%w==0)return -1;
 i+=d;return i<0||i>=n?-1:i;}
 public int Block(Arrow b){
 int k=1;
 for(int j=Step(b.p[0],b.d);j>=0;j=Step(j,b.d),k++)if(grid[j]!=null&&!grid[j].gone)return k;
 return 0;}
 public int goal;
 public Arrow[] Targets(Arrow b,bool boost=false){
 // A prévia e o disparo usam a mesma fotografia, antes de qualquer retirada.
 if(!b.special||b.gone||Block(b)!=0)return new Arrow[0];
 return a.Where(q=>White(q)&&Block(q)==0).OrderBy(q=>Distance(b,q)).Take(boost?12:6).ToArray();}
 public int Distance(Arrow b,Arrow q){
 int x=b.p[0]%w-q.p[0]%w,y=b.p[0]/w-q.p[0]/w;return x*x+y*y;}
 public Board(int level,int mode=0){
 if(mode!=0)level+=(mode-1)*1500;
 using(var r=new BinaryReader(typeof(Board).Assembly.GetManifestResourceStream(mode==0?"Fases":"Livre"))){
 r.BaseStream.Position=(level-1)*4;
 int begin=r.ReadInt32(),end=r.ReadInt32();r.BaseStream.Position=begin;
 mapId=mode==0?level:level-(mode-1)*1500;mapMode=mode;
 w=r.ReadByte();h=r.ReadByte();baseGoal=goal=r.ReadByte();n=w*h;grid=new Arrow[n];
 int filled=0;int[] directions={1,-1,w,-w};
 while(r.BaseStream.Position<end){
 Arrow q=new Arrow();int j=r.ReadUInt16(),flags=r.ReadByte(),len=flags&127;
 q.orangeSlot=q.special=(flags&128)!=0;int bits=0;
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
partial class Fluxo:Form{
 const int Total=2000;
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [STAThread] static void Main(){SetProcessDPIAware();Application.EnableVisualStyles();try{Application.Run(new Fluxo());}
 catch(IOException ex){SaveWarning(ex);}
 catch(UnauthorizedAccessException ex){SaveWarning(ex);}}
 static void SaveWarning(Exception ex){
 MessageBox.Show("Não foi possível abrir o perfil no AppData. Verifique o acesso à pasta.\n\n"+ex.Message,"ViraFlecha",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 string path;
 readonly Random draw=new Random();
 string ModeName(int id){return T(id==1?"easy":id==2?"medium":id==3?"hard":"campaign");}
 int mode,map;
 readonly int[] lastMap=new int[4];
 bool picker,exitHot,confirmQuit,escHeld;
 void AskQuit(bool open){
 TickTime();confirmQuit=open;hover=pressed=null;drag=false;down=Point.Empty;Capture=false;
 Cursor=Cursors.Default;Sound(3);Invalidate();}
 void DrawQuit(){
 int x=W/2,y=H/2;
 Box(0,0,W,H,Color.FromArgb(185,6,11,23),0);
 Box(x-258,y-119,516,238,subtle,24);
 Box(x-257,y-118,514,236,paper,23);
 Label(T("quitTitle"),x,y-64,25,headline,true,true,460);
 Label(T("auto"),x,y-15,16,ink,true,false,462);
 Button(FreshBox,T("exit"),false);
 Button(ContinueBox,T("keepPlaying"),true);
 }
 Rectangle FreeBox{get{return new Rectangle(W/2-329,H/2+153,295,43);}}
 Rectangle ModeBox(int i){return new Rectangle(W/2-203,H/2-107+79*(i-1),406,67);}
 void Shuffle(){
 int previous=lastMap[mode];
 int next=draw.Next(1,previous==0?1501:1500);
 if(previous!=0&&next>=previous)next++;
 lastMap[mode]=map=next;Init(false);}
 void ReturnToMenu(){
 PauseSave();confirmQuit=false;mode=map=0;menu=true;picker=false;screen=0;
 if(replay){screen=1;selected=level;chapterIndex=Chapter;replay=false;}
 level=frontier;Init(false);}
 Board board;int level=1,lives,removed,moves;
 bool drag,failed,menu=true;
 Arrow pressed;double pressedAt;
 bool holding{get{return pressed!=null&&!drag&&Now-pressedAt>=.23;}}
 byte[] checkpoint;
 int savedMoves,savedRemoved;
 double selectionStart=-1;
 bool savedRed;
 bool choosing{get{return lives==0&&!exhausted&&checkpoint!=null;}}
 Rectangle ContinueBox{get{return new Rectangle(W/2+6,H/2+36,222,50);}}
 Rectangle FreshBox{get{return new Rectangle(W/2-228,H/2+36,222,50);}}
 sealed class HalfSave {
 public int shield,tier=1,credits;public bool charged;
 public int id,moves,errors,combo;
 public double elapsed;
 public byte[] cells;
 }
 readonly HalfSave[] slots=new HalfSave[5];
 int StageId{get{return mode==0?level:map;}}
 HalfSave CurrentHalf{get{var v=slots[Slot];return v!=null&&v.id==StageId?v:null;}}
 string SlotPath(int slot){return prefs+".half2."+slot;}
 void LoadSlots(){
 for(int i=0;i<slots.Length;i++){
 slots[i]=null;
 if(!File.Exists(SlotPath(i)))continue;
 try{
 using(var r=new BinaryReader(File.OpenRead(SlotPath(i)))){
 int version=r.ReadInt32();if((version<1||version>3)||r.ReadInt32()!=i)continue;
 var v=new HalfSave{id=r.ReadInt32(),moves=r.ReadInt32(),errors=r.ReadInt32(),combo=r.ReadInt32(),elapsed=r.ReadDouble()};
 if(version>=2){v.credits=r.ReadInt32();v.charged=r.ReadBoolean();v.tier=r.ReadByte();if(version>=3)v.shield=r.ReadByte();if(v.tier>6||v.shield>2)continue;}
 if(v.id<1||v.id>(i==0||i==4?Total:1500)||i==0&&v.id!=level)continue;
 if(version<3)v.tier=Board.Tier(i==0||i==4?v.id:Math.Max(frontier,highest+1));
 var b=new Board(v.id,i==4?0:i);b.Equip(v.tier);
 v.cells=r.ReadBytes(b.a.Count);
 int n=v.cells.Count(x=>x==1);
 if(v.cells.Length!=b.a.Count||r.BaseStream.Position!=r.BaseStream.Length||v.cells.Any(x=>x>2)||
 n*2<b.a.Count||n>=b.a.Count||v.moves<1||v.moves>n||v.credits<0||v.credits>4||v.moves>=b.a.Count-b.goal+v.credits||
 v.combo<1||v.combo>n||v.errors<0||v.errors>7||!(v.elapsed>=0&&v.elapsed<1e9))continue;
 slots[i]=v;
 }}catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
 }}
 void StoreHalf(){
 var v=new HalfSave{shield=shield,tier=board.tier,credits=credits,charged=charged,id=StageId,moves=moves,errors=errors,combo=roundBest,elapsed=active,cells=checkpoint};
 slots[Slot]=v;
 string dest=SlotPath(Slot),tmp=dest+".tmp";
 try{
 using(var w=new BinaryWriter(File.Create(tmp))){
 w.Write(3);w.Write(Slot);w.Write(v.id);w.Write(v.moves);w.Write(v.errors);w.Write(v.combo);w.Write(v.elapsed);w.Write(v.credits);w.Write(v.charged);w.Write((byte)v.tier);w.Write((byte)v.shield);w.Write(v.cells);}
 if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
 }catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
 }
 void ForgetHalf(){
 checkpoint=null;savedRed=false;
 if(CurrentHalf==null)return;
 slots[Slot]=null;
 try{File.Delete(SlotPath(Slot));}catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
 }
 void RestoreStage(HalfSave v){
 checkpoint=v.cells;savedRemoved=checkpoint.Count(x=>x==1);savedMoves=v.moves;
 savedRed=checkpoint.Contains((byte)2);
 errors=v.errors;roundBest=v.combo;roundStart=Now-v.elapsed;reward=false;
 ResumeHalf();
 }
 Rectangle DrawAnother(int i){var r=ModeBox(i);return new Rectangle(r.Right-151,r.Y+14,140,39);}
 void MarkHalf(){
 if(picks>0||checkpoint!=null||removed*2<board.a.Count||modal)return;
 Sound(4);savedMoves=moves;savedRemoved=removed;
 checkpoint=board.a.Select(q=>(byte)(q.gone?1:q.red?2:0)).ToArray();
 savedRed=checkpoint.Contains((byte)2);StoreHalf();
 }
 void ResumeHalf(){ClearLayer();
 for(int i=0;i<board.a.Count;i++){
 Arrow q=board.a[i];q.guarded=false;q.gone=checkpoint[i]==1;q.red=checkpoint[i]==2;q.start=-100;q.hit=0;q.absorbed=false;}
 picks=0;board.Equip(CurrentHalf.tier);shield=CurrentHalf.shield;credits=CurrentHalf.credits;charged=CurrentHalf.charged;lives=6;savedRed=checkpoint.Contains((byte)2);sampledAt=Now;moves=savedMoves;removed=savedRemoved;
 hover=pressed=null;down=Point.Empty;finish=-10;born=Now;
 introEnd=-1;zoom=1;px=py=0;LayoutBoard();Cursor=Cursors.Default;Wake(.6);}
 void DrawChoice(){
 int x=W/2,y=H/2;
 Box(x-260,y-127,520,254,panel,23);
 Label(T("empty"),x,y-81,29,headline,true);
 Label(T("resume"),x,y-36,17,ink,true,false,480);
 Label(T("half",board.a.Count-savedRemoved,board.a.Count-board.goal-savedMoves+CurrentHalf.credits),x,y-4,14,muted,true,false,480);
 Box(FreshBox.X,FreshBox.Y,222,50,subtle,13);
 Box(ContinueBox.X,ContinueBox.Y,222,50,mint,13);
 Label(T("restart"),x-117,y+61,16,headline,true,true,208);
 Label(T("restore"),x+117,y+61,16,BackColor,true,true,208);}
 void Init(bool read){
 active=0;sampledAt=Now;checkpoint=null;savedRed=false;Cursor=Cursors.Default;
 if(read)try{int v=int.Parse(File.ReadAllText(path));if(v>=1&&v<=10000)level=Math.Min(v,Total);}catch{}
 impacts.Clear();board=new Board(mode==0?level:map,mode);picks=lesson=0;board.Equip(Board.Tier(mode==0?level:Math.Max(frontier,highest+1)));shield=credits=0;charged=false;ProfileMap();if(read){LoadProgress();LoadSlots();}lives=6;removed=moves=0;finish=-10;
 drag=false;Capture=false;zoom=1;px=py=0;hover=pressed=null;down=Point.Empty;born=Now;LayoutBoard();Wake(.6);if(!menu)BeginRound();}
 void Advance(bool exit=false){
 if(won&&replay){ReturnToMenu();return;}
 if(mode!=0){
 if(exit)ReturnToMenu();else if(won)Shuffle();else Init(false);
 return;}
 bool final=won&&level==Total;
 if(won)level=frontier=final?1:level+1;
 menu=exit;Init(false);}
 void Save(){
 if(mode!=0||replay)return;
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
 public Fluxo():this(PlayerStore.DefaultPath()){}
 internal Fluxo(string dataPath){
 path=dataPath;
 if(File.Exists(NamePath))player=PlayerStore.Clean(File.ReadAllText(NamePath));
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="ViraFlecha";MinimumSize=new Size(940,600);WindowState=FormWindowState.Maximized;
 DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.FromArgb(13,20,36);
 timer.Tick+=(o,e)=>{PlayImpacts();if(modal&&!won&&!choosing&&Now-finish>2.65)Advance();Invalidate();if(Now>until)timer.Stop();};
 ReadPrefs();Init(true);
 }
 void LayoutBoard(){
 s=Math.Min((W-58f)/board.w,(H-142f)/board.h)*zoom;
 // Permite levar qualquer canto ao centro sem perder o tabuleiro.
 float mx=(board.w-1)*s/2+W*.25f,my=(board.h-1)*s/2+(H-128)*.25f;
 px=Math.Max(-mx,Math.Min(mx,px));py=Math.Max(-my,Math.Min(my,py));
 ox=W/2f+px-(board.w-1)*s/2;oy=H/2f+20+py-(board.h-1)*s/2;
 }
 PointF P(int i){return new PointF(ox+i%board.w*s,oy+i/board.w*s);}
 int budget{get{return board.a.Count-board.goal-moves+credits;}}
 bool exhausted{get{return !won&&picks==0&&budget<=0;}}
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
 DrawTabs(x,y);if(page!=0){if(page==3)DrawBackup(x,y);else DrawChoices(x,y);Button(BackBox,T("back"),false);return;}

 Label(T("theme"),x-205,y-141,15,muted);
 Button(LightBox,(light?"✓  ":"")+T("light"),light);Button(DarkBox,(light?"":"✓  ")+T("dark"),!light);
 Box(x-205,y-43,410,1,subtle,0);
 Label(T("volume"),x-205,y-11,16,headline);
 Label(volume+"%",x+178,y-11,16,silent?ink:mint,true);
 int pos=Slider.Left+(int)Math.Round(volume*Slider.Width/100.0);
 Box(Slider.Left,y+36,Slider.Width,8,subtle,4);
 if(pos>Slider.Left)Box(Slider.Left,y+36,pos-Slider.Left,8,silent?ink:mint,4);
 Box(pos-11,y+29,22,22,silent?ink:mint,11);
 Box(pos-5,y+35,10,10,paper,5);
 Label(T("mute"),x-205,y+90,16,headline);
 Box(x+149,y+76,54,28,silent?mint:subtle,14);
 Box(x+(silent?178:153),y+80,20,20,silent?BackColor:headline,10);
 Button(BackBox,T("back"),false);}
 bool light,settings;
 Color paper,subtle,dots,headline;
 int wins,perfect,totalArrows,bestCombo,roundBest,errors;
 int layers,turns,longest,openings;
 string prefs{get{return path+".viraflecha";}}
 void ReadPrefs(){
 try{var v=File.ReadAllLines(prefs).Select(int.Parse).ToArray();
 if(v.Length>=11)bossWins=Math.Min(200,Math.Max(0,v[10]));if(v.Length>=10){language=Math.Min(9,Math.Max(0,v[8]));style=Math.Min(9+Unlocked,Math.Max(0,v[9]));}if(v.Length>=8)gridOn=v[7]!=0;if(v.Length>=7){volume=Math.Max(0,Math.Min(100,v[5]));silent=v[6]!=0;}if(v.Length>=5){light=v[0]==1;wins=v[1];perfect=v[2];totalArrows=v[3];bestCombo=v[4];}}catch{}
 TitleText();ApplyVolume();Palette();}
 void WritePrefs(){
 try{File.WriteAllLines(prefs,new[]{light?1:0,wins,perfect,totalArrows,bestCombo,volume,silent?1:0,gridOn?1:0,language,style,bossWins}.Select(v=>v.ToString()));}catch{failed=true;}}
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
 Rectangle StartBox{get{return new Rectangle(W/2-329,H/2+96,295,46);}}
 Rectangle Options{get{return new Rectangle(W/2+151,H/2-195,176,42);}}
 Rectangle LightBox{get{return new Rectangle(W/2-205,H/2-116,195,54);}}
 Rectangle DarkBox{get{return new Rectangle(W/2+10,H/2-116,195,54);}}
 Rectangle BackBox{get{return new Rectangle(W/2-104,H/2+(settings?168:146),208,43);}}
 void StartGame(){menu=false;screen=0;BeginRound();hover=null;Cursor=Cursors.Default;Wake(.55);}
 void Button(Rectangle r,string title,bool primary){
 bool hot=r.Contains(PointToClient(MousePosition));
 Color c=primary?mint:panel;
 if(hot){r.Offset(0,-1);c=primary?(light?Color.FromArgb(0,94,83):Color.FromArgb(135,255,216)):subtle;}
 if(primary)Box(r.Left,r.Top+3,r.Width,r.Height,Color.FromArgb(54,mint),14);
 else Box(r.Left-1,r.Top-1,r.Width+2,r.Height+2,hot?mint:subtle,14);
 Box(r.Left,r.Top,r.Width,r.Height,c,13);
 Label(title,r.Left+r.Width/2,r.Top+r.Height/2,primary?18:15,primary?BackColor:headline,true,true,r.Width-16);}
 void MenuClick(Point p){
 if(screen!=0){PanelClick(p);return;}
 if(!settings&&!picker){
 if(MapButton.Contains(p)){OpenMap();return;}
 if(ProfileButton.Contains(p)){screen=2;Sound(3);Invalidate();return;}
 }
 if(settings&&TabClick(p))return;
 if(picker){
 if(BackBox.Contains(p)){picker=false;Sound(3);Invalidate();return;}
 for(int i=1;i<=3;i++)if(ModeBox(i).Contains(p)){
 Sound(3);picker=false;
 int stored=SavedMap(i);
 if(stored!=0&&!DrawAnother(i).Contains(p))RequestStage(i,stored,0);
 else{mode=i;lastMap[i]=stored!=0?stored:lastMap[i];Shuffle();StartGame();}
 return;}
 return;}
 if(!settings&&FreeBox.Contains(p)){picker=true;Sound(3);Invalidate();return;}
 if(settings&&Slider.Contains(p)){sliding=true;Capture=true;SetVolume(p.X);return;}
 if(settings&&MuteBox.Contains(p)){silent=!silent;ApplyVolume();WritePrefs();Sound(3);Invalidate();return;}
 if(settings?BackBox.Contains(p)||LightBox.Contains(p)||DarkBox.Contains(p):Options.Contains(p)||StartBox.Contains(p))Sound(3);
 if(settings){
 if(BackBox.Contains(p))settings=false;
 else if(LightBox.Contains(p)||DarkBox.Contains(p)){light=LightBox.Contains(p);Palette();WritePrefs();}
 }else if(Options.Contains(p)){settings=true;page=0;}
 else if(StartBox.Contains(p))RequestStage(0,frontier,0);
 Invalidate();}
 void Stat(int x,int y,string value,string caption){
 Label(value,x,y,22,headline);Label(caption,x,y+24,13,muted,false,false,144);}
 void DrawMenu(){
 int x=W/2,y=H/2;
 Box(0,0,W,H,Color.FromArgb(225,BackColor),0);
 if(screen!=0){DrawPanel();return;}
 if(settings){
 DrawSettings(x,y);return;}
 if(picker){
 Box(x-240,y-223,480,446,subtle,25);Box(x-239,y-222,478,444,paper,24);
 Label(T("free"),x,y-181,27,headline,true);
 int available=Board.Tier(Math.Max(frontier,highest+1));
 Label(T("powersCount",available)+(available<6?"    •    "+T("newSkill")+"   "+T("level",Board.Unlock[available]):""),x,y-142,14,muted,true,true,488);
 for(int i=1;i<=3;i++){
 var r=ModeBox(i);bool hot=r.Contains(PointToClient(MousePosition));
 Color accent=i==1?mint:i==2?ink:orange;
 Box(r.X-1,r.Y-1,r.Width+2,r.Height+2,hot?accent:subtle,15);
 Box(r.X,r.Y,r.Width,r.Height,hot?subtle:panel,14);
 for(int j=0;j<3;j++)Box(r.X+18+j*7,r.Y+40-j*6,4,9+j*6,j<i?accent:muted,2);
 Label(ModeName(i),r.X+56,r.Y+22,18,headline);
 if(SavedMap(i)!=0){
 Label("#"+SavedMap(i)+"  •  "+T(snapshots[i]!=null?"continue":"checkpoint"),r.X+56,r.Y+46,14,mint,false,true,193);
 Button(DrawAnother(i),T("draw"),false);continue;}
 Label((i==1?Dimensions(38,21):i==2?Dimensions(78,37):Dimensions(106,50))+"  •  "+T(i==1?"easyInfo":i==2?"mediumInfo":"hardInfo"),r.X+56,r.Y+46,14,ink,false,false,294);
 Label(RTL?"←":"→",r.Right-30,r.Y+32,22,accent,true);}
 Button(BackBox,T("back"),false);return;}
 for(int i=18;i>0;i-=3)Box(x-368-i,y-226-i,736+2*i,462+2*i,Color.FromArgb(light?5:12,0,10,25),27+i);
 Box(x-368,y-231,736,462,subtle,27);Box(x-367,y-230,734,460,paper,26);
 Brand.Mark(g,x-335,y-204,58,mint,orange);
 Label("ViraFlecha",x-266,y-176,26,headline);
 Button(MapButton,T("atlas"),false);Button(ProfileButton,T("profile"),false);Button(Options,T("settings"),false);
 Box(x-329,y-128,656,1,subtle,0);
 ChapterPanel(x,y);
 Button(FreeBox,T("free"),false);
 Button(StartBox,T(Current!=null?"continue":CurrentHalf==null?"start":"restore")+Forward,true);
 Box(x-5,y-100,1,285,subtle,0);
 int a=x+24;
 Box(a-12,y-113,334,128,Color.FromArgb(110,panel),16);
 Box(a-12,y+31,334,169,Color.FromArgb(110,panel),16);
 Label(T("map"),a,y-95,12,mint);Label(T("rating")+"  "+Metrics(0,level)[2]+"/100",a+220,y-95,12,orange,true,true,158);
 Stat(a,y-60,turns.ToString(),T("turns"));Stat(a+158,y-60,layers.ToString(),T("layers"));
 Label(T("longest",longest,openings),a,y+1,14,ink,false,false,304);
 Label(T("history"),a,y+51,12,mint,false,true,133);
 Label(player,a+224,y+51,14,headline,true,true,148);
 Stat(a,y+82,wins.ToString(),T("wins"));Stat(a+158,y+82,perfect.ToString(),T("perfect"));
 Stat(a,y+147,totalArrows.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo(Locales[language])),T("arrowsWon"));Stat(a+158,y+147,bestCombo.ToString(),T("combo"));
 }
 void Victory(){
 if(Boss){BossVictory();return;}
 int x=W/2,y=H/2;
 Box(x-260,y-155,520,286,paper,24);
 if(mode==0)Label(StarText(Stars)+"   "+Duration(active)+(record?"    •    "+T("record"):""),x,y-121,16,orange,true,true,475);
 Label(mode!=0?ModeName(mode)+"   •   "+T("clear"):level==Total?T("finished"):T("complete",level),x,y-83,28,mint,true,true,480);
 Label(T("score",moves,errors,roundBest),x,y-29,16,ink,true,true,480);
 Label(replay?T("atlas"):mode!=0?T("again"):level==Total?T("cycle"):T("unlock",level+1),x,y+4,15,muted,true,false,480);
 Button(FreshBox,T("exit"),false);Button(ContinueBox,replay?T("atlas"):mode!=0?T("draw"):T("next")+Forward,true);}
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
 return second-best<.028||picks>0&&result!=null&&!Board.White(result)?null:result;
 }

 const double ExitSpeed=.85;
 void Release(Arrow source){
 // Uma jogada pode destravar várias setas que já custaram uma vida.
 bool picking=picks>0;
 if(picking)picks--;else moves++;
 double time=source.start;
 int batch=0;
 while(source!=null){
 var group=new List<Arrow>{source};
 if(source.special||source.power!=0)Sound(2);else if(batch==0)Sound(0);
 if(source.power==4)selectionStart=Now;
 Activate(source,group);
 int k=0;
 foreach(var q in group){
 q.picked=picking&&batch==0;q.absorbed=q.picked;q.gone=true;q.hit=0;q.start=time-.012+.104*batch+.045*k++;removed++;
 Wake(q.start-time+(q.absorbed?.17:.46)/ExitSpeed+.025);
 }
 batch++;
 source=lives==6&&!savedRed?null:board.a.FirstOrDefault(q=>q.red&&!q.gone&&board.Block(q)==0);
 }
 picks=Math.Min(picks,board.a.Count(Board.White));
 }
 struct Impact { public double due; public bool lost,last; }
 readonly List<Impact> impacts=new List<Impact>();
 void PlayImpacts(){
 for(int i=impacts.Count-1;i>=0;i--){
 var impact=impacts[i];if(Now<impact.due)continue;
 Sound(1);if(impact.lost)Sound(6);if(impact.last)Sound(7);
 impacts.RemoveAt(i);
 }}
 void Play(Arrow b){
 if(lesson!=0||menu||b==null||picks>0&&!Board.White(b)||b.gone||modal||(Now-b.start<b.Recoil&&board.Hit(b,charged)>0))return;
 bool picking=picks>0;TickTime();int previousRemoved=removed;roundPowers=roundBonus=0;hint=hover=null;b.hit=picking?0:board.Hit(b,charged);b.start=Now;
 if(b.hit>0){
 b.guarded=!b.red&&shield>0;
 if(b.guarded){shield--;shieldFlash=Now;Wake(.38);}
 b.firstHit=!b.red&&!b.guarded;
 if(b.firstHit){errors++;lives--;b.red=true;savedRed=true;}
 impacts.Add(new Impact{lost=b.firstHit,last=lives==0,due=b.start+b.Approach-Effects.LeadSeconds});
 }
 else {int before=removed;Release(b);roundBest=Math.Max(roundBest,removed-before);MarkHalf();}
 if(exhausted){ForgetHalf();Sound(7);}
 if(modal)finish=Now;
 Track(previousRemoved,b.hit==0,picking);
 if(won){ForgetHalf();if(Boss&&!replay){int old=Unlocked;bossWins=Math.Min(200,bossWins+1);reward=Unlocked>old;}Sound(5);Save();wins++;if(errors==0)perfect++;totalArrows+=removed;bestCombo=Math.Max(bestCombo,roundBest);WritePrefs();}Wake(modal?2.8:b.special?.54:b.hit==0?.48:.21);
 }
 bool gridOn,gridKey;
 Rectangle QuitBox{get{return new Rectangle(16,H-38,112,31);}}
 Rectangle GridBox{get{return new Rectangle(W-151,H-39,134,32);}}
 void ToggleGrid(){
 gridOn=!gridOn;ClearLayer();WritePrefs();Sound(3);Invalidate();}
 protected override void OnKeyDown(KeyEventArgs e){
 if(lesson!=0){if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space)DismissLesson();e.SuppressKeyPress=true;return;}
 if(screen!=0){
 if(e.KeyCode==Keys.Escape)ClosePanel();
 else if(screen==1&&(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right))GoChapter(chapterIndex+(e.KeyCode==Keys.Left?-1:1));
 return;}
 if(e.KeyCode==Keys.Escape&&settings){settings=false;Invalidate();return;}
 if(e.KeyCode==Keys.Escape&&picker){picker=false;Invalidate();return;}
 if(e.KeyCode==Keys.Escape&&!menu&&!modal&&!Intro){
 if(!escHeld)AskQuit(!confirmQuit);
 escHeld=true;e.Handled=true;return;}
 if(confirmQuit)return;
 if((e.KeyCode==Keys.D0||e.KeyCode==Keys.NumPad0)&&!menu&&!modal&&!Intro&&down.IsEmpty){
 zoom=1;px=py=0;hover=null;LayoutBoard();PersistRun();Invalidate();e.Handled=true;return;}
 if(e.KeyCode==Keys.G&&!e.Control&&!e.Alt&&!menu&&!modal&&!gridKey){gridKey=true;ToggleGrid();e.Handled=true;}
 base.OnKeyDown(e);}
 protected override void OnKeyUp(KeyEventArgs e){
 if(e.KeyCode==Keys.Escape)escHeld=false;if(e.KeyCode==Keys.G)gridKey=false;base.OnKeyUp(e);}
 protected override void OnActivated(EventArgs e){base.OnActivated(e);backgrounded=false;sampledAt=Now;fx.Focus(true);}
 protected override void OnDeactivate(EventArgs e){PauseSave();backgrounded=true;fx.Focus(false);escHeld=gridKey=false;base.OnDeactivate(e);}
 void DrawGridSwitch(){
 var q=GridBox;
 Box(q.Left,q.Top,q.Width,q.Height,panel,11);
 Label(T("grid")+" G",q.Left+7,q.Top+16,13,gridOn?mint:ink,false,true,73);
 Box(q.Right-51,q.Top+6,40,20,gridOn?mint:subtle,10);
 Box(q.Right-(gridOn?28:48),q.Top+9,14,14,gridOn?BackColor:headline,7);}
 void GridLines(){
 if(!gridOn)return;
 using(var pen=new Pen(Color.FromArgb(light?43:49,ink),Math.Max(1,s*.026f))){
 for(int col=0;col<board.w;col++)g.DrawLine(pen,P(col),P(board.n-board.w+col));
 for(int row=0;row<board.n;row+=board.w)g.DrawLine(pen,P(row),P(row+board.w-1));
 }}
 protected override void OnMouseDown(MouseEventArgs e){
 if(lesson!=0){if(e.Button==MouseButtons.Left&&LessonButton.Contains(e.Location))DismissLesson();return;}
 if(confirmQuit){
 if(e.Button==MouseButtons.Left){
 if(FreshBox.Contains(e.Location)){Sound(3);ReturnToMenu();}
 else if(ContinueBox.Contains(e.Location))AskQuit(false);}
 return;}
 if(e.Button==MouseButtons.Middle&&!menu&&!modal&&!Intro&&e.Y>=84&&e.Y<H-44){
 drag=true;down=e.Location;oldx=px;oldy=py;pressed=hover=null;
 Capture=true;Cursor=Cursors.SizeAll;Invalidate();return;}
 if(drag||e.Button!=MouseButtons.Left)return;
 if(won&&Now-finish>1.12){
 if(ContinueBox.Contains(e.Location))Advance();else if(FreshBox.Contains(e.Location)){if(replay){ReturnToMenu();screen=0;}else Advance(true);}
 return;}
 if(choosing&&Now-finish>1.12){
 if(ContinueBox.Contains(e.Location)){ResumeHalf();PersistRun();}
 else if(FreshBox.Contains(e.Location)){ForgetHalf();Init(false);}
 return;}
 if(modal)return;
 if(menu){MenuClick(e.Location);return;}
 if(Intro)return;
 if(QuitBox.Contains(e.Location)){AskQuit(true);return;}
 if(GridBox.Contains(e.Location)){ToggleGrid();return;}
 if(e.Y<84||e.Y>H-44)return;
 down=e.Location;oldx=px;oldy=py;drag=false;pressed=hover=At(down);pressedAt=Now;Capture=true;Wake(.25);}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);if(pressed==null&&hover!=null){hover=null;Invalidate();}}
 protected override void OnMouseMove(MouseEventArgs e){
 if(lesson!=0){Cursor=LessonButton.Contains(e.Location)?Cursors.Hand:Cursors.Default;Invalidate();return;}
 if(sliding){SetVolume(e.X);return;}
 if(menu){var p=e.Location;bool hot=screen!=0?PanelHot(p):picker?(BackBox.Contains(p)||ModeBox(1).Contains(p)||ModeBox(2).Contains(p)||ModeBox(3).Contains(p)):settings?(SettingsHot(p)):(MapButton.Contains(p)||ProfileButton.Contains(p)||StartBox.Contains(p)||FreeBox.Contains(p)||Options.Contains(p));Cursor=hot?Cursors.Hand:Cursors.Default;Invalidate();return;}
 if(confirmQuit||choosing||won){Invalidate();Cursor=ContinueBox.Contains(e.Location)||FreshBox.Contains(e.Location)?Cursors.Hand:Cursors.Default;return;}
 if(board==null||modal||Intro)return;
 if(drag){
 px=oldx+e.X-down.X;py=oldy+e.Y-down.Y;LayoutBoard();
 oldx=px;oldy=py;down=e.Location;Invalidate();return;}
 if(!down.IsEmpty)return;
 var b=At(e.Location);if(b!=hover){hover=b;Invalidate();}
 bool onExit=QuitBox.Contains(e.Location);
 if(onExit!=exitHot){exitHot=onExit;Invalidate();}
 Cursor=b==null&&!GridBox.Contains(e.Location)&&!onExit?Cursors.Default:Cursors.Hand;}
 protected override void OnMouseCaptureChanged(EventArgs e){
 base.OnMouseCaptureChanged(e);if(!Capture){EndSlide();if(drag)Cursor=Cursors.Default;drag=false;pressed=null;down=Point.Empty;Invalidate();}}
 protected override void OnMouseUp(MouseEventArgs e){
 if(drag&&e.Button==MouseButtons.Middle){
 PersistRun();
 drag=false;down=Point.Empty;Capture=false;Cursor=Cursors.Default;Invalidate();return;}
 if(drag||e.Button!=MouseButtons.Left)return;
 if(sliding){SetVolume(e.X);EndSlide();return;}
 Arrow b=pressed;bool fire=b!=null&&!holding&&!drag&&ClientRectangle.Contains(e.Location);
 pressed=null;down=Point.Empty;Capture=false;Invalidate();if(fire){Play(b);Update();}}
 void Guide(){
 var b=pressed;int hit=board.Hit(b,charged),j=b.p[0],end=j;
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
 if(screen==1){GoChapter(chapterIndex-Math.Sign(e.Delta));return;}
 if(menu||modal||Intro||confirmQuit||e.Y<84||e.Y>H-44)return;
 if(!drag&&!down.IsEmpty)return;
 float z=Math.Min(5,Math.Max(.5f,zoom*(float)Math.Pow(1.18,e.Delta/120.0)));
 if((zoom<1&&z>1)||(zoom>1&&z<1))z=1;
 px+=(e.X-W/2f-px)*(1-z/zoom);py+=(e.Y-H/2f-20-py)*(1-z/zoom);zoom=z;hover=null;LayoutBoard();
 if(drag){down=e.Location;oldx=px;oldy=py;}PersistRun();Invalidate();}
 Graphics g;
 void Box(int x,int y,int w,int h,Color c,int r=12){
 if(w<=0)return;r=Math.Min(r,Math.Min(w,h)/2);
 using(var brush=new SolidBrush(c))using(var p=new GraphicsPath()){
 if(r==0){g.FillRectangle(brush,x,y,w,h);return;}
 int d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();g.FillPath(brush,p);}}




 void Shaft(Pen pen,List<PointF> points){
 using(var line=new GraphicsPath()){
 PointF prev=points[0];
 for(int i=1;i<points.Count-1;i++){
 var a=points[i-1];var b=points[i];var c=points[i+1];
 float ux=a.X-b.X,uy=a.Y-b.Y,vx=c.X-b.X,vy=c.Y-b.Y;
 if(ux*vy==uy*vx)continue;
 float u=Math.Abs(ux)+Math.Abs(uy),v=Math.Abs(vx)+Math.Abs(vy);
 float r=Math.Min((style==6||style==8?.085f:style==5||style==1?.48f:.315f)*s,Math.Min(u,v)*.48f);
 PointF start=new PointF(b.X+r*ux/u,b.Y+r*uy/u),end=new PointF(b.X+r*vx/v,b.Y+r*vy/v);
 line.AddLine(prev,start);
 line.AddBezier(start,new PointF(b.X+.448f*r*ux/u,b.Y+.448f*r*uy/u),new PointF(b.X+.448f*r*vx/v,b.Y+.448f*r*vy/v),end);
 prev=end;}
 line.AddLine(prev,points[points.Count-1]);
 if(style==9&&pen.Width<s*.35f){pen.DashStyle=DashStyle.Custom;pen.DashPattern=new[]{2.6f,1.45f};pen.DashCap=DashCap.Round;}
 g.DrawPath(pen,line);
 if(style==4||style==7){float radius=.135f*s;var tail=points[0];using(var dot=pen.Brush)g.FillEllipse(dot,tail.X-radius,tail.Y-radius,radius*2,radius*2);}}}
 void Tip(Brush brush,PointF h,float dx,float dy){
 if(style!=0){StyledTip(brush,h,dx,dy);return;}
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
 void DrawArrow(Arrow b,double now,bool highlight=false){
 double age=now-b.start;
 if(b.gone&&age>=0)age*=ExitSpeed;
 if(b.gone&&age>=(b.absorbed?.17:.46))return;
 if(b.special&&b.gone&&age>=0){var center=P(b.p[0]);float radius=(float)(s*(.5+age*10));using(var ring=new Pen(Color.FromArgb((int)(200*(1-age/.46)),orange),3))g.DrawEllipse(ring,center.X-radius,center.Y-radius,2*radius,2*radius);}
 int n=b.p.Count-1;float dx=b.d==1?1:b.d==-1?-1:0,dy=b.d==board.w?1:b.d==-board.w?-1:0;
 PointF head=P(b.p[0]);
 float shift=0;
 Color color=b==hint?Color.FromArgb(255,195,84):b==hover?mint:b.red?Color.FromArgb(255,105,125):PowerColor(b);
 if(highlight&&Board.White(b))color=b==hover?Color.FromArgb(216,157,255):Color.White;
 if(preview.Contains(b))color=light?Color.FromArgb(174,95,0):Color.FromArgb(255,211,119);
 if(b.special&&b!=hover&&b!=hint)color=b.red?Color.FromArgb(255,98,65):orange;
 if(b.absorbed&&b.gone&&age>=0){
 color=Color.FromArgb((int)(255*(1-age/.17)),b.picked?Violet:orange);}
 else if(b.gone&&age>=0){
 float dist=dx>0?W-head.X:dx<0?head.X:dy>0?H-head.Y:head.Y;
 shift=(float)((Math.Max(0,dist)/s+n+2)*(.84+.16*age/.46)*age/.46);color=b.special||b.power!=0?PowerColor(b):mint;}
 else if(age<0)color=b.red?Color.Salmon:PowerColor(b);
 else if(b.hit>0&&age<b.Recoil){
 shift=b.Travel(age);
 bool approaching=age<b.Approach;
 color=b.guarded?Ice:approaching&&b.firstHit?PowerColor(b):Danger;
 if(!approaching){
 float t=(float)((age-b.Approach)/.082);
 float r=s*(.22f+.34f*t);
 using(var pulse=new Pen(Color.FromArgb((int)(195*(1-t)),b.guarded?Ice:Danger),Math.Max(1,s*.075f)))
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
 using(var pen=new Pen(color,Math.Max(.78f,s*(hot?.216f:Stroke(style)))){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
 using(var brush=new SolidBrush(color)){
 if(b.special&&!b.gone&&age>=b.Recoil&&b!=hover&&b!=hint){
 PointF tail=pts[0];
 using(var gradient=new LinearGradientBrush(tail,head,b.red?Color.Crimson:Color.FromArgb(255,82,132),color)){
 pen.Brush=gradient;Shaft(pen,pts);}
 }else Shaft(pen,pts);
 if(b.power!=0&&!b.gone&&s>=9){
 var tail=pts[0];float r=s*.175f;
 g.FillEllipse(brush,tail.X-r,tail.Y-r,r*2,r*2);
 using(var dot=new SolidBrush(BackColor))g.FillEllipse(dot,tail.X-r*.5f,tail.Y-r*.5f,r,r);
 }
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
 if(disposing){FlushFiles();fx.Dispose();ClearLayer();timer.Dispose();}base.Dispose(disposing);}
 void PaintBoard(double now){
 Graphics output=g;
 // Margem para arrastar sem redesenhar todas as setas em cada evento.
 const int pad=224;
 int dx=(int)Math.Round(ox-cachedX),dy=(int)Math.Round(oy-cachedY);
 bool rebuild=background==null||W+2*pad!=background.Width||H+2*pad!=background.Height||cachedBoard!=board||cachedS!=s||Math.Abs(dx)>pad||Math.Abs(dy)>pad;
 if(rebuild){
 ClearLayer();cachedBoard=board;cachedX=ox;cachedY=oy;cachedS=s;
 dx=dy=0;
 background=new Bitmap(W+2*pad,H+2*pad,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 using(var layer=Graphics.FromImage(background)){
 g=layer;g.Clear(BackColor);g.TranslateTransform(pad,pad);g.SmoothingMode=SmoothingMode.AntiAlias;
 if(gridOn)using(var brush=new SolidBrush(dots)){
 float r=Math.Max(1,s*.055f);
 for(int i=0;i<board.n;i++){
 var p=P(i);if(p.X< -pad||p.X>W+pad||p.Y< -pad||p.Y>H+pad)continue;
 g.FillEllipse(brush,p.X-r,p.Y-r,r*2,r*2);}}
 var selected=hover;hover=null;preview.Clear();previewSource=null;
 foreach(var b in board.a){
 if(b.guarded||b.red||b.gone){dynamicArrows.Add(b);continue;}
 DrawArrow(b,now);}
 hover=selected;g=output;
 }}
 foreach(var b in board.a){
 if(!(b.guarded||b.red||b.gone)||!dynamicArrows.Add(b))continue;
 using(var layer=Graphics.FromImage(background))
 using(var erase=new Pen(BackColor,s*.97f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})
 using(var dot=new SolidBrush(dots)){
 layer.TranslateTransform(pad+cachedX-ox,pad+cachedY-oy);
 layer.SmoothingMode=SmoothingMode.AntiAlias;
 var points=b.p.Select(P).ToArray();layer.DrawLines(erase,points);
 float r=Math.Max(1,s*.055f);
 if(gridOn)foreach(var p in points)layer.FillEllipse(dot,p.X-r,p.Y-r,r*2,r*2);
 }}
 g.CompositingMode=CompositingMode.SourceCopy;
 g.DrawImageUnscaled(background,dx-pad,dy-pad);
 g.CompositingMode=CompositingMode.SourceOver;GridLines();
 var candidate=!menu&&!modal&&hover!=null&&hover.special?hover:null;
 if(previewSource!=candidate||previewRemoved!=removed){
 previewSource=candidate;previewRemoved=removed;preview.Clear();
 if(candidate!=null&&board.Hit(candidate,charged)==0)preview.UnionWith(board.Extras(candidate,charged));}
 foreach(var b in board.a)if(b.guarded||b.red||b.gone||b==hover||preview.Contains(b))DrawArrow(b,now);
 if(picks>0){
  Box(0,84,W,H-128,Color.FromArgb((int)((light?148:125)*Math.Min(1,Math.Max(0,now-selectionStart)/.16)),10,6,30),0);
  foreach(var b in board.a)if(Board.White(b)||b.gone&&b.power==4)DrawArrow(b,now,true);
 }
 }
 protected override void OnPaint(PaintEventArgs e){
 if(board==null)return;
 g=e.Graphics;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.SmoothingMode=SmoothingMode.AntiAlias;LayoutBoard();double now=Now;
 g.SetClip(new Rectangle(0,84,W,H-128));
    PaintBoard(now);
   if(menu){g.ResetClip();DrawMenu();return;}
 double fade=Math.Max(0,1-(now-born)/.44);
 if(fade>0)Box(0,84,W,H-128,Color.FromArgb((int)(255*fade*fade*(3-2*fade)),BackColor),0);
   if(holding&&picks==0)Guide();
   g.ResetClip();
   Box(0,0,W,80,paper,0);
   Brand.Mark(g,16,17,45,mint,orange);Label("ViraFlecha",65,38,21,headline);
   Box(188,21,146,38,panel,12);
   if(Boss)Crown(350,39,9,BossColor);
   Label(mode==0?T("level",level):ModeName(mode)+"  #"+map,261,40,mode==0?17:15,headline,true,true,136);
   DrawShield(now);
   for(int i=0;i<6;i++)Label("♥",W/2-75+30*i,39,26,i<lives?Danger:subtle,true);
   Label(budget.ToString(),W-213,29,22,budget<=10?Danger:headline,true);
   Label(T("moves"),W-213,55,11,muted,true);
   Box(W-153,21,1,38,subtle,0);
   Label((board.a.Count-removed).ToString(),W-91,29,22,mint,true);
   Label(T("arrows"),W-91,55,11,muted,true);
   Box(0,H-44,W,44,paper,0);
   Box(0,80,W,4,panel,0);Box(0,80,W*removed/board.a.Count,4,Boss?BossColor:mint,0);CheckpointFlag();
   string status=holding?T(board.Hit(pressed,charged)==0?"open":"blocked"):T("help");
   if(checkpoint!=null&&!holding)status="✓  "+T("checkpoint");
   if(!modal)Button(QuitBox,T("exit"),false);
   if(!holding&&!modal)status=(checkpoint!=null?"✓  "+T("checkpoint"):T("hold"))+"   •   "+T("rating")+" "+Metrics(mode,StageId)[2]+"/100";
   if(!holding&&hover!=null&&(hover.special||hover.power!=0))status=T("skill"+(hover.special?1:hover.power));
   if(charged)status="×2   •   "+status;
   if(picks>0)status=T("chooseWhite",picks);
   Label(status,modal?24:146,H-23,14,picks>0?Violet:holding&&board.Hit(pressed,charged)>0?Danger:holding||checkpoint!=null?mint:ink,false,true,W-(modal?490:620));
   string bonus=hover!=null&&hover.special?T("bonus")+"  +"+preview.Count:T("need")+"  "+Math.Max(0,board.a.Count-removed-budget);
   if(picks>0)bonus=new string('●',picks);
   Label(bonus,W-370,H-23,14,picks>0?Violet:orange,true,true,184);
   Label(failed?T("error"):Math.Round(zoom*100)+"%",W-215,H-23,14,muted,true,true,106);DrawGridSwitch();
   if(lesson!=0){DrawLesson();return;}
   if(Intro){BossIntro(now);return;}
   if(confirmQuit){DrawQuit();return;}
   if(modal&&now-finish>1.12){
   int x=W/2,y=H/2;
   Box(0,0,W,H,Color.FromArgb(195,6,11,23),0);
   if(won){Victory();return;}if(choosing){DrawChoice();return;}
   Box(x-245,y-83,490,166,panel,23);
   Label(T(exhausted?"out":"empty"),x,y-21,27,orange,true);
   Label(T("retry"),x,y+27,17,ink,true);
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
