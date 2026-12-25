package local.reelguard.app;
import android.app.AlertDialog;
import android.content.Intent;
import android.provider.Settings;
import android.widget.*;

class Mode {
 static final String NAME="AUTO 9";
 static final String INFO="Choose the apps you want Take a Break to check. Then allow Accessibility and open your usual apps directly. No extra login.";
 final Main m;
 Button button; TextView status;
 Mode(Main m){this.m=m;}
 void controls(){
   status=m.line("",15,Main.MINT,16);
   button=m.button("Enable Accessibility",true);
   button.setOnClickListener(v->{
     if(Guard.instance!=null&&Counter.p.getBoolean("autoConsent",false)){settings();return;}
     new AlertDialog.Builder(m).setTitle("Allow short-video detection?")
       .setMessage("Android Accessibility grants access to screen content. Take a Break checks visible controls in the apps you select, shows your count and covers blocked feeds. It can go back when you tap Leave feed.\n\nDaily counts sync with your laptop through Netlify. Screen text and video titles stay on this phone. You can turn this off in Accessibility settings.\n\nOn the next screen, choose Take a Break under installed or downloaded apps.")
       .setNegativeButton("Cancel",null).setPositiveButton("Continue",(d,w)->{
         Counter.p.edit().putBoolean("autoConsent",true).apply();
         changed();if(Guard.instance==null)settings();
       }).show();
   });
   m.line("Only short-video feeds are targeted. Saved-item detection depends on the controls each app exposes.",14,Main.MUTED,12);
 }
 void settings(){
   try{m.startActivity(new Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS));}
   catch(android.content.ActivityNotFoundException e){Toast.makeText(m,"Open Accessibility in Android Settings.",Toast.LENGTH_LONG).show();}
 }
 void changed(){
   if(Guard.instance!=null)Guard.instance.configure();
   showState();
 }
 void showState(){
   boolean any=Counter.enabled(Counter.YT)||Counter.enabled(Counter.IG);
   boolean connected=Guard.instance!=null&&Counter.p.getBoolean("autoConsent",false);
   button.setEnabled(any||connected);button.setAlpha(any||connected?1f:.65f);
   button.setText(connected?"Manage Accessibility":any?"Enable Accessibility":"Choose an app first");
   status.setText(!any?"Monitoring off":!connected?"Permission needed • Accessibility → Take a Break":
     "Monitoring on • Open the selected apps directly\n"+Guard.diagnostic);
 }
 void resume(){showState();status.postDelayed(refresh,900);}
 final Runnable refresh=this::showState;
 void pause(){if(status!=null)status.removeCallbacks(refresh);}
 void destroy(){pause();}
 boolean back(){return false;}
}