using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;

static class Smoke
{
    public static async Task<int> Run()
    {
        var folder=Directory.CreateTempSubdirectory().FullName;
        try {
            var r=new Receiver(folder);
            string? received=null;
            string target="";
            // Separate ports let the tests run beside an installed Linkdrop.
            const int port=48321;
            const string bridge="http://127.0.0.1:48322/inbox";
            var queue=new TabInbox();
            var first=new PendingTab(Guid.NewGuid(),"https://example.org/","one","Android",true);
            int launches=0;
            int Send(PendingTab t)=>queue.Receive(t,_=>launches++);
            if(Send(first)!=202 || launches!=0)return 4;
            queue.Allow(first);
            if(Send(first)!=201 || Send(first with {Phone="two"})!=202 ||
               Send(first with {Requested=false})!=202 || launches!=1)return 5;
            queue.Revoke();
            if(Send(first)!=202 || launches!=1)return 6;
            // Links must survive a restart. Permission to open them must not.
            queue.Allow(first);
            r.SaveLinks(queue.Items);
            var restored=new TabInbox();
            restored.Load(new Receiver(folder).LoadLinks());
            if(!restored.Items.SequenceEqual(queue.Items) || restored.Allowed.Count!=0)return 8;
            if(System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(folder,"links"))).Contains("example.org"))return 9;
            queue.Revoke();
            var sample=new Browser[]{new("Chrome","chrome.exe",false,false,true),new("Brave","brave.exe",true,true,false)};
            if(Browsers.Pick(sample,"active")?.Name!="Brave" || Browsers.Pick(sample,"chrome")?.Name!="Chrome" ||
               Browsers.Pick(sample,"firefox")!=null || Browsers.Pick(sample,"")!=null ||
               Browsers.Target("cmd")!="" || Browsers.Target("active")!="active")return 7;
            await using var app=r.Build(tab=>{received=tab.Url;target=tab.Target;return Send(tab);},true,
                browsers:()=>Browsers.Describe(new Browser[]{new("Chrome","chrome.exe",true,false,true),new("Brave","brave.exe",true,true,false),new("Edge","msedge.exe",false,false,false)}),port:port);
            await app.StartAsync();
            using var client=new HttpClient(new HttpClientHandler {
                ServerCertificateCustomValidationCallback=(_,c,_,_)=>c?.GetCertHashString(HashAlgorithmName.SHA256)==r.Pin
            }) { BaseAddress=new Uri("https://127.0.0.1:"+port) };
            async Task Expect(Task<HttpResponseMessage> task,int code) {
                using var response=await task;
                if((int)response.StatusCode!=code) throw new Exception(response.ToString());
            }
            await Expect(client.GetAsync("/status"),401);
            foreach(var path in new[]{"/","/app.js","/app.css","/icon.png"}) {
                using var page=await client.GetAsync(path);
                if((int)page.StatusCode!=200 || !page.Headers.Contains("Content-Security-Policy") ||
                   (await page.Content.ReadAsStringAsync()).Contains(r.Pair("").Split('|')[3]))return 10;
            }
            await Expect(client.PostAsync("/",new StringContent("https://example.org/")),401);
            await Expect(client.GetAsync("/other"),401);
            client.DefaultRequestHeaders.Authorization=new("Bearer",r.Pair("").Split('|')[3]);
            await Expect(client.GetAsync("/status"),200);
            foreach(var bad in new[]{"file:///a","javascript:alert(1)","https://user@a.com","text"})
                await Expect(client.PostAsync("/send",new StringContent(bad)),400);
            const string url="https://example.org/play?v=1&t=30#clip";
            await Expect(client.PostAsync("/send",new StringContent(url)),200);
            if(received!=url) return 2;
            if(Environment.GetEnvironmentVariable("LINKDROP_TEST_JAVA") is string classes)
            {
                using var java=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("java"){
                    ArgumentList={"-cp",classes,"app.linkdrop.Interop",port.ToString()},
                    RedirectStandardInput=true,UseShellExecute=false
                })!;
                await java.StandardInput.WriteLineAsync(r.Pair("127.0.0.1"));
                await java.WaitForExitAsync();
                if(java.ExitCode!=0 || received!="https://example.org/android?x=1&y=2" || target!="brave") return 3;
                Console.WriteLine("Android Peer delivery passed");
            }
            r.Reset();
            await Expect(client.GetAsync("/status"),401);
            await Expect(client.PostAsync(bridge,null),403);
            client.DefaultRequestHeaders.Add("Origin","chrome-extension://cjgjepkhfpnacjpengooembikopjdjem");
            await Expect(client.PostAsync(bridge,null),403);
            client.DefaultRequestHeaders.Add("X-Linkdrop-Browser",r.BrowserKey);
            await Expect(client.PostAsync(bridge,null),200);
            await Expect(client.PostAsync("/inbox",null),403);
            await app.StopAsync();
            return 0;
        } catch(Exception e){Console.Error.WriteLine(e);return 1;}
        finally {Directory.Delete(folder,true);}
    }
}
