package com.gabrielmsorensen.auradesk;
import android.service.wallpaper.WallpaperService;
import android.content.*;
import android.graphics.*;
import android.media.*;
import android.os.*;
import android.net.Uri;
import android.view.SurfaceHolder;

public class AuraWallpaper extends WallpaperService {
 public Engine onCreateEngine(){return new Renderer();}
 class Renderer extends Engine implements SharedPreferences.OnSharedPreferenceChangeListener{
 final Handler h=new Handler(Looper.getMainLooper());
 Drag drag;
 public void onTouchEvent(android.view.MotionEvent e){
 if(drag==null||!visible||width==0||height==0)return;
 float ratio=1;
 if(screen!=null&&screen.vh>0)ratio=(float)screen.vw*height/(screen.vh*width);
 else if(scene.image!=null)ratio=(float)scene.image.getWidth()*height/(scene.image.getHeight()*width);
 drag.move(e,width,height,ratio,false);
 if(drag.moved&&player==null){h.removeCallbacks(tick);tick.run();}
 }
 SharedPreferences prefs;Scene scene;MediaPlayer player;boolean visible,ready;String key;VideoCanvas screen;int width,height;boolean tried;
 void fallback(){
 release();String path=prefs.getString("uri","");String spare=path.replaceFirst("[.]mp4$",".compat.mp4");
 if(!tried&&path.startsWith("file:")&&!spare.equals(path)&&new java.io.File(Uri.parse(spare).getPath()).isFile()){tried=true;sync();return;}
 scene.load();tick.run();
 }
 public void onCreate(SurfaceHolder holder){super.onCreate(holder);prefs=getSharedPreferences("applied",0);if(!prefs.contains("index")){SharedPreferences old=getSharedPreferences("aura",0);prefs.edit().putInt("index",old.getInt("index",0)).putBoolean("video",old.getBoolean("video",false)).putString("uri",old.getString("uri","")).putBoolean("clock",old.getBoolean("clock",true)).putBoolean("night",old.getBoolean("night",false)).putInt("speed",old.getInt("speed",1)).putInt("fx",old.getInt("fx",1)).apply();}setTouchEventsEnabled(true);drag=new Drag(prefs);scene=new Scene(AuraWallpaper.this,prefs);prefs.registerOnSharedPreferenceChangeListener(this);}
 public void onSharedPreferenceChanged(SharedPreferences p,String k){if("pan".equals(k)||"vertical".equals(k)||"zoom".equals(k))return;h.removeCallbacks(update);h.postDelayed(update,120);}
 Runnable update=()->{release();sync();};
 void release(){if(player!=null){player.release();player=null;}if(screen!=null){screen.close();screen=null;}}
 Runnable tick=new Runnable(){public void run(){
 if(!visible||!ready||player!=null)return;
 SurfaceHolder holder=getSurfaceHolder();Canvas c=null;
 try{c=holder.lockCanvas();if(c!=null)scene.draw(c,c.getWidth(),c.getHeight());}catch(IllegalArgumentException ignored){}finally{if(c!=null)holder.unlockCanvasAndPost(c);}
 h.postDelayed(this,scene.delay());}};
 void sync(){
 h.removeCallbacks(tick);
 if(!visible||!ready){release();return;}
 String uri=prefs.getString("uri",""),source=uri+":"+prefs.getInt("index",0);
 if(!source.equals(key)){tried=prefs.getBoolean("compatible",false);release();key=source;scene.image=null;}
 if(prefs.getBoolean("video",false)&&!uri.isEmpty()){
 if(player!=null)return;
 if(tried)uri=uri.replaceFirst("[.]mp4$",".compat.mp4");
 try{player=new MediaPlayer();player.setDataSource(AuraWallpaper.this,Uri.parse(uri));screen=new VideoCanvas(getSurfaceHolder().getSurface(),width,height,prefs);player.setSurface(screen.input);player.setLooping(true);float gain=(isPreview()?!prefs.getBoolean("previewMute",false):prefs.getBoolean("wallAudio",false))?prefs.getInt("volume",18)*.01f:0;player.setVolume(gain,gain);
 player.setOnPreparedListener(m->{if(m==player&&visible&&ready){screen.vw=m.getVideoWidth();screen.vh=m.getVideoHeight();try{if(prefs.getInt("tempo",100)!=100)m.setPlaybackParams(m.getPlaybackParams().setSpeed(prefs.getInt("tempo",100)/100f));m.start();h.postDelayed(()->{if(m==player&&visible&&screen.rendered==0)fallback();},2500);}catch(Exception ex){fallback();}}});
 player.setOnErrorListener((m,a,b)->{if(player==m){fallback();}return true;});player.prepareAsync();return;
 }catch(Exception ex){fallback();return;}}
 if(scene.image==null)scene.load();tick.run();}
 public void onVisibilityChanged(boolean v){visible=v;sync();}
 public void onSurfaceChanged(SurfaceHolder s,int f,int w,int height){super.onSurfaceChanged(s,f,w,height);this.width=w;this.height=height;if(screen!=null){screen.w=w;screen.h=height;}ready=true;sync();}
 public void onSurfaceDestroyed(SurfaceHolder s){ready=false;sync();scene.image=null;super.onSurfaceDestroyed(s);}
 public void onDestroy(){prefs.unregisterOnSharedPreferenceChangeListener(this);h.removeCallbacksAndMessages(null);release();super.onDestroy();}
 }
}