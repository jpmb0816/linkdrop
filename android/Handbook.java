package app.linkdrop;

import android.view.*;
import android.widget.*;

final class Handbook {
    static void guide(Main a,LinearLayout root){
        root.addView(a.label("Quick guide",28,a.ink));a.gap(root,6);
        root.addView(a.label("From your phone to the right browser window.",15,a.muted));
        a.gap(root,18);
        LinearLayout steps=a.panel();
        step(a,steps,"1","Connect your devices",
            "Open Linkdrop on Windows. Use the same Wi-Fi or connect both devices to Tailscale before pairing.");
        step(a,steps,"2","Pair your PC",
            "On Windows, select Add phone. Tap the button below and scan the QR code. Keep the code private.");
        steps.addView(a.button("Scan pairing code",R.drawable.scanpc,0xff5746d9,-1,v->a.scan()));
        a.gap(steps,20);
        step(a,steps,"3","Send a link",
            "Share to Linkdrop or paste a web link. Choose Save for later to keep it on the PC until you open it, or Open now to open it right away. Tap Open in to choose the browser on that PC. Then tap Send.");
        step(a,steps,"4","Pick a browser",
            "On the PC, open each link in the browser you want, or open them all. The first Open now link asks for permission. You can allow that phone until you exit Linkdrop.");
        steps.addView(a.button("Go to dashboard",R.drawable.grid,a.chip,a.accent,v->a.navigate(0)));
        root.addView(steps);a.gap(root,22);
        root.addView(a.label("Common questions",20,a.ink));
        question(a,root,"Why is my PC offline?",
            "Wake the PC and open Linkdrop. Check Wi-Fi or Tailscale, then tap the refresh icon beside My PCs. Guest Wi-Fi may isolate devices. Check that Windows Firewall allows TCP 47321 from your phone. If access was revoked, scan the new code.");
        question(a,root,"What do active, open and closed mean?",
            "Active is the browser you used last on that PC. Open browsers have a window. You can choose a closed browser too, and Linkdrop will start it.");
        question(a,root,"Can I save links on my phone?",
            "Yes. Tap Save on this phone under the link. It works while your PC is off. Later, tap Choose on a saved link and send it. It leaves the list once it is sent.");
        question(a,root,"Can I use an iPhone or another device?",
            "Yes, in its browser. In Linkdrop on Windows, open Add phone, choose iPhone & others and scan the code with that device.");
        question(a,root,"How do I send away from home?",
            "Connect both devices to the same Tailscale network. If you paired before installing Tailscale, scan again or tap the three dots beside the PC and enter its Tailscale address.");
        question(a,root,"How do I install the extension?",
            "Extract the Linkdrop ZIP. In Chrome or Edge, open Manage extensions, enable Developer mode, select Load unpacked and choose the extension folder. In Linkdrop on Windows, open Settings and click Copy browser key, then paste it in the extension. Use the extension in the window you want.");
        question(a,root,"Why is my shared link missing?",
            "Some apps share files or captions without a URL. Choose Copy link in the original app and tap Paste on the dashboard. Review the address before sending.");
        question(a,root,"How do I disconnect a phone?",
            "Tap the three dots beside the PC and choose Remove PC. If you lost a phone, open Settings in Linkdrop on Windows and choose Disconnect all phones. Then scan the new code on the phones you trust.");
    }
    private static void step(Main a,LinearLayout box,String number,String title,String body){
        LinearLayout line=a.box(true);
        TextView badge=a.label(number,15,a.accent);
        badge.setGravity(Gravity.CENTER);badge.setBackground(a.round(a.chip,16));
        line.addView(badge,a.dp(32),a.dp(32));a.gap(line,10);
        line.addView(a.label(title,17,a.ink),a.flex());box.addView(line);a.gap(box,8);
        paragraph(a,box,body);
    }
    private static void paragraph(Main a,LinearLayout box,String body){
        TextView text=a.label(body,15,a.muted);text.setLineSpacing(0,1.18f);
        box.addView(text);a.gap(box,14);
    }
    private static void question(Main a,LinearLayout root,String title,String body){
        a.gap(root,10);
        LinearLayout panel=a.panel();
        TextView toggle=a.label(title,16,a.ink);
        toggle.setCompoundDrawablePadding(a.dp(10));
        toggle.setCompoundDrawablesWithIntrinsicBounds(null,null,a.symbol(R.drawable.expand,a.accent),null);
        panel.addView(toggle);
        TextView answer=a.label(body,15,a.muted);
        answer.setLineSpacing(0,1.18f);answer.setPadding(0,a.dp(12),0,0);
        answer.setVisibility(View.GONE);panel.addView(answer);
        panel.setOnClickListener(v->{
            boolean open=answer.getVisibility()!=View.VISIBLE;
            answer.setVisibility(open?View.VISIBLE:View.GONE);
            toggle.setCompoundDrawablesWithIntrinsicBounds(null,null,a.symbol(open?R.drawable.close:R.drawable.expand,a.accent),null);
        });
        root.addView(panel);
    }
    static void about(Main a,LinearLayout root){
        root.addView(a.label("About",28,a.ink));a.gap(root,16);
        LinearLayout brand=a.panel();brand.setGravity(Gravity.CENTER_HORIZONTAL);
        ImageView logo=new ImageView(a);logo.setImageResource(R.drawable.logo);
        brand.addView(logo,a.dp(64),a.dp(64));a.gap(brand,10);
        brand.addView(a.label("Linkdrop",24,a.ink));
        try {
            String version=a.getPackageManager().getPackageInfo(a.getPackageName(),0).versionName;
            brand.addView(a.label("Android  ·  Version "+version,14,a.muted));
        } catch(android.content.pm.PackageManager.NameNotFoundException ignored){}
        a.gap(brand,16);
        TextView intro=a.label("Send links directly to your Windows PC over Wi-Fi or Tailscale.",16,a.ink);
        intro.setGravity(Gravity.CENTER);brand.addView(intro);
        root.addView(brand);a.gap(root,16);
        LinearLayout privacy=a.panel();
        TextView heading=a.label("Privacy & permissions",18,a.ink);
        heading.setCompoundDrawablesWithIntrinsicBounds(a.symbol(R.drawable.shield,a.accent),null,null,null);
        heading.setCompoundDrawablePadding(a.dp(8));privacy.addView(heading);a.gap(privacy,12);
        paragraph(a,privacy,"Links travel over an encrypted connection to the paired computer. Linkdrop needs no account and keeps no sent-link history.");
        paragraph(a,privacy,"The camera scans pairing codes. Paste reads the clipboard only when you tap it. Saved PCs and your theme stay on this phone.");
        privacy.addView(a.button("Open guide",R.drawable.book,a.chip,a.accent,v->a.navigate(1)));
        root.addView(privacy);a.gap(root,12);
        question(a,root,"Open source credits","QR scanning uses ZXing Core 3.5.3 under the Apache License 2.0. The distribution includes the license in notices/ZXing.txt.");
    }
}
