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
 SharedPreferences prefs;Scene scene;MediaPlayer player;boolean visible,ready;String key;
 public void onCreate(SurfaceHolder holder){super.onCreate(holder);prefs=getSharedPreferences("aura",0);scene=new Scene(AuraWallpaper.this,prefs);prefs.registerOnSharedPreferenceChangeListener(this);}
 public void onSharedPreferenceChanged(SharedPreferences p,String k){h.removeCallbacks(update);h.postDelayed(update,120);}
 Runnable update=()->sync();
 void release(){if(player!=null){player.release();player=null;}}
 Runnable tick=new Runnable(){public void run(){
 if(!visible||!ready||player!=null)return;
 SurfaceHolder holder=getSurfaceHolder();Canvas c=null;
 try{c=holder.lockCanvas();if(c!=null)scene.draw(c,c.getWidth(),c.getHeight());}catch(IllegalArgumentException ignored){}finally{if(c!=null)holder.unlockCanvasAndPost(c);}
 h.postDelayed(this,scene.delay());}};
 void sync(){
 h.removeCallbacks(tick);
 if(!visible||!ready){release();return;}
 String uri=prefs.getString("uri",""),source=uri+":"+prefs.getInt("index",0);
 if(!source.equals(key)){release();key=source;scene.image=null;}
 if(prefs.getBoolean("video",false)&&!uri.isEmpty()){
 if(player!=null)return;
 try{player=new MediaPlayer();player.setDataSource(AuraWallpaper.this,Uri.parse(uri));player.setSurface(getSurfaceHolder().getSurface());player.setLooping(true);player.setVolume(0,0);
 player.setOnPreparedListener(m->{if(m==player&&visible&&ready){m.setVideoScalingMode(MediaPlayer.VIDEO_SCALING_MODE_SCALE_TO_FIT_WITH_CROPPING);m.start();}});
 player.setOnErrorListener((m,a,b)->{if(player==m){release();scene.load();tick.run();}return true;});player.prepareAsync();return;
 }catch(Exception ex){release();}}
 if(scene.image==null)scene.load();tick.run();}
 public void onVisibilityChanged(boolean v){visible=v;sync();}
 public void onSurfaceChanged(SurfaceHolder s,int f,int w,int height){super.onSurfaceChanged(s,f,w,height);ready=true;sync();}
 public void onSurfaceDestroyed(SurfaceHolder s){ready=false;sync();scene.image=null;super.onSurfaceDestroyed(s);}
 public void onDestroy(){prefs.unregisterOnSharedPreferenceChangeListener(this);h.removeCallbacksAndMessages(null);release();super.onDestroy();}
 }
}