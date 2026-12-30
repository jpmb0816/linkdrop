using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using QRCoder;

partial class Main : Window
{
    readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Linkdrop");
    readonly Receiver receiver;
    readonly Forms.NotifyIcon? tray;
    readonly TabInbox inbox = new();
    readonly CancellationTokenSource lifetime = new();
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern uint WTSGetActiveConsoleSessionId();
    static readonly int Session=Process.GetCurrentProcess().SessionId;
    static bool Active()=>WTSGetActiveConsoleSessionId()==Session;
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
    readonly bool preview;
    bool dark, exiting;
    string theme="system";
    Browser[] browsers=Array.Empty<Browser>();
    string ThemeFile => Path.Combine(folder,"theme");

    [STAThread]
    public static int MainEntry(string[] args)
    {
        if(args.Contains("--test")) return Smoke.Run().GetAwaiter().GetResult();
        if(args.Contains("--preview")) return Preview();
        bool background=args.Contains("--tray");
        using var activate = new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\LinkdropShow");
        using var mutex = new Mutex(true,"Local\\LinkdropReceiver",out bool first);
        if(!first) { if(!background) activate.Set(); return 0; }
        try {
            var app=new Application();
            var window=new Main();
            app.MainWindow=window;
            var listener=ThreadPool.RegisterWaitForSingleObject(activate,
                (_,_)=>window.Dispatcher.BeginInvoke(window.Reveal),null,Timeout.Infinite,false);
            try {
                if(!background) window.Show();
                return app.Run();
            } finally { listener.Unregister(null); }
        }
        catch(Exception e) { MessageBox.Show(e.Message,"Linkdrop could not start"); return 1; }
    }

    // Render every page in both themes with sample data for review.
    static int Preview()
    {
        var testDir=Directory.CreateTempSubdirectory();
        try {
            _=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            Directory.CreateDirectory("tests/bin");
            var window=new Main(testDir.FullName) {WindowStartupLocation=WindowStartupLocation.Manual,Left=-20000,ShowInTaskbar=false};
            window.Machine.Text="Studio PC";
            window.browsers=new Browser[]{new("Chrome","chrome.exe",true,true,false),new("Edge","msedge.exe",true,false,true),
                new("Firefox","firefox.exe",false,false,false),new("Brave","brave.exe",false,false,false)};
            window.Addresses.Text="Addresses: 100.80.10.12, 192.168.1.20";
            window.Show();
            void Save(string name) {
                window.UpdateLayout();
                var bitmap=new RenderTargetBitmap((int)window.Root.ActualWidth,(int)window.Root.ActualHeight,96,96,PixelFormats.Pbgra32);
                bitmap.Render(window.Root);
                var encoder=new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var output=File.Create("tests/bin/"+name+".png");
                encoder.Save(output);
            }
            foreach(var mode in new[]{"light","dark"}) {
                window.theme=mode; window.Paint();
                foreach(var tab in window.inbox.Items.ToArray())window.inbox.Remove(tab.Id);
                window.Render(); window.LinksTab.IsChecked=true; Save("empty-"+mode);
                window.inbox.Receive(new(Guid.NewGuid(),"https://example.org/articles/weekend-reading","demo","Pixel 8",false),_=>{});
                window.inbox.Receive(new(Guid.NewGuid(),"https://example.com/watch?v=demo&list=evening-videos&index=12&feature=share","demo","Pixel 8",false,"brave"),_=>{});
                window.Render(); Save("links-"+mode);
                window.inbox.Receive(new(Guid.NewGuid(),"https://example.org/watch?v=demo","demo","Pixel 8",true,"active"),_=>{});
                window.Render(); Save("request-"+mode);
                window.PhoneTab.IsChecked=true; Save("phone-"+mode);
                window.WebWay.IsChecked=true; Save("web-"+mode); window.AndroidWay.IsChecked=true;
                window.SettingsTab.IsChecked=true; Save("settings-"+mode);
            }
            window.Close();
            return 0;
        } finally {testDir.Delete(true);}
    }

    public Main(string? previewFolder=null)
    {
        InitializeComponent();
        preview=previewFolder!=null;
        if(previewFolder!=null) folder=previewFolder;
        var fresh = !File.Exists(Path.Combine(folder,"access"));
        receiver = new Receiver(folder);
        // An unreadable file must not stop new links from arriving.
        try {inbox.Load(receiver.LoadLinks());} catch(Exception) {}
        inbox.Changed=()=>{ try {receiver.SaveLinks(inbox.Items);} catch(Exception) {} };
        if(File.Exists(ThemeFile) && File.ReadAllText(ThemeFile).Trim() is "light" or "dark") theme=File.ReadAllText(ThemeFile).Trim();
        (theme=="light"?LightTheme:theme=="dark"?DarkTheme:SystemTheme).IsChecked=true;
        Paint();
        Machine.Text = Environment.MachineName;
        About.Text = "Linkdrop "+typeof(Main).Assembly.GetName().Version!.ToString(3)+"  ·  "+receiver.DisplayName;
        SourceInitialized += (_,_)=>PaintFrame();
        AndroidWay.IsChecked=true;
        LinksTab.IsChecked=true;
        if(preview) {SetState("Ready to receive",true);Refresh();return;}
        tray = new Forms.NotifyIcon { Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!), Text="Linkdrop",Visible=true, ContextMenuStrip=new Forms.ContextMenuStrip() };
        tray.Click += (_,e)=> { if(e is Forms.MouseEventArgs m && m.Button==Forms.MouseButtons.Left) Reveal(); };
        tray.ContextMenuStrip.Items.Add("Open Linkdrop",null,(_,_)=>Reveal());
        tray.ContextMenuStrip.Items.Add("Exit",null,(_,_)=>{exiting=true;Application.Current.Shutdown();});
        Closing += (_,e)=> { if(!exiting) { e.Cancel=true; Hide(); LinksTab.IsChecked=true; } };
        SystemEvents.UserPreferenceChanged += PreferenceChanged;
        Closed += (_,_)=> {SystemEvents.UserPreferenceChanged -= PreferenceChanged; tray.Dispose(); lifetime.Cancel();};
        NetworkChange.NetworkAddressChanged += (_,_)=>Dispatcher.BeginInvoke(Refresh);
        var watch=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1.5)};
        watch.Tick+=(_,_)=>WatchBrowsers();
        watch.Start();
        Activated+=(_,_)=>WatchBrowsers();
        _ = Task.Run(Serve);
        SetState("Starting…",false);
        if(fresh) PhoneTab.IsChecked=true;
        Refresh();
        Render();
    }

    async Task Serve()
    {
        // The active console account owns the ports. Release them on user switch.
        var stop=lifetime.Token;
        while(!stop.IsCancellationRequested){
            if(!Active()){await Task.Delay(750,stop);continue;}
            try {
                await using var server=receiver.Build(Receive,false,
                    ()=>Dispatcher.Invoke(()=>inbox.Items.Select(t=>new {id=t.Id,url=t.Url,name=t.Name}).ToArray()),
                    id=>Dispatcher.Invoke(()=>Dismiss(id)), Active, ()=>Browsers.Describe(Browsers.Find()));
                await server.StartAsync(stop);
                using var discovery=CancellationTokenSource.CreateLinkedTokenSource(stop);
                var listen=Discover(discovery.Token);
                await Dispatcher.InvokeAsync(()=>{listening=true;Refresh();});
                while(Active() && !stop.IsCancellationRequested)await Task.Delay(750);
                discovery.Cancel();
                await server.StopAsync();
                await listen;
                if(!stop.IsCancellationRequested)await Dispatcher.InvokeAsync(()=>{
                    listening=false;inbox.Revoke();Render();SetState("Paused while another account is in use",false);
                });
            } catch(Exception) when(!stop.IsCancellationRequested){
                await Dispatcher.InvokeAsync(()=>{listening=false;SetState("Can’t receive links right now. Retrying…",false);});
                await Task.Delay(3000,stop);
            }
        }
    }
    async Task Discover(CancellationToken stop)
    {
        try {
            using var udp = new UdpClient(Receiver.Port);
            var reply=Encoding.ASCII.GetBytes("LD1|"+receiver.Pin+"|"+Environment.MachineName);
            while(true) {
                var packet=await udp.ReceiveAsync(stop);
                if(Active() && Encoding.ASCII.GetString(packet.Buffer)=="LD1?") await udp.SendAsync(reply,packet.RemoteEndPoint);
            }
        } catch(OperationCanceledException) when(stop.IsCancellationRequested) {}
        catch(SocketException) { _ = Dispatcher.BeginInvoke(()=>MessageBox.Show("Linkdrop can’t announce this PC on your network. Phones you already added can still connect.")); }
    }

    bool listening;
    void SetState(string text,bool ready){State.Text=text;Dot.Fill=(Brush)Resources[ready?"green":"amber"];}

    void Reveal() { Show(); WindowState=WindowState.Normal; Activate(); }
    // Use the browser picked on the phone. Fall back to the default if it is gone.
    static void Launch(PendingTab tab)=>Browsers.Launch(tab.Url,tab.Target==""?null:Browsers.Pick(Browsers.Find(),tab.Target));
    int Receive(PendingTab tab) => Dispatcher.Invoke(()=> {
        if(!Active())return 503;
        int status=inbox.Receive(tab,Launch);
        LinksTab.IsChecked=true;
        Render();
        if(status!=201 && (tab.Requested || tab.Phone=="")) Reveal();
        else if(status==202)tray?.ShowBalloonTip(2200,"New link",tab.Name+" sent a link.",Forms.ToolTipIcon.Info);
        return status;
    });
    async void CopyBrowserKey(object sender,RoutedEventArgs e){
        try { Clipboard.SetText(receiver.BrowserKey); }
        catch(Exception){MessageBox.Show(this,"The clipboard is busy. Try again.","Linkdrop");return;}
        KeyButton.Content="Copied. Paste it in the extension.";
        await Task.Delay(3000);
        KeyButton.Content="Copy browser key";
    }
    bool Dismiss(Guid id) { var removed=inbox.Remove(id); Render(); return removed; }

    Button Action(string text,string? style,Action run)
    {
        var button=new Button{Content=text,Style=(Style)FindResource((object?)style ?? typeof(Button))};
        button.Click+=(_,_)=>{
            try {run();}
            catch(Exception){MessageBox.Show(this,"Windows couldn’t open this link. Try another browser.","Linkdrop");}
        };
        return button;
    }

    void Render(Browser[]? found=null)
    {
        if(!preview)browsers=found??Browsers.Find();
        Cards.Children.Clear();
        int count=inbox.Items.Count();
        LinksTab.Content=count==0?"Links":"Links ("+count+")";
        foreach(var (key,label) in inbox.Allowed.ToArray()){
            var row=new DockPanel();
            var stop=Action("Stop",null,()=>{inbox.Stop(key);Render();});
            stop.Margin=new Thickness(12,0,0,0);
            DockPanel.SetDock(stop,Dock.Right);row.Children.Add(stop);
            row.Children.Add(new TextBlock{Text="Links from "+label+" open automatically until you exit Linkdrop.",VerticalAlignment=VerticalAlignment.Center});
            Cards.Children.Add(new Border{Child=row,Style=(Style)FindResource("panel")});
        }
        if(count>0 && browsers.Length>0)Cards.Children.Add(BrowserStatus());
        foreach(var group in inbox.Items.GroupBy(t=>t.Phone).OrderByDescending(g=>g.Any(t=>t.Requested))){
            var heading=new DockPanel{Margin=new Thickness(2,2,0,10)};
            if(group.Count()>1){
                var all=Action("Open all ("+group.Count()+")",null,()=>{
                    try {foreach(var item in group){Launch(item);inbox.Remove(item.Id);}}
                    finally {Render();}
                });
                all.Margin=new Thickness(12,0,0,0);
                DockPanel.SetDock(all,Dock.Right);heading.Children.Add(all);
            }
            heading.Children.Add(new TextBlock{Text="From "+group.First().Name,VerticalAlignment=VerticalAlignment.Center,FontWeight=FontWeights.SemiBold});
            Cards.Children.Add(heading);
            foreach(var tab in group.Reverse().OrderByDescending(t=>t.Requested))
                Cards.Children.Add(new Border{Child=Card(tab),Style=(Style)FindResource("panel")});
        }
        if(count>0)Cards.Children.Add(new TextBlock{Text="Links stay here until you open or remove them.",Style=(Style)FindResource("note"),FontSize=12,TextAlignment=TextAlignment.Center,Margin=new Thickness(0)});
        if(count>1){
            var clear=Action("Remove all links","quiet",()=>{
                if(MessageBox.Show(this,"Remove all "+inbox.Items.Count()+" links from this PC?","Remove all links?",MessageBoxButton.OKCancel,MessageBoxImage.Warning,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
                inbox.Clear();Render();
            });
            clear.FontSize=12;clear.HorizontalAlignment=HorizontalAlignment.Center;
            Cards.Children.Add(clear);
        }
        ShowEmpty();
    }

    System.Windows.Shapes.Ellipse StatusDot(bool open)=>new(){
        Width=8,Height=8,StrokeThickness=1.5,Margin=new Thickness(0,1,5,0),VerticalAlignment=VerticalAlignment.Center,
        Fill=open?(Brush)Resources["green"]:Brushes.Transparent,Stroke=(Brush)Resources[open?"green":"muted"]};

    // Explain the dots once, above the links.
    UIElement BrowserStatus()
    {
        var active=browsers.FirstOrDefault(b=>b.Active);
        var usual=browsers.FirstOrDefault(b=>b.Default);
        var row=new DockPanel{Margin=new Thickness(2,0,2,14)};
        var key=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Top};
        foreach(var open in new[]{true,false}){
            var dot=StatusDot(open);if(!open)dot.Margin=new Thickness(12,1,6,0);
            key.Children.Add(dot);
            key.Children.Add(new TextBlock{Text=open?"Open":"Closed",FontSize=12,Foreground=(Brush)Resources["muted"]});
        }
        DockPanel.SetDock(key,Dock.Right);row.Children.Add(key);
        var text=new TextBlock();
        text.Inlines.Add(new System.Windows.Documents.Run("Active browser: "){Foreground=(Brush)Resources["muted"]});
        text.Inlines.Add(new System.Windows.Documents.Run(active?.Name??"None open"){FontWeight=FontWeights.SemiBold});
        if(usual!=null)text.Inlines.Add(new System.Windows.Documents.Run("  ·  Default: "+usual.Name){Foreground=(Brush)Resources["muted"]});
        row.Children.Add(text);
        return row;
    }

    // Redraw only when a browser opens, closes or becomes active.
    void WatchBrowsers()
    {
        if(!IsVisible || WindowState==WindowState.Minimized || LinksTab.IsChecked!=true || !inbox.Items.Any())return;
        var now=Browsers.Find();
        if(!now.SequenceEqual(browsers))Render(now);
    }

    StackPanel Card(PendingTab tab)
    {
        var id=tab.Id;var url=tab.Url;
        var chosen=Browsers.Pick(browsers,tab.Target);
        var panel=new StackPanel();
        if(tab.Requested)panel.Children.Add(new TextBlock{Text="Wants to open now"+(chosen==null?"":" in "+chosen.Name),FontSize=12,FontWeight=FontWeights.SemiBold,Foreground=(Brush)Resources["accent"],Margin=new Thickness(0,0,0,4)});
        var top=new DockPanel();
        var remove=Action("\uE711","quiet",()=>Dismiss(id));
        remove.FontFamily=(FontFamily)FindResource("icons");remove.FontSize=12;remove.ToolTip="Remove link";
        remove.VerticalAlignment=VerticalAlignment.Top;remove.Margin=new Thickness(8,-6,-6,0);
        System.Windows.Automation.AutomationProperties.SetName(remove,"Remove link");
        DockPanel.SetDock(remove,Dock.Right);top.Children.Add(remove);
        top.Children.Add(new TextBlock{Text=new Uri(url).IdnHost,Style=(Style)FindResource("title")});
        panel.Children.Add(top);
        panel.Children.Add(new TextBlock{Text=url,ToolTip=url,Style=(Style)FindResource("note"),TextWrapping=TextWrapping.NoWrap,TextTrimming=TextTrimming.CharacterEllipsis});
        var main=new WrapPanel();
        var first=Action(tab.Requested?"Open once":chosen==null?"Open":"Open in "+chosen.Name,"primary",()=>{Launch(tab);Dismiss(id);});
        first.ToolTip=chosen!=null?"Opens in "+chosen.Name+", chosen on your phone.":"Opens in your default browser"+(browsers.FirstOrDefault(b=>b.Default) is Browser usual?", "+usual.Name+".":".");
        main.Children.Add(first);
        if(tab.Requested){
            var always=Action("Allow until I exit",null,()=>{Launch(tab);inbox.Allow(tab);Dismiss(id);});
            always.ToolTip="Links sent with Open now will open in the browser chosen on the phone without asking, until you exit Linkdrop.";
            main.Children.Add(always);
            main.Children.Add(Action("Save for later",null,()=>{inbox.Keep(id);Render();}));
        }
        panel.Children.Add(main);
        if(browsers.Length>0){
            // Keep each browser button aligned with its label.
            var choices=tab.Requested?new WrapPanel():main;
            if(tab.Requested)panel.Children.Add(choices);
            choices.Children.Add(new TextBlock{Text=tab.Requested?"Open in":"or in",Foreground=(Brush)Resources["muted"],VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,8)});
            foreach(var browser in browsers.Where(b=>tab.Requested || b!=chosen)){
                var button=Action(browser.Name,null,()=>{
                    Browsers.Launch(url,browser);
                    Dismiss(id);
                });
                var face=new StackPanel{Orientation=Orientation.Horizontal};
                face.Children.Add(StatusDot(browser.Open));
                face.Children.Add(new TextBlock{Text=browser.Name,FontWeight=browser.Active?FontWeights.SemiBold:FontWeights.Normal});
                button.Content=face;button.Padding=new Thickness(9,8,9,8);button.Margin=new Thickness(0,0,5,8);
                string state=browser.Active?"active":browser.Open?"open":"closed";
                button.ToolTip=browser.Active?browser.Name+" is the browser you used last.":browser.Open?browser.Name+" is open.":browser.Name+" is closed. Linkdrop will start it.";
                System.Windows.Automation.AutomationProperties.SetName(button,"Open in "+browser.Name+", "+state);
                choices.Children.Add(button);
            }
        }
        return panel;
    }

    void ShowEmpty()=>Empty.Visibility=LinksTab.IsChecked==true && Cards.Children.Count==0?Visibility.Visible:Visibility.Collapsed;
    int network;
    string webLink="";
    void ChoosePhone(object sender,RoutedEventArgs e)=>Refresh();
    void SwitchNetwork(object sender,RoutedEventArgs e){network++;Refresh();}
    async void CopyWebLink(object sender,RoutedEventArgs e){
        try { Clipboard.SetText(webLink); }
        catch(Exception){MessageBox.Show(this,"The clipboard is busy. Try again.","Linkdrop");return;}
        LinkButton.Content="Copied. Keep it private.";
        await Task.Delay(3000);
        LinkButton.Content="Copy link instead";
    }
    void ShowPhone(object sender,RoutedEventArgs e)=>PhoneTab.IsChecked=true;
    void Navigate(object sender,RoutedEventArgs e)
    {
        if(PhoneTab.IsChecked==true)Refresh();
        LinksPage.Visibility=LinksTab.IsChecked==true?Visibility.Visible:Visibility.Collapsed;
        PhonePage.Visibility=PhoneTab.IsChecked==true?Visibility.Visible:Visibility.Collapsed;
        SettingsPage.Visibility=SettingsTab.IsChecked==true?Visibility.Visible:Visibility.Collapsed;
        ShowEmpty();
    }

    void Refresh()
    {
        var ips=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType!=NetworkInterfaceType.Loopback)
            .OrderByDescending(n=>n.Name.Contains("Tailscale",StringComparison.OrdinalIgnoreCase))
            .SelectMany(n=>n.GetIPProperties().UnicastAddresses).Where(a=>a.Address.AddressFamily==AddressFamily.InterNetwork)
            .Select(a=>a.Address.ToString()).Where(ip=>!ip.StartsWith("169.254.")).Distinct().Take(8).ToArray();
        if(!preview){
            if(listening)SetState(ips.Length==0?"No network connection":"Ready to receive",ips.Length>0);
            Addresses.Text=ips.Length==0?"Connect this PC to a network, then scan the code.":"Addresses: "+string.Join(", ",ips);
        }
        // The browser page opens one address, so offer the real network and Tailscale only.
        var routes=new List<(string Name,string Ip)>();
        if(preview)routes.AddRange(new[]{("Wi-Fi","192.168.1.20"),("Tailscale","100.80.10.12")});
        else foreach(var nic in NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType!=NetworkInterfaceType.Loopback)) {
            var info=nic.GetIPProperties();
            foreach(var address in info.UnicastAddresses.Where(a=>a.Address.AddressFamily==AddressFamily.InterNetwork)) {
                var b=address.Address.GetAddressBytes();
                bool tail=b[0]==100 && (b[1]&192)==64;
                bool routed=info.GatewayAddresses.Any(g=>g.Address.AddressFamily==AddressFamily.InterNetwork && !g.Address.Equals(System.Net.IPAddress.Any));
                if(tail)routes.Add(("Tailscale",address.Address.ToString()));
                else if(routed)routes.Insert(0,("Wi-Fi",address.Address.ToString()));
            }
        }
        if(routes.Count==0)routes.AddRange(ips.Take(1).Select(ip=>("Wi-Fi",ip)));
        bool web=WebWay.IsChecked==true && routes.Count>0;
        if(routes.Count>0)network%=routes.Count;
        webLink=web?receiver.WebLink(routes[network].Ip):"";
        Addresses.Visibility=web?Visibility.Collapsed:Visibility.Visible;
        WebTools.Visibility=web?Visibility.Visible:Visibility.Collapsed;
        NetworkButton.Visibility=routes.Count>1?Visibility.Visible:Visibility.Collapsed;
        if(routes.Count>1){
            var next=routes[(network+1)%routes.Count];
            NetworkButton.Content="Use "+next.Name+(routes.Count(r=>r.Name==next.Name)>1?" "+next.Ip:"")+" instead";
        }
        PhoneSteps.Inlines.Clear();
        void Say(string text,bool bold=false)=>PhoneSteps.Inlines.Add(new System.Windows.Documents.Run(text){FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal});
        if(web){
            Say("1.  Connect the device to ");Say(routes[network].Name=="Tailscale"?"Tailscale":"the same Wi-Fi",true);Say(".\n2.  Scan this code with its camera and open the link.\n3.  Continue past the certificate warning, then bookmark the page.");
        } else if(WebWay.IsChecked==true)Say("Connect this PC to a network first.");
        else {Say("1.  Open Linkdrop on your Android phone.\n2.  Tap ");Say("Add PC",true);Say(" and scan this code.");}
        using var code=QRCodeGenerator.GenerateQrCode(web?webLink:receiver.Pair(string.Join(",",ips)),QRCodeGenerator.ECCLevel.M);
        using var png=new PngByteQRCode(code);
        using var stream=new MemoryStream(png.GetGraphic(6));
        var img=new BitmapImage();
        img.BeginInit(); img.CacheOption=BitmapCacheOption.OnLoad; img.StreamSource=stream; img.EndInit();
        QR.Source=img;
    }
    void Revoke(object sender,RoutedEventArgs e) {
        if(MessageBox.Show(this,"Every phone will stop sending links to this PC until it scans the new code.","Disconnect all phones?",MessageBoxButton.OKCancel,MessageBoxImage.Warning,MessageBoxResult.Cancel)==MessageBoxResult.OK){receiver.Reset();inbox.Revoke();Render();PhoneTab.IsChecked=true;Refresh();}
    }
    static Brush BrushOf(string s)=>(Brush)new BrushConverter().ConvertFromString(s)!;
    static bool SystemDark()=>Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1) is 0;
    void PreferenceChanged(object sender,UserPreferenceChangedEventArgs e)=>Dispatcher.BeginInvoke(()=>{
        if(theme=="system" && dark!=SystemDark()){Paint();Render();}
    });
    void ChooseTheme(object sender,RoutedEventArgs e)
    {
        if(!IsLoaded)return;
        theme=LightTheme.IsChecked==true?"light":DarkTheme.IsChecked==true?"dark":"system";
        File.WriteAllText(ThemeFile,theme);
        Paint();Render();
    }
    void PaintFrame()
    {
        var handle=new System.Windows.Interop.WindowInteropHelper(this).Handle;
        int value=dark?1:0;
        // Match the title bar. Windows versions without this attribute ignore it.
        if(handle!=IntPtr.Zero)_=DwmSetWindowAttribute(handle,20,ref value,sizeof(int));
    }
    void Paint()
    {
        dark=theme=="dark" || theme=="system" && SystemDark();
        Resources["bg"]=BrushOf(dark?"#13141D":"#F3F4FA");
        Resources["card"]=BrushOf(dark?"#1E202D":"#FFFFFF");
        Resources["line"]=BrushOf(dark?"#2D3042":"#E1E3EF");
        Resources["ink"]=BrushOf(dark?"#F8F8FF":"#191A30");
        Resources["muted"]=BrushOf(dark?"#B4B8CF":"#575B72");
        Resources["chip"]=BrushOf(dark?"#34364D":"#E9E9F8");
        Resources["accent"]=BrushOf(dark?"#BFB6FF":"#5746D9");
        Resources["thumb"]=BrushOf(dark?"#5A5E7A":"#B3B7CC");
        Resources["green"]=BrushOf(dark?"#4ADE9B":"#14935B");
        Resources["amber"]=BrushOf(dark?"#F6B94A":"#B86E00");
        Resources["red"]=BrushOf(dark?"#FF9C9C":"#B3261E");
        PaintFrame();
        if(State.Text!="")SetState(State.Text,State.Text=="Ready to receive");
    }
}
static class Program { [STAThread] static int Main(string[] args)=>global::Main.MainEntry(args); }


