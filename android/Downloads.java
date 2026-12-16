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
 boolean video,imported;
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
 all.clear();cache.evictAll();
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
 i.uri=i.video?Uri.fromFile(video).toString():i.cover;
 i.description=i.video?"Oficina  •  Vídeo no celular":clip?"Vídeo no PC  •  Só capa aqui":"Oficina  •  Capa estática";
 all.add(i);
 }
 }catch(Exception e){a.toast("Sincronização incompleta. Atualize de novo.");}
 Collections.sort(all,(x,y)->Integer.compare(rank(x),rank(y)));filter();
 }
 int rank(Item i){return i.video&&!i.imported?0:i.imported?1:2;}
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
 if(i.uri==null){a.toast("Arquivo indisponível. Sincronize novamente.");return;}
 if(!i.video&&!i.imported)new android.app.AlertDialog.Builder(a).setTitle("Usar a imagem de capa?").setMessage("Somente a capa está neste celular. A animação original não será reproduzida.").setPositiveButton("Usar imagem",(d,w)->open(i)).setNegativeButton("Cancelar",null).show();
 else open(i);}
 void open(Item i){
 a.prefs.edit().putString("uri",i.uri).putBoolean("video",i.video).putString("title",i.name).apply();a.page(false);a.refresh();}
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
 ((TextView)labels.getChildAt(0)).setText(it.name);TextView desc=(TextView)labels.getChildAt(1);desc.setText(it.description);desc.setTextColor(it.video?a.green:a.muted);
 String key=it.cover;im.setTag(key);im.setImageResource(android.R.drawable.ic_media_play);
 if(key!=null){Bitmap b=cache.get(key);if(b!=null)im.setImageBitmap(b);else loader.execute(()->{
 try{BitmapFactory.Options o=new BitmapFactory.Options();o.inJustDecodeBounds=true;Uri u=Uri.parse(key);
 try(InputStream input=a.getContentResolver().openInputStream(u)){BitmapFactory.decodeStream(input,null,o);}
 o.inJustDecodeBounds=false;o.inSampleSize=1;while(Math.max(o.outWidth,o.outHeight)/o.inSampleSize>480)o.inSampleSize*=2;
 try(InputStream input=a.getContentResolver().openInputStream(u)){Bitmap bmp=BitmapFactory.decodeStream(input,null,o);if(bmp==null)return;cache.put(key,bmp);im.post(()->{if(key.equals(im.getTag()))im.setImageBitmap(bmp);});}
 }catch(Exception ignored){} });}return r;}
 }
}