package com.gabrielmsorensen.auradesk;

import android.content.*;
import android.graphics.*;
import android.os.BatteryManager;
import android.view.*;
import java.text.SimpleDateFormat;
import java.util.*;

final class Widgets {
 static final String[] keys={"clock","date","battery"};
 static final int[] tops={18,27,33};
 static final String[] labels={"Relógio","Data","Bateria"};
 static final int[] colors={Color.WHITE,0xffbefa71,0xffc4aaff,0xff16141c};
 final Paint pen=new Paint(Paint.ANTI_ALIAS_FLAG);
 final SharedPreferences p;
 final BatteryManager battery;
 final String[] lines=new String[3];
 final RectF[] boxes={new RectF(),new RectF(),new RectF()};
 long minute=-1;
 Widgets(Context c,SharedPreferences prefs){
  p=prefs;battery=(BatteryManager)c.getSystemService(Context.BATTERY_SERVICE);
 }
 boolean enabled(int i){return p.getBoolean(keys[i],i==0||i==1&&p.getBoolean("clock",true));}
 boolean active(){return enabled(0)||enabled(1)||enabled(2);}
 void draw(Canvas c,int w,int h){
  if(!active()||w<=0||h<=0)return;
  long now=System.currentTimeMillis()/60000;
  if(minute!=now){
   minute=now;
   Date d=new Date();Locale pt=new Locale("pt","BR");
   lines[0]=new SimpleDateFormat("HH:mm",pt).format(d);
   lines[1]=new SimpleDateFormat("EEE, dd MMM",pt).format(d).toUpperCase(pt);
   int level=battery.getIntProperty(BatteryManager.BATTERY_PROPERTY_CAPACITY);
   lines[2]=level<0?"BATERIA":"BATERIA  "+level+"%";
  }
  pen.setTextAlign(Paint.Align.CENTER);
  for(int i=0;i<3;i++){
   if(!enabled(i))continue;
   String k=keys[i];
   float size=Math.min(w,h*.65f)*(i==0?.16f:.046f)*p.getInt(k+"Size",100)/100f;
   pen.setTypeface(Typeface.create(i==0?"sans-serif-light":"sans-serif-medium",p.getBoolean(k+"Bold",false)?1:0));
   pen.setTextSize(size);
   if(pen.measureText(lines[i])>w*.94f)pen.setTextSize(size*w*.94f/pen.measureText(lines[i]));
   pen.setColor(colors[p.getInt(k+"Color",0)]);
   pen.setAlpha(p.getInt(k+"Alpha",100)*255/100);
   pen.setShadowLayer(w*.009f,0,w*.003f,0xaa000000);
   float rx=pen.measureText(lines[i])/2+w*.015f,ry=(pen.descent()-pen.ascent())/2;
   float x=Math.max(rx,Math.min(w-rx,w*p.getInt(k+"X",50)/100f));
   float y=Math.max(ry,Math.min(h-ry,h*p.getInt(k+"Y",tops[i])/100f));
   boxes[i].set(x-rx,y-ry,x+rx,y+ry);
   c.drawText(lines[i],x,y-(pen.ascent()+pen.descent())/2,pen);
  }
 }
 static void copy(SharedPreferences p,SharedPreferences.Editor e){
  for(String k:keys){
   e.putBoolean(k,p.getBoolean(k,k.equals("clock")||k.equals("date")&&p.getBoolean("clock",true)));
   e.putBoolean(k+"Bold",p.getBoolean(k+"Bold",false));
   for(String suffix:new String[]{"Size","Color","Alpha","X","Y"})
    if(p.contains(k+suffix))e.putInt(k+suffix,p.getInt(k+suffix,0));
  }
 }
 static class Editor extends View{
  final Widgets widgets;
  int moving=-1;float dx,dy;
  Editor(Main a){super(a);widgets=new Widgets(a,a.prefs);}
  protected void onDraw(Canvas c){
   widgets.draw(c,getWidth(),getHeight());
   if(widgets.active())postInvalidateDelayed(60000-System.currentTimeMillis()%60000);
  }
  public boolean onTouchEvent(MotionEvent e){
   float x=e.getX(),y=e.getY();
   if(e.getActionMasked()==MotionEvent.ACTION_DOWN){
    moving=-1;
    for(int i=2;i>=0;i--){
     RectF b=widgets.boxes[i];
     if(widgets.enabled(i)&&b.contains(x,y)){moving=i;dx=x-b.centerX();dy=y-b.centerY();break;}
    }
    if(moving<0)return false;
    getParent().requestDisallowInterceptTouchEvent(true);
   }
   if(moving<0)return false;
   if(e.getActionMasked()==MotionEvent.ACTION_MOVE){
    String k=keys[moving];
    widgets.p.edit().putInt(k+"X",pct(x-dx,getWidth())).putInt(k+"Y",pct(y-dy,getHeight())).apply();
    invalidate();
   }
   if(e.getActionMasked()==MotionEvent.ACTION_UP||e.getActionMasked()==MotionEvent.ACTION_CANCEL)moving=-1;
   return true;
  }
  int pct(float v,int n){return Math.max(0,Math.min(100,Math.round(100*v/n)));}
 }
}