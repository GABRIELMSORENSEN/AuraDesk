package com.gabrielmsorensen.auradesk;
import android.app.*;
import android.os.*;
import android.view.*;
import android.graphics.*;
import android.graphics.drawable.*;
import android.widget.*;
import android.content.*;
import android.net.Uri;
import android.provider.OpenableColumns;
import java.io.*;
import java.util.*;

public class Main extends Activity {
 static final String[] names={"Horizonte âmbar","Mar de vidro","Órbita violeta","Luar de inverno"};
 static final int green=0xffb7f476,ink=0xff101216,muted=0xffadb5c1;
 SharedPreferences prefs;
 LinearLayout body,controls,root;
 Downloads downloads;Button home,library;ScrollView scroll;
 void page(boolean show){
 scroll.setVisibility(show?View.GONE:View.VISIBLE);downloads.setVisibility(show?View.VISIBLE:View.GONE);
 home.setTextColor(show?muted:green);library.setTextColor(show?green:muted);
 if(show){video.pause();preview.live=false;downloads.reload();}else{scroll.scrollTo(0,0);preview.live=true;preview.invalidate();if(prefs.getBoolean("video",false))video.start();}
 }
 protected void onDestroy(){downloads.loader.shutdownNow();video.stopPlayback();super.onDestroy();}
 
 Surface preview;
 VideoView video;
 TextView title;
 FrameLayout stage;
 Button[] effects=new Button[4];
 int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
 GradientDrawable shape(int color,int radius){GradientDrawable g=new GradientDrawable();g.setCornerRadius(dp(radius));g.setColor(color);return g;}
 LinearLayout.LayoutParams params(int h,int top){LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,dp(h));p.topMargin=dp(top);return p;}
 TextView text(String s,int size,int color){TextView v=new TextView(this);v.setText(s);v.setTextSize(size);v.setTextColor(color);v.setGravity(Gravity.CENTER_VERTICAL);v.setSingleLine();return v;}
 Button button(String s,boolean primary,View.OnClickListener a){Button b=new Button(this);b.setAllCaps(false);b.setText(s);b.setTextSize(14);b.setTextColor(primary?ink:Color.WHITE);b.setPadding(0,0,0,0);b.setBackground(shape(primary?green:0xff242932,13));b.setOnClickListener(a);return b;}
 void distribute(LinearLayout row,View v,int n){LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-1,1);if(n>0)p.leftMargin=dp(6);row.addView(v,p);}
 LinearLayout row(LinearLayout box,int h,int gap){LinearLayout r=new LinearLayout(this);box.addView(r,params(h,gap));return r;}
 void label(LinearLayout box,String s){TextView t=text(s,11,muted);t.setLetterSpacing(.12f);box.addView(t,params(24,12));}
 public void onCreate(Bundle b){
 super.onCreate(b);prefs=getSharedPreferences("aura",0);
 scroll=new ScrollView(this);scroll.setBackgroundColor(ink);scroll.setFillViewport(true);
 body=new LinearLayout(this);body.setOrientation(1);scroll.addView(body);root=new LinearLayout(this);root.setOrientation(1);root.setBackgroundColor(ink);setContentView(root);
 root.setOnApplyWindowInsetsListener((v,in)->{root.setPadding(dp(18),in.getSystemWindowInsetTop()+dp(10),dp(18),in.getSystemWindowInsetBottom()+dp(24));return in;});
 LinearLayout header=row(root,48,0);TextView logo=text("◒  AURA",23,green);logo.setTypeface(Typeface.DEFAULT_BOLD);header.addView(logo,new LinearLayout.LayoutParams(-2,-1));header.addView(text(" DESK",23,muted),new LinearLayout.LayoutParams(0,-1,1));
 header.addView(button("＋ Importar",false,v->pick()),new LinearLayout.LayoutParams(dp(108),dp(42)));
 LinearLayout nav=row(root,39,6);home=button("Início",false,v->page(false));library=button("Downloads",false,v->page(true));
 distribute(nav,home,0);distribute(nav,library,1);home.setTextColor(green);library.setTextColor(muted);
 root.addView(scroll,new LinearLayout.LayoutParams(-1,0,1));
 downloads=new Downloads(this);root.addView(downloads,new LinearLayout.LayoutParams(-1,0,1));downloads.setVisibility(View.GONE);
 title=text("",20,Color.WHITE);title.setEllipsize(android.text.TextUtils.TruncateAt.END);title.setTypeface(Typeface.DEFAULT_BOLD);body.addView(title,params(36,10));
 stage=new FrameLayout(this);stage.setBackground(shape(0xff232635,18));stage.setClipToOutline(true);
 body.addView(stage,params(202,8));preview=new Surface(this);stage.addView(preview);video=new VideoView(this);stage.addView(video,new FrameLayout.LayoutParams(-1,-1,Gravity.CENTER));
 video.setOnPreparedListener(m->{m.setVolume(0,0);m.setLooping(true);if(scroll.isShown())video.start();});
 video.setOnErrorListener((m,what,extra)->{toast("Vídeo incompatível. Tente MP4 H.264.");return true;});
 label(body,"PAISAGENS");LinearLayout tiles=row(body,66,4);
 for(int i=0;i<4;i++){final int j=i;ImageButton tile=new ImageButton(this);tile.setBackground(shape(0xff242932,10));tile.setScaleType(ImageView.ScaleType.CENTER_CROP);tile.setClipToOutline(true);tile.setContentDescription(names[i]);tile.setPadding(0,0,0,0);
 try(InputStream is=getAssets().open("landscape-"+i+".png")){BitmapFactory.Options o=new BitmapFactory.Options();o.inSampleSize=4;tile.setImageBitmap(BitmapFactory.decodeStream(is,null,o));}catch(Exception ignored){}
 tile.setOnClickListener(v->{prefs.edit().putInt("index",j).remove("uri").remove("video").apply();refresh();});distribute(tiles,tile,i);}
 controls=new LinearLayout(this);controls.setOrientation(1);body.addView(controls);
 label(controls,"ATMOSFERA");LinearLayout fx=row(controls,42,4);
 for(int i=0;i<4;i++){final int j=i;effects[i]=button(new String[]{"Limpo","Faíscas","Chuva","Neve"}[i],false,v->{prefs.edit().putInt("fx",j).apply();mark();preview.invalidate();});distribute(fx,effects[i],i);}
 LinearLayout toggles=row(controls,46,8);
 for(String key:new String[]{"clock","night"}){CheckBox c=new CheckBox(this);c.setText(key.equals("clock")?"Relógio e data":"Modo noturno");c.setTextSize(13);c.setTextColor(Color.WHITE);c.setChecked(prefs.getBoolean(key,key.equals("clock")));c.setOnCheckedChangeListener((v,on)->{prefs.edit().putBoolean(key,on).apply();preview.invalidate();});distribute(toggles,c,toggles.getChildCount());}
 LinearLayout speed=row(controls,40,0);TextView hz=text("",14,muted);speed.addView(hz,new LinearLayout.LayoutParams(dp(84),-1));SeekBar seek=new SeekBar(this);seek.setMax(3);seek.setProgress(prefs.getInt("speed",1));hz.setText(Scene.fps(prefs)+" FPS");speed.addView(seek,new LinearLayout.LayoutParams(0,-1,1));
 seek.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){public void onProgressChanged(SeekBar s,int i,boolean user){prefs.edit().putInt("speed",i).apply();hz.setText(Scene.fps(prefs)+" FPS");}public void onStartTrackingTouch(SeekBar s){}public void onStopTrackingTouch(SeekBar s){}});
 body.addView(button("Definir papel de parede",true,v->applyWallpaper()),params(54,14));
 body.addView(text("Vídeos sem som  •  Reprodução pausada fora da tela",12,muted),params(26,7));
 refresh();
 }
 void mark(){for(int i=0;i<4;i++){boolean active=prefs.getInt("fx",1)==i;effects[i].setTextColor(active?ink:Color.WHITE);effects[i].setBackground(shape(active?green:0xff242932,12));}}
 void refresh(){
 mark();boolean isVideo=prefs.getBoolean("video",false);String uri=prefs.getString("uri","");
 title.setText(uri.isEmpty()?names[prefs.getInt("index",0)]:prefs.getString("title",isVideo?"Meu vídeo":"Minha imagem"));
 video.stopPlayback();controls.setVisibility(isVideo?8:0);preview.setVisibility(isVideo?8:0);video.setVisibility(isVideo?0:8);
 if(isVideo)video.setVideoURI(Uri.parse(uri));else{preview.scene.load();preview.invalidate();}}
 void toast(String msg){Toast.makeText(this,msg,Toast.LENGTH_LONG).show();}
 void pick(){Intent i=new Intent(Intent.ACTION_OPEN_DOCUMENT).setType("*/*").addCategory(Intent.CATEGORY_OPENABLE);i.putExtra(Intent.EXTRA_ALLOW_MULTIPLE,true);i.putExtra(Intent.EXTRA_MIME_TYPES,new String[]{"image/*","video/*"});startActivityForResult(i,7);}
 protected void onActivityResult(int code,int result,Intent data){
 super.onActivityResult(code,result,data);if(code!=7||result!=RESULT_OK||data==null)return;
 ClipData clips=data.getClipData();
 if(clips!=null){
 int count=0;
 for(int k=0;k<clips.getItemCount();k++)try{
 Uri src=clips.getItemAt(k).getUri();String type=getContentResolver().getType(src);
 if(type==null||(!type.startsWith("image/")&&!type.startsWith("video/")))continue;
 getContentResolver().takePersistableUriPermission(src,Intent.FLAG_GRANT_READ_URI_PERMISSION);
 downloads.remember(src,type.startsWith("video/"));count++;
 }catch(Exception ignored){}
 downloads.mode=2;downloads.query.setText("");page(true);toast("Arquivos importados  "+count);return;}
 Uri u=data.getData();try{String mime=getContentResolver().getType(u);if(mime==null||(!mime.startsWith("image/")&&!mime.startsWith("video/")))throw new IOException();
 getContentResolver().takePersistableUriPermission(u,Intent.FLAG_GRANT_READ_URI_PERMISSION);
 downloads.remember(u,mime.startsWith("video/"));prefs.edit().putString("uri",u.toString()).putString("title",prefs.getString("name:"+u,"Importado")).putBoolean("video",mime.startsWith("video/")).apply();page(false);refresh();
 }catch(Exception ex){toast("Não foi possível abrir este arquivo.");}}
 void applyWallpaper(){try{startActivity(new Intent(WallpaperManager.ACTION_CHANGE_LIVE_WALLPAPER).putExtra(WallpaperManager.EXTRA_LIVE_WALLPAPER_COMPONENT,new ComponentName(this,AuraWallpaper.class)));}catch(Exception e){toast("Selecione Aura Desk em Papéis de parede animados.");}}
 protected void onPause(){super.onPause();video.pause();preview.live=false;}
 protected void onResume(){super.onResume();if(downloads.getVisibility()==View.VISIBLE){downloads.reload();return;}preview.live=true;preview.invalidate();if(prefs.getBoolean("video",false))video.start();}
 class Surface extends View {
 Scene scene;boolean live=true;Surface(Context c){super(c);scene=new Scene(c,prefs);}
 protected void onDraw(Canvas c){scene.draw(c,getWidth(),getHeight());if(live)postInvalidateDelayed(scene.delay());}
 }
}
class Scene{
 final Context ctx;final SharedPreferences p;Bitmap image;Paint paint=new Paint(3);float[] dots=new float[210];String time="",date="";long last=-1;
 Scene(Context c,SharedPreferences prefs){ctx=c;p=prefs;Random r=new Random(121);for(int i=0;i<dots.length;i++)dots[i]=r.nextFloat();}
 static int fps(SharedPreferences p){return new int[]{12,24,30,60}[p.getInt("speed",1)];}
 int delay(){return p.getInt("fx",1)==0?1000:1000/fps(p);}
 void load(){String uri=p.getString("uri","");image=null;
 if(!uri.isEmpty()&&!p.getBoolean("video",false))try{
 BitmapFactory.Options o=new BitmapFactory.Options();o.inJustDecodeBounds=true;
 try(InputStream i=ctx.getContentResolver().openInputStream(Uri.parse(uri))){BitmapFactory.decodeStream(i,null,o);}
 o.inJustDecodeBounds=false;o.inSampleSize=1;while(Math.max(o.outWidth,o.outHeight)/o.inSampleSize>3000)o.inSampleSize*=2;
 try(InputStream i=ctx.getContentResolver().openInputStream(Uri.parse(uri))){image=BitmapFactory.decodeStream(i,null,o);}
 }catch(Exception ignored){}
 if(image==null)try(InputStream i=ctx.getAssets().open("landscape-"+p.getInt("index",0)+".png")){image=BitmapFactory.decodeStream(i);}catch(Exception ignored){}
 }
 void draw(Canvas c,int w,int h){
 c.drawColor(0xff141724);if(image==null||w<1||h<1)return;paint.setAlpha(255);
 float scale=Math.max(w/(float)image.getWidth(),h/(float)image.getHeight()),rw=image.getWidth()*scale,rh=image.getHeight()*scale;
 float x=(w-rw)*(p.getString("uri","").isEmpty()?.68f:.5f),y=(h-rh)*.5f;
 c.drawBitmap(image,null,new RectF(x,y,x+rw,y+rh),paint);
 if(p.getBoolean("night",false)){int hour=Calendar.getInstance().get(Calendar.HOUR_OF_DAY);if(hour<7||hour>=19)c.drawColor(0x77041126);}
 int mode=p.getInt("fx",1);float t=(SystemClock.elapsedRealtime()%1000000)/1000f;
 if(mode!=0)for(int i=0;i<210;i+=3){float z=.3f+.7f*dots[i+2],px=dots[i]*w+(float)Math.sin(i+t)*w*.015f,py=((dots[i+1]+t*z*(mode==2?.52f:mode==1?-.04f:.09f))%1+1)%1*h;
 paint.setColor(mode==1?0xbbffdfae:0xaaffffff);if(mode==2){paint.setStrokeWidth(w*.002f);c.drawLine(px,py,px-w*.007f,py+h*.021f,paint);}else c.drawCircle(px,py,w*.004f*z,paint);}
 if(p.getBoolean("clock",true)){
 long m=System.currentTimeMillis()/60000;if(m!=last){last=m;Date now=new Date();Locale pt=new Locale("pt","BR");time=new java.text.SimpleDateFormat("HH:mm",pt).format(now);date=new java.text.SimpleDateFormat("EEEE, dd MMMM",pt).format(now).toUpperCase(pt);}
 paint.setColor(Color.WHITE);paint.setTextSize(Math.min(w*.139f,h*.21f));paint.setTypeface(Typeface.create("sans-serif-light",0));paint.setShadowLayer(6,0,2,0x88000000);c.drawText(time,w*.078f,h*.28f,paint);paint.setTextSize(Math.min(w*.029f,h*.041f));c.drawText(date,w*.085f,h*.28f+paint.getTextSize()*1.6f,paint);paint.clearShadowLayer();}
 }
}