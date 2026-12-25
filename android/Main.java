package local.reelguard.app;
import android.app.Activity;
import android.content.Intent;
import android.content.pm.ShortcutInfo;
import android.content.pm.ShortcutManager;
import android.graphics.drawable.Icon;
import android.net.Uri;
import android.provider.Settings;
import android.app.AlertDialog;
import android.os.Bundle;
import android.view.*;
import android.content.SharedPreferences;
import android.widget.*;
import android.graphics.*;
import android.graphics.drawable.GradientDrawable;
import android.text.InputType;

public class Main extends Activity {
 static final int BG=0xff101b20,CARD=0xff1b2b31,MINT=0xffa5f0ce,INK=0xfff4f6ed,MUTED=0xffb0c4c6;
 LinearLayout box;
 TextView summary,detail,stamp,limitInfo;
 boolean register;
 ProgressBar meter;
 Face face;
 Mode mode;
 final SharedPreferences.OnSharedPreferenceChangeListener listener=(p,k)->{
   if(summary!=null){if(Counter.get("limit")==0)draw();else if("last".equals(k)||"phone".equals(k))update();}
 };
 int dp(int v){return Math.round(getResources().getDisplayMetrics().density*v);}
 GradientDrawable fill(int color,int corner){
   GradientDrawable d=new GradientDrawable();d.setColor(color);d.setCornerRadius(dp(corner));return d;
 }
 <T extends View>T row(T view,int gap){
   LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,-2);
   lp.topMargin=dp(gap);box.addView(view,lp);return view;
 }
 TextView line(String text,int size,int color,int gap){
   TextView t=row(new TextView(this),gap);t.setText(text);t.setTextSize(size);t.setTextColor(color);
   if(size>=22)t.setTypeface(Typeface.DEFAULT_BOLD);return t;
 }
 Button button(String text,boolean primary){
   Button b=row(new Button(this),12);b.setText(text);b.setAllCaps(false);b.setTextSize(16);
   b.setTextColor(primary?BG:MINT);b.setBackground(fill(primary?MINT:CARD,16));b.setMinHeight(dp(52));return b;
 }
 EditText field(String title,boolean secret){
   line(title,14,MUTED,16);
   EditText e=row(new EditText(this),6);e.setTextColor(INK);e.setTextSize(16);e.setSingleLine();
   e.setBackground(fill(CARD,14));e.setPadding(dp(16),dp(14),dp(16),dp(14));
   e.setInputType(InputType.TYPE_CLASS_TEXT|(secret?InputType.TYPE_TEXT_VARIATION_PASSWORD:InputType.TYPE_TEXT_VARIATION_EMAIL_ADDRESS));
   e.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);return e;
 }
 public void onCreate(Bundle b){
   super.onCreate(b);Counter.init(this);mode=new Mode(this);draw();
 }
 protected void onResume(){super.onResume();Counter.p.registerOnSharedPreferenceChangeListener(listener);if(Counter.get("limit")>0){update();if(Counter.connected())mode.resume();Counter.refresh();}else if(summary!=null)draw();}
 protected void onPause(){Counter.p.unregisterOnSharedPreferenceChangeListener(listener);mode.pause();super.onPause();}
 protected void onDestroy(){mode.destroy();super.onDestroy();}
 public void onBackPressed(){if(!mode.back())super.onBackPressed();}
 void update(){
   if(summary==null)return;Counter.reset();int n=Counter.total(),limit=Counter.get("limit");if(limit==0)return;
   summary.setText(n+" / "+limit);
   detail.setText("This phone  "+Counter.get("phone")+"     Other devices  "+Counter.get("pc")+"\n"+
     (Counter.night()?"Night break until 7 AM":n>=limit?"Limit reached":(limit-n)+" left today"));
   meter.setMax(limit);meter.setProgress(Math.min(n,limit));face.invalidate();
   long last=Counter.p.getLong("last",0);
   long due=Counter.p.getLong("due",0);
   limitInfo.setText(due==0?"Limit changes take 24 hours.":"New limit "+Counter.get("pending")+" from "+android.text.format.DateFormat.format("MMM d, HH:mm",due));
   stamp.setText(last==0?"Saved on this phone":"Last sync  "+android.text.format.DateFormat.format("MMM d, HH:mm",last));
 }
 void choose(String key,String name){
   Switch s=row(new Switch(this),8);s.setText(name);s.setTextColor(INK);s.setTextSize(16);
   s.setPadding(dp(16),dp(14),dp(12),dp(14));s.setBackground(fill(CARD,14));s.setChecked(Counter.enabled(key));
   s.setOnCheckedChangeListener((v,on)->{Counter.p.edit().putBoolean(key,on).apply();mode.changed();});
 }
 void draw(){
   ScrollView scroll=new ScrollView(this);scroll.setBackgroundColor(BG);scroll.setFillViewport(true);
   scroll.setOnApplyWindowInsetsListener((v,i)->{v.setPadding(i.getSystemWindowInsetLeft(),i.getSystemWindowInsetTop(),i.getSystemWindowInsetRight(),i.getSystemWindowInsetBottom());return i;});
   box=new LinearLayout(this);box.setOrientation(LinearLayout.VERTICAL);box.setPadding(dp(22),dp(20),dp(22),dp(32));
   scroll.addView(box);setContentView(scroll);
   line("TAKE A BREAK   /   "+Mode.NAME,13,MINT,0).setLetterSpacing(.14f);
   summary=null;
   if(Counter.get("limit")==0){
     getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
     Face hero=new Face(this);box.addView(hero,new LinearLayout.LayoutParams(dp(65),dp(54)));
     line(register?"Create account":"Sign in",30,INK,8);
     line(register?"Use a unique Take a Break password.":"View your daily count before connecting this phone.",15,MUTED,4);
     EditText name=field("Username",false);name.setInputType(InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_FLAG_NO_SUGGESTIONS);
     EditText pass=field(register?"Password · 15 to 128 characters":"Password",true);
     EditText mail=register?field("Email address",false):null;
     EditText cap=register?field("Daily limit",false):null;
     if(register){cap.setInputType(InputType.TYPE_CLASS_NUMBER);cap.setText("100");}
     button(register?"Create account":"Sign in",true).setOnClickListener(v->{
       int n=0;
       if(register)try{n=Integer.parseInt(cap.getText().toString());}catch(Exception e){cap.setError("Enter a whole number");return;}
       v.setEnabled(false);
       Counter.call(register?"signup":"login",name.getText().toString().trim(),pass.getText().toString(),register?mail.getText().toString().trim():"",n,"",err->{
         v.setEnabled(true);if(isDestroyed())return;pass.setText("");if(err!=null){toast(err);return;}register=false;draw();
       });
     });
     button(register?"Already registered? Sign in":"Create account",false).setOnClickListener(v->{if(!Counter.busy){register=!register;draw();}});
     phoneSettings();
     return;
   }
   getWindow().clearFlags(WindowManager.LayoutParams.FLAG_SECURE);
   line("@"+Counter.str("username"),20,INK,8);
   LinearLayout outer=box;
   box=row(new LinearLayout(this),16);box.setOrientation(LinearLayout.VERTICAL);
   box.setBackground(fill(CARD,24));box.setPadding(dp(20),dp(16),dp(20),dp(18));
   face=new Face(this);box.addView(face,new LinearLayout.LayoutParams(dp(66),dp(55)));
   summary=line("",36,INK,4);
   meter=row(new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal),8);
   meter.setProgressTintList(android.content.res.ColorStateList.valueOf(MINT));
   detail=line("",16,MUTED,10);box=outer;
   if(!Counter.connected()){
     line("View only",21,INK,18);
     line("Connect this phone to start counting here. You can select apps after connecting.",15,MUTED,4);
     button("Connect this device",true).setOnClickListener(v->act("connect","","",0));
   }else{
     line("Choose apps",22,INK,22);line(Mode.INFO,14,MUTED,4);
     choose(Counter.YT,"YouTube");choose(Counter.IG,"Instagram");
     mode.controls();mode.changed();
   }
   line("Night break   10 PM – 7 AM IST\nDaily reset   Midnight IST",15,MUTED,20);
   stamp=line("",13,MUTED,12);
   button("Sync now",false).setOnClickListener(v->act("sync","","",0));
   line("Account",22,INK,24);limitInfo=line("",14,MUTED,6);
   button("Connected devices",false).setOnClickListener(v->new AlertDialog.Builder(this).setTitle("Devices · today").setMessage(Counter.str("devices").isEmpty()?"No connected devices":Counter.str("devices")).setPositiveButton("OK",null).show());
   button("Change daily limit",false).setOnClickListener(v->change(false));
   button("Change password",false).setOnClickListener(v->change(true));
   button("Sign out",false).setOnClickListener(v->new AlertDialog.Builder(this).setTitle("Sign out?").setMessage("Sync first if you have offline counts. Monitoring on this phone will stop.").setNegativeButton("Cancel",null).setPositiveButton("Sign out",(d,w)->act("logout","","",0)).show());
   phoneSettings();
   update();
 }
 void phoneSettings(){
   line("On this phone",22,INK,24);
   ShortcutManager manager=getSystemService(ShortcutManager.class);
   if(manager!=null&&manager.isRequestPinShortcutSupported()){
     button("Add to Home screen",false).setOnClickListener(v->{
       Intent launch=new Intent(this,Main.class).setAction(Intent.ACTION_MAIN)
         .addCategory(Intent.CATEGORY_LAUNCHER).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK|Intent.FLAG_ACTIVITY_RESET_TASK_IF_NEEDED);
       ShortcutInfo shortcut=new ShortcutInfo.Builder(this,"take-a-break")
         .setShortLabel("Take a Break").setIcon(Icon.createWithResource(this,getApplicationInfo().icon))
         .setIntent(launch).build();
       try{if(!manager.requestPinShortcut(shortcut,null))toast("Drag the app from your app list to the Home screen.");}
       catch(IllegalStateException e){toast("Unlock your phone and try again.");}
     });
   }
   button("App info and uninstall",false).setOnClickListener(v->{
     try{startActivity(new Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS,Uri.parse("package:"+getPackageName())));}
     catch(android.content.ActivityNotFoundException e){toast("Open Settings, then Apps, then Take a Break.");}
   });
   line("Android manages background monitoring through Accessibility. Only connected phones with permission can monitor selected apps.",14,MUTED,10);
 }
 void toast(String s){Toast.makeText(this,s,Toast.LENGTH_LONG).show();}
 void act(String action,String password,String next,int cap){
   Counter.call(action,Counter.str("username"),password,"",cap,next,err->{
     if(isDestroyed())return;
     if(err!=null)toast(err);
     if(Counter.get("limit")==0||action.equals("connect"))draw();else update();
     if(err==null&&action.equals("password"))toast("Password changed. Other sessions signed out.");
   });
 }
 void change(boolean password){
   LinearLayout fields=new LinearLayout(this);fields.setOrientation(LinearLayout.VERTICAL);fields.setPadding(dp(24),dp(8),dp(24),0);
   EditText a=new EditText(this),b=new EditText(this);
   a.setHint(password?"Current password":"New daily limit");
   a.setInputType(password?129:InputType.TYPE_CLASS_NUMBER);fields.addView(a);
   if(password){b.setHint("New password, 15 to 128 characters");b.setInputType(129);fields.addView(b);}
   AlertDialog dialog=new AlertDialog.Builder(this).setTitle(password?"Change password":"Change after 24 hours").setView(fields).setNegativeButton("Cancel",null).setPositiveButton("Confirm",(d,w)->{
     if(password)act("password",a.getText().toString(),b.getText().toString(),0);
     else try{act("limit","","",Integer.parseInt(a.getText().toString()));}catch(Exception e){toast("Enter a whole number.");}
   }).create();
   if(password)dialog.getWindow().addFlags(WindowManager.LayoutParams.FLAG_SECURE);
   dialog.show();
 }
}