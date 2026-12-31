// Runs beside a disposable extraction of the ZIP, never inside the build.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

static class WindowsFlow {
    const string Origin = "https://flow.example.ts.net";
    static string assets, inventory;
    static CoreWebView2 browser;
    static bool signedIn, unavailable;
    static int attempts, exits, load = 17;
    static string stage = "launcher";

    static CoreWebView2WebResourceResponse Reply(int status, string body, string type = "text/html", string extra = "") {
        return browser.Environment.CreateWebResourceResponse(
            status == 204 ? null : new MemoryStream(Encoding.UTF8.GetBytes(body)),
            status, status == 200 ? "OK" : "Fixture",
            "Cache-Control: no-store\r\nContent-Type: " + type + "; charset=utf-8" + extra);
    }

    static string Asset(string name) { return File.ReadAllText(Path.Combine(assets, name)); }

    static CoreWebView2WebResourceResponse Route(CoreWebView2WebResourceRequest request) {
        var uri = new Uri(request.Uri);
        string path = uri.AbsolutePath;
        if (uri.GetLeftPart(UriPartial.Authority) != Origin) return Reply(404, "");
        if (path == "/desktop/ready.png")
            return Reply(200, "<svg xmlns='http://www.w3.org/2000/svg' width='1' height='1'/>", "image/svg+xml");
        if (path == "/desktop/screen.css") return Reply(200, Asset("mac-client/ui/screen.css"), "text/css");
        if (path == "/desktop/login") {
            // Script outcomes by request order. Never read or log POST bodies.
            bool post = request.Method == "POST";
            if (post && ++attempts > 1) {
                signedIn = true;
                return Reply(303, "", "text/html", "\r\nLocation: " + Origin + "/");
            }
            return Reply(post ? 401 : 200, Asset("desktop-login.html").Replace("{{message}}",
                post ? "<p class='error' role='alert'>Неверный логин или пароль.</p>" : ""));
        }
        if (!signedIn) return Reply(401, "");
        if (path == "/desktop/logout" && request.Method == "POST") {
            signedIn = false;
            exits++;
            return Reply(204, "");
        }
        switch (path) {
            case "/": case "/vms": return Reply(200, Asset("index.html"));
            case "/panel.css": return Reply(200, Asset("panel.css"), "text/css");
            case "/panel.js": case "/app.js": case "/host-monitor.js": case "/iso.js":
                return Reply(200, Asset(path.Substring(1)), "text/javascript");
            case "/api/status": return Reply(200, inventory, "application/json");
            case "/api/host/power": return Reply(200, "null", "application/json");
            case "/api/reachability": return Reply(unavailable ? 503 : 204, "");
            case "/api/host/metrics":
                if (unavailable) return Reply(503, "{}","application/json");
                return Reply(200, @"{""time"":1800000000000,""cpu"":{""load"":LOAD,""logical"":[LOAD]},
                    ""memory"":{""available"":8589934592},""disks"":[{""name"":""Disk""}],
                    ""network"":[{""name"":""LAN""}],""gpus"":[{""name"":""GPU"",""load"":1}],
                    ""engines"":[],""processes"":[{""pid"":1,""name"":""Example"",""memory"":1024}]}"
                    .Replace("LOAD", load.ToString()).Replace("1800000000000",
                        ((DateTime.UtcNow.Ticks - 621355968000000000L) / 10000).ToString()), "application/json");
            default: return Reply(404, "");
        }
    }

    // Only booleans leave the page. A navigation can temporarily give null.
    const string Helpers = @"const q=s=>document.querySelector(s);
        const visible=e=>!!e && e.checkVisibility({opacityProperty:true,visibilityProperty:true});
        const shows=(s,t)=>visible(q(s)) && q(s).innerText.trim()===t;";
    static async Task Expect(string label, string condition, int seconds = 12) {
        stage = label;
        var timer = Stopwatch.StartNew();
        while (timer.Elapsed.TotalSeconds < seconds) {
            if (await browser.ExecuteScriptAsync("(()=>{" + Helpers + "return !!(" + condition + ")})()") == "true") {
                Console.WriteLine("OK " + label);
                return;
            }
            await Task.Delay(150);
        }
        throw new TimeoutException();
    }

    static async Task Login(bool reject) {
        await Expect("masked native desktop login",
            "visible(q('#username')) && visible(q('#password')) && q('#password').type==='password' && " +
            "getComputedStyle(q('#password')).webkitTextSecurity==='disc' && visible(q('form button')) && " +
            "q('.screen h1 + p').innerText.includes('для подключения к серверу')");
        await browser.ExecuteScriptAsync("document.querySelector('#username').value='fixture';" +
            "document.querySelector('#password').value='" + (reject ? "invalid" : "example") +
            "';document.querySelector('form button').click();void 0");
        if (reject) await Expect("rejected sign-in", "shows('[role=alert]','Неверный логин или пароль.')");
        else await Expect("host overview", "location.pathname==='/' && shows('#title','FlowHost') && " +
            "shows('[data-host-state]','Сервер на связи') && visible(q('[data-desktop-logout]'))");
    }

    static async Task Run(WebView2 view) {
        while (view.CoreWebView2 == null) await Task.Delay(100);
        browser = view.CoreWebView2;
        await Expect("launcher", "visible(q('#server')) && !!q('form').onsubmit");
        browser.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All,
            CoreWebView2WebResourceRequestSourceKinds.All);
        browser.WebResourceRequested += (s,a) => a.Response = Route(a.Request);
        await browser.ExecuteScriptAsync("document.querySelector('#server').value='flow.example.ts.net';" +
            "document.querySelector('#retry').click();void 0");
        await Login(true);
        await Login(false);
        const string metric = "shows('.host-monitor-grid .metric',";
        foreach (int value in new[]{17, 36, 58}) {
            load = value;
            await Expect("live CPU " + value, metric + "'" + value + "%')");
        }
        unavailable = true;
        await Expect("stale reading retained", metric + "'58%') && visible(q('.host-monitor p.warning')) && " +
            "q('.host-monitor p.warning').innerText.includes('Показан замер')");
        await Expect("server unavailable", "shows('[data-host-state]','Панель недоступна')", 28);
        load = 74;
        unavailable = false;
        await Expect("fresh reading", metric + "'74%') && !q('.host-monitor > p.warning')");
        await Expect("connection restored", "shows('[data-host-state]','Сервер на связи')", 28);
        await browser.ExecuteScriptAsync("document.querySelector('.nav a[href=\"/vms\"]').click()");
        await Expect("two VM rows", @"location.pathname==='/vms' && shows('#title','Виртуальные машины') &&
            ['FlowAlpha','FlowBeta'].every(name=>Array.from(document.querySelectorAll('#content tbody td:first-child a'))
                .some(a=>visible(a) && a.innerText.trim()===name)) && visible(q('[data-desktop-logout]'))");
        await browser.ExecuteScriptAsync("document.querySelector('[data-desktop-logout]').click()");
        await Expect("signed out", "visible(q('#password')) && !q('#content') && !q('[role=alert]')");
        if (signedIn || exits != 1) throw new Exception();
        await Login(false);
        if (!signedIn || attempts != 3) throw new Exception();
        Console.WriteLine("OK signed in again");
    }

    [STAThread] static int Main(string[] args) {
        assets = args[0];
        inventory = File.ReadAllText(args[1]);
        Application.EnableVisualStyles();
        var type = Assembly.LoadFrom("HyperPanel.exe").GetType("Client", true);
        using (var form = (Form)Activator.CreateInstance(type, new object[]{false})) {
            int result = 1;
            form.Shown += async (s,e) => {
                try {
                    await Run(form.Controls.OfType<WebView2>().Single());
                    result = 0;
                } catch (Exception error) {
                    Console.Error.WriteLine("Failed at " + stage + " (" + error.GetType().Name + ")");
                } finally { form.Close(); }
            };
            int pid = 0;
            form.FormClosing += (s,e) => {
                if (browser != null) pid = (int)browser.BrowserProcessId;
            };
            Application.Run(form);
            // Give WebView2 time to release the temporary profile before cleanup.
            if (pid != 0) {
                try {
                    using (var process = Process.GetProcessById(pid)) process.WaitForExit(10000);
                } catch (ArgumentException) { } // Already stopped.
            }
            return result;
        }
    }
}
