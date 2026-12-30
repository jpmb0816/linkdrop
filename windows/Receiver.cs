using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

sealed class Receiver
{
    public const int Port = 47321;
    readonly string folder;
    readonly X509Certificate2 certificate;
    volatile string token;
    public string BrowserKey {get;}
    public string Pin => certificate.GetCertHashString(HashAlgorithmName.SHA256);
    public string DisplayName => $"{Environment.MachineName} · {Pin[..6]}";
    public string Pair(string ip) => $"LD1|{ip}|{Pin}|{token}|{Environment.MachineName} - {Pin[..6]}";

    // Browsers keep the part after # to themselves, so the key is not sent in the page request.
    public string WebLink(string ip) => $"https://{ip}:{Port}/#{token}";

    // The browser version. These files hold no private data, so they load before pairing.
    static readonly Dictionary<string,(string Type,byte[] Body)> Pages=new(){
        ["/"]=("text/html; charset=utf-8",Resource("index.html")),
        ["/app.css"]=("text/css; charset=utf-8",Resource("app.css")),
        ["/app.js"]=("text/javascript; charset=utf-8",Resource("app.js")),
        ["/icon.png"]=("image/png",Resource("icon.png"))};
    static byte[] Resource(string name)
    {
        using var stream=typeof(Receiver).Assembly.GetManifestResourceStream("web/"+name)!;
        using var copy=new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    public Receiver(string folder)
    {
        this.folder = folder;
        Directory.CreateDirectory(folder);
        if (!File.Exists(Path.Combine(folder,"identity")))
        {
            using var key = RSA.Create(2048);
            var request = new CertificateRequest("CN=Linkdrop", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(10));
            Store("identity", cert.Export(X509ContentType.Pfx));
        }
        certificate = X509CertificateLoader.LoadPkcs12(Read("identity"), null, X509KeyStorageFlags.UserKeySet);
        if (!File.Exists(Path.Combine(folder,"access"))) Reset();
        token = Convert.ToHexString(Read("access"));
        if(!File.Exists(Path.Combine(folder,"browser"))) Store("browser",RandomNumberGenerator.GetBytes(32));
        BrowserKey=Convert.ToHexString(Read("browser"));
    }

    byte[] Read(string file) => ProtectedData.Unprotect(File.ReadAllBytes(Path.Combine(folder,file)), null, DataProtectionScope.CurrentUser);
    void Store(string file, byte[] bytes)
    {
        var path = Path.Combine(folder,file);
        File.WriteAllBytes(path+".tmp", ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser));
        File.Move(path+".tmp",path,true);
    }

    // Waiting links are private, so they get the same per-account encryption.
    public void SaveLinks(IEnumerable<PendingTab> links)=>Store("links",JsonSerializer.SerializeToUtf8Bytes(links));
    public PendingTab[] LoadLinks()
    {
        if(!File.Exists(Path.Combine(folder,"links")))return Array.Empty<PendingTab>();
        var links=JsonSerializer.Deserialize<PendingTab[]>(Read("links")) ?? Array.Empty<PendingTab>();
        return links.Where(t=>t.Url!=null && Valid(t.Url) && t.Phone!=null && t.Name!=null && t.Target!=null).ToArray();
    }

    public void Reset()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        Store("access",bytes);
        token = Convert.ToHexString(bytes);
    }

    public static bool Valid(string url) =>
        url.Length <= 8192 && !url.Contains('\\') &&
        Uri.TryCreate(url,UriKind.Absolute,out var u) &&
        (u.Scheme == "https" || u.Scheme == "http") && u.UserInfo.Length == 0 &&
        u.Host.Length > 0 && u.IsWellFormedOriginalString();

    public WebApplication Build(Func<PendingTab,int> receive, bool test = false, Func<object>? list = null, Func<Guid,bool>? dismiss = null, Func<bool>? active=null,
        Func<string>? browsers = null, int port = Port)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => {
            k.Limits.MaxRequestBodySize = 8192;
            k.Limits.MaxConcurrentConnections = 32;
            k.Listen(test ? IPAddress.Loopback : IPAddress.Any, port, l => l.UseHttps(certificate));
            k.Listen(IPAddress.Loopback, port+1);
        });
        var app = builder.Build();
        app.Use(async (context,next) => {
            if(active!=null && !active()){context.Response.StatusCode=503;return;}
            bool local = context.Connection.LocalPort == port+1;
            if (local || context.Request.Path.StartsWithSegments("/inbox"))
            {
                if (!local || !context.Request.Path.StartsWithSegments("/inbox") ||
                    context.Request.Headers.Origin != "chrome-extension://cjgjepkhfpnacjpengooembikopjdjem" ||
                    context.Request.Headers["X-Linkdrop-Browser"] != BrowserKey)
                {
                    context.Response.StatusCode = 403;
                    return;
                }
                context.Response.Headers.CacheControl = "no-store";
                await next(context);
                return;
            }
            if(HttpMethods.IsGet(context.Request.Method) && Pages.TryGetValue(context.Request.Path.Value??"",out var page)) {
                var headers=context.Response.Headers;
                headers.ContentSecurityPolicy="default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self'; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
                headers.XContentTypeOptions="nosniff";
                headers["Referrer-Policy"]="no-referrer";
                headers.CacheControl="no-cache";
                context.Response.ContentType=page.Type;
                context.Response.ContentLength=page.Body.Length;
                await context.Response.Body.WriteAsync(page.Body);
                return;
            }
            if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(context.Request.Headers.Authorization.ToString()),
                Encoding.UTF8.GetBytes("Bearer "+token)))
            {
                context.Response.StatusCode = 401;
                return;
            }
            await next(context);
        });
        app.MapPost("/inbox", () => Results.Json(list?.Invoke()));
        app.MapPost("/inbox/{id:guid}", (Guid id) => dismiss?.Invoke(id)==true ? Results.Ok() : Results.NotFound());
        app.MapGet("/status", () => Results.Text("ready|"+Environment.MachineName+"\n"+browsers?.Invoke()));
        app.MapPost("/send", async (HttpRequest request) => {
            if (request.ContentLength is null or <= 0 or > 8192) return Results.BadRequest();
            using var reader = new StreamReader(request.Body);
            var url = await reader.ReadToEndAsync();
            if (!Valid(url)) return Results.BadRequest();
            string key=request.Headers["X-Linkdrop-Phone"].ToString();
            if(key.Length>0 && !Guid.TryParseExact(key,"D",out _))return Results.BadRequest();
            string phone=key==""?"":Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(key)));
            string name=request.Headers["X-Linkdrop-Name"].ToString();
            if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"^[a-zA-Z0-9 ._-]{1,40}$"))name="Android";
            name=key==""?"Earlier Android app":name+" · "+phone[..6];
            bool instant=phone!="" && request.Headers["X-Linkdrop-Mode"]=="open";
            try { return Results.StatusCode(receive(new PendingTab(Guid.NewGuid(),url,phone,name,instant,
                Browsers.Target(request.Headers["X-Linkdrop-Target"].ToString())))); }
            catch { return Results.StatusCode(502); }
        });
        return app;
    }
}

