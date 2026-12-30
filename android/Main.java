package app.linkdrop;

import android.Manifest;
import android.app.*;
import android.content.*;
import android.content.pm.PackageManager;
import android.content.res.Configuration;
import android.graphics.*;
import android.graphics.drawable.*;
import android.os.*;
import android.text.InputType;
import android.view.*;
import android.widget.*;
import java.util.*;
import java.util.concurrent.*;
import java.util.regex.*;

public class Main extends Activity {
    SharedPreferences prefs;
    final List<Peer> peers=new ArrayList<>();
    final ExecutorService pool=Executors.newFixedThreadPool(10);
    final Handler handler=new Handler(Looper.getMainLooper());
    int bg,card,ink,muted,accent,chip,generation;
    boolean dark,busy,active;
    String theme;
    EditText field;
    TextView notice;
    LinearLayout devices,savedBox;
    final Runnable poll=new Runnable(){
        public void run(){refresh();handler.postDelayed(this,8000);}
    };

    int dp(int x){return Math.round(x*getResources().getDisplayMetrics().density);}
    GradientDrawable round(int color,int radius){
        GradientDrawable d=new GradientDrawable();
        d.setColor(color);d.setCornerRadius(dp(radius));return d;
    }
    LinearLayout box(boolean row){
        LinearLayout b=new LinearLayout(this);
        b.setOrientation(row?0:1);
        if(row)b.setGravity(Gravity.CENTER_VERTICAL);
        return b;
    }
    LinearLayout.LayoutParams flex(){return new LinearLayout.LayoutParams(0,-2,1);}
    TextView label(String s,int size,int color){
        TextView t=new TextView(this);
        t.setText(s);t.setTextSize(size);t.setTextColor(color);
        if(size>=17)t.setTypeface(Typeface.create("sans-serif-medium",0));
        return t;
    }
    TextView button(String title,int icon,int fill,int color,View.OnClickListener click){
        TextView b=label(title,14,color);
        b.setGravity(Gravity.CENTER);b.setMinHeight(dp(48));b.setMinWidth(dp(48));
        b.setPadding(dp(12),0,dp(12),0);
        Drawable d=getDrawable(icon).mutate();d.setTint(color);
        b.setCompoundDrawablesWithIntrinsicBounds(d,null,null,null);
        b.setCompoundDrawablePadding(title.isEmpty()?0:dp(7));
        b.setBackground(new RippleDrawable(android.content.res.ColorStateList.valueOf(0x30000000),round(fill,14),null));
        b.setOnClickListener(click);
        return b;
    }
    void gap(LinearLayout b,int size){b.addView(new Space(this),dp(size),dp(size));}
    String extract(CharSequence text){
        Matcher m=Pattern.compile("(?i)https?://[^\\s<>\"\\p{Z}]+").matcher(text==null?"":text);
        return m.find()?m.group(): "";
    }
    public void onCreate(Bundle state){
        super.onCreate(state);
        prefs=getSharedPreferences("linkdrop",MODE_PRIVATE);
        // Keep the choice saved by versions that only had light and dark.
        theme=prefs.getString("theme",prefs.contains("dark")?prefs.getBoolean("dark",false)?"dark":"light":"system");
        for(String key:prefs.getAll().keySet())if(key.startsWith("pc-"))
            peers.add(new Peer(prefs.getString(key,"")));
        page=state==null?0:state.getInt("page");
        draw(state!=null?state.getString("url"):extract(getIntent().getCharSequenceExtra(Intent.EXTRA_TEXT)));
    }
    protected void onSaveInstanceState(Bundle b){super.onSaveInstanceState(b);b.putString("url",field.getText().toString());b.putInt("page",page);}
    protected void onResume(){
        super.onResume();active=true;
        for(Peer p:peers)p.online=null;
        checked.clear();render();handler.post(poll);
    }
    protected void onPause(){active=false;handler.removeCallbacks(poll);super.onPause();}
    protected void onDestroy(){pool.shutdownNow();super.onDestroy();}

    final ScrollView[] pages=new ScrollView[3];
    final TextView[] tabs=new TextView[3];
    final String[] titles={"Dashboard","Guide","About"};
    final int[] icons={R.drawable.grid,R.drawable.book,R.drawable.info};
    int page;
    TextView summary,caption,refreshButton;
    final Set<String> checked=new HashSet<>();
    String nearby="";

    Drawable symbol(int id,int color){
        Drawable icon=getDrawable(id).mutate();
        icon.setTint(color);
        return icon;
    }
    LinearLayout panel(){
        LinearLayout p=box(false);
        p.setPadding(dp(16),dp(16),dp(16),dp(16));
        p.setBackground(round(card,20));
        return p;
    }
    void navigate(int index){
        page=index;
        if(index!=0){
            field.clearFocus();
            getSystemService(android.view.inputmethod.InputMethodManager.class)
                .hideSoftInputFromWindow(field.getWindowToken(),0);
        }
        for(int i=0;i<pages.length;i++){
            boolean selected=index==i;
            pages[i].setVisibility(selected?View.VISIBLE:View.GONE);
            TextView tab=tabs[i];
            int color=selected?accent:muted;
            tab.setTextColor(color);
            tab.setSelected(selected);
            tab.setBackground(round(selected?chip:0,16));
            tab.setCompoundDrawablesWithIntrinsicBounds(null,symbol(icons[i],color),null,null);
        }
    }
    @Override public void onBackPressed(){
        if(page!=0)navigate(0);else super.onBackPressed();
    }
    void chooseTheme(){
        String[] values={"system","light","dark"};
        new AlertDialog.Builder(this,dialogStyle()).setTitle("Theme")
            .setSingleChoiceItems(new String[]{"System default","Light","Dark"},Arrays.asList(values).indexOf(theme),(d,i)->{
                theme=values[i];prefs.edit().putString("theme",theme).remove("dark").apply();
                d.dismiss();draw(field.getText().toString());
            }).setNegativeButton("Cancel",null).show();
    }
    int dialogStyle(){return dark?android.R.style.Theme_Material_Dialog_Alert:android.R.style.Theme_Material_Light_Dialog_Alert;}
    void draw(String url){
        dark=theme.equals("dark")||theme.equals("system")&&(getResources().getConfiguration().uiMode&48)==32;
        bg=dark?0xff12131e:0xfff3f4fb;card=dark?0xff202232:0xffffffff;
        ink=dark?0xfff8f8ff:0xff191a30;muted=dark?0xffbbbed4:0xff575b72;
        chip=dark?0xff34364d:0xffecebff;accent=dark?0xffc0baff:0xff5345da;
        LinearLayout shell=box(false);
        shell.setBackgroundColor(bg);
        shell.setOnApplyWindowInsetsListener((v,i)->{
            v.setPadding(i.getSystemWindowInsetLeft(),i.getSystemWindowInsetTop(),i.getSystemWindowInsetRight(),i.getSystemWindowInsetBottom());return i;
        });
        if(Build.VERSION.SDK_INT>=30)getWindow().setDecorFitsSystemWindows(false);
        getWindow().getDecorView().setSystemUiVisibility(dark?0:8208);
        shell.setFocusableInTouchMode(true);
        setContentView(shell);
        LinearLayout head=box(true);
        head.setPadding(dp(18),dp(10),dp(14),dp(10));
        ImageView logo=new ImageView(this);logo.setImageResource(R.drawable.logo);
        head.addView(logo,dp(34),dp(34));gap(head,10);
        head.addView(label("Linkdrop",23,ink),flex());
        TextView appearance=button("",dark?R.drawable.moon:R.drawable.sun,card,accent,v->chooseTheme());
        appearance.setContentDescription("Choose theme");
        head.addView(appearance);shell.addView(head);
        FrameLayout content=new FrameLayout(this);
        shell.addView(content,new LinearLayout.LayoutParams(-1,0,1));
        LinearLayout nav=box(true);
        nav.setBackgroundColor(card);
        nav.setPadding(dp(12),dp(8),dp(12),dp(8));
        for(int i=0;i<pages.length;i++){
            int index=i;
            ScrollView scroll=pages[i]=new ScrollView(this);
            scroll.setVerticalScrollBarEnabled(false);
            LinearLayout root=box(false);root.setPadding(dp(18),dp(6),dp(18),dp(22));
            scroll.addView(root);content.addView(scroll);
            if(i==0)dashboard(root,url);
            else if(i==1)Handbook.guide(this,root);
            else Handbook.about(this,root);
            TextView tab=tabs[i]=label(titles[i],13,muted);
            tab.setGravity(Gravity.CENTER);tab.setMinHeight(dp(56));
            tab.setCompoundDrawablePadding(dp(3));
            tab.setOnClickListener(v->navigate(index));nav.addView(tab,flex());
        }
        shell.addView(nav);
        navigate(page);
        render();
    }

    void dashboard(LinearLayout root,String url){
        // A share intent opens directly on the link and destination list.
        LinearLayout hero=box(true);
        GradientDrawable gradient=new GradientDrawable(GradientDrawable.Orientation.TL_BR,
            new int[]{0xff4130b8,0xff6453e2});
        gradient.setCornerRadius(dp(22));hero.setBackground(gradient);
        hero.setPadding(dp(18),dp(12),dp(12),dp(12));
        LinearLayout stats=box(false);
        TextView kicker=label("COMPUTERS",11,0xffe2e0ff);kicker.setLetterSpacing(.12f);
        stats.addView(kicker);gap(stats,5);
        summary=label("",25,-1);stats.addView(summary);gap(stats,3);
        caption=label("",14,0xffe6e5ff);stats.addView(caption);
        hero.addView(stats,flex());
        ImageView art=new ImageView(this);art.setImageResource(R.drawable.flight);
        hero.addView(art,dp(getResources().getConfiguration().screenWidthDp<360?82:112),dp(96));
        if(!Intent.ACTION_SEND.equals(getIntent().getAction())){
            root.addView(hero);gap(root,16);
        }
        LinearLayout composer=panel();
        LinearLayout bar=box(true);
        TextView heading=label("Send a link",19,ink);
        heading.setCompoundDrawablesWithIntrinsicBounds(symbol(R.drawable.link,accent),null,null,null);
        heading.setCompoundDrawablePadding(dp(8));bar.addView(heading,flex());
        bar.addView(button("Paste",R.drawable.paste,chip,accent,v->{
            ClipData data=((ClipboardManager)getSystemService(CLIPBOARD_SERVICE)).getPrimaryClip();
            String value=extract(data==null?null:data.getItemAt(0).getText());
            if(value.isEmpty())message("Copy a web link first");else {field.setText(value);field.setSelection(value.length());}
        }));
        composer.addView(bar);gap(composer,10);
        LinearLayout input=box(true);input.setBackground(round(bg,13));
        field=new EditText(this);field.setText(url);field.setHint("Type or paste a link");
        field.setInputType(InputType.TYPE_CLASS_TEXT|InputType.TYPE_TEXT_VARIATION_URI|InputType.TYPE_TEXT_FLAG_MULTI_LINE);
        field.setMinHeight(dp(56));field.setMaxLines(4);field.setTextSize(16);
        field.setTextColor(ink);field.setHintTextColor(muted);field.setBackground(null);
        field.setPadding(dp(12),dp(12),0,dp(12));
        input.addView(field,flex());
        TextView clear=button("",R.drawable.close,0,muted,v->field.setText(""));
        clear.setContentDescription("Clear link");input.addView(clear);
        composer.addView(input);gap(composer,10);
        composer.addView(button("Save on this phone",R.drawable.save,chip,accent,v->saveLink()));
        root.addView(composer);gap(root,16);

        LinearLayout row=box(true);row.addView(label("My PCs",20,ink),flex());
        refreshButton=button("",R.drawable.sync,0,accent,v->{
            handler.removeCallbacks(poll);handler.post(poll);
        });
        refreshButton.setContentDescription("Refresh computers");
        row.addView(refreshButton);
        row.addView(button("Add PC",R.drawable.scanpc,chip,accent,v->scan()));
        root.addView(row);
        notice=label("",14,muted);root.addView(notice);
        devices=box(false);root.addView(devices);
        savedBox=box(false);root.addView(savedBox);renderSaved();
    }
    // Links wait here until they are sent or removed. URLs never contain line breaks.
    List<String> savedLinks(){
        List<String> list=new ArrayList<>();
        for(String s:prefs.getString("saved","").split("\n"))if(!s.isEmpty())list.add(s);
        return list;
    }
    void storeLinks(List<String> list){
        prefs.edit().putString("saved",String.join("\n",list)).apply();
        renderSaved();
    }
    String readLink(){
        String url=field.getText().toString().trim();
        if(url.isEmpty()||!url.equals(extract(url))||url.getBytes(java.nio.charset.StandardCharsets.UTF_8).length>8192){
            field.setError("Enter one web link that starts with http:// or https://");return null;
        }
        return url;
    }
    void saveLink(){
        String url=readLink();
        if(url==null)return;
        List<String> list=savedLinks();
        list.remove(url);
        if(list.size()>=50){message("You have 50 saved links. Send or remove some first.");return;}
        list.add(0,url);storeLinks(list);
        message("Saved on this phone");
        if(Intent.ACTION_SEND.equals(getIntent().getAction()))finish();else field.setText("");
    }
    void renderSaved(){
        savedBox.removeAllViews();
        List<String> list=savedLinks();
        if(list.isEmpty())return;
        gap(savedBox,22);
        savedBox.addView(label("Saved on this phone ("+list.size()+")",20,ink));
        for(String url:list){
            gap(savedBox,10);
            LinearLayout tile=panel();
            String host=android.net.Uri.parse(url).getHost();
            tile.addView(label(host==null?"Link":host,16,ink));gap(tile,2);
            TextView address=label(url,13,muted);address.setMaxLines(2);
            address.setEllipsize(android.text.TextUtils.TruncateAt.END);tile.addView(address);gap(tile,10);
            LinearLayout row=box(true);
            row.addView(button("Choose",R.drawable.send,chip,accent,v->{
                field.setText(url);field.setSelection(url.length());field.setError(null);
                pages[0].smoothScrollTo(0,0);
                message("Now tap Send beside a PC");
            }));
            gap(row,8);
            TextView remove=button("Remove",R.drawable.close,0,muted,v->{
                List<String> rest=savedLinks();rest.remove(url);storeLinks(rest);
            });
            remove.setContentDescription("Remove "+(host==null?"link":host));row.addView(remove);
            tile.addView(row);savedBox.addView(tile);
        }
    }
    void scan(){
        if(checkSelfPermission(Manifest.permission.CAMERA)!=PackageManager.PERMISSION_GRANTED)
            requestPermissions(new String[]{Manifest.permission.CAMERA},1);
        else startActivityForResult(new Intent(this,Scan.class),1);
    }
    public void onRequestPermissionsResult(int request,String[] perms,int[] grants){
        if(grants.length>0 && grants[0]==0)scan();else message("Linkdrop needs the camera to scan the code on your PC. You can allow it in Android Settings.");
    }
    protected void onActivityResult(int req,int result,Intent data){
        if(result!=RESULT_OK)return;
        String code=data.getStringExtra("code");
        Peer p=new Peer(code);
        prefs.edit().putString("pc-"+p.pin,code).apply();
        peers.removeIf(old->old.pin.equals(p.pin));peers.add(p);navigate(0);render();
    }
    void refresh(){
        int round=++generation;
        refreshButton.animate().rotationBy(360).setDuration(550).start();
        List<Peer> snapshot=new ArrayList<>(peers);
        pool.execute(()->{
            Map<String,String> names=new HashMap<>();
            Map<String,String> found=Peer.discover(names);
            runOnUiThread(()->{
                if(!active || generation!=round || isDestroyed())return;
                for(Peer p:snapshot){
                    Set<String> ips=new LinkedHashSet<>();
                    ips.add(found.remove(p.pin));ips.add(prefs.getString("ip-"+p.pin,null));
                    ips.addAll(Arrays.asList(p.addresses.split(",")));ips.remove(null);ips.remove("");
                    java.util.concurrent.atomic.AtomicInteger remaining=new java.util.concurrent.atomic.AtomicInteger(ips.size());
                    if(ips.isEmpty()){p.online=null;checked.add(p.pin);}
                    for(String ip:ips)pool.execute(()->{
                        List<String[]> seen=p.status(ip);
                        boolean ok=seen!=null;
                        runOnUiThread(()->{
                            if(round!=generation || !active)return;
                            if(ok){remaining.set(-1);p.online=ip;p.browsers=seen;}
                            else if(remaining.decrementAndGet()==0)p.online=null;
                            else return;
                            checked.add(p.pin);
                            render();
                        });
                    });
                }
                names.keySet().retainAll(found.keySet());
                nearby=String.join(", ",names.values());
                render();
            });
        });
    }
    void render(){
        int onlineCount=0;
        boolean checking=false;
        for(Peer p:peers){
            if(p.online!=null)onlineCount++;
            if(!checked.contains(p.pin))checking=true;
        }
        summary.setText(peers.isEmpty()?"Get started":checking&&onlineCount==0?"Checking…":onlineCount+" online");
        caption.setText(peers.isEmpty()?"Pair your first PC":peers.size()+" paired  ·  "+(checking?"Checking status":(peers.size()-onlineCount)+" offline"));
        notice.setVisibility(nearby.isEmpty()?View.GONE:View.VISIBLE);
        notice.setText("Nearby · "+nearby);
        devices.removeAllViews();
        if(peers.isEmpty()){
            gap(devices,8);
            LinearLayout empty=panel();
            empty.addView(label("Connect to Windows",18,ink));gap(empty,6);
            empty.addView(label("Open Linkdrop on your PC, select Add phone, then tap Add PC here to scan the code.",15,muted));
            gap(empty,12);empty.addView(button("View setup guide",R.drawable.book,chip,accent,v->navigate(1)));
            devices.addView(empty);
        }
        for(Peer p:peers){
            gap(devices,12);
            LinearLayout row=box(true);row.setBackground(round(card,18));row.setPadding(dp(12),dp(14),dp(6),dp(14));
            ImageView icon=new ImageView(this);icon.setImageResource(R.drawable.pc);icon.setColorFilter(accent);
            row.addView(icon,dp(26),dp(26));gap(row,10);
            LinearLayout details=box(false);details.addView(label(p.name,17,ink));
            boolean online=p.online!=null;
            details.addView(label(online?"Online":checked.contains(p.pin)?"Offline":"Checking…",14,online?(dark?0xff70e5bf:0xff08704f):muted));
            row.addView(details,flex());
            TextView send=button("Send",R.drawable.send,0xff5746d9,-1,v->send(p));
            if(getResources().getConfiguration().screenWidthDp<360 || getResources().getConfiguration().fontScale>1.2f)send.setText("");
            send.setContentDescription("Send to "+p.name);
            send.setEnabled(online&&!busy);send.setAlpha(send.isEnabled()?1f:.36f);row.addView(send);
            TextView menu=button("",R.drawable.gear,0,muted,v->manage(p));
            menu.setContentDescription("Manage "+p.name);row.addView(menu);
            LinearLayout tile=box(false);tile.setBackground(round(card,18));tile.addView(row);
            boolean now=prefs.getBoolean("open-"+p.pin,false);
            LinearLayout options=box(true);
            options.setPadding(dp(10),0,dp(10),dp(10));
            for(boolean mode:new boolean[]{false,true}){
                TextView choice=label(mode?"Open now":"Save for later",14,mode==now?accent:muted);
                choice.setGravity(Gravity.CENTER);choice.setMinHeight(dp(48));choice.setSelected(mode==now);
                choice.setBackground(round(mode==now?chip:0,12));
                choice.setOnClickListener(v->{prefs.edit().putBoolean("open-"+p.pin,mode).apply();render();});
                options.addView(choice,flex());
            }
            tile.addView(options);
            if(online)browsers(tile,p);
            TextView help=label(!online&&checked.contains(p.pin)?"Can’t reach this PC. You can save the link on this phone for now. Check that it’s awake, Linkdrop is open, and both devices share Wi-Fi or Tailscale.":
                now?"Opens on your PC. It may ask you to allow it first.":"Saved on your PC until you open it, even after a restart.",13,muted);
            help.setPadding(dp(14),0,dp(14),dp(14));tile.addView(help);
            devices.addView(tile);
        }
    }
    // Text and symbols carry the state, so color is not the only cue.
    CharSequence browserLabel(String[] b){
        boolean closed=b[2].equals("closed");
        String state=b[2].equals("active")?"active":closed?"closed":"open";
        android.text.SpannableString s=new android.text.SpannableString((closed?"○ ":"● ")+b[1]+" "+state);
        s.setSpan(new android.text.style.ForegroundColorSpan(closed?muted:dark?0xff70e5bf:0xff08704f),0,1,0);
        if(b[2].equals("active"))s.setSpan(new android.text.style.StyleSpan(Typeface.BOLD),2,s.length(),0);
        return s;
    }
    String browserChoice(Peer p){
        String target=prefs.getString("browser-"+p.pin,"");
        String usual="",active="";
        for(String[] b:p.browsers){
            if(b[0].equals(target))return b[1];
            if(b[3].equals("default"))usual=" ("+b[1]+")";
            if(b[2].equals("active"))active=" ("+b[1]+")";
        }
        if(target.equals("active"))return "Active browser"+(active.isEmpty()?" (none open)":active);
        return "Default browser"+usual;
    }
    void browsers(LinearLayout tile,Peer p){
        if(p.browsers.isEmpty()){
            TextView old=label("Update Linkdrop on this PC to choose a browser here.",13,muted);
            old.setPadding(dp(14),0,dp(14),dp(10));tile.addView(old);return;
        }
        LinearLayout row=box(true);row.setPadding(dp(12),0,dp(12),dp(8));
        TextView choose=label("Open in: "+browserChoice(p),14,ink);
        choose.setGravity(Gravity.CENTER_VERTICAL);choose.setMinHeight(dp(48));
        choose.setPadding(dp(14),dp(6),dp(12),dp(6));
        choose.setBackground(new RippleDrawable(android.content.res.ColorStateList.valueOf(0x30000000),round(bg,12),null));
        choose.setCompoundDrawablesWithIntrinsicBounds(null,null,symbol(R.drawable.expand,accent),null);
        choose.setContentDescription("Open in "+browserChoice(p)+" on "+p.name+". Tap to change.");
        choose.setOnClickListener(v->chooseBrowser(p));
        row.addView(choose,flex());tile.addView(row);
        android.text.SpannableStringBuilder all=new android.text.SpannableStringBuilder();
        for(String[] b:p.browsers){if(all.length()>0)all.append("    ");all.append(browserLabel(b));}
        TextView states=label("",13,muted);states.setText(all);states.setLineSpacing(dp(3),1);
        states.setPadding(dp(14),0,dp(14),dp(10));tile.addView(states);
    }
    void chooseBrowser(Peer p){
        List<String> values=new ArrayList<>(Arrays.asList("","active"));
        List<CharSequence> names=new ArrayList<>(Arrays.asList("Default browser","Active browser (used last)"));
        for(String[] b:p.browsers){values.add(b[0]);names.add(browserLabel(b));}
        new AlertDialog.Builder(this,dialogStyle()).setTitle("Open links in")
            .setSingleChoiceItems(names.toArray(new CharSequence[0]),Math.max(0,values.indexOf(prefs.getString("browser-"+p.pin,""))),(d,i)->{
                prefs.edit().putString("browser-"+p.pin,values.get(i)).apply();d.dismiss();render();
            }).setNegativeButton("Cancel",null).show();
    }
    void manage(Peer p){
        EditText ip=new EditText(this);
        ip.setHint("For example, 100.80.10.12");ip.setText(prefs.getString("ip-"+p.pin,""));
        new AlertDialog.Builder(this,dialogStyle())
            .setTitle(p.name).setMessage((p.online==null?"Not connected.":"Connected at "+p.online+".")+"\n\nIf this PC stays offline, enter its Wi-Fi or Tailscale address (IPv4).")
            .setView(ip).setNeutralButton("Remove PC",(d,i)->{
                prefs.edit().remove("pc-"+p.pin).remove("ip-"+p.pin).remove("open-"+p.pin).remove("sender-"+p.pin).remove("browser-"+p.pin).apply();peers.remove(p);render();refresh();
            }).setNegativeButton("Cancel",null).setPositiveButton("Save",(d,i)->{
                String addr=ip.getText().toString().trim();
                if(!addr.isEmpty()&&!android.util.Patterns.IP_ADDRESS.matcher(addr).matches()){message("That address doesn’t look right. Use four numbers, such as 192.168.1.20.");return;}
                prefs.edit().putString("ip-"+p.pin,addr).apply();refresh();
            }).show();
    }
    void message(String s){Toast.makeText(this,s,Toast.LENGTH_LONG).show();}
    void send(Peer p){
        if(busy||p.online==null)return;
        String url=readLink();
        if(url==null)return;
        boolean now=prefs.getBoolean("open-"+p.pin,false);
        String key=prefs.getString("sender-"+p.pin,UUID.randomUUID().toString());
        prefs.edit().putString("sender-"+p.pin,key).apply();
        String target=prefs.getString("browser-"+p.pin,"");
        busy=true;render();
        pool.execute(()->{
            int result=p.send(p.online,url,key,Build.MODEL,now,target);
            runOnUiThread(()->{
                if(isDestroyed())return;
                busy=false;
                if(result==200 || result==201 || result==202){
                    List<String> rest=savedLinks();
                    if(rest.remove(url))storeLinks(rest);
                    message(result==201?"Opened on "+p.name:result==200?"Sent to "+p.name:
                        now?"Sent. Allow it on "+p.name+" to open.":"Saved on "+p.name);
                    if(Intent.ACTION_SEND.equals(getIntent().getAction()))finish();
                } else if(result==409)message(p.name+" has too many links waiting. Open or remove some there, then try again.");
                else {p.online=null;message("Couldn’t confirm the link arrived. Check Linkdrop on "+p.name+" before sending again.");}
                render();
            });
        });
    }
}
