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
 final BatteryManager battery; final RainClocks rain;
 final String[] lines=new String[3];
 final RectF[] boxes={new RectF(),new RectF(),new RectF()};
 long minute=-1;
 Widgets(Context c,SharedPreferences prefs){
  rain=new RainClocks(c);p=prefs;battery=(BatteryManager)c.getSystemService(Context.BATTERY_SERVICE);
 }
 boolean enabled(int i){return p.getBoolean(keys[i],i==0||i==1&&p.getBoolean("clock",true));}
 boolean active(){return enabled(0)||enabled(1)||enabled(2);}
 void draw(Canvas c,int w,int h){
  if(w<=0||h<=0)return;
  long now=System.currentTimeMillis()/60000;
  if(minute!=now){
   minute=now;
   Date d=new Date();Locale pt=new Locale("pt","BR");
   lines[0]=new SimpleDateFormat("HH:mm",pt).format(d);
   lines[1]=new SimpleDateFormat("EEE, dd MMM",pt).format(d).toUpperCase(pt);
   day=new SimpleDateFormat("EEEE",pt).format(d).toUpperCase(pt);
   numeric=new SimpleDateFormat("dd.MM.yyyy",pt).format(d);
   calendar=new SimpleDateFormat("dd  /  MMMM",pt).format(d).toUpperCase(pt);
   level=battery.getIntProperty(BatteryManager.BATTERY_PROPERTY_CAPACITY);
   lines[2]=level<0?"BATERIA":"BATERIA  "+level+"%";
  }
  pen.setTextAlign(Paint.Align.CENTER);
  for(int i=0;i<3;i++){
   if(!enabled(i))continue;
   render(c,w,h,i,p.getInt(keys[i]+"Style",0),false);
  }
 }
 static final String[][] styles={{"Minimal","Analógico","Digital","Editorial"},{"Curta","Semana","Numérica","Calendário"},{"Texto","Anel","Barra","Compacta"}};
 int level;
 String day,numeric,calendar;
 void render(Canvas c,int w,int h,int i,int style,boolean mini){
   String k=keys[i];
   float size=mini?Math.min(h*.47f,w*(i==0?.29f:.137f)):Math.min(w,h*.65f)*(i==0?.16f:.046f)*p.getInt(k+"Size",100)/100f;
   boolean dial=i==0&&style==1,ring=i==2&&style==1,bar=i==2&&style==2;
   String label=lines[i];
   if(i==1)label=new String[]{label,day,numeric,calendar}[style];
   if(i==2&&style>0)label=level<0?"–":level+"%";
   if(i==0&&style==3)label=label.replace(":"," · ");
   String font=style==2?"monospace":style==3?"serif":i==0?"sans-serif-light":"sans-serif-medium";
   pen.setTextAlign(Paint.Align.CENTER);
   pen.setTypeface(Typeface.create(font,p.getBoolean(k+"Bold",false)?1:0));
   pen.setTextSize(size);
   if(pen.measureText(label)>w*(mini?.81f:.90f))pen.setTextSize(size*w*(mini?.81f:.90f)/pen.measureText(label));
   pen.setColor(p.getInt(k+"Rgb",colors[p.getInt(k+"Color",0)]));
   pen.setAlpha(p.getInt(k+"Alpha",100)*255/100);
   if(mini&&Color.luminance(pen.getColor())<.15f)pen.setColor(Color.WHITE);
   pen.setShadowLayer(w*.009f,0,w*.003f,0xaa000000);
   if(i==0&&style>=4&&style-4<RainClocks.names.length){
    float scale=mini?Math.min(w/420f,h/210f):Math.min(Math.min(w*.97f/400,h/208f),size/87f);
    float hw=scale*200,hh=scale*103;
    float cx=mini?w/2f:Math.max(hw,Math.min(w-hw,w*p.getInt(k+"X",50)/100f));
    float cy=mini?h/2f:Math.max(hh,Math.min(h-hh,h*p.getInt(k+"Y",tops[i])/100f));
    if(!mini)boxes[i].set(cx-hw,cy-hh,cx+hw,cy+hh);
    c.save();c.translate(cx,cy);c.scale(scale,scale);rain.draw(c,pen,style-4);c.restore();return;
   }
   float rx=pen.measureText(label)/2+w*.015f,ry=(pen.descent()-pen.ascent())/2;
   if(ring||dial)rx=ry=Math.min(Math.min(w,h)*.46f,size*(ring?2.1f:.95f));
   if(bar){rx=Math.min(w*.47f,size*4);ry=size;}
   float x=mini?w*.5f:Math.max(rx,Math.min(w-rx,w*p.getInt(k+"X",50)/100f));
   float y=mini?h*.5f:Math.max(ry,Math.min(h-ry,h*p.getInt(k+"Y",tops[i])/100f));
   if(!mini)boxes[i].set(x-rx,y-ry,x+rx,y+ry);
   if(dial||ring){
    c.save();c.translate(x,y);float r=rx*.91f;
    pen.setStyle(Paint.Style.STROKE);pen.setStrokeWidth(r*.055f);pen.setStrokeCap(Paint.Cap.ROUND);
    int a=pen.getAlpha();pen.setAlpha(a/3);c.drawCircle(0,0,r,pen);pen.setAlpha(a);
    if(dial){
     for(int j=0;j<12;j++){c.drawLine(0,-r*.8f,0,-r*.91f,pen);c.rotate(30);}
     Calendar t=Calendar.getInstance();float m=t.get(Calendar.MINUTE);
     c.rotate(t.get(Calendar.HOUR)*30+m/2);pen.setStrokeWidth(r*.09f);c.drawLine(0,0,0,-r*.52f,pen);
     c.rotate(m*6-t.get(Calendar.HOUR)*30-m/2);pen.setStrokeWidth(r*.045f);c.drawLine(0,r*.12f,0,-r*.78f,pen);
    }else{pen.setStrokeWidth(r*.13f);c.drawArc(-r,-r,r,r,-90,Math.max(level,0)*3.6f,false,pen);}
    c.restore();pen.setStyle(Paint.Style.FILL);
    if(dial)return;
    pen.setTextSize(rx*.47f);
   }
   if(bar){
    float b=y+ry*.64f;int a=pen.getAlpha();pen.setStrokeWidth(size*.19f);
    pen.setAlpha(a/3);c.drawLine(x-rx,b,x+rx,b,pen);pen.setAlpha(a);
    c.drawLine(x-rx,b,x-rx+rx*2*Math.max(level,0)/100f,b,pen);y-=ry*.29f;
   }
   c.drawText(label,x,y-(pen.ascent()+pen.descent())/2,pen);
 }

 static void copy(SharedPreferences p,SharedPreferences.Editor e){
  for(String k:keys){
   e.putBoolean(k,p.getBoolean(k,k.equals("clock")||k.equals("date")&&p.getBoolean("clock",true)));
   e.putBoolean(k+"Bold",p.getBoolean(k+"Bold",false));
   for(String suffix:new String[]{"Rgb","Style","Size","Color","Alpha","X","Y"})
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