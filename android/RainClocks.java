package com.gabrielmsorensen.auradesk;

import android.content.Context;
import android.graphics.*;
import java.io.File;
import java.text.SimpleDateFormat;
import java.util.*;

// Composições nativas correspondentes às coleções do PC. Nenhum script INI é executado.
final class RainClocks {
 static final String[] names={"Mond","Neo Style","Future Style","Hun Style","Clear Futurist","Bit","College","Exclusive","Glacial","Lion","Pacific","Pacific Future","Product","Retro","Ribbon","Roll","Straight","Stroke","Tilt Reveal","Vertical"};
 static final String fixed="FUTRFW.TTF",q="Quicksand.otf",prod="Product Sans Regular.ttf";
 static final String[] faces={"Anurati.otf","GracedScript_PersonalUseOnly.ttf",fixed,"HunDIN1451.ttf","Agatha Needs Flesh.ttf","A-15-BIT.ttf","SF_Collegiate_Solid.ttf",prod,"GlacialIndifference-Regular.otf","AUSTRALIA-TITLE.otf","Pacifico.ttf","Pacifico.ttf",prod,"Retro Mono Wide.ttf","BebasNeue Light.ttf","GalanoGrotesqueDEMO-Bold.otf","GalanoGrotesqueDEMO-Bold.otf","LeviReBrushed.ttf","Roboto-Thin.ttf",fixed};
 final Map<String,Typeface> cache=new HashMap<>();
 final File dir;
 final Paint ink=new Paint(Paint.ANTI_ALIAS_FLAG);
 final Locale pt=new Locale("pt","BR");
 final Calendar cal=Calendar.getInstance();
 String week,month,num,year,hh,mm,day,time,shortMonth,date;
 long last=-1;
 RainClocks(Context c){dir=new File(c.getExternalFilesDir(null),"Fonts");}
 Typeface font(String name){
  if(!cache.containsKey(name)){
   Typeface f=Typeface.SANS_SERIF;
   try{File file=new File(dir,name);if(file.isFile())f=Typeface.createFromFile(file);}catch(RuntimeException ignored){}
   cache.put(name,f);
  }
  return cache.get(name);
 }
 String format(String fmt){return new SimpleDateFormat(fmt,pt).format(cal.getTime()).toUpperCase(pt);}
 void line(Canvas c,String text,String face,float size,float y){
  ink.setTypeface(font(face));ink.setTextSize(size);
  float width=ink.measureText(text);
  if(width>380)ink.setTextSize(size*380/width);
  c.drawText(text,0,y-(ink.ascent()+ink.descent())*.5f,ink);
 }
 void dial(Canvas c,float y,float r){
  c.save();c.translate(0,y);ink.setStyle(Paint.Style.STROKE);ink.setStrokeWidth(2);c.drawCircle(0,0,r,ink);
  float m=cal.get(Calendar.MINUTE),a=cal.get(Calendar.HOUR)*30+m/2;
  c.rotate(a);ink.setStrokeWidth(5);c.drawLine(0,0,0,-r*.55f,ink);
  c.rotate(m*6-a);ink.setStrokeWidth(3);c.drawLine(0,0,0,-r*.8f,ink);
  ink.setStyle(Paint.Style.FILL);c.restore();
 }
 void draw(Canvas c,Paint p,int id){
  if(last!=System.currentTimeMillis()/60000){
   last=System.currentTimeMillis()/60000;cal.setTimeInMillis(System.currentTimeMillis());
   week=format("EEEE");month=format("MMMM");num=format("dd");year=format("yyyy");
   hh=format("HH");mm=format("mm");day=format("EEE");shortMonth=format("MMM");
   date=num+"  "+month+",  "+year;time=hh+":"+mm;
  }
  ink.set(p);ink.setShadowLayer(4,0,2,0x88000000);ink.setStrokeWidth(2);
  String f=faces[id];
  switch(id){
   case 0:
    ink.setLetterSpacing(.17f);line(c,week,f,52,-40);ink.setLetterSpacing(.08f);
    line(c,date+".",q,20,11);line(c,"–  "+time+"  –",q,22,49);break;
   case 1:dial(c,-40,49);line(c,week.toLowerCase(pt),f,46,34);line(c,date,fixed,13,81);break;
   case 2:dial(c,-42,46);line(c,time,f,24,23);line(c,date,f,12,53);line(c,week,f,12,77);break;
   case 3:dial(c,-46,43);line(c,time,f,64,33);line(c,week+" - "+num,"AlteHaasGroteskRegular.ttf",17,81);break;
   case 4:line(c,month,f,88,-38);line(c,hh+" "+mm,fixed,30,26);line(c,week+" - "+num,fixed,14,72);break;
   case 5:line(c,time,f,93,0);break;
   case 6:line(c,week,f,62,-42);line(c,month+" "+num,f,36,12);line(c,time,fixed,20,62);break;
   case 7:line(c,"#"+num+" "+shortMonth,f,80,-21);line(c,week,fixed,22,55);break;
   case 8:line(c,hh+" | "+mm,f,100,-22);line(c,week+" - "+num+" "+shortMonth,f,24,61);break;
   case 9:line(c,"T","Lions.ttf",74,-57);line(c,week,f,38,1);line(c,hh+"x"+mm+"   "+date,"Avantgarde.ttf",18,56);break;
   case 10:line(c,shortMonth.toLowerCase(pt)+".",f,84,-32);line(c,year,"GeosansLight.ttf",24,33);line(c,time+"   "+week+" "+num,"GeosansLight.ttf",22,69);break;
   case 11:line(c,hh+"  "+mm,f,72,-21);line(c,date,fixed,14,53);line(c,week,fixed,14,79);break;
   case 12:line(c,hh+mm+" "+day,f,78,-27);line(c,num+shortMonth+"'"+year.substring(2),f,42,49);break;
   case 13:line(c,num+"'"+shortMonth,f,48,-39);line(c,hh+" "+mm,prod,69,35);break;
   case 14:line(c,time,f,102,-23);c.drawLine(-140,36,140,36,ink);line(c,week+"/"+num,f,28,66);break;
   case 15:line(c,month,fixed,25,-62);line(c,time,f,90,1);line(c,day+"  "+num,fixed,16,72);break;
   case 16:line(c,time,f,99,-19);line(c,day,fixed,26,62);break;
   case 17:line(c,num,f,90,-38);line(c,week+", "+year,fixed,16,27);line(c,hh+" "+mm,fixed,27,67);break;
   case 18:c.rotate(-9);line(c,num,f,92,-29);line(c,week+"  "+month+"  "+year,f,19,43);break;
   case 19:line(c,week,f,19,-73);line(c,hh+"  |  "+num,f,40,-17);line(c,mm+"  |  "+format("MM"),f,40,48);break;
  }
 }
}