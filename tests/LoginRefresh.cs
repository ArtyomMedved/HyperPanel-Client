// Exercise the packaged WinForms menu and the real WebView2 with offline responses.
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

static class LoginRefresh {
    const string Origin = "https://flow.example.ts.net";
    static CoreWebView2 browser;
    static CoreWebView2Deferral pending;
    static int gets, posts;
    static bool delay, outage;
    static string stage = "launcher";

    static CoreWebView2WebResourceResponse Reply(int status, string body, string type = "text/html") {
        return browser.Environment.CreateWebResourceResponse(
            new MemoryStream(Encoding.UTF8.GetBytes(body)), status, status == 200 ? "OK" : "Fixture",
            "Cache-Control: no-store\r\nContent-Type: " + type + "; charset=utf-8");
    }

    static void Route(object sender, CoreWebView2WebResourceRequestedEventArgs e) {
        var uri = new Uri(e.Request.Uri);
        if (uri.GetLeftPart(UriPartial.Authority) == Origin) {
            if (uri.AbsolutePath == "/desktop/ready.png") {
                e.Response = Reply(200, "<svg xmlns='http://www.w3.org/2000/svg' width='1' height='1'/>", "image/svg+xml");
                return;
            }
            if (uri.AbsolutePath == "/desktop/login") {
                // Count submissions without reading the request body.
                bool post = e.Request.Method == "POST";
                if (post) posts++;
                else if (e.Request.Method == "GET") gets++;
                else { e.Response = Reply(405, ""); return; }
                if (!post && delay && pending == null) pending = e.GetDeferral();
                e.Response = outage ? Reply(503, "Offline") : Reply(post ? 401 : 200,
                    "<main class='screen'><form method='post' action='/desktop/login' id='" +
                    (post ? "rejected" : "fresh" + gets) + "'>" +
                    "<input type='password' name='password'><button>Submit</button></form></main>");
                return;
            }
        }
        e.Response = Reply(404, "");
    }

    static async Task Expect(string label, Func<Task<bool>> condition) {
        stage = label;
        var timer = Stopwatch.StartNew();
        while (timer.Elapsed.TotalSeconds < 18) {
            if (await condition()) { Console.WriteLine("OK " + stage); return; }
            await Task.Delay(100);
        }
        throw new TimeoutException();
    }

    static async Task<bool> Shows(string selector) {
        return await browser.ExecuteScriptAsync("document.readyState==='complete' && !!document.querySelector('" +
            selector + "')") == "true";
    }

    static async Task Run(Form form) {
        var view = form.Controls.OfType<WebView2>().Single();
        var menu = form.MainMenuStrip.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "Разделы");
        var refresh = menu.DropDownItems.OfType<ToolStripMenuItem>().Single(i => i.Text == "Обновить");
        await Expect("launcher", async () => {
            browser = view.CoreWebView2;
            return browser != null && await Shows("#server");
        });
        browser.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All,
            CoreWebView2WebResourceRequestSourceKinds.All);
        browser.WebResourceRequested += Route;
        await browser.ExecuteScriptAsync("document.querySelector('#server').value='flow.example.ts.net';" +
            "document.querySelector('#retry').click();void 0");
        await Expect("initial login", () => Shows("#fresh1"));

        foreach (bool timeout in new[]{true, false}) {
            if (!timeout) {
                await browser.ExecuteScriptAsync("document.querySelector('input').value='fixture';" +
                    "document.querySelector('form button').click();void 0");
                await Expect("rejected POST remains visible", async () => view.Visible && await Shows("#rejected"));
            }
            int previous = gets;
            delay = timeout;
            outage = !timeout;
            refresh.PerformClick();
            Button retry = null;
            await Expect(timeout ? "timeout hides stale login" : "503 hides rejected login", () => {
                retry = form.Controls.Find("RetryLogin", true).OfType<Button>().SingleOrDefault();
                return Task.FromResult(gets > previous && !view.Visible && retry != null && retry.Visible && retry.Enabled);
            });
            delay = outage = false;
            if (timeout) {
                if (pending == null) throw new Exception();
                pending.Complete();
                pending = null;
                await Task.Delay(300);
                if (view.Visible || !retry.Visible) throw new Exception();
            }
            int next = gets + 1;
            retry.PerformClick();
            await Expect("retry displays a fresh GET", async () =>
                view.Visible && !retry.Visible && await Shows("#fresh" + next));
            if (posts != (timeout ? 0 : 1)) throw new Exception();
        }
        Console.WriteLine("OK no repeated POST");
    }

    [STAThread] static int Main() {
        Application.EnableVisualStyles();
        var type = Assembly.LoadFrom("HyperPanel.exe").GetType("Client", true);
        using (var form = (Form)Activator.CreateInstance(type, new object[]{false})) {
            int result = 1;
            form.Shown += async (s,e) => {
                try { await Run(form); result = 0; }
                catch (Exception error) {
                    Console.Error.WriteLine("Failed at " + stage + " (" + error.GetType().Name + ")");
                } finally {
                    if (pending != null) pending.Complete();
                    form.Close();
                }
            };
            int pid = 0;
            form.FormClosing += (s,e) => {
                if (browser != null) pid = (int)browser.BrowserProcessId;
            };
            Application.Run(form);
            if (pid != 0) {
                try { using (var process = Process.GetProcessById(pid)) process.WaitForExit(10000); }
                catch (ArgumentException) { }
            }
            return result;
        }
    }
}
