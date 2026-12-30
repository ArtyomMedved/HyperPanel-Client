"""Build the portable Windows x64 client with .NET Framework or Mono and a pinned WebView2 SDK."""
import hashlib,json,os,shutil,subprocess,sys,tempfile,urllib.request,zipfile
from pathlib import Path
os.chdir(Path(__file__).resolve().parents[1])
if '--test-window' in sys.argv and os.name!='nt':raise SystemExit('--test-window requires Windows')
version='1.0.4443.33'
sdk='https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/'+version+'/microsoft.web.webview2.'+version+'.nupkg'
digest='a570cb0767db31c525040c4f889aa32cedbd71ff92d5fc2e0e98b85f9530d44b'
dest=Path('dist')
dest.mkdir(exist_ok=True)
archive=dest/'HyperPanel-Client-0.3.0-beta.2-Windows-x64.zip'
with tempfile.TemporaryDirectory() as tmp:
    root=Path(tmp)/'HyperPanel'
    root.mkdir()
    pkg=Path(tmp)/'sdk.zip'
    if os.getenv('WEBVIEW2_SDK'):shutil.copyfile(os.environ['WEBVIEW2_SDK'],pkg)
    else:urllib.request.urlretrieve(sdk,pkg)
    if hashlib.sha256(pkg.read_bytes()).hexdigest()!=digest:raise ValueError('WebView2 SDK hash mismatch')
    libs=['Microsoft.Web.WebView2.'+s+'.dll' for s in ('Core','WinForms')]
    with zipfile.ZipFile(pkg) as z:
        for name in libs:(root/name).write_bytes(z.read('lib/net462/'+name))
        (root/'WebView2Loader.dll').write_bytes(z.read('build/native/x64/WebView2Loader.dll'))
        (root/'LICENSE-WebView2.txt').write_bytes(z.read('LICENSE.txt'))
    (root/'ui').mkdir()
    for name in ('index.html','screen.css','launcher.js'):shutil.copyfile('ui/'+name,root/'ui'/name)
    js=Path(tmp)/'desktop.js'
    js.write_text("""if (window.top===window && location.protocol==='https:' && location.hostname.endsWith('.ts.net')) {
    const terminalNonce='HP_NONCE_VALUE', loginCSS=%s, panelCSS=%s;
    %s
    }"""%(json.dumps(Path('ui/screen.css').read_text(encoding='utf-8')),json.dumps(Path('src/desktop.css').read_text(encoding='utf-8')),Path('src/desktop.js').read_text(encoding='utf-8')
        .replace('card.append(form,status,manual)','card.append(form,status)')
        .replace('В Терминале введи пароль HyperPanel','В окне HyperPanel введи пароль панели')
        .replace('Не удалось открыть Терминал. Используй команду ниже.','SSH не запущен. Проверьте клиент OpenSSH в Windows.')), encoding='utf-8')
    if os.name=='nt':
        compiler=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
        flags=[str(compiler),'-nologo','-codepage:65001']
    else:
        flags=['mcs','-sdk:4.8']
    flags+=['-platform:x64','-optimize+','-r:System.Drawing.dll','-r:System.Windows.Forms.dll','-win32icon:'+str(Path('icons/icon.ico'))]
    subprocess.run(flags+['-target:exe','-out:'+str(root/'HyperPanelProxy.exe'),Path('windows/Proxy.cs')],check=True)
    client=flags+['-r:'+str(root/name) for name in libs]+['-resource:'+str(js)+',desktop.js']
    sources=[Path('windows/Client.cs'),Path('windows/WindowTitle.cs')]
    subprocess.run(client+['-target:winexe','-out:'+str(root/'HyperPanel.exe')]+sources,check=True)
    runtime=[] if os.name=='nt' else ['mono']
    tests=Path(tmp)/'WindowTitleTests.exe'
    subprocess.run(flags+['-out:'+str(tests),Path('windows/WindowTitle.cs'),Path('windows/WindowTitleTests.cs')],check=True)
    subprocess.run(runtime+[tests],check=True,timeout=30)
    subprocess.run(runtime+[root/'HyperPanel.exe','--check'],check=True,timeout=30)
    with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as z:
        for file in sorted(root.rglob('*')):
            if file.is_file():z.write(file,file.relative_to(tmp))
    # Compile a separate test executable only after the release ZIP is closed.
    if '--test-window' in sys.argv:
        wpf=compiler.parent/'WPF'
        smoke=root/'WindowSmoke.exe'
        refs=['-r:'+str(wpf/(name+'.dll')) for name in ('UIAutomationClient','UIAutomationTypes','WindowsBase')]
        subprocess.run(client+refs+['-target:exe','-main:WindowSmoke','-out:'+str(smoke)]+sources+[Path('windows/WindowSmoke.cs')],check=True)
        subprocess.run([smoke],check=True,timeout=60)
checksum=hashlib.sha256(archive.read_bytes()).hexdigest()
Path(str(archive)+'.sha256').write_bytes((checksum+'  '+archive.name+'\n').encode('ascii'))
print(archive,checksum)
