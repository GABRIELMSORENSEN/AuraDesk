package com.gabrielmsorensen.auradesk;
import android.view.*;
import android.graphics.*;
import android.media.*;
import android.net.Uri;
import android.widget.*;
import java.io.*;

class Clip extends TextureView implements TextureView.SurfaceTextureListener {
 boolean portrait;
 void fitStage(){android.util.DisplayMetrics dm=getResources().getDisplayMetrics();int w=portrait?(int)(a.dp(320)*(dm.widthPixels/(float)dm.heightPixels)):-1;setLayoutParams(new FrameLayout.LayoutParams(w,-1,Gravity.CENTER));}
 Main a;MediaPlayer player;VideoCanvas canvas;android.view.Surface output;
 boolean live,prepared,compat,muted=false;Uri src;String info="";int position=0;
 Clip(Main main){super(main);a=main;setSurfaceTextureListener(this);}
 void setVideoURI(Uri u){src=u;compat=false;position=0;
 if("file".equals(u.getScheme())&&(a.prefs.getBoolean("safe:"+u,false)||a.prefs.getBoolean("economy",false))){
 File spare=new File(u.getPath().replaceFirst("[.]mp4$",".compat.mp4"));if(!spare.getPath().equals(u.getPath())&&spare.isFile()){src=Uri.fromFile(spare);compat=true;}}
 start();}
 void start(){live=true;if(prepared&&player!=null){speed();player.start();return;}if(!isAvailable()||src==null||player!=null)return;
 try{
 output=new android.view.Surface(getSurfaceTexture());canvas=new VideoCanvas(output,getWidth(),getHeight(),a.prefs);
 MediaPlayer m=player=new MediaPlayer();m.setDataSource(a,src);m.setSurface(canvas.input);m.setLooping(true);
 m.setOnPreparedListener(v->{if(v!=player)return;prepared=true;canvas.vw=m.getVideoWidth();canvas.vh=m.getVideoHeight();
 info=(compat?"Compatível":"Arquivo local")+"  •  "+canvas.vw+" × "+canvas.vh;
 a.videoInfo.setText(info);a.timeline.setMax(m.getDuration());sound();
 if(position>0)m.seekTo(position);if(live){speed();m.start();}post(update);postDelayed(()->{if(m==player&&live&&canvas.rendered==0)fail();},2400);});
 m.setOnErrorListener((v,w,e)->{if(v==player)fail();return true;});m.prepareAsync();
 }catch(Exception e){fail();}}
 void fail(){
 String path=src.toString(),other=path.replaceFirst("[.]mp4$",".compat.mp4");
 stopPlayback();
 if(!compat&&!other.equals(path)&&path.startsWith("file:")&&new File(Uri.parse(other).getPath()).exists()){
 a.prefs.edit().putBoolean("safe:"+path,true).apply();compat=true;src=Uri.parse(other);position=0;start();return;}
 a.videoInfo.setText("Sem imagem. Envie uma cópia compatível pelo PC.");}
 void sound(){float gain=muted?0:a.prefs.getInt("volume",18)*.01f;if(prepared)player.setVolume(gain,gain);}
 void speed(){if(prepared&&live)try{player.setPlaybackParams(player.getPlaybackParams().setSpeed(a.prefs.getInt("tempo",100)/100f));}catch(Exception ignored){}}
 Runnable update=new Runnable(){public void run(){if(prepared){int ms=player.getCurrentPosition();if(!a.timeline.isPressed())a.timeline.setProgress(ms);a.videoInfo.setText(info+"   •   "+String.format(java.util.Locale.ROOT,"%02d:%02d",ms/60000,(ms/1000)%60));postDelayed(this,400);}}};
 void pause(){live=false;if(prepared)player.pause();}
 void stopPlayback(){live=false;removeCallbacks(update);if(player!=null){if(prepared)try{position=player.getCurrentPosition();}catch(Exception ignored){}player.release();player=null;}prepared=false;if(canvas!=null){canvas.close();canvas=null;}if(output!=null){output.release();output=null;}}
 public void onSurfaceTextureAvailable(SurfaceTexture t,int w,int h){if(live)start();}
 public void onSurfaceTextureSizeChanged(SurfaceTexture t,int w,int h){if(canvas!=null){canvas.w=w;canvas.h=h;}}
 public boolean onSurfaceTextureDestroyed(SurfaceTexture t){boolean play=live;stopPlayback();live=play;return true;}
 public void onSurfaceTextureUpdated(SurfaceTexture t){}
}