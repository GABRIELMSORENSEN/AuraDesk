package com.gabrielmsorensen.auradesk;

import android.content.SharedPreferences;
import android.view.MotionEvent;

final class Drag {
 final SharedPreferences prefs;
 float origX,origY,panX,panY,startZoom,spacing;
 boolean swipe,moved;
 Drag(SharedPreferences p){prefs=p;}
 static float span(MotionEvent e){
 return (float)Math.hypot(e.getX(0)-e.getX(1),e.getY(0)-e.getY(1));
 }
 static int limit(float v){return Math.min(100,Math.max(0,Math.round(v)));}
 int move(MotionEvent e,int width,int height,float ratio,boolean allowSwipe){
 int action=e.getActionMasked();
 if(width<=0||height<=0)return 0;
 if(action==MotionEvent.ACTION_DOWN){
 origX=e.getX();origY=e.getY();panX=prefs.getInt("pan",50);panY=prefs.getInt("vertical",50);
 startZoom=prefs.getInt("zoom",100);spacing=0;moved=false;
 swipe=allowSwipe&&origY>height*.77f;
 }else if(action==MotionEvent.ACTION_POINTER_DOWN&&e.getPointerCount()==2){
 spacing=Math.max(1,span(e));startZoom=prefs.getInt("zoom",100);swipe=false;
 }else if(action==MotionEvent.ACTION_MOVE){
 if(e.getPointerCount()==2&&spacing>0){
 prefs.edit().putInt("zoom",Math.max(100,Math.min(220,Math.round(startZoom*span(e)/spacing)))).apply();moved=true;
 }else if(e.getPointerCount()==1&&spacing==0&&!swipe){
 float dx=e.getX()-origX,dy=e.getY()-origY;
 if(Math.abs(dx)+Math.abs(dy)<6)return 0;
 boolean video=prefs.getBoolean("video",false);
 boolean fit=video&&prefs.getBoolean("fit",false);
 float zoom=prefs.getInt("zoom",100)/100f;
 float rx=fit?zoom-1:Math.max(1,ratio)*zoom-1,ry=fit?zoom-1:Math.max(1,1/ratio)*zoom-1;
 if((rx<.01&&Math.abs(dx)>Math.abs(dy))||(ry<.01&&Math.abs(dy)>Math.abs(dx))){
 zoom=Math.max(zoom,1.25f);rx=fit?zoom-1:Math.max(1,ratio)*zoom-1;ry=fit?zoom-1:Math.max(1,1/ratio)*zoom-1;}
 float direction=video&&prefs.getBoolean("mirror",false)?-1:1;
 SharedPreferences.Editor edit=prefs.edit();
 if(rx>.01)edit.putInt("pan",limit(panX-direction*100*dx/(width*rx)));
 if(ry>.01)edit.putInt("vertical",limit(panY-100*dy/(height*ry)));
 edit.putInt("zoom",Math.round(zoom*100)).apply();moved=true;
 }
 }else if(action==MotionEvent.ACTION_UP&&swipe){
 float dx=e.getX()-origX;if(Math.abs(dx)>width*.18f&&Math.abs(dx)>Math.abs(e.getY()-origY))return dx<0?1:-1;
 }
 return 0;
 }
}