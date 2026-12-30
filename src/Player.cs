using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

internal static class PlayerStore {
 internal static string DefaultPath(){
  return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Fluxo-campanha100.txt");
 }
 internal static string Clean(string value){
  var name=value.Trim();
  if(name.Length==0||name.Length>24||name.Any(char.IsControl)||!name.Any(c=>!char.IsWhiteSpace(c)&&char.GetUnicodeCategory(c)!=System.Globalization.UnicodeCategory.Format))return "";
  try{return name.Normalize();}catch(ArgumentException){return "";}
 }
 internal static void SaveName(string file,string value){
  string name=Clean(value);
  if(name.Length==0)throw new ArgumentException();
  string tmp=file+".tmp";
  File.WriteAllText(tmp,name,new UTF8Encoding(false));
  if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
 }
}

partial class Fluxo {
 string player="";
 string NamePath{get{return prefs+".name";}}
 Rectangle IdentityBox{get{return R(-384,-232,287,44);}}
 protected override void OnShown(EventArgs e){
  base.OnShown(e);
  if(player.Length==0&&!Identify())Close();
 }
 bool Identify(){
  using(var form=new Form())
  using(var nameFont=new Font("Segoe UI",20,FontStyle.Regular,GraphicsUnit.Pixel))
  using(var buttonFont=new Font("Segoe UI",16,FontStyle.Bold,GraphicsUnit.Pixel)){
   form.Text="ViraFlecha  •  "+T("profile");form.Icon=Icon;
   form.FormBorderStyle=FormBorderStyle.FixedDialog;form.MaximizeBox=false;form.MinimizeBox=false;
   form.ShowInTaskbar=false;form.StartPosition=FormStartPosition.CenterParent;
   form.ClientSize=new Size(476,player.Length==0?367:332);form.BackColor=paper;
   var input=new TextBox{AccessibleName=T("playerName"),Text=player,MaxLength=24,
    BorderStyle=BorderStyle.None,BackColor=panel,ForeColor=headline,Font=nameFont,
    RightToLeft=RTL?RightToLeft.Yes:RightToLeft.No,Bounds=new Rectangle(50,171,376,32)};
   var save=new Button{Text=T("saveName"),FlatStyle=FlatStyle.Flat,Font=buttonFont,
    BackColor=mint,ForeColor=BackColor,Cursor=Cursors.Hand,Bounds=new Rectangle(34,250,408,48)};
   save.FlatAppearance.BorderSize=0;
   bool error=false;
   form.Paint+=(o,e)=>{
    Graphics old=g;g=e.Graphics;
    try{
     g.SmoothingMode=SmoothingMode.AntiAlias;
     g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
     Brand.Mark(g,214,17,48,mint,orange);
     Label(T(player.Length==0?"welcomePlayer":"renamePlayer"),238,89,25,headline,true,true,408);
     Label(T("playerName"),36,137,15,ink,false,true,352);
     Label(input.TextLength+"/24",411,137,13,muted,true);
     Box(33,155,410,58,error?Danger:input.Focused?mint:subtle,12);
     Box(35,157,406,54,panel,11);
     if(error)Label(T("error"),238,230,14,Danger,true,true,406);
    }finally{g=old;}
   };
   Action refresh=()=>{error=false;save.Enabled=PlayerStore.Clean(input.Text).Length>0;
    save.BackColor=save.Enabled?mint:subtle;form.Invalidate();};
   input.TextChanged+=(o,e)=>refresh();
   input.GotFocus+=(o,e)=>form.Invalidate();input.LostFocus+=(o,e)=>form.Invalidate();
   save.Click+=(o,e)=>{
    try{
     PlayerStore.SaveName(NamePath,input.Text);
     player=PlayerStore.Clean(input.Text);form.DialogResult=DialogResult.OK;
    }catch(IOException){error=true;}catch(UnauthorizedAccessException){error=true;}
    form.Invalidate();
   };
   form.Controls.Add(input);form.Controls.Add(save);form.AcceptButton=save;
   if(player.Length==0){
    var restore=new Button{Text=T("importSave"),ForeColor=mint,BackColor=paper,FlatStyle=FlatStyle.Flat,
     Bounds=new Rectangle(34,306,408,43),Font=buttonFont,Cursor=Cursors.Hand};
    restore.FlatAppearance.BorderSize=0;restore.FlatAppearance.MouseOverBackColor=panel;
    restore.Click+=(o,e)=>{if(ImportDialog(form))form.DialogResult=DialogResult.OK;};
    form.Controls.Add(restore);
   }
   form.Shown+=(o,e)=>{input.Focus();input.SelectAll();};
   form.KeyPreview=true;form.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape)form.Close();};
   refresh();bool accepted=form.ShowDialog(this)==DialogResult.OK;
   Invalidate();return accepted;
  }
 }
}
