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
 static final String[] names={"Horizonte âmbar","Mar de vidro","Órbita violeta","Luar de inverno","Eclipse"};
 static final int green=0xffff719f,ink=0xff101014,muted=0xffadb5c1;
 SharedPreferences prefs;
 LinearLayout body,controls,root;
 Downloads downloads;Button home,library;ScrollView scroll;
 final Map<String,SeekBar> sliders=new HashMap<>();
 void resetPosition(){prefs.edit().putInt("zoom",100).putInt("pan",50).putInt("vertical",50).apply();syncSliders();preview.invalidate();if(video.canvas!=null)video.canvas.repaint();}
 void syncSliders(){
 for(String k:new String[]{"pan","vertical","zoom"})if(sliders.containsKey(k))sliders.get(k).setProgress(prefs.getInt(k,k.equals("zoom")?100:50)-(k.equals("zoom")?100:0));}
 void cycle(int direction){
 if(downloads.all.isEmpty())downloads.reload();
 ArrayList<Downloads.Item> choices=new ArrayList<>();
 String now=prefs.getString("uri","");int pos=-1;
 for(Downloads.Item i:downloads.all)if(i.video||i.imported||i.cover!=null&&!i.shortClip){if(now.equals(i.uri))pos=choices.size();choices.add(i);}
 if(choices.size()==0){toast("Importe um vídeo ou foto em Downloads.");return;}
 if(pos<0)pos=direction>0?-1:0;
 downloads.open(choices.get((pos+direction+choices.size())%choices.size()));
 }
 void page(boolean show){
 scroll.setVisibility(show?View.GONE:View.VISIBLE);downloads.setVisibility(show?View.VISIBLE:View.GONE);
 home.setTextColor(show?muted:green);library.setTextColor(show?green:muted);
 if(show){video.stopPlayback();preview.live=false;downloads.reload();}else{scroll.scrollTo(0,0);preview.live=true;preview.invalidate();if(prefs.getBoolean("video",false)&&video.src!=null&&!video.live)video.start();}
 }
 protected void onDestroy(){downloads.dismiss();downloads.loader.shutdownNow();video.stopPlayback();super.onDestroy();}

 Surface preview;
 Clip video; LinearLayout videoOptions;TextView videoInfo;SeekBar timeline;Button toggle,audio;
 TextView title;
 FrameLayout stage;
 Button[] effects=new Button[4];
 int dp(int n){return Math.round(n*getResources().getDisplayMetrics().density);}
 GradientDrawable shape(int color,int radius){GradientDrawable g=new GradientDrawable();g.setCornerRadius(dp(radius));if(color==green){g.setOrientation(GradientDrawable.Orientation.LEFT_RIGHT);g.setColors(new int[]{0xffff4fa3,0xffffb347});}else g.setColor(color);return g;}
 LinearLayout.LayoutParams params(int h,int top){LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,dp(h));p.topMargin=dp(top);return p;}
 TextView text(String s,int size,int color){TextView v=new TextView(this);v.setText(s);v.setTextSize(size);v.setTextColor(color);v.setGravity(Gravity.CENTER_VERTICAL);v.setSingleLine();return v;}
 Button button(String s,boolean primary,View.OnClickListener a){Button b=new Button(this);b.setAllCaps(false);b.setText(s);b.setTextSize(14);b.setTextColor(primary?ink:Color.WHITE);b.setPadding(0,0,0,0);b.setBackground(shape(primary?green:0xff282331,13));b.setOnClickListener(a);return b;}
 void distribute(LinearLayout row,View v,int n){LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(0,-1,1);if(n>0)p.leftMargin=dp(6);row.addView(v,p);}
 LinearLayout row(LinearLayout box,int h,int gap){LinearLayout r=new LinearLayout(this);box.addView(r,params(h,gap));return r;}
 void label(LinearLayout box,String s){TextView t=text(s,11,muted);t.setLetterSpacing(.12f);box.addView(t,params(24,12));}
 public void onCreate(Bundle b){
 super.onCreate(b);prefs=getSharedPreferences("aura",0);
 scroll=new ScrollView(this);scroll.setBackgroundColor(ink);scroll.setFillViewport(true);
 body=new LinearLayout(this);body.setOrientation(1);scroll.addView(body);root=new LinearLayout(this);root.setOrientation(1);root.setBackgroundColor(ink);setContentView(root);
 root.setOnApplyWindowInsetsListener((v,in)->{root.setPadding(dp(18),in.getSystemWindowInsetTop()+dp(10),dp(18),in.getSystemWindowInsetBottom()+dp(24));return in;});
 LinearLayout header=row(root,48,0);ImageView mark=new ImageView(this);mark.setImageResource(getResources().getIdentifier("ic_aura","drawable",getPackageName()));header.addView(mark,new LinearLayout.LayoutParams(dp(36),dp(48)));TextView logo=text(" AURA",21,Color.WHITE);logo.setTypeface(Typeface.DEFAULT_BOLD);header.addView(logo,new LinearLayout.LayoutParams(-2,-1));TextView desk=text(" DESK",21,Color.WHITE);desk.setTypeface(Typeface.DEFAULT_BOLD);desk.getPaint().setShader(new LinearGradient(0,0,desk.getPaint().measureText(" DESK"),0,new int[]{0xff957aff,0xffff4fa3,0xffffb347},null,Shader.TileMode.CLAMP));header.addView(desk,new LinearLayout.LayoutParams(0,-1,1));
 header.addView(button("＋ Importar",false,v->pick()),new LinearLayout.LayoutParams(dp(108),dp(42)));
 LinearLayout nav=row(root,39,6);home=button("Início",false,v->page(false));library=button("Downloads",false,v->page(true));
 distribute(nav,home,0);distribute(nav,library,1);home.setTextColor(green);library.setTextColor(muted);
 root.addView(scroll,new LinearLayout.LayoutParams(-1,0,1));
 downloads=new Downloads(this);root.addView(downloads,new LinearLayout.LayoutParams(-1,0,1));downloads.setVisibility(View.GONE);
 title=text("",20,Color.WHITE);title.setEllipsize(android.text.TextUtils.TruncateAt.END);title.setTypeface(Typeface.DEFAULT_BOLD);body.addView(title,params(36,10));
 stage=new FrameLayout(this);stage.setBackground(shape(0xff232635,18));stage.setClipToOutline(true);
 body.addView(stage,params(202,8));preview=new Surface(this);stage.addView(preview);video=new Clip(this);stage.addView(video,new FrameLayout.LayoutParams(-1,-1,Gravity.CENTER));
 Widgets.Editor overlay=new Widgets.Editor(this);
 stage.addView(overlay);sizeStage(true);
 Drag drag=new Drag(prefs);
 stage.setOnTouchListener((v,e)->{
 v.getParent().requestDisallowInterceptTouchEvent(true);
 boolean clip=prefs.getBoolean("video",false);int width=clip?video.getWidth():v.getWidth(),height=v.getHeight();
 float ratio=1;
 if(clip&&video.canvas!=null&&video.canvas.vh>0)ratio=(float)video.canvas.vw*height/(video.canvas.vh*width);
 if(!clip&&preview.scene.image!=null)ratio=(float)preview.scene.image.getWidth()*height/(preview.scene.image.getHeight()*width);
 int direction=drag.move(e,width,height,ratio,true);
 if(direction!=0)cycle(direction);else if(drag.moved){syncSliders();preview.invalidate();if(video.canvas!=null&&!video.live)video.canvas.repaint();}
 return true;});
 LinearLayout gestures=row(body,36,6);
 distribute(gestures,button("‹ Anterior",false,v->cycle(-1)),0);
 distribute(gestures,button("Centralizar",false,v->resetPosition()),1);
 distribute(gestures,button("Próximo ›",false,v->cycle(1)),2);
 body.addView(text("Arraste para mover • Pinça para zoom • Deslize na base para trocar",11,muted),params(24,0));
 label(body,"WIDGETS   /   ARRASTE NA PRÉVIA");
 LinearLayout picks=row(body,42,0);
 Widgets widgets=overlay.widgets;
 for(int i=0;i<3;i++){
  final int id=i;String k=Widgets.keys[i];
  CheckBox check=new CheckBox(this);check.setText(Widgets.labels[i]);check.setTextSize(13);
  check.setChecked(widgets.enabled(i));check.setTextColor(Color.WHITE);
  if(i==1&&!prefs.contains(k))prefs.edit().putBoolean(k,check.isChecked()).apply();
  check.setOnCheckedChangeListener((v,on)->{prefs.edit().putBoolean(k,on).apply();overlay.invalidate();});
  distribute(picks,check,id);
 }
 SeekBar[] opacity=new SeekBar[3];
 LinearLayout gallery=new LinearLayout(this);gallery.setOrientation(1);gallery.setVisibility(8);
 body.addView(gallery,body.indexOfChild(gestures));
 Button tab=button("Widgets",false,v->{
  boolean open=gallery.getVisibility()!=0;
  page(false);gallery.setVisibility(open?0:8);gestures.setVisibility(open?8:0);
  v.setBackground(shape(open?green:0xff282331,12));((Button)v).setTextColor(open?ink:Color.WHITE);
  if(open){for(int n=0;n<8;n++){LinearLayout r=(LinearLayout)gallery.getChildAt(n);for(int t=0;t<4;t++)r.getChildAt(t).invalidate();}sizeStage(true);scroll.post(()->scroll.scrollTo(0,stage.getTop()));}
 });
 distribute(nav,tab,2);
 for(int i=0;i<8;i++){
  final int id=i<3?i:0;String key=Widgets.keys[id];
  LinearLayout group=row(gallery,80,6);
  for(int j=0;j<4;j++){
   final int style=i<3?j:4+(i-3)*4+j;String styleName=style<4?Widgets.styles[id][style]:RainClocks.names[style-4];
   View tile=new View(this){
    protected void onDraw(Canvas c){
     int w=getWidth(),h=getHeight();
     boolean selected=widgets.enabled(id)&&prefs.getInt(key+"Style",0)==style;
     Paint stroke=new Paint(Paint.ANTI_ALIAS_FLAG);stroke.setColor(selected?green:muted);
     stroke.setTextSize(dp(11));stroke.setTextAlign(Paint.Align.CENTER);
     stroke.setTextSize(Math.min(dp(11),dp(11)*(w-10)/stroke.measureText(styleName)));c.drawText(styleName,w/2,h-dp(9),stroke);
     if(selected){stroke.setStyle(Paint.Style.STROKE);stroke.setStrokeWidth(dp(2));c.drawRoundRect(3,3,w-3,h-3,dp(12),dp(12),stroke);}

     if(widgets.minute>=0)widgets.render(c,w,h-dp(21),id,style,true);postInvalidateDelayed(60000-System.currentTimeMillis()%60000);
    }
   };
   tile.setContentDescription(Widgets.labels[id]+" "+styleName);
   tile.setBackground(shape(0xff282331,12));distribute(group,tile,j);
   tile.setOnClickListener(v->{
    CheckBox enabled=(CheckBox)picks.getChildAt(id);
    boolean same=enabled.isChecked()&&prefs.getInt(key+"Style",0)==style;
    prefs.edit().putInt(key+"Style",style).apply();enabled.setChecked(!same);overlay.invalidate();
    if(style>=4&&!same)((CheckBox)picks.getChildAt(1)).setChecked(false);
    for(int n=0;n<8;n++){LinearLayout r=(LinearLayout)gallery.getChildAt(n);for(int t=0;t<4;t++)r.getChildAt(t).invalidate();}
   });
  }
 }
 LinearLayout catalog=row(gallery,40,5);
 Button packs=button("Rainmeter ↓",false,null);
 distribute(catalog,packs,0);
 distribute(catalog,button("Cores",false,v->new ColorWheel(this,overlay,"clock").showPicker(opacity[0])),1);
 distribute(catalog,button("Aplicar",true,v->applyWallpaper()),2);
 final int[] pageId={0};
 Runnable layout=()->{
  int page=pageId[0];
  for(int n=0;n<8;n++)gallery.getChildAt(n).setVisibility(n/3==page?0:8);
  packs.setText(new String[]{"Rainmeter ›","Mais ›","Nativos ›"}[page]);
 };
 packs.setOnClickListener(v->{pageId[0]=(pageId[0]+1)%3;layout.run();});
 pageId[0]=1;layout.run();
 gallery.addView(text("Mond + mnml UI   •   Toque para escolher ou remover",12,muted),params(30,0));
 home.setOnClickListener(v->{if(gallery.getVisibility()==0)tab.performClick();else page(false);});
 library.setOnClickListener(v->{if(gallery.getVisibility()==0)tab.performClick();page(true);});

 LinearLayout panel=new LinearLayout(this);panel.setOrientation(1);panel.setVisibility(8);
 body.addView(button("Tamanho, cor e opacidade",false,v->{
  gallery.setVisibility(8);gestures.setVisibility(0);tab.setBackground(shape(0xff282331,12));tab.setTextColor(Color.WHITE);
  panel.setVisibility(panel.getVisibility()==0?8:0);
  scroll.post(()->scroll.smoothScrollTo(0,stage.getTop()));
 }),params(40,3));body.addView(panel);
 for(int i=0;i<3;i++){
  String k=Widgets.keys[i]; final int top=Widgets.tops[i];
  LinearLayout actions=row(panel,38,8);
  distribute(actions,text(Widgets.labels[i],14,green),0);
  final int slot=i;distribute(actions,button("Cores",false,v->new ColorWheel(this,overlay,k).showPicker(opacity[slot])),1);
  distribute(actions,button("Peso",false,v->{prefs.edit().putBoolean(k+"Bold",!prefs.getBoolean(k+"Bold",false)).apply();overlay.invalidate();}),2);
  distribute(actions,button("Repor",false,v->{prefs.edit().putInt(k+"X",50).putInt(k+"Y",top).apply();overlay.invalidate();}),3);
  for(String suffix:new String[]{"Size","Alpha"}){
   boolean size=suffix.equals("Size");int low=size?50:15;
   String key=k+suffix,name=size?"Tamanho":"Opacidade";
   LinearLayout line=row(panel,34,0);TextView tag=text("",12,muted);
   line.addView(tag,new LinearLayout.LayoutParams(dp(112),-1));
   SeekBar bar=new SeekBar(this);bar.setMax((size?220:100)-low);if(!size)opacity[i]=bar;
   int val=prefs.getInt(key,100);bar.setProgress(val-low);tag.setText(name+" "+val+"%");
   line.addView(bar,new LinearLayout.LayoutParams(0,-1,1));
   bar.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){
    public void onProgressChanged(SeekBar b,int value,boolean user){
     prefs.edit().putInt(key,low+value).apply();tag.setText(name+" "+(low+value)+"%");overlay.invalidate();
    }
    public void onStartTrackingTouch(SeekBar b){}
    public void onStopTrackingTouch(SeekBar b){}
   });
  }
 }
 videoOptions=new LinearLayout(this);videoOptions.setOrientation(1);body.addView(videoOptions);
 videoInfo=text("Carregando vídeo…",13,green);videoOptions.addView(videoInfo,params(26,5));
 timeline=new SeekBar(this);videoOptions.addView(timeline,params(27,0));
 timeline.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){public void onProgressChanged(SeekBar s,int i,boolean user){}public void onStartTrackingTouch(SeekBar s){}public void onStopTrackingTouch(SeekBar s){if(video.prepared)video.player.seekTo(s.getProgress());}});
 LinearLayout buttons=row(videoOptions,39,5);
 toggle=button("Pausar",false,v->{if(video.live)video.pause();else video.start();toggle.setText(video.live?"Pausar":"Reproduzir");});distribute(buttons,toggle,0);
 audio=button("Silenciar",false,v->{video.muted=!video.muted;video.sound();audio.setText(video.muted?"Ouvir":"Silenciar");});distribute(buttons,audio,1);
 distribute(buttons,button("Aplicar",true,v->applyWallpaper()),2);
 adjust("Volume","volume",0,100,18);
 LinearLayout sizing=row(videoOptions,36,5);
 distribute(sizing,button("Tela do celular",false,v->{sizeStage(true);}),0);
 distribute(sizing,button("Janela ampla",false,v->{sizeStage(false);}),1);
 LinearLayout flags=row(videoOptions,42,3);
 for(String key:new String[]{"fit","mirror"}){CheckBox c=new CheckBox(this);c.setText(key.equals("fit")?"Ajustar à tela":"Espelhar");c.setTextColor(Color.WHITE);c.setChecked(prefs.getBoolean(key,false));c.setOnCheckedChangeListener((v,on)->prefs.edit().putBoolean(key,on).apply());distribute(flags,c,flags.getChildCount());}
 adjust("Zoom","zoom",100,220,100);adjust("Velocidade","tempo",50,150,100);adjust("Brilho","brightness",30,150,100);adjust("Contraste","contrast",40,160,100);adjust("Saturação","saturation",0,200,100);adjust("Posição X","pan",0,100,50);adjust("Posição Y","vertical",0,100,50);
  LinearLayout options=row(videoOptions,42,4);
 for(String key:new String[]{"economy","wallAudio"}){CheckBox c=new CheckBox(this);c.setText(key.equals("economy")?"Poupar GPU":"Som no fundo");c.setTextColor(Color.WHITE);c.setChecked(prefs.getBoolean(key,false));c.setOnCheckedChangeListener((v,on)->prefs.edit().putBoolean(key,on).apply());distribute(options,c,options.getChildCount());}
 label(body,"PAISAGENS");LinearLayout tiles=row(body,66,4);
 for(int i=0;i<names.length;i++){final int j=i;ImageButton tile=new ImageButton(this);tile.setBackground(shape(0xff282331,10));tile.setScaleType(ImageView.ScaleType.CENTER_CROP);tile.setClipToOutline(true);tile.setContentDescription(names[i]);tile.setPadding(0,0,0,0);
 try(InputStream is=getAssets().open("landscape-"+i+(i==4?".webp":".png"))){BitmapFactory.Options o=new BitmapFactory.Options();o.inSampleSize=4;tile.setImageBitmap(BitmapFactory.decodeStream(is,null,o));}catch(Exception ignored){}
 tile.setOnClickListener(v->{resetPosition();prefs.edit().putInt("index",j).remove("uri").remove("video").apply();refresh();});distribute(tiles,tile,i);}
 controls=new LinearLayout(this);controls.setOrientation(1);body.addView(controls);
 label(controls,"ATMOSFERA");LinearLayout fx=row(controls,42,4);
 for(int i=0;i<4;i++){final int j=i;effects[i]=button(new String[]{"Limpo","Faíscas","Chuva","Neve"}[i],false,v->{prefs.edit().putInt("fx",j).apply();mark();preview.invalidate();});distribute(fx,effects[i],i);}
 LinearLayout toggles=row(controls,46,8);
 for(String key:new String[]{"night"}){CheckBox c=new CheckBox(this);c.setText(key.equals("clock")?"Relógio e data":"Modo noturno");c.setTextSize(13);c.setTextColor(Color.WHITE);c.setChecked(prefs.getBoolean(key,key.equals("clock")));c.setOnCheckedChangeListener((v,on)->{prefs.edit().putBoolean(key,on).apply();preview.invalidate();});distribute(toggles,c,toggles.getChildCount());}
 LinearLayout speed=row(controls,40,0);TextView hz=text("",14,muted);speed.addView(hz,new LinearLayout.LayoutParams(dp(84),-1));SeekBar seek=new SeekBar(this);seek.setMax(3);seek.setProgress(prefs.getInt("speed",1));hz.setText(Scene.fps(prefs)+" FPS");speed.addView(seek,new LinearLayout.LayoutParams(0,-1,1));
 seek.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){public void onProgressChanged(SeekBar s,int i,boolean user){prefs.edit().putInt("speed",i).apply();hz.setText(Scene.fps(prefs)+" FPS");}public void onStartTrackingTouch(SeekBar s){}public void onStopTrackingTouch(SeekBar s){}});
 body.addView(button("Definir papel de parede",true,v->applyWallpaper()),params(54,14));
 body.addView(text("O som do fundo é opcional. Pausa fora da tela.",12,muted),params(26,7));
 refresh();
 }
 void sizeStage(boolean portrait){
  LinearLayout.LayoutParams l=params(portrait?340:202,8);
  android.util.DisplayMetrics dm=new android.util.DisplayMetrics();
  getWindowManager().getDefaultDisplay().getRealMetrics(dm);
  if(portrait){l.width=Math.min(dm.widthPixels-dp(40),Math.round(l.height*dm.widthPixels/(float)dm.heightPixels));l.height=Math.round(l.width*dm.heightPixels/(float)dm.widthPixels);l.gravity=Gravity.CENTER_HORIZONTAL;}
  stage.setLayoutParams(l);
 }
 void adjust(String name,String key,int min,int max,int value){
 LinearLayout line=row(videoOptions,34,2);int val=prefs.getInt(key,value);TextView tag=text(name+"  "+val+"%",12,muted);line.addView(tag,new LinearLayout.LayoutParams(dp(126),-1));
 SeekBar bar=new SeekBar(this);sliders.put(key,bar);bar.setMax(max-min);bar.setProgress(val-min);line.addView(bar,new LinearLayout.LayoutParams(0,-1,1));
 bar.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){public void onProgressChanged(SeekBar s,int i,boolean u){prefs.edit().putInt(key,min+i).apply();tag.setText(name+"  "+(min+i)+"%");if(key.equals("volume")){video.muted=(min+i)==0;audio.setText(video.muted?"Ouvir":"Silenciar");video.sound();}}public void onStartTrackingTouch(SeekBar s){}public void onStopTrackingTouch(SeekBar s){if(key.equals("tempo"))video.speed();if(!video.live&&video.canvas!=null)video.canvas.repaint();}});
 }
 void mark(){for(int i=0;i<4;i++){boolean active=prefs.getInt("fx",1)==i;effects[i].setTextColor(active?ink:Color.WHITE);effects[i].setBackground(shape(active?green:0xff282331,12));}}
 void refresh(){syncSliders();
 mark();boolean isVideo=prefs.getBoolean("video",false);String uri=prefs.getString("uri","");
 title.setText(uri.isEmpty()?names[prefs.getInt("index",0)]:prefs.getString("title",isVideo?"Meu vídeo":"Minha imagem"));
 video.stopPlayback();videoInfo.setText("Carregando…");videoOptions.setVisibility(isVideo?0:8);toggle.setText("Pausar");controls.setVisibility(isVideo?8:0);preview.setVisibility(isVideo?8:0);video.setVisibility(isVideo?0:8);
 if(isVideo){preview.scene.gif=null;preview.scene.image=null;video.setVideoURI(Uri.parse(uri));}else{preview.scene.load();preview.setLayerType(preview.scene.gif==null?View.LAYER_TYPE_NONE:View.LAYER_TYPE_SOFTWARE,null);preview.invalidate();}}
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
 downloads.remember(u,mime.startsWith("video/"));prefs.edit().putString("uri",u.toString()).putString("title",prefs.getString("name:"+u,"Importado")).putBoolean("video",mime.startsWith("video/")).apply();refresh();page(false);
 }catch(Exception ex){toast("Não foi possível abrir este arquivo.");}}
 void applyWallpaper(){if(prefs.getBoolean("video",false)&&(!video.prepared||video.canvas==null||video.canvas.rendered==0)){toast("Aguarde o vídeo abrir antes de aplicar.");return;}try{
 SharedPreferences.Editor e=getSharedPreferences("applied",0).edit().clear();
 e.putInt("index",prefs.getInt("index",0));e.putBoolean("compatible",video.compat);e.putBoolean("previewMute",video.muted);
 for(String k:new String[]{"uri","index","clock","night","video","fx","speed","brightness","contrast","saturation","pan","fit","mirror","tempo","zoom","vertical","volume","wallAudio","economy"}){
 Object val=prefs.getAll().get(k);if(val instanceof String)e.putString(k,(String)val);if(val instanceof Integer)e.putInt(k,(Integer)val);if(val instanceof Boolean)e.putBoolean(k,(Boolean)val);}
 Widgets.copy(prefs,e);e.apply();startActivity(new Intent(WallpaperManager.ACTION_CHANGE_LIVE_WALLPAPER).putExtra(WallpaperManager.EXTRA_LIVE_WALLPAPER_COMPONENT,new ComponentName(this,AuraWallpaper.class)));}catch(Exception e){toast("Selecione Aura Desk em Papéis de parede animados.");}}
 protected void onPause(){super.onPause();downloads.dismiss();video.stopPlayback();preview.live=false;}
 protected void onResume(){super.onResume();if(downloads.getVisibility()==View.VISIBLE){downloads.reload();return;}preview.live=true;preview.invalidate();if(prefs.getBoolean("video",false)&&!video.live){video.start();toggle.setText("Pausar");}}
 class Surface extends View {
 Scene scene;boolean live=true;Surface(Context c){super(c);scene=new Scene(c,prefs);}
 protected void onDraw(Canvas c){scene.draw(c,getWidth(),getHeight());if(live)postInvalidateDelayed(scene.delay());}
 }
}
class Scene{
 Widgets widgets;
 final Context ctx;final SharedPreferences p;Movie gif;Bitmap image;Paint paint=new Paint(3);float[] dots=new float[210];String time="",date="";long last=-1;
 Scene(Context c,SharedPreferences prefs){ctx=c;p=prefs;Random r=new Random(121);for(int i=0;i<dots.length;i++)dots[i]=r.nextFloat();}
 static int fps(SharedPreferences p){return new int[]{12,24,30,60}[p.getInt("speed",1)];}
 int delay(){return gif==null&&p.getInt("fx",1)==0?1000:1000/fps(p);}
 void load(){String uri=p.getString("uri","");image=null;gif=null;
 if(!uri.isEmpty()&&!p.getBoolean("video",false))try{
 BitmapFactory.Options o=new BitmapFactory.Options();o.inJustDecodeBounds=true;
 try(InputStream i=ctx.getContentResolver().openInputStream(Uri.parse(uri))){BitmapFactory.decodeStream(i,null,o);}
 if("image/gif".equals(o.outMimeType)&&o.outWidth>0&&o.outHeight>0&&o.outWidth<=1920&&o.outHeight<=1920){
 try(InputStream input=ctx.getContentResolver().openInputStream(Uri.parse(uri))){gif=Movie.decodeStream(input);}
 }
 o.inJustDecodeBounds=false;o.inSampleSize=1;while(Math.max(o.outWidth,o.outHeight)/o.inSampleSize>3000)o.inSampleSize*=2;
 try(InputStream i=ctx.getContentResolver().openInputStream(Uri.parse(uri))){image=BitmapFactory.decodeStream(i,null,o);}
 }catch(Exception ignored){}
 if(image==null)try(InputStream i=ctx.getAssets().open("landscape-"+p.getInt("index",0)+(p.getInt("index",0)==4?".webp":".png"))){image=BitmapFactory.decodeStream(i);}catch(Exception ignored){}
 }
 void draw(Canvas c,int w,int h){
 c.drawColor(0xff141724);if(image==null||w<1||h<1)return;paint.setAlpha(255);
 float scale=Math.max(w/(float)image.getWidth(),h/(float)image.getHeight())*p.getInt("zoom",100)*.01f,rw=image.getWidth()*scale,rh=image.getHeight()*scale;
 float x=(w-rw)*p.getInt("pan",50)*.01f,y=(h-rh)*p.getInt("vertical",50)*.01f;
 if(gif!=null&&gif.duration()>0){
 gif.setTime((int)(SystemClock.uptimeMillis()%gif.duration()));c.save();c.translate(x,y);c.scale(rw/gif.width(),rh/gif.height());gif.draw(c,0,0);c.restore();
 }else c.drawBitmap(image,null,new RectF(x,y,x+rw,y+rh),paint);
 if(p.getBoolean("night",false)){int hour=Calendar.getInstance().get(Calendar.HOUR_OF_DAY);if(hour<7||hour>=19)c.drawColor(0x77041126);}
 int mode=p.getInt("fx",1);float t=(SystemClock.elapsedRealtime()%1000000)/1000f;
 if(mode!=0)for(int i=0;i<210;i+=3){float z=.3f+.7f*dots[i+2],px=dots[i]*w+(float)Math.sin(i+t)*w*.015f,py=((dots[i+1]+t*z*(mode==2?.52f:mode==1?-.04f:.09f))%1+1)%1*h;
 paint.setColor(mode==1?0xbbffdfae:0xaaffffff);if(mode==2){paint.setStrokeWidth(w*.002f);c.drawLine(px,py,px-w*.007f,py+h*.021f,paint);}else c.drawCircle(px,py,w*.004f*z,paint);}
 if(widgets!=null)widgets.draw(c,w,h);
 }
}
