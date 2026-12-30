using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

sealed record Browser(string Name,string Exe,bool Open,bool Active,bool Default)
{
    public string Id=>Exe[..^4];
}

static class Browsers
{
    static readonly (string Name,string Exe,string Id)[] Known={
        ("Chrome","chrome.exe","ChromeHTML"),("Edge","msedge.exe","MSEdgeHTM"),
        ("Firefox","firefox.exe","FirefoxURL"),("Brave","brave.exe","BraveHTML")};

    // Phones may ask for a known browser or the active one. Anything else means default.
    public static string Target(string value)=>value=="active" || Known.Any(b=>b.Exe==value+".exe")?value:"";
    public static Browser? Pick(Browser[] found,string target)=>
        target==""?null:found.FirstOrDefault(b=>target=="active"?b.Active:b.Id==target);

    // One line per browser for paired phones: id|name|state|default
    public static string Describe(Browser[] found)=>string.Join("\n",found.Select(b=>
        $"{b.Id}|{b.Name}|{(b.Active?"active":b.Open?"open":"closed")}|{(b.Default?"default":"")}"));

    public static void Launch(string url,Browser? browser)
    {
        var start=new ProcessStartInfo(browser?.Exe??url){UseShellExecute=true};
        if(browser!=null)start.ArgumentList.Add(url);
        Process.Start(start);
    }

    delegate bool WindowCallback(IntPtr window,IntPtr state);
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowCallback callback,IntPtr state);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr window);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,uint relation);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr window,int attribute,out int value,int size);

    // Installed browsers. Active is the open one the user worked in last.
    public static Browser[] Find()
    {
        var open=OpenNames();
        string id=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice","ProgId","") as string ?? "";
        return Known.Where(b=>Installed(b.Exe)).Select(b=>{
            int order=open.IndexOf(b.Exe[..^4]);
            return new Browser(b.Name,b.Exe,order>=0,order==0,id.StartsWith(b.Id,StringComparison.OrdinalIgnoreCase));
        }).ToArray();
    }

    // Windows lists windows front to back, so the first match was used most recently.
    static List<string> OpenNames()
    {
        var names=new List<string>();
        var processes=new Dictionary<uint,string>();
        EnumWindows((window,_)=>{
            // Skip dialogs and hidden background windows that browsers keep.
            if(!IsWindowVisible(window) || GetWindowTextLength(window)==0 || GetWindow(window,4)!=IntPtr.Zero)return true;
            if(DwmGetWindowAttribute(window,14,out int cloaked,sizeof(int))==0 && cloaked==1)return true;
            GetWindowThreadProcessId(window,out uint id);
            if(!processes.TryGetValue(id,out var name)){
                try {using var process=Process.GetProcessById((int)id);name=process.ProcessName.ToLowerInvariant();}
                catch(Exception){name="";}
                processes[id]=name;
            }
            if(Known.Any(b=>b.Exe==name+".exe" && Installed(b.Exe)) && !names.Contains(name))names.Add(name);
            return true;
        },IntPtr.Zero);
        return names;
    }

    static bool Installed(string exe)=>new[]{Registry.CurrentUser,Registry.LocalMachine}.Any(root=>{
        using var key=root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\"+exe);
        return key!=null;
    });
}
