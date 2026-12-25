using System;
using System.Windows.Forms;
using System.Drawing;
using System.IO;
using Microsoft.Win32;

partial class Guard {
 Label authMessage;
 Pill connectButton;
 bool registering;
 TextBox input(string title,int y,bool hide){
   Controls.Add(new Label{Text=title,Font=F(14,true),BackColor=white,ForeColor=ink,Left=55,Top=y,Width=398,Height=21});
   var t=new TextBox{Font=F(17),BackColor=paper,ForeColor=ink,BorderStyle=BorderStyle.FixedSingle,UseSystemPasswordChar=hide,MaxLength=hide?128:254};
   t.SetBounds(55,y+25,395,30);Controls.Add(t);return t;
 }
 void loginScreen(bool create){
   registering=create;options=false;Controls.Clear();ClientSize=new Size(506,653);CenterToScreen();
   var name=input("Username",180,false);
   var pwd=input(create?"Password  ·  15 to 128 characters":"Password",249,true);
   TextBox email=null;
   var limit=new NumericUpDown{Minimum=1,Maximum=100000,Value=100,Font=F(16),BackColor=paper,ForeColor=ink};
   var startup=startupBox=new CheckBox{Text="Start with Windows",Font=F(14),BackColor=white,Left=55,Top=407,Width=192,Height=32};
   startup.Checked=startupEnabled();
   if(create){
     email=input("Email address",318,false);
     limit.SetBounds(350,405,100,30);Controls.Add(limit);
     Controls.Add(new Label{Text="Daily limit",Font=F(14),Left=262,Top=410,Height=25,Width=87,BackColor=white});
     var previous=Path.Combine(dir,"profile");
     if(File.Exists(previous)){
       var old=File.ReadAllLines(previous);int n;
       if(old.Length>2&&int.TryParse(old[2],out n)&&n>0&&n<=100000)limit.Value=n;
     }
   }else startup.Top=340;
   Controls.Add(startup);
   authMessage=new Label{Font=F(14),ForeColor=C(0x8c3c30),BackColor=white,Left=55,Top=447,Height=42,Width=398};
   Controls.Add(authMessage);
   var submit=button(create?"Create account":"Sign in",55,495,395,46,ink,white,white,()=>{
     if(syncing!=0)return;
     if(name.Text.Trim()==""||pwd.Text.Length<(create?15:12)){authMessage.Text=create?"Enter a username and at least 15 password characters.":"Enter your username and password.";return;}
     wantStartup=startup.Checked;
     dispatch(create?"signup":"login",name.Text.Trim(),pwd.Text,create?email.Text.Trim():"",(int)limit.Value);pwd.Clear();
   });
   AcceptButton=submit;
   button(create?"Already registered?  Sign in":"Create account",55,552,395,46,light,ink,white,()=>{if(syncing==0)loginScreen(!create);});
   name.Focus();Invalidate();
 }
 CheckBox startupBox;
 static bool startupEnabled(){
   using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))return k!=null&&k.GetValue("ReelGuard")!=null;
 }
 bool wantStartup;
 void setStartup(){
   using(var k=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){
     if(wantStartup)k.SetValue("ReelGuard","\""+Application.ExecutablePath+"\" --tray");else k.DeleteValue("ReelGuard",false);
   }
 }
 void accountAction(bool changePassword){
   using(var f=new Form{Text=changePassword?"Change password":"Change daily limit",ClientSize=new Size(424,268),StartPosition=FormStartPosition.CenterParent,BackColor=paper,ForeColor=ink,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false}){
     f.Controls.Add(new Label{Text=changePassword?"Current password":"New daily limit",Font=F(16,true),Left=25,Top=20,Width=365});
     var first=new TextBox{UseSystemPasswordChar=changePassword,Font=F(17),Left=25,Top=52,Width=374,Text=changePassword?"":cap.ToString()};
     f.Controls.Add(first);
     f.Controls.Add(new Label{Text=changePassword?"New password (15–128 characters)":"Changes take effect after 24 hours on all devices. A different request restarts the wait.",Font=F(15),Left=25,Top=100,Height=60,Width=374});
     var second=new TextBox{UseSystemPasswordChar=true,Font=F(17),Left=25,Top=138,Width=374,Visible=changePassword};
     f.Controls.Add(second);
     var ok=new Button{Text=changePassword?"Change password":"Schedule change",DialogResult=DialogResult.OK,Left=25,Top=197,Width=374,Height=45,BackColor=mint,Font=F(16,true),FlatStyle=FlatStyle.Flat};
     f.Controls.Add(ok);f.AcceptButton=ok;
     if(f.ShowDialog(this)!=DialogResult.OK)return;
     if(changePassword)dispatch("password","",first.Text,"",0,second.Text);
     else{int n;if(int.TryParse(first.Text,out n))dispatch("limit","","","",n);else MessageBox.Show(this,"Enter a whole number.");}
   }
 }
}