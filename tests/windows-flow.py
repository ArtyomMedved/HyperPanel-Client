"""Run only on Windows, against a temporary extraction of the portable client."""
import os
from pathlib import Path
import subprocess
import sys
import tempfile

tests = Path(__file__).resolve().parent
app, assets = (Path(arg).resolve() for arg in sys.argv[1:])
compiler = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
subprocess.run([
    compiler, "-nologo", "-codepage:65001", "-platform:x64", "-out:WindowsFlow.exe",
    "-r:System.Windows.Forms.dll", "-r:System.Drawing.dll",
    "-r:Microsoft.Web.WebView2.Core.dll", "-r:Microsoft.Web.WebView2.WinForms.dll",
    tests / "WindowsFlow.cs",
], cwd=app, check=True)

# Block DNS fallback, including browser background requests. No TLS exceptions.
with tempfile.TemporaryDirectory() as profile:
    env = dict(os.environ, WEBVIEW2_USER_DATA_FOLDER=profile,
               WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS='--disable-background-networking --host-resolver-rules="MAP * ~NOTFOUND"')
    subprocess.run([app / "WindowsFlow.exe", assets, tests / "flow-inventory.json"],
                   cwd=app, env=env, timeout=150, check=True)
