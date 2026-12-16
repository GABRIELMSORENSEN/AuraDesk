package com.gabrielmsorensen.auradesk;
import android.content.*;
import android.graphics.*;
import android.net.Uri;
import android.view.*;
import android.widget.*;
import android.text.*;
import android.provider.OpenableColumns;
import android.database.Cursor;
import java.io.*;
import java.util.*;
import java.util.concurrent.*;
import org.json.*;

class Downloads extends LinearLayout {
 final Main a;
 final File dir;
 final TextView status;
 final ListView list;
 final EditText query;
 final Button[] tabs=new Button[3];
 final ArrayList<Item> all=new ArrayList<>(), shown=new ArrayList<>();
 final ExecutorService loader=Executors.newFixedThreadPool(2);
 final android.util.LruCache<String,Bitmap> cache=new android.util.LruCache<>(30);
 int mode=1;
 static class Item {
 String name,uri,cover,description,id;
 boolean video,imported,shortClip;
 }
 Downloads(Main main){
 super(main);a=main;setOrientation(VERTICAL);File root=a.getExternalFilesDir(null);dir=new File(root!=null?root:a.getFilesDir(),"Workshop");dir.mkdirs();
 query=new EditText(a);query.setHint("Buscar nos downloads");query.setTextColor(Color.WHITE);query.setHintTextColor(a.muted);query.setSingleLine(true);query.setTextSize(15);query.setPadding(a.dp(15),0,0,0);query.setBackground(a.shape(0xff222731,12));addView(query,a.params(44,12));
 LinearLayout row=a.row(this,40,9);
 for(int i=0;i<3;i++){final int j=i;tabs[i]=a.button(new String[]{"No celular","Oficina","Importados"}[i],false,v->{mode=j;filter();});a.distribute(row,tabs[i],i);}
 status=a.text("",13,a.muted);addView(status,a.params(36,4));
 list=new ListView(a);list.setDividerHeight(a.dp(7));list.setAdapter(new Cards());addView(list,new LinearLayout.LayoutParams(-1,0,1));
 list.setOnItemClickListener((p,v,i,id)->choose(shown.get(i)));
 list.setOnItemLongClickListener((p,v,i,id)->{Item it=shown.get(i);if(!it.imported)return false;
 new android.app.AlertDialog.Builder(a).setMessage("Remover da lista sem apagar o arquivo?").setNegativeButton("Cancelar",null).setPositiveButton("Remover",(d,k)->{Set<String> saved=imports();saved.remove(it.uri);a.prefs.edit().putStringSet("imports",saved).remove("name:"+it.uri).apply();reload();}).show();return true;});
 query.addTextChangedListener(new TextWatcher(){public void beforeTextChanged(CharSequence s,int st,int c,int n){}public void onTextChanged(CharSequence s,int st,int b,int c){filter();}public void afterTextChanged(Editable e){}});
 LinearLayout footer=a.row(this,44,8);a.distribute(footer,a.button("Atualizar",false,v->reload()),0);
 a.distribute(footer,a.button("Receber do PC",false,v->new android.app.AlertDialog.Builder(a).setTitle("Transferir por USB").setMessage("No Aura Desk do Windows, abra Downloads e clique em Enviar ao Android. Para um vídeo, clique com o botão direito na capa e escolha Enviar ao Android. Deixe o celular conectado com ADB autorizado e toque em Atualizar ao terminar.").setPositiveButton("OK",null).show()),1);
 }
 Set<String> imports(){return new LinkedHashSet<>(a.prefs.getStringSet("imports",Collections.emptySet()));}
 void remember(Uri u,boolean video){
 Set<String> set=imports();set.add(u.toString());String name=video?"Vídeo importado":"Foto importada";
 try(Cursor c=a.getContentResolver().query(u,new String[]{OpenableColumns.DISPLAY_NAME},null,null,null)){if(c!=null&&c.moveToFirst()&&c.getString(0)!=null)name=c.getString(0);}catch(Exception ignored){}
 a.prefs.edit().putStringSet("imports",set).putString("name:"+u,name).putBoolean("vid:"+u,video).apply();}
 void reload(){
 all.clear();
 for(String s:imports()){
 Item i=new Item();i.uri=s;i.imported=true;i.name=a.prefs.getString("name:"+s,"Arquivo local");i.video=a.prefs.getBoolean("vid:"+s,false);i.description=i.video?"Vídeo importado":"Imagem importada";i.cover=i.video?null:s;all.add(i);}
 File idx=new File(dir,"index.json");
 if(idx.isFile())try{
 JSONArray data=new JSONArray(new String(java.nio.file.Files.readAllBytes(idx.toPath()),"UTF-8"));
 for(int n=0;n<data.length();n++){
 JSONObject o=data.getJSONObject(n);String id=o.getString("id");if(!id.matches("[0-9]+"))continue;
 Item i=new Item();i.id=id;i.name=o.optString("title","").trim();if(i.name.isEmpty())i.name="Oficina #"+id;
 String cover=o.optString("cover","");File coverFile=new File(dir,cover);
 if(cover.matches("[0-9]+[.](?i:gif|jpg|jpeg|png)")&&coverFile.isFile())i.cover=Uri.fromFile(coverFile).toString();
 File video=new File(dir,id+".mp4");i.video=video.isFile()&&video.length()>0;
 boolean clip="video".equalsIgnoreCase(o.optString("kind"));
 File teaser=new File(dir,id+".preview.mp4");
 i.shortClip=!i.video&&teaser.isFile()&&teaser.length()>0;
 i.uri=i.video?Uri.fromFile(video).toString():i.shortClip?Uri.fromFile(teaser).toString():i.cover;
 i.description=i.video?"▶ Vídeo completo  •  Local":i.shortClip?"▶ Prévia  •  Original no PC":clip?"Vídeo no PC  •  Só capa aqui":cover.toLowerCase(Locale.ROOT).endsWith(".gif")?"Oficina  •  Prévia GIF":"Oficina  •  Capa estática";
 all.add(i);
 }
 }catch(Exception e){a.toast("Sincronização incompleta. Atualize de novo.");}
 Collections.sort(all,(x,y)->Integer.compare(rank(x),rank(y)));filter();
 }
 int rank(Item i){return i.video&&!i.imported?0:i.imported?1:i.shortClip?2:3;}
 void filter(){
 String word=query.getText().toString().trim().toLowerCase(Locale.ROOT);shown.clear();int local=0;
 for(Item i:all){boolean here=i.video||i.imported;if(here)local++;
 if(mode==0&&!here||mode==1&&i.imported||mode==2&&!i.imported)continue;
 if(!i.name.toLowerCase(Locale.ROOT).contains(word)&&(i.id==null||!i.id.contains(word)))continue;
 shown.add(i);}
 for(int j=0;j<3;j++){tabs[j].setBackground(a.shape(j==mode?a.green:0xff242932,11));tabs[j].setTextColor(j==mode?a.ink:Color.WHITE);}
 status.setText(shown.isEmpty()?(word.isEmpty()?"Importe arquivos ou receba do PC.":"Nenhum resultado."):shown.size()+(shown.size()==1?" item":" itens")+"   •   "+local+(local==1?" arquivo no celular":" arquivos no celular"));
 ((Cards)list.getAdapter()).notifyDataSetChanged();list.setSelection(0);}
 void choose(Item i){
 if(i.video){open(i);return;}if(i.shortClip){showClip(i);return;}if(i.uri==null){a.toast("Arquivo indisponível. Sincronize novamente.");return;}
 if(!i.video&&!i.imported&&i.uri.toLowerCase(Locale.ROOT).endsWith(".gif")){open(i);return;}
 if(!i.video&&!i.imported)new android.app.AlertDialog.Builder(a).setTitle("Usar a imagem de capa?").setMessage("Somente a capa está neste celular. A animação original não será reproduzida.").setPositiveButton("Usar imagem",(d,w)->open(i)).setNegativeButton("Cancelar",null).show();
 else open(i);}
 android.app.Dialog popup;
 void dismiss(){if(popup!=null)popup.dismiss();}
 void showClip(Item i){
 dismiss();
 android.app.Dialog d=popup=new android.app.Dialog(a,android.R.style.Theme_Material_NoActionBar);
 LinearLayout box=new LinearLayout(a);box.setOrientation(VERTICAL);box.setPadding(a.dp(18),a.dp(32),a.dp(18),a.dp(22));box.setBackgroundColor(a.ink);
 ScrollView scroll=new ScrollView(a);scroll.addView(box);d.setContentView(scroll);
 TextView title=a.text(i.name,19,Color.WHITE);title.setEllipsize(TextUtils.TruncateAt.END);box.addView(title,a.params(38,12));
 FrameLayout frame=new FrameLayout(a);frame.setBackgroundColor(Color.BLACK);box.addView(frame,a.params(212,12));
 VideoView v=new VideoView(a);frame.addView(v,new FrameLayout.LayoutParams(-1,-1,Gravity.CENTER));
 TextView info=a.text("Abrindo prévia…",13,a.green);box.addView(info,a.params(34,7));
 SeekBar seek=new SeekBar(a);box.addView(seek,a.params(36,0));
 LinearLayout buttons=a.row(box,44,5);Button play=a.button("Pausar",false,b->{if(v.isPlaying()){v.pause();((Button)b).setText("Reproduzir");}else{v.start();((Button)b).setText("Pausar");}});a.distribute(buttons,play,0);
 a.distribute(buttons,a.button("Voltar",false,b->d.dismiss()),1);
 SeekBar volume=new SeekBar(a);volume.setMax(100);volume.setProgress(a.prefs.getInt("volume",18));final android.media.MediaPlayer[] engine={null};
 box.addView(a.text("Volume da prévia",12,a.muted),a.params(25,10));box.addView(volume,a.params(38,2));
 volume.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){public void onProgressChanged(SeekBar s,int n,boolean u){if(engine[0]!=null)engine[0].setVolume(n*.01f,n*.01f);}public void onStartTrackingTouch(SeekBar s){}public void onStopTrackingTouch(SeekBar s){}});
 TextView help=a.text(i.shortClip?"Para usar o vídeo completo, abra Downloads no PC, selecione este título e clique em Enviar vídeo.":"A prévia usa o arquivo completo. Abra o editor para ajustar o papel de parede.",14,a.muted);help.setSingleLine(false);box.addView(help,a.params(82,8));
 if(!i.shortClip)box.addView(a.button("Editar vídeo",true,b->{d.dismiss();open(i);}),a.params(50,4));
 seek.setOnSeekBarChangeListener(new SeekBar.OnSeekBarChangeListener(){public void onProgressChanged(SeekBar b,int n,boolean u){}public void onStartTrackingTouch(SeekBar b){}public void onStopTrackingTouch(SeekBar b){v.seekTo(b.getProgress());}});
 Runnable tick=new Runnable(){public void run(){if(d.isShowing()){if(!seek.isPressed())seek.setProgress(v.getCurrentPosition());seek.postDelayed(this,250);}}};
 v.setOnPreparedListener(m->{engine[0]=m;m.setVolume(volume.getProgress()*.01f,volume.getProgress()*.01f);m.setLooping(true);seek.setMax(m.getDuration());info.setText((i.shortClip?"Prévia curta":"Vídeo completo")+"   •   "+m.getVideoWidth()+" × "+m.getVideoHeight()+"   •   "+(m.getDuration()/1000)+" s");v.start();seek.post(tick);});
 v.setOnErrorListener((m,w,e)->{info.setText("Formato incompatível com o aparelho.");return true;});
 d.setOnDismissListener(dialog->{seek.removeCallbacks(tick);v.stopPlayback();popup=null;});
 d.show();v.setVideoURI(Uri.parse(i.uri));}
 void open(Item i){
 if(!i.uri.equals(a.prefs.getString("uri","")))a.resetPosition();
 a.prefs.edit().putString("uri",i.uri).putBoolean("video",i.video).putString("title",i.video||i.imported?i.name:(i.uri.endsWith(".gif")?"GIF • ":"Capa • ")+i.name).apply();a.refresh();a.page(false);}
 class Cards extends BaseAdapter{
 public int getCount(){return shown.size();}public Item getItem(int pos){return shown.get(pos);}public long getItemId(int pos){return pos;}
 public View getView(int pos,View v,ViewGroup parent){
 Item it=getItem(pos);LinearLayout r;
 if(v==null){r=new LinearLayout(a);r.setGravity(Gravity.CENTER_VERTICAL);r.setBackground(a.shape(0xff1b2027,12));r.setPadding(a.dp(9),a.dp(9),a.dp(10),a.dp(9));
 ImageView im=new ImageView(a);im.setScaleType(ImageView.ScaleType.CENTER_CROP);im.setBackground(a.shape(0xff0d1016,9));im.setClipToOutline(true);r.addView(im,new LayoutParams(a.dp(92),a.dp(61)));
 LinearLayout labels=new LinearLayout(a);labels.setOrientation(VERTICAL);labels.setPadding(a.dp(12),0,0,0);
 TextView name=a.text("",14,Color.WHITE);name.setEllipsize(TextUtils.TruncateAt.END);labels.addView(name,a.params(25,0));labels.addView(a.text("",12,a.muted),a.params(22,2));r.addView(labels,new LayoutParams(0,-2,1));
 }else r=(LinearLayout)v;
 ImageView im=(ImageView)r.getChildAt(0);LinearLayout labels=(LinearLayout)r.getChildAt(1);
 ((TextView)labels.getChildAt(0)).setText(it.name);TextView desc=(TextView)labels.getChildAt(1);desc.setText(it.description);desc.setTextColor(it.video||it.shortClip?a.green:a.muted);
 String key=it.cover;im.setTag(key);im.setImageResource(android.R.drawable.ic_media_play);
 if(key!=null){Bitmap b=cache.get(key);if(b!=null)im.setImageBitmap(b);else loader.execute(()->{
 try{if(Thread.interrupted())return;BitmapFactory.Options o=new BitmapFactory.Options();o.inJustDecodeBounds=true;Uri u=Uri.parse(key);
 try(InputStream input=a.getContentResolver().openInputStream(u)){BitmapFactory.decodeStream(input,null,o);}
 o.inJustDecodeBounds=false;o.inSampleSize=1;while(Math.max(o.outWidth,o.outHeight)/o.inSampleSize>480)o.inSampleSize*=2;
 try(InputStream input=a.getContentResolver().openInputStream(u)){Bitmap bmp=BitmapFactory.decodeStream(input,null,o);if(bmp==null)return;cache.put(key,bmp);im.post(()->{if(key.equals(im.getTag()))im.setImageBitmap(bmp);});}
 }catch(Exception ignored){} });}return r;}
 }
}