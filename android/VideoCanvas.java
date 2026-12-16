package com.gabrielmsorensen.auradesk;
import android.graphics.*;
import android.opengl.*;
import android.os.*;
import android.view.Surface;
import android.content.SharedPreferences;
import static android.opengl.GLES20.*;
import static android.opengl.EGL14.*;
import java.nio.*;

final class VideoCanvas {
 EGLDisplay d; EGLSurface window; EGLContext ctx;
 int program,tex,w,h,vw,vh,rendered;long lastFrame;
 boolean preview;
 float[] matrix=new float[16];FloatBuffer quad;
 SurfaceTexture frames; Surface input; SharedPreferences prefs;
 static final int OES=GLES11Ext.GL_TEXTURE_EXTERNAL_OES;
 static int shader(int type,String source){
 int s=glCreateShader(type);glShaderSource(s,source);glCompileShader(s);
 int[] check={0};glGetShaderiv(s,GL_COMPILE_STATUS,check,0);if(check[0]==0)throw new IllegalStateException(glGetShaderInfoLog(s));return s;}
 VideoCanvas(Surface out,int width,int height,SharedPreferences p){
 prefs=p;w=width;h=height;
 d=eglGetDisplay(EGL_DEFAULT_DISPLAY);int[] a=new int[2];eglInitialize(d,a,0,a,1);
 EGLConfig[] cfg=new EGLConfig[1];
 eglChooseConfig(d,new int[]{EGL_RED_SIZE,8,EGL_GREEN_SIZE,8,EGL_BLUE_SIZE,8,EGL_SURFACE_TYPE,EGL_WINDOW_BIT,EGL_RENDERABLE_TYPE,EGL_OPENGL_ES2_BIT,EGL_NONE},0,cfg,0,1,a,0);
 ctx=eglCreateContext(d,cfg[0],EGL_NO_CONTEXT,new int[]{EGL_CONTEXT_CLIENT_VERSION,2,EGL_NONE},0);
 window=eglCreateWindowSurface(d,cfg[0],out,new int[]{EGL_NONE},0);
 if(!eglMakeCurrent(d,window,window,ctx))throw new IllegalStateException("EGL");
 program=glCreateProgram();
 int vs=shader(GL_VERTEX_SHADER,"attribute vec2 pos; varying vec2 uv; uniform mat4 tx; uniform vec2 size; uniform vec2 crop; uniform vec2 pan; void main(){gl_Position=vec4(pos*size,0.,1.);vec2 t=pos*crop*.5+.5;t+=pan;uv=(tx*vec4(t,0.,1.)).xy;}");
 int fs=shader(GL_FRAGMENT_SHADER,"#extension GL_OES_EGL_image_external : require\nprecision mediump float;uniform samplerExternalOES video;uniform vec3 color;varying vec2 uv;void main(){vec3 rgb=texture2D(video,uv).rgb;float y=dot(rgb,vec3(.299,.587,.114));rgb=mix(vec3(y),rgb,color.y);gl_FragColor=vec4(((rgb-.5)*color.z+.5)*color.x,1.);}");
 glAttachShader(program,vs);glAttachShader(program,fs);glLinkProgram(program);glDeleteShader(vs);glDeleteShader(fs);
 glGenTextures(1,a,0);tex=a[0];glBindTexture(OES,tex);
 glTexParameteri(OES,GL_TEXTURE_MIN_FILTER,GL_LINEAR);glTexParameteri(OES,GL_TEXTURE_MAG_FILTER,GL_LINEAR);
 glTexParameteri(OES,GL_TEXTURE_WRAP_S,GL_CLAMP_TO_EDGE);glTexParameteri(OES,GL_TEXTURE_WRAP_T,GL_CLAMP_TO_EDGE);
 frames=new SurfaceTexture(tex);input=new Surface(frames);
 quad=ByteBuffer.allocateDirect(32).order(ByteOrder.nativeOrder()).asFloatBuffer();
 quad.put(new float[]{-1,-1,1,-1,-1,1,1,1}).position(0);
 frames.setOnFrameAvailableListener(t->draw(),new Handler(Looper.getMainLooper()));
 }
 int u(String key){return glGetUniformLocation(program,key);}
 void draw(){
 if(frames==null||!eglMakeCurrent(d,window,window,ctx))return;
 frames.updateTexImage();
 long now=android.os.SystemClock.elapsedRealtime();
 if(prefs.getBoolean("economy",false)&&now-lastFrame<31)return;
 lastFrame=now;frames.getTransformMatrix(matrix);paint();}
 void repaint(){if(rendered>0&&frames!=null&&eglMakeCurrent(d,window,window,ctx))paint();}
 void paint(){
 if(vh==0||vw==0)return;
 glViewport(0,0,w,h);glClearColor(0,0,0,1);glClear(GL_COLOR_BUFFER_BIT);glUseProgram(program);
 int loc=glGetAttribLocation(program,"pos");glEnableVertexAttribArray(loc);glVertexAttribPointer(loc,2,GL_FLOAT,false,0,quad);
 float ratio=(float)vw*h/(vh*w);boolean fit=prefs.getBoolean("fit",false);
 float zoom=prefs.getInt("zoom",100)*.01f;
 float x=(fit?1:Math.min(1,1/ratio))/zoom,y=(fit?1:Math.min(1,ratio))/zoom;
 glUniform2f(u("size"),fit?Math.min(1,ratio):1,fit?Math.min(1,1/ratio):1);
 glUniform2f(u("crop"),prefs.getBoolean("mirror",false)?-x:x,y);
 glUniform2f(u("pan"),(prefs.getInt("pan",50)/100f-.5f)*(1-x),(.5f-prefs.getInt("vertical",50)/100f)*(1-y));
 glUniform3f(u("color"),prefs.getInt("brightness",100)/100f,prefs.getInt("saturation",100)/100f,prefs.getInt("contrast",100)/100f);
 glUniformMatrix4fv(u("tx"),1,false,matrix,0);
 glDrawArrays(GL_TRIANGLE_STRIP,0,4);if(widgets!=null&&widgets.active())overlay();if(eglSwapBuffers(d,window))rendered++;
 }
 Widgets widgets;
 int layer,stamp;
 Bitmap sheet;
 long minute=-1;
 // Textura transparente atualizada uma vez por minuto, sem copiar os quadros de vídeo.
 void overlay(){
  if(layer==0){
   layer=glCreateProgram();
   int vs=shader(GL_VERTEX_SHADER,"attribute vec2 pos;varying vec2 uv;void main(){gl_Position=vec4(pos,0.,1.);uv=pos*vec2(.5,-.5)+.5;}");
   int fs=shader(GL_FRAGMENT_SHADER,"precision mediump float;uniform sampler2D img;varying vec2 uv;void main(){gl_FragColor=texture2D(img,uv);}");
   glAttachShader(layer,vs);glAttachShader(layer,fs);glLinkProgram(layer);glDeleteShader(vs);glDeleteShader(fs);
   int[] t=new int[1];glGenTextures(1,t,0);stamp=t[0];
   glBindTexture(GL_TEXTURE_2D,stamp);
   glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_MIN_FILTER,GL_LINEAR);
   glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_MAG_FILTER,GL_LINEAR);
   glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_WRAP_S,GL_CLAMP_TO_EDGE);
   glTexParameteri(GL_TEXTURE_2D,GL_TEXTURE_WRAP_T,GL_CLAMP_TO_EDGE);
  }
  glUseProgram(layer);glBindTexture(GL_TEXTURE_2D,stamp);
  long now=System.currentTimeMillis()/60000;
  if(cachedW!=w||cachedH!=h||minute!=now){
   if(sheet!=null)sheet.recycle();
   sheet=Bitmap.createBitmap(w,h,Bitmap.Config.ARGB_8888);
   widgets.draw(new Canvas(sheet),w,h);GLUtils.texImage2D(GL_TEXTURE_2D,0,sheet,0);minute=now;
   sheet.recycle();sheet=null;cachedW=w;cachedH=h;
  }
  int loc=glGetAttribLocation(layer,"pos");glEnableVertexAttribArray(loc);glVertexAttribPointer(loc,2,GL_FLOAT,false,0,quad);
  glEnable(GL_BLEND);glBlendFunc(GL_ONE,GL_ONE_MINUS_SRC_ALPHA);
  glDrawArrays(GL_TRIANGLE_STRIP,0,4);glDisable(GL_BLEND);
 }
 int cachedW,cachedH;
 void close(){
 frames.setOnFrameAvailableListener(null);input.release();frames.release();frames=null;
 eglMakeCurrent(d,window,window,ctx);if(layer!=0){glDeleteProgram(layer);glDeleteTextures(1,new int[]{stamp},0);}glDeleteProgram(program);glDeleteTextures(1,new int[]{tex},0);
 eglMakeCurrent(d,EGL_NO_SURFACE,EGL_NO_SURFACE,EGL_NO_CONTEXT);eglDestroySurface(d,window);eglDestroyContext(d,ctx);eglTerminate(d);
 }
}