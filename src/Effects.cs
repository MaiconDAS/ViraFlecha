using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

// Mistura local em PCM. Os eventos do jogo só colocam sons na fila.
sealed class Effects : IDisposable {
 [StructLayout(LayoutKind.Sequential,Pack=2)]struct Format {
 public ushort tag,channels;public uint rate,bytes;public ushort align,bits,extra;}
 [StructLayout(LayoutKind.Sequential)]struct Header {
 public IntPtr data;public uint size,recorded;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;}
 [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr h,uint id,ref Format fmt,IntPtr callback,IntPtr param,uint flags);
 [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr h,IntPtr p,int size);
 [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr p,int size);
 [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr h,IntPtr p,int size);
 [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr h);
 [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr h);
 class Voice { public short[] sample;public int pos; }
 readonly List<Voice> voices=new List<Voice>();
 readonly AutoResetEvent wake=new AutoResetEvent(false);
 readonly short[][] clips=new short[9][];
 volatile bool closing,focused=true;
 public void Focus(bool active){focused=active;if(!closing)wake.Set();}
 volatile int volume;
 Thread thread;
 public void Volume(int value){
 lock(voices){volume=value;if(value==0){voices.Clear();pending=0;tapPos=-1;}}}
 int pending,tapPos=-1;
 public void Play(int id){
 if(volume==0||closing)return;
 lock(voices){
 if(thread==null){thread=new Thread(Output){IsBackground=true,Name="ViraFlecha SFX"};thread.Start();}
 if(id==0)pending++;
 else {
 if(voices.Count>=10)voices.RemoveAt(0);
 voices.Add(new Voice{sample=clips[id]});}}
 wake.Set();}
 public Effects(){
 using(var r=new BinaryReader(typeof(Effects).Assembly.GetManifestResourceStream("Efeitos"))){
 for(int i=0;i<8;i++){
 int n=r.ReadInt32();clips[i]=new short[n];Buffer.BlockCopy(r.ReadBytes(2*n),0,clips[i],0,2*n);}}
 // Impacto breve com grave e uma varredura de ruído na entrada do chefe.
 var noise=new Random(27);double filter=0;
 clips[8]=new short[34000];
 for(int i=0;i<clips[8].Length;i++){
 double t=i/48000.0;
 filter+=.054*(noise.NextDouble()*2-1-filter);
 double thump=Math.Sin(2*Math.PI*(92*t+10*(1-Math.Exp(-t*35))));
 clips[8][i]=(short)(Math.Min(1,t*300)*Math.Min(1,(34000-i)/2000.0)*(17000*thump*Math.Exp(-7*t)+13500*filter*Math.Exp(-35*(t-.25)*(t-.25))));
 }}
 // Cinco blocos de 10 ms cobrem as pausas de até 41 ms medidas no Windows.
 const int Samples=480,BufferCount=5;
 public const double LeadSeconds=(BufferCount-.5)*Samples/48000.0;
 // Mantém os sons isolados intactos e suaviza picos antes da conversão para PCM.
 static short Limit(int value){
 int peak=Math.Abs(value);
 if(peak<=23000)return (short)value;
 int extra=peak-23000;
 return (short)(Math.Sign(value)*(23000+extra*8000L/(extra+8000)));
 }
 int[] mix=new int[Samples];short[] block=new short[Samples];
 void Mix(){
 lock(voices){
 if(voices.Count==0&&pending==0&&tapPos<0){
 Array.Clear(block,0,Samples);return;}
 Array.Clear(mix,0,Samples);
 // Canal exclusivo para o toque. Preserva o ataque e encurta apenas a cauda em rajadas.
 for(int i=0;i<Samples;i++){
 if(tapPos<0){
 if(pending==0)break;
 pending--;tapPos=0;}
 // Atenua o final antes do próximo ataque para evitar estalos.
 int tap=clips[0][tapPos]*2;
 if(pending>0&&tapPos>1200)tap=tap*Math.Max(0,1440-tapPos)/240;
 mix[i]=tap;
 tapPos++;
 if(tapPos>=clips[0].Length||(pending>0&&tapPos>=1440))tapPos=-1;
 }
 for(int k=voices.Count-1;k>=0;k--){
 Voice v=voices[k];int count=Math.Min(Samples,v.sample.Length-v.pos);
 int gain=v.sample==clips[6]?70:v.sample==clips[7]?85:100;
 for(int i=0;i<count;i++)mix[i]+=v.sample[v.pos++]*gain/100;
 if(v.pos==v.sample.Length)voices.RemoveAt(k);}
 for(int i=0;i<Samples;i++)block[i]=(short)(Limit(mix[i])*volume/100);
 }}
 void Output(){
 IntPtr h=IntPtr.Zero;var buffers=new IntPtr[BufferCount];int size=Marshal.SizeOf(typeof(Header));
 try{
 try{Thread.CurrentThread.Priority=ThreadPriority.AboveNormal;}catch(System.Security.SecurityException){}
 var format=new Format{tag=1,channels=1,rate=48000,bytes=96000,align=2,bits=16};
 if(waveOutOpen(out h,0xffffffff,ref format,wake.SafeWaitHandle.DangerousGetHandle(),IntPtr.Zero,0x50000)!=0)return;
 for(int i=0;i<buffers.Length;i++){
 var p=buffers[i]=Marshal.AllocHGlobal(size+Samples*2);
 Marshal.StructureToPtr(new Header{data=p+size,size=Samples*2},p,false);
 if(waveOutPrepareHeader(h,p,size)!=0)return;}
 int index=0;int offset=Marshal.OffsetOf(typeof(Header),"flags").ToInt32();
 while(!closing){
 IntPtr p=buffers[index];
 if((Marshal.ReadInt32(p,offset)&16)!=0){wake.WaitOne(15);continue;}
 if(!focused||volume==0){
 bool idle;
 lock(voices)idle=voices.Count==0&&pending==0&&tapPos<0;
 if(idle){wake.WaitOne();continue;}}
 Mix();
 Marshal.Copy(block,0,p+size,Samples);
 if(waveOutWrite(h,p,size)!=0)return;
 index=(index+1)%buffers.Length;}
 }catch(Exception){ /* O jogo também funciona sem dispositivo de áudio. */ }
 finally{
 if(h!=IntPtr.Zero){
 waveOutReset(h);
 foreach(var p in buffers)if(p!=IntPtr.Zero){waveOutUnprepareHeader(h,p,size);Marshal.FreeHGlobal(p);}
 waveOutClose(h);}
 lock(voices){voices.Clear();pending=0;tapPos=-1;thread=null;}
 }}
 public void Dispose(){closing=true;wake.Set();var t=thread;if(t==null||t.Join(350))wake.Dispose();}
}