package com.gabrielmsorensen.auradesk;

import android.app.AlertDialog;
import android.graphics.*;
import android.view.*;
import android.widget.*;
import java.util.Locale;

final class ColorWheel extends View {
 final Main a;
 final Widgets.Editor overlay;
 final String key;
 final Paint paint=new Paint(Paint.ANTI_ALIAS_FLAG);
 final float[] hsv=new float[3];
 final TextView value;
 Shader disc;
 int alpha;
 ColorWheel(Main a,Widgets.Editor overlay,String key){
  super(a);this.a=a;this.overlay=overlay;this.key=key;
  value=a.text("",16,Color.WHITE);
  Color.colorToHSV(a.prefs.getInt(key+"Rgb",Widgets.colors[a.prefs.getInt(key+"Color",0)]),hsv);
  alpha=a.prefs.getInt(key+"Alpha",100);
  setContentDescription("Escolha matiz e saturação");
 }
 protected void onSizeChanged(int w,int h,int oldW,int oldH){
  float x=w/2f,y=h/2f;
  int[] colors={Color.RED,Color.YELLOW,Color.GREEN,Color.CYAN,Color.BLUE,Color.MAGENTA,Color.RED};
  disc=new ComposeShader(new SweepGradient(x,y,colors,null),new RadialGradient(x,y,radius(),Color.WHITE,0x00ffffff,Shader.TileMode.CLAMP),PorterDuff.Mode.SRC_OVER);
 }
 float radius(){return Math.max(1,Math.min(getWidth(),getHeight())*.44f);}
 protected void onDraw(Canvas c){
  float x=getWidth()/2f,y=getHeight()/2f,r=radius();
  paint.setStyle(Paint.Style.FILL);paint.setColor(Color.WHITE);paint.setShader(disc);c.drawCircle(x,y,r,paint);
  paint.setShader(null);paint.setColor(Color.argb((int)(255*(1-hsv[2])),0,0,0));c.drawCircle(x,y,r,paint);
  float px=x+r*hsv[1]*(float)Math.cos(Math.toRadians(hsv[0])),py=y+r*hsv[1]*(float)Math.sin(Math.toRadians(hsv[0]));
  paint.setStyle(Paint.Style.STROKE);paint.setColor(Color.BLACK);paint.setStrokeWidth(a.dp(5));c.drawCircle(px,py,a.dp(9),paint);
  paint.setColor(Color.WHITE);paint.setStrokeWidth(a.dp(3));c.drawCircle(px,py,a.dp(9),paint);
 }
 public boolean onTouchEvent(MotionEvent e){
  if(e.getActionMasked()==MotionEvent.ACTION_DOWN||e.getActionMasked()==MotionEvent.ACTION_MOVE){
   float x=e.getX()-getWidth()/2f,y=e.getY()-getHeight()/2f;
   hsv[0]=(float)((360+Math.toDegrees(Math.atan2(y,x)))%360);
   hsv[1]=(float)Math.min(1,Math.hypot(x,y)/radius());update();
  }
  return true;
 }
 void update(){
  int rgb=Color.HSVToColor(hsv);a.prefs.edit().putInt(key+"Rgb",rgb).putInt(key+"Alpha",alpha).apply();
  value.setText(String.format(Locale.ROOT,"   #%06X     •     %d%%",rgb&0xffffff,alpha));
  value.setBackground(a.shape(rgb,9));value.setTextColor(Color.luminance(rgb)>.18?Color.BLACK:Color.WHITE);
  invalidate();overlay.invalidate();
 }
 void refresh(View view){view.invalidate();if(view instanceof ViewGroup){ViewGroup group=(ViewGroup)view;for(int i=0;i<group.getChildCount();i++)refresh(group.getChildAt(i));}}
 void showPicker(SeekBar opacity){
  int old=a.prefs.getInt(key+"Rgb",Color.HSVToColor(hsv)),original=alpha;
  LinearLayout box=new LinearLayout(a);box.setOrientation(1);int pad=a.dp(14);box.setPadding(pad,0,pad,0);
  box.addView(this,a.params(182,0));box.addView(value,a.params(33,0));
  for(int i=0;i<2;i++){
   boolean light=i==0;LinearLayout row=a.row(box,36,3);
   row.addView(a.text(light?"Brilho":"Opacidade",13,Color.WHITE),new LinearLayout.LayoutParams(a.dp(90),-1));
   SeekBar b=new SeekBar(a);b.setMax(light?100:85);b.setProgress(light?Math.round(hsv[2]*100):alpha-15);
   row.addView(b,new LinearLayout.LayoutParams(0,-1,1));
   b.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){
    public void onProgressChanged(SeekBar bar,int n,boolean user){if(light)hsv[2]=n/100f;else alpha=n+15;update();}
    public void onStartTrackingTouch(SeekBar b){}
    public void onStopTrackingTouch(SeekBar b){}
   });
  }
  AlertDialog d=new AlertDialog.Builder(a).setView(box).setNegativeButton("Cancelar",(v,n)->v.cancel()).setPositiveButton("Usar cor",(v,n)->opacity.setProgress(alpha-15)).create();
  d.setOnCancelListener(v->{a.prefs.edit().putInt(key+"Rgb",old).putInt(key+"Alpha",original).apply();overlay.invalidate();});
  d.setOnDismissListener(v->refresh(a.body));
  d.getWindow().setGravity(Gravity.BOTTOM);d.getWindow().setDimAmount(.1f);
  a.scroll.scrollTo(0,a.stage.getTop());update();d.show();
 }
}