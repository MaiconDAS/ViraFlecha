using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Fluxo {
 void CheckpointFlag(){
  bool reached=checkpoint!=null||won;
  int x=W/2;
  Color c=reached?mint:muted;
  using(var brush=new SolidBrush(c))
  using(var pole=new Pen(c,2)){
   g.DrawLine(pole,x,65,x,82);
   g.FillPolygon(brush,new[]{new Point(x,65),new Point(x+13,69),new Point(x,74)});
   using(var edge=new SolidBrush(paper))g.FillEllipse(edge,x-5,77,10,10);
   g.FillEllipse(brush,x-3,79,6,6);
  }
 }
 Rectangle ExportBox{get{return R(-198,-11,396,49);}}
 Rectangle ImportBox{get{return R(-198,52,396,49);}}
 void DrawBackup(int x,int y){
  Label(player,x,y-111,24,headline,true,true,492);
  Label(T("level",frontier)+"   •   "+T("wins")+"  "+wins,x,y-74,16,mint,true,true,475);
  Label(T("portable"),x,y-40,14,ink,true,false,529);
  Button(ExportBox,T("exportSave"),true);
  Button(ImportBox,T("importSave"),false);
 }
 // O formato tem posições fixas. Nenhum caminho vem do arquivo recebido.
 static string[] FilesFor(string root){
  string p=root+".viraflecha";
  var files=new List<string>{root,p,p+".name",p+".stats3",p+".book3"};
  for(int i=0;i<5;i++){files.Add(p+".run3."+i);files.Add(p+".half2."+i);}
  return files.ToArray();
 }
 byte[][] CaptureFiles(){
  FlushFiles();
  return FilesFor(path).Select(f=>File.Exists(f)?File.ReadAllBytes(f):null).ToArray();
 }
 static byte[] Pack(byte[][] data){
  byte[] payload=Encode(w=>{
   w.Write(0x31534656);
   foreach(var part in data){
    w.Write(part==null?-1:part.Length);
    if(part!=null)w.Write(part);
   }
  });
  using(var hash=SHA256.Create())return payload.Concat(hash.ComputeHash(payload)).ToArray();
 }
 static byte[][] ReadBackup(string file){
  using(var s=File.OpenRead(file))
  using(var reader=new BinaryReader(s))
  using(var hash=SHA256.Create()){
   if(s.Length<96||s.Length>1048576)throw new InvalidDataException();
   var payload=reader.ReadBytes((int)s.Length-32);
   if(!hash.ComputeHash(payload).SequenceEqual(reader.ReadBytes(32)))throw new InvalidDataException();
   using(var r=new BinaryReader(new MemoryStream(payload))){
    if(r.ReadInt32()!=0x31534656)throw new InvalidDataException();
    var data=new byte[FilesFor("").Length][];
    for(int i=0;i<data.Length;i++){
     int n=r.ReadInt32();
     if(n< -1||n>131072||n>r.BaseStream.Length-r.BaseStream.Position)throw new InvalidDataException();
     if(n>=0)data[i]=r.ReadBytes(n);
    }
    if(r.BaseStream.Position!=r.BaseStream.Length||data[2]==null||data[2].Length>128)throw new InvalidDataException();
    return data;
   }
  }
 }
 static void Install(string root,byte[][] data){
  var files=FilesFor(root);
  for(int i=0;i<files.Length;i++){
   string f=files[i];
   if(data[i]==null){File.Delete(f);continue;}
   string tmp=f+".restore-"+Guid.NewGuid().ToString("N");
   try{
    File.WriteAllBytes(tmp,data[i]);
    if(File.Exists(f))File.Replace(tmp,f,null);else File.Move(tmp,f);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
 }
 static string PreviewBackup(byte[][] data,out int stage){
  string root=Path.Combine(Path.GetTempPath(),"vf-"+Guid.NewGuid().ToString("N"));
  try{
   Install(root,data);
   int id=1;
   if(data[0]!=null&&(!int.TryParse(File.ReadAllText(root),out id)||id<1||id>10000))throw new InvalidDataException();
   if(data[1]!=null){
    int v;var values=File.ReadAllLines(root+".viraflecha");
    if(values.Length<5||values.Length>11||values.Any(x=>!int.TryParse(x,out v)))throw new InvalidDataException();
   }
   using(var probe=new Fluxo(root)){
    if(probe.failed||probe.player.Length==0||probe.level!=Math.Min(id,Total))throw new InvalidDataException();
    for(int i=0;i<5;i++){
     if(data[5+i*2]!=null&&probe.snapshots[i]==null||data[6+i*2]!=null&&probe.slots[i]==null)throw new InvalidDataException();
    }
    stage=probe.level;return probe.player;
   }
  }finally{foreach(string f in FilesFor(root))if(File.Exists(f))File.Delete(f);}
 }
 static string Desktop{get{return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);}}
 static string ExportTo(string folder,byte[][] data,bool safety){
  if(!Directory.Exists(folder))throw new DirectoryNotFoundException();
  if(data[2]==null)data[2]=Encoding.UTF8.GetBytes("ViraFlecha");
  string file=Path.Combine(folder,"ViraFlecha-"+(safety?"auto-":"")+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,4)+".vfsave");
  byte[] bytes=Pack(data);
  using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write))stream.Write(bytes,0,bytes.Length);
  if(!File.ReadAllBytes(file).SequenceEqual(bytes))throw new IOException();
  return file;
 }
 void Restore(byte[][] data,string folder){
  byte[][] old=CaptureFiles();
  if(old.Any(v=>v!=null))ExportTo(folder,(byte[][])old.Clone(),true);
  try{Install(path,data);ReloadPlayer();}
  catch{Install(path,old);ReloadPlayer();throw;}
 }
 void ReloadPlayer(){
  player=File.Exists(NamePath)?PlayerStore.Clean(File.ReadAllText(NamePath)):"";
  failed=light=silent=settings=picker=replay=confirmQuit=false;
  level=1;mode=map=screen=page=wins=perfect=totalArrows=bestCombo=language=style=bossWins=0;
  volume=45;gridOn=false;menu=true;book.Clear();daily.Clear();stats=new Totals();
  Array.Clear(snapshots,0,5);Array.Clear(slots,0,5);Array.Clear(lastMap,0,4);
  ReadPrefs();Init(true);Invalidate();
 }
 void ExportDialog(){
  try{
   string file=ExportTo(Desktop,CaptureFiles(),false);
   MessageBox.Show(this,T("savedCopy")+"\n\n"+file,"ViraFlecha",MessageBoxButtons.OK,MessageBoxIcon.Information);
  }catch(Exception ex){MessageBox.Show(this,T("error")+"\n"+ex.Message,"ViraFlecha",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 }
 bool ImportDialog(Form owner){
  using(var pickerFile=new OpenFileDialog{Title=T("importSave"),InitialDirectory=Desktop,Filter="ViraFlecha (*.vfsave)|*.vfsave",RestoreDirectory=true}){
   if(pickerFile.ShowDialog(owner)!=DialogResult.OK)return false;
   try{
    var data=ReadBackup(pickerFile.FileName);
    int stage;string name=PreviewBackup(data,out stage);
    string prompt=name+"   •   "+T("level",stage)+"\n\n"+(FilesFor(path).Any(File.Exists)?T("replaceSave"):T("importSave")+"?");
    if(MessageBox.Show(owner,prompt,T("importSave"),MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return false;
    Restore(data,Desktop);return true;
   }catch(Exception){MessageBox.Show(owner,T("badBackup"),"ViraFlecha",MessageBoxButtons.OK,MessageBoxIcon.Warning);return false;}
  }
 }
}
