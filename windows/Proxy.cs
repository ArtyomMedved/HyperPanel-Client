// ProxyCommand helper. SSH owns stdin/stdout, so prompt in a separate dialog.
using System;
using System.IO;
using System.Net.Sockets;
using System.Net.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Threading.Tasks;
class Proxy {
    static string Prompt(string host){
        Application.EnableVisualStyles();
        using(var form=new Form{Text="HyperPanel • SSH",Width=470,Height=185,StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
            var password=new TextBox{Top=57,Left=18,Width=412,UseSystemPasswordChar=true,MaxLength=128};
            var button=new Button{Text="Подключиться",Left=273,Top=93,Width=157,Height=34,DialogResult=DialogResult.OK};
            form.Controls.Add(new Label{Text="Пароль HyperPanel для "+host,Left=18,Top=13,Width=412,Height=42});
            form.Controls.Add(password);form.Controls.Add(button);form.AcceptButton=button;
            return form.ShowDialog()==DialogResult.OK?password.Text:"";
        }
    }
    [STAThread] static int Main(string[] args){
        Guid vm;
        if(args.Length!=2||args[0].Length>253||!Regex.IsMatch(args[0],@"\A(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.){2,}ts\.net\z")||!Guid.TryParseExact(args[1],"D",out vm))return 1;
        string host=args[0];
        try{
            using(var tcp=new TcpClient()){
                if(!tcp.ConnectAsync(host,443).Wait(10000))throw new TimeoutException();
                using(var tls=new SslStream(tcp.GetStream())){
                    tls.ReadTimeout=tls.WriteTimeout=12000;
                    tls.AuthenticateAsClient(host);
                    string password=Prompt(host);
                    if(password.Length==0)return 1;
                    string auth=Convert.ToBase64String(Encoding.UTF8.GetBytes("hyperpanel:"+password));
                    byte[] req=Encoding.ASCII.GetBytes("GET /ssh/"+vm+" HTTP/1.1\r\nHost: "+host+"\r\nConnection: Upgrade\r\nUpgrade: hyperpanel-ssh\r\nAuthorization: Basic "+auth+"\r\n\r\n");
                    tls.Write(req,0,req.Length);
                    var head=new StringBuilder();
                    while(head.Length<16384){
                        int c=tls.ReadByte();
                        if(c<0)throw new EndOfStreamException();
                        head.Append((char)c);
                        if(c==10&&head.ToString().EndsWith("\r\n\r\n"))break;
                    }
                    string header=head.ToString();
                    if(!header.EndsWith("\r\n\r\n")||!header.StartsWith("HTTP/1.1 101 ")||header.IndexOf("\r\nUpgrade: hyperpanel-ssh\r\n",StringComparison.OrdinalIgnoreCase)<0)
                        throw new IOException("Сервер отклонил SSH. Проверьте пароль и доступ к ВМ.");
                    tls.ReadTimeout=tls.WriteTimeout=-1;
                    Task.Run(()=>{try{Console.OpenStandardInput().CopyTo(tls);}finally{tcp.Close();}});
                    tls.CopyTo(Console.OpenStandardOutput());
                }
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine("HyperPanel SSH: "+e.Message);return 1;}
    }
}
