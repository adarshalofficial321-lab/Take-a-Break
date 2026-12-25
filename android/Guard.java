package local.reelguard.app;
import android.accessibilityservice.*;
import android.view.accessibility.*;
import android.view.*;
import android.widget.*;
import android.graphics.*;
import android.os.*;
import java.util.*;

public class Guard extends AccessibilityService {
 static Guard instance;
 static String diagnostic="Waiting for a selected app";
 final Handler h=new Handler(Looper.getMainLooper());
 WindowManager wm;View overlay;TextView text;Face face;
 boolean blocked,feed,library,spared,scrolled,yt,queued;
 long lastScroll,lastCount,lastLibrary,lastScan;
 String fingerprint="",app="";
 int index=-1,nodes;
 boolean player,like,comments,share,shorts,collection,marked;
 String author="",caption="";
 int dp(int n){return (int)(getResources().getDisplayMetrics().density*n);}
 public void onServiceConnected(){Counter.init(this);wm=getSystemService(WindowManager.class);instance=this;configure();}
 boolean consented(){return Counter.p.getBoolean("autoConsent",false)&&Counter.connected();}
 void configure(){
   leave();library=false;
   AccessibilityServiceInfo info=getServiceInfo();if(info==null)return;
   ArrayList<String> selected=new ArrayList<>();
   if(consented()&&Counter.enabled(Counter.YT))selected.add(Counter.YT);
   if(consented()&&Counter.enabled(Counter.IG))selected.add(Counter.IG);
   info.packageNames=selected.toArray(new String[0]);
   info.eventTypes=selected.isEmpty()?0:AccessibilityEvent.TYPE_WINDOW_STATE_CHANGED|AccessibilityEvent.TYPE_WINDOW_CONTENT_CHANGED|AccessibilityEvent.TYPE_VIEW_SCROLLED;
   setServiceInfo(info);
 }
 public void onDestroy(){instance=null;leave();super.onDestroy();}
 public void onInterrupt(){leave();}
 void clear(){if(overlay!=null){wm.removeView(overlay);overlay=null;}}
 void leave(){h.removeCallbacksAndMessages(null);queued=false;clear();feed=false;spared=false;fingerprint="";scrolled=false;index=-1;}
 final Runnable scan=()->{
   queued=false;lastScan=SystemClock.elapsedRealtime();
   try{check();}catch(RuntimeException e){leave();}
 };
 final Runnable watch=new Runnable(){public void run(){
   if(!feed)return;
   if(!getSystemService(PowerManager.class).isInteractive()){leave();return;}
   AccessibilityNodeInfo n=getRootInActiveWindow();
   if(n==null){leave();return;}
   boolean same=app.equals(String.valueOf(n.getPackageName()));n.recycle();
   if(!same){leave();return;}
   if(!spared){Counter.reset();Counter.refresh();render(Counter.stopped());}
   h.postDelayed(this,1000);
 }};
 public void onAccessibilityEvent(AccessibilityEvent e){
   String pkg=String.valueOf(e.getPackageName());
   if(!consented()||!Counter.enabled(pkg))return;
   long now=SystemClock.elapsedRealtime();
   if(e.getEventType()==AccessibilityEvent.TYPE_VIEW_SCROLLED&&feed){
     int next=e.getFromIndex();
     boolean page=e.getClassName()!=null&&e.getClassName().toString().contains("ViewPager");
     boolean swipe=Build.VERSION.SDK_INT>=28&&Math.abs(e.getScrollDeltaY())>dp(200);
     if((next>=0&&next!=index&&e.getItemCount()>1&&(page||e.getToIndex()==next))||swipe){
       if(now-lastScroll>350&&now-lastCount>400)scrolled=true;
       lastScroll=now;index=next;
     }
   }
   if(!queued){queued=true;h.postDelayed(scan,Math.max(110,lastScan+420-now));}
 }
 void inspect(AccessibilityNodeInfo n,int depth){
   if(n==null||depth>38||++nodes>650)return;
   if(n.isPassword()||n.isEditable()||!app.equals(String.valueOf(n.getPackageName())))return;
   if(n.isVisibleToUser()){
     String id=String.valueOf(n.getViewIdResourceName()).toLowerCase(Locale.ROOT);
     String desc=n.getContentDescription()==null?"":n.getContentDescription().toString().toLowerCase(Locale.ROOT);
     String t=n.getText()==null?"":n.getText().toString().toLowerCase(Locale.ROOT);
     String label=desc.isEmpty()?t:desc;
     if(yt?(id.contains("reel_watch")||id.contains("shorts_player")||id.endsWith("/reel_player_page_container")):(id.contains("clips_viewer")||id.contains("clips_video_container")||id.contains("clips_media_view")))player=true;
     if((n.isSelected()&&(label.startsWith(yt?"shorts":"reels")||label.startsWith(yt?"ഷോർട്സ്":"റീലുകൾ")))||
        desc.startsWith(yt?"shorts player":"reels viewer")||id.contains(yt?"reel_action":"clips_action"))shorts=true;
     if(desc.startsWith("like")||desc.startsWith("dislike")||id.contains("like_button")||desc.startsWith("ലൈക്ക്"))like=true;
     if(desc.contains("comment")||id.contains("comment_button")||desc.contains("കമന്റ്"))comments=true;
     if(desc.startsWith("share")||id.contains("share_button")||desc.startsWith("പങ്കിട"))share=true;
     if(label.equals("saved")||label.equals("watch later")||label.equals("all posts")||label.equals("സംരക്ഷിച്ചത്")||id.contains("saved_feed")||id.contains("playlist_header"))collection=true;
     if(desc.equals("remove from saved")||desc.equals("unsave")||desc.equals("remove from watch later")||(desc.equals("save")&&n.isSelected()))marked=true;
     if(id.contains("username")||id.contains("channel_name")||label.startsWith("@"))author=label;
     if(id.contains("reel_title")||id.contains("caption_text")||id.contains("clips_caption")||id.endsWith("/video_title"))caption=label;
   }
   for(int i=0;i<n.getChildCount()&&nodes<650;i++){
     AccessibilityNodeInfo c=n.getChild(i);if(c!=null){inspect(c,depth+1);c.recycle();}
   }
 }
 void check(){
   long now=SystemClock.elapsedRealtime();
   AccessibilityNodeInfo root=getRootInActiveWindow();
   if(root==null){leave();return;}
   String pkg=String.valueOf(root.getPackageName());
   if(!consented()||!Counter.enabled(pkg)){root.recycle();leave();return;}
   if(!pkg.equals(app)){leave();app=pkg;library=false;}
   yt=pkg.equals(Counter.YT);
   diagnostic=yt?"YouTube detected":"Instagram detected";
   player=like=comments=share=shorts=collection=marked=false;nodes=0;author=caption="";
   inspect(root,0);root.recycle();
   if(!(player||(shorts&&like&&comments&&share))){
     if(collection){library=true;lastLibrary=now;}
     author=caption="";
     if(now-lastCount>650)leave();else if(feed){queued=true;h.postDelayed(scan,700);}
     return;
   }
   String sig=author+"|"+caption;
   author=caption="";
   if(!sig.equals("|"))sig=Integer.toHexString(sig.hashCode());
   boolean changed=!feed||((scrolled||(!sig.equals("|")&&!fingerprint.equals("|")&&!sig.equals(fingerprint)))&&now-lastCount>410);
   if(changed){
     spared=marked||collection||(!feed&&library&&now-lastLibrary<4500);
     library=false;feed=true;lastCount=now;fingerprint=sig;scrolled=false;
   }else if(fingerprint.equals("|"))fingerprint=sig;
   if(marked)spared=true;
   if(changed){h.removeCallbacks(watch);h.postDelayed(watch,1000);}
   if(spared){diagnostic="Saved item • skipped";clear();return;}
   diagnostic=yt?"Shorts feed detected":"Reels feed detected";
   Counter.reset();
   if(changed)Counter.add();
   render(Counter.stopped());
 }
 void render(boolean stop){
   if(overlay==null||stop!=blocked){
     clear();blocked=stop;
     LinearLayout l=new LinearLayout(this);l.setGravity(Gravity.CENTER);l.setPadding(dp(12),dp(8),dp(12),dp(8));l.setBackgroundColor(0xff132721);
     if(stop)l.setOrientation(LinearLayout.VERTICAL);
     face=new Face(this);l.addView(face,dp(stop?90:44),dp(stop?75:37));
     text=new TextView(this);text.setGravity(Gravity.CENTER);text.setTextSize(stop?22:16);text.setTextColor(Color.WHITE);l.addView(text);
     if(stop){Button b=new Button(this);b.setText("Leave feed");b.setOnClickListener(v->{performGlobalAction(GLOBAL_ACTION_BACK);clear();});l.addView(b);}
     WindowManager.LayoutParams params=new WindowManager.LayoutParams(stop?-1:-2,stop?-1:-2,WindowManager.LayoutParams.TYPE_ACCESSIBILITY_OVERLAY,WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE|(stop?0:WindowManager.LayoutParams.FLAG_NOT_TOUCHABLE),PixelFormat.TRANSLUCENT);
     params.gravity=Gravity.TOP|Gravity.CENTER_HORIZONTAL;wm.addView(l,params);overlay=l;
   }
   String label=(stop?(Counter.night()?"Night break until 7 AM":"Daily limit reached")+"\n":"  ")+Counter.total()+" / "+Counter.get("limit");
   if(!label.contentEquals(text.getText())){face.invalidate();text.setText(label);}
 }
}