using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("HyperPanel Client")]
[assembly: AssemblyVersion("0.3.0.2")]
[assembly: AssemblyInformationalVersion("0.3.0-beta.2")]
class Client : Form {
    const string Home="https://launcher.hyperpanel.invalid/index.html";
    readonly WebView2 view=new WebView2();
    readonly string nonce=Guid.NewGuid().ToString("N");
    string server;
    readonly Timer loginTimer=new Timer{Interval=9000};
    readonly Panel loginStatus=new Panel{Dock=DockStyle.Fill,Visible=false};
    readonly Label loginMessage=new Label{Dock=DockStyle.Top,Height=130,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.White};
    readonly Button retryLogin=new Button{Name="RetryLogin",Text="Повторить",Width=180,Height=42,UseVisualStyleBackColor=true};
    ulong? loginNavigation;
    static readonly string root=AppDomain.CurrentDomain.BaseDirectory;
    static readonly string profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HyperPanelClient","WebView2");
    readonly bool smoke;
    public Client(bool test){
        smoke=test;
        Text="HyperPanel"; StartPosition=FormStartPosition.CenterScreen;
        AutoScaleMode=AutoScaleMode.Dpi; AutoScaleDimensions=new SizeF(96,96);
        ClientSize=new Size(1160,760);MinimumSize=new Size(420,490);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=Color.FromArgb(9,15,24);
        view.DefaultBackgroundColor=BackColor;view.Dock=DockStyle.Fill;
        var menu=new MenuStrip();
        var sections=new ToolStripMenuItem("Разделы");
        string[] labels={"Обзор хоста","Рабочий стол","Виртуальные машины","Доступ SSH / RDP","Хранилище","Виртуальная сеть","История нагрузки","Журнал операций"};
        string[] paths={"/","/host-desktop","/vms","/connections","/storage","/network","/history","/activity"};
        for(int i=0;i<paths.Length;i++){
            string path=paths[i];
            sections.DropDownItems.Add(labels[i],null,(s,e)=>{if(server!=null && !loginStatus.Visible)view.CoreWebView2.Navigate("https://"+server+path);});
        }
        sections.DropDownItems.Add(new ToolStripSeparator());
        sections.DropDownItems.Add("Обновить",null,(s,e)=>{RefreshPage();});
        sections.DropDownItems.Add("Сменить сервер",null,(s,e)=>{if(view.CoreWebView2!=null){EndLoginRefresh();server=null;view.CoreWebView2.Navigate(Home);}});
        menu.Items.Add(sections); MainMenuStrip=menu;
        loginStatus.Controls.Add(loginMessage);
        loginStatus.Controls.Add(retryLogin);
        loginStatus.Resize+=(s,e)=>retryLogin.Location=new Point((loginStatus.Width-retryLogin.Width)/2,loginMessage.Bottom);
        retryLogin.Click+=(s,e)=>RefreshPage();
        loginTimer.Tick+=(s,e)=>{
            LoginUnavailable();
            view.CoreWebView2.Stop();
        };
        FormClosed+=(s,e)=>loginTimer.Dispose();
        Controls.Add(loginStatus);Controls.Add(view);Controls.Add(menu);
        Shown+=Open;
    }
    void RefreshPage(){
        var browser=view.CoreWebView2;
        if(browser==null || loginTimer.Enabled)return;
        string login="https://"+server+"/desktop/login";
        Uri current;
        if(server==null || (!loginStatus.Visible && (!Uri.TryCreate(browser.Source,UriKind.Absolute,out current) ||
            current.GetLeftPart(UriPartial.Path)!=login))){
            view.Reload();
            return;
        }
        // Reload can resubmit the previous POST. Always request an empty login form.
        loginNavigation=null;
        loginMessage.Text="Проверяем связь с "+server+"…";
        retryLogin.Visible=false;
        view.Visible=false;
        loginStatus.Visible=true;
        loginTimer.Start();
        try{
            var request=browser.Environment.CreateWebResourceRequest(login,"GET",null,
                "Cache-Control: no-cache, no-store\r\nPragma: no-cache");
            browser.NavigateWithWebResourceRequest(request);
        }catch(Exception){LoginUnavailable();}
    }
    void LoginUnavailable(){
        loginTimer.Stop();
        loginNavigation=null;
        loginMessage.Text="Не удалось загрузить форму входа с "+server+".\nПроверьте сеть и Tailscale. Повтор не отправит пароль.";
        retryLogin.Visible=true;
        retryLogin.Focus();
    }
    void EndLoginRefresh(){
        loginTimer.Stop();
        loginNavigation=null;
        loginStatus.Visible=false;
        view.Visible=true;
    }
    async void Open(object sender,EventArgs e){
        try{
            var env=await CoreWebView2Environment.CreateAsync(null,smoke?Path.Combine(root,"TestProfile"):profile);
            await view.EnsureCoreWebView2Async(env);
            var browser=view.CoreWebView2;
            browser.Settings.IsPasswordAutosaveEnabled=false;
            browser.Settings.IsGeneralAutofillEnabled=false;
            browser.Settings.AreHostObjectsAllowed=false;
            browser.Settings.IsWebMessageEnabled=false;
            browser.Settings.IsStatusBarEnabled=false;
            browser.SetVirtualHostNameToFolderMapping("launcher.hyperpanel.invalid",Path.Combine(root,"ui"),CoreWebView2HostResourceAccessKind.Deny);
            browser.NewWindowRequested+=(s,a)=>a.Handled=true;
            browser.NavigationStarting+=Navigate;
            browser.NavigationCompleted+=(s,a)=>{
                if(!loginTimer.Enabled || loginNavigation!=a.NavigationId)return;
                if(a.IsSuccess && a.HttpStatusCode==200)EndLoginRefresh();
                else LoginUnavailable();
            };
            using(var script=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("desktop.js")))
                await browser.AddScriptToExecuteOnDocumentCreatedAsync(script.ReadToEnd().Replace("HP_NONCE_VALUE",nonce));
            if(smoke)browser.NavigationCompleted+=async(s,a)=>{
                try{
                    string result=await browser.ExecuteScriptAsync("!!(document.querySelector('#server') && document.querySelector('form').onsubmit && getComputedStyle(document.body).backgroundColor !== 'rgba(0, 0, 0, 0)')");
                    Environment.ExitCode=a.IsSuccess && result=="true"?0:2;
                }catch{Environment.ExitCode=3;}
                Close();
            };
            browser.Navigate(Home);
        }catch(Exception error){
            if(!smoke)MessageBox.Show("Не удалось открыть приложение. Проверьте Microsoft Edge WebView2 Runtime.\n"+error.Message,"HyperPanel");
            Environment.ExitCode=1;Close();
        }
    }
    static bool Host(string name){
        return name.Length<=253 && Regex.IsMatch(name,@"\A(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.){2,}ts\.net\z");
    }
    static bool Target(string id,string login){
        Guid parsed;
        return Guid.TryParseExact(id,"D",out parsed)&&parsed.ToString()==id&&Regex.IsMatch(login,@"\A[A-Za-z_][A-Za-z0-9_.-]{0,47}\z");
    }
    static string MissingComponent(bool ssh,bool proxy){
        if(!ssh)return "missing-ssh";
        if(!proxy)return "missing-proxy";
        return null;
    }
    void Navigate(object s,CoreWebView2NavigationStartingEventArgs a){
        if(a.Uri==Home&&server==null)return;
        a.Cancel=true;
        Uri u;
        if(!Uri.TryCreate(a.Uri,UriKind.Absolute,out u)||u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo!=""||!Host(u.Host)||smoke)return;
        if(server==null && u.AbsolutePath=="/desktop/login" && u.Query=="" && !a.IsRedirected)server=u.Host;
        if(server!=u.Host)return;
        if(loginTimer.Enabled && !a.IsRedirected && u.AbsolutePath=="/desktop/login")
            loginNavigation=a.NavigationId;
        if(!u.AbsolutePath.StartsWith("/_mac/ssh/",StringComparison.Ordinal)){a.Cancel=false;return;}
        string[] parts=u.AbsolutePath.Split('/');
        if(parts.Length!=6||parts[3]!=nonce||!Target(parts[4],parts[5])||a.IsRedirected)return;
        var current=new Uri(view.CoreWebView2.Source);
        if(current.Host!=server||current.AbsolutePath!="/vm")return;
        string host=server;
        BeginInvoke((Action)(()=>{
            if(server!=host)return;
            string result="cancelled";
            try{
                var ssh=Path.Combine(Environment.SystemDirectory,"OpenSSH","ssh.exe");
                string missing=MissingComponent(File.Exists(ssh),File.Exists(Path.Combine(root,"HyperPanelProxy.exe")));
                if(missing!=null)result=missing;
                else if(MessageBox.Show(this,"Открыть SSH для "+parts[5]+" через "+host+"?","HyperPanel",MessageBoxButtons.YesNo)==DialogResult.Yes){
                    var args="-o \"ProxyCommand=HyperPanelProxy.exe "+host+" "+parts[4]+"\" -o HostKeyAlias=hyperpanel-"+parts[4]+" "+parts[5]+"@"+host;
                    using(var process=Process.Start(new ProcessStartInfo(ssh,args){WorkingDirectory=root,UseShellExecute=true})){
                        result=process==null?"failed":"started";
                    }
                }
            }catch(Exception err){result="failed";MessageBox.Show(err.Message,"SSH");}
            if(!view.IsDisposed && view.CoreWebView2!=null && server==host)
                view.CoreWebView2.ExecuteScriptAsync("window.dispatchEvent(new CustomEvent('hp-terminal',{detail:'"+result+"'}))");
        }));
    }
    [STAThread] static int Main(string[] args){
        if(args.Contains("--check"))return MissingComponent(true,true)==null &&
            MissingComponent(false,true)=="missing-ssh" && MissingComponent(true,false)=="missing-proxy" &&
            MissingComponent(false,false)=="missing-ssh" && Host("server.example.ts.net")&&!Host("bad.ts.net")&&!Host("server.example.ts.net.evil")&&Target(Guid.NewGuid().ToString(),"ubuntu")&&!Target(Guid.NewGuid().ToString(),"-o")?0:1;
        Application.EnableVisualStyles();
        bool test=args.Contains("--smoke");
        if(test)Environment.ExitCode=4;
        Application.Run(new Client(test));
        return Environment.ExitCode;
    }
}
