package local.reelguard.app;
import android.view.View;
import android.graphics.*;
class Face extends View {
 final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);
 final Path smile=new Path();
 Face(android.content.Context c){super(c);setContentDescription("Brain showing daily progress");}
 protected void onDraw(Canvas c){
   c.scale(getWidth()/60f,getHeight()/50f);
   float r=Math.min(1f,(float)Counter.total()/Math.max(1,Counter.get("limit")));
   p.setStyle(Paint.Style.FILL);p.setColor(r>.8?0xffb5a9b2:r>.5?0xffdfa6b0:0xffff95ae);
   for(int x=18;x<=42;x+=12)for(int y=16;y<=30;y+=14)c.drawCircle(x,y,14,p);
   c.drawCircle(14,24,12,p);c.drawCircle(46,24,12,p);
   p.setColor(0xff302234);for(int x=20;x<=40;x+=20)c.drawOval(x-3,18+3*r,x+3,26-3*r,p);
   p.setStrokeWidth(3);p.setStyle(Paint.Style.STROKE);p.setStrokeCap(Paint.Cap.ROUND);
   smile.reset();smile.moveTo(22,33);smile.quadTo(30,44-21*r,38,33);c.drawPath(smile,p);
   p.setColor(0xffa86a80);p.setStrokeWidth(2);c.drawLine(30,4,30,12,p);c.drawArc(8,4,20,16,10,96,false,p);
 }
}