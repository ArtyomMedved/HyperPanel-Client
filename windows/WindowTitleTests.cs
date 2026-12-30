using System;

static class WindowTitleTests {
    const string A="one.example.ts.net", B="two.example.ts.net";
    static int checks;
    static void Check(WindowTitle title,string host=null){
        checks++;
        if(title.Value!=(host==null?"HyperPanel":"HyperPanel — "+host))
            throw new Exception("Unexpected title at check "+checks);
    }
    static void Main(){
        var title=new WindowTitle();
        title.Begin(1);
        Check(title);
        title.Complete(1,true,200,"https://"+A+"/desktop/login?test=1#fragment",A);
        Check(title,A);
        title.Begin(null);
        Check(title);
        title.Begin(2);
        title.Begin(3);
        title.Complete(2,true,200,"https://"+B+"/",B);
        Check(title);
        title.Complete(3,true,200,"https://"+B+"/",B);
        title.Complete(2,false,0,null,A);
        Check(title,B);
        title.Begin(4);
        title.Begin(null);
        title.Complete(4,true,200,"https://"+B+"/",B);
        Check(title);
        foreach(var url in new[]{null,"https://launcher.hyperpanel.invalid/index.html",
            "http://"+A,"https://user@"+A,"https://"+B,"https://"+A+":444","https://"+A+".invalid"}){
            title.Begin(5);
            title.Complete(5,true,200,url,A);
            Check(title);
        }
        foreach(int status in new[]{0,302,401,503}){
            title.Begin(6);
            title.Complete(6,true,status,"https://"+A,A);
            Check(title);
        }
        title.Begin(7);
        title.Complete(7,false,200,"https://"+A,A);
        Check(title);
        Console.WriteLine(checks+" window title checks passed");
    }
}
