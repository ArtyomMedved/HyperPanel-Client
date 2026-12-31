"""Run against a disposable copy of the extracted Windows client, offline."""
import os
from pathlib import Path
import subprocess
import sys
import tempfile

app = Path(sys.argv[1]).resolve()
compiler = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
subprocess.run([
    compiler, "-nologo", "-codepage:65001", "-platform:x64", "-out:LoginRefresh.exe",
    "-r:System.Windows.Forms.dll", "-r:System.Drawing.dll",
    "-r:Microsoft.Web.WebView2.Core.dll", "-r:Microsoft.Web.WebView2.WinForms.dll",
    Path(__file__).resolve().with_name("LoginRefresh.cs"),
], cwd=app, check=True)

with tempfile.TemporaryDirectory() as profile:
    env = dict(os.environ, WEBVIEW2_USER_DATA_FOLDER=profile,
               WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS='--disable-background-networking --host-resolver-rules="MAP * ~NOTFOUND"')
    subprocess.run([app / "LoginRefresh.exe"], cwd=app, env=env, timeout=100, check=True)
