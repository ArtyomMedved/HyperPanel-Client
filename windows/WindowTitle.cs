using System;
using System.Text.RegularExpressions;

// Track only the latest top-level navigation. A cancelled older load can finish later.
internal sealed class WindowTitle {
    internal const string Default="HyperPanel";
    ulong? pending;
    internal string Value {get; private set;}

    internal WindowTitle(){Begin(null);}
    internal static bool Host(string name){
        return name.Length<=253 && Regex.IsMatch(name,@"\A(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.){2,}ts\.net\z");
    }
    internal static bool Panel(string source,out Uri uri){
        return Uri.TryCreate(source,UriKind.Absolute,out uri) && uri.Scheme=="https" &&
            uri.IsDefaultPort && uri.UserInfo=="" && Host(uri.Host);
    }
    internal void Begin(ulong? id){
        pending=id;
        Value=Default;
    }
    internal void Complete(ulong id,bool success,int status,string source,string server){
        if(pending!=id)return;
        pending=null;
        Uri uri;
        if(success && ((status>=200 && status<300) || status==304) &&
            Panel(source,out uri) && uri.Host==server)
            Value=Default+" — "+uri.Host;
    }
}
