// Compiled only for Windows CI. No test hooks or fixture hosts in the portable client.
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

partial class Client {
    async Task VerifyWindow(string expected){
        var handle=Handle;
        var name=await Task.Run(()=>AutomationElement.FromHandle(handle).Current.Name);
        if(Text!=expected || name!=expected)throw new Exception("Unexpected native or UI Automation window name");
    }

    async Task WaitForPage(Func<Task> navigate,string expected,int status){
        var browser=view.CoreWebView2;
        var next=new TaskCompletionSource<int>();
        EventHandler<CoreWebView2NavigationCompletedEventArgs> completed=(s,a)=>next.TrySetResult(a.HttpStatusCode);
        browser.NavigationCompleted+=completed;
        try{
            await navigate();
            int actual=await next.Task;
            await Task.Yield();
            if(status!=0 && actual!=status)throw new Exception("Expected HTTP "+status+", got "+actual);
            await VerifyWindow(expected);
        }finally{browser.NavigationCompleted-=completed;}
    }

    async Task RunWindowSmoke(){
        var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Path.GetTempPath(),"HyperPanel-"+Guid.NewGuid().ToString("N")));
        await view.EnsureCoreWebView2Async(env);
        var browser=view.CoreWebView2;
        ConfigureBrowser(browser);
        browser.AddWebResourceRequestedFilter("https://*.ts.net/*",CoreWebView2WebResourceContext.All);
        bool unavailable=false;
        browser.WebResourceRequested+=(s,a)=>{
            var uri=new Uri(a.Request.Uri);
            bool image=uri.AbsolutePath=="/desktop/ready.png";
            bool ok=image || (!unavailable && uri.AbsolutePath=="/desktop/login");
            string body=image?"<svg xmlns='http://www.w3.org/2000/svg' width='1' height='1'/>":"<title>Untrusted title</title>";
            string type=image?"image/svg+xml":"text/html";
            a.Response=env.CreateWebResourceResponse(new MemoryStream(Encoding.UTF8.GetBytes(body)),
                ok?200:503,ok?"OK":"Unavailable","Content-Type: "+type+"\r\nCache-Control: no-store");
        };
        await WaitForPage(()=>{browser.Navigate(Home);return Task.FromResult(0);},"HyperPanel",0);
        await WaitForPage(()=>browser.ExecuteScriptAsync(
            "document.querySelector('#server').value='one.example.ts.net'; document.querySelector('#retry').click()"),
            "HyperPanel — one.example.ts.net",200);
        unavailable=true;
        await WaitForPage(()=>{RefreshPage();return Task.FromResult(0);},"HyperPanel",503);
        if(view.Visible || !retryLogin.Visible)throw new Exception("Stale login remained visible");
        unavailable=false;
        await WaitForPage(()=>{SwitchServer();return Task.FromResult(0);},"HyperPanel",0);
        if(!view.Visible || loginStatus.Visible)throw new Exception("Server switch retained retry screen");
        await WaitForPage(async ()=>{
            view.Focus();
            await browser.ExecuteScriptAsync("document.querySelector('#server').value='two.example.ts.net'; document.querySelector('#server').focus()");
            await browser.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent",
                "{\"type\":\"keyDown\",\"key\":\"Enter\",\"code\":\"Enter\",\"windowsVirtualKeyCode\":13,\"text\":\"\\r\"}");
        },"HyperPanel — two.example.ts.net",200);
        await WaitForPage(()=>{browser.Navigate("https://two.example.ts.net/unavailable");return Task.FromResult(0);},"HyperPanel",503);
    }

    internal static int TestWindow(){
        Application.EnableVisualStyles();
        using(var form=new Client(false)){
            form.Shown-=form.Open;
            int result=1;
            form.Shown+=async (sender,args)=>{
                try{await form.RunWindowSmoke();result=0;}
                catch(Exception e){Console.Error.WriteLine(e);}
                finally{form.Close();}
            };
            Application.Run(form);
            return result;
        }
    }
}

static class WindowSmoke {
    [STAThread] static int Main(){return Client.TestWindow();}
}
