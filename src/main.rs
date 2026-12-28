#![cfg_attr(not(debug_assertions), windows_subsystem = "windows")]

#[cfg(target_os = "macos")]
mod ssh;

use tauri::{
    menu::{MenuBuilder, MenuItemBuilder, SubmenuBuilder},
    webview::NewWindowResponse,
    Manager, WebviewUrl, WebviewWindowBuilder,
};

use std::sync::Mutex;
static SERVER: Mutex<Option<String>> = Mutex::new(None);
fn valid_host(host: &str) -> bool {
    host.len() <= 253
        && host.ends_with(".ts.net")
        && host.split('.').count() >= 4
        && host.split('.').all(|label| {
            !label.is_empty()
                && label.len() <= 63
                && !label.starts_with('-')
                && !label.ends_with('-')
                && label
                    .bytes()
                    .all(|c| c.is_ascii_lowercase() || c.is_ascii_digit() || c == b'-')
        })
}
#[cfg(target_os = "windows")]
const LAUNCHER: &str = "http://tauri.localhost/";
#[cfg(not(target_os = "windows"))]
const LAUNCHER: &str = "tauri://localhost/";
const SECTIONS: &[(&str, &str, &str)] = &[
    ("overview", "Обзор хоста", "/"),
    ("desktop", "Рабочий стол сервера", "/host-desktop"),
    ("history", "История нагрузки", "/history"),
    ("machines", "Виртуальные машины", "/vms"),
    ("connections", "Доступ SSH / RDP", "/connections"),
    ("storage", "Хранилище и ISO", "/storage"),
    ("network", "Виртуальная сеть", "/network"),
    ("archives", "Копии и шаблоны", "/archives"),
    ("activity", "Журнал операций", "/activity"),
];

fn route(path: &str) -> Result<tauri::Url, Box<dyn std::error::Error>> {
    let host = SERVER
        .lock()
        .unwrap()
        .clone()
        .ok_or("Сначала подключись к серверу")?;
    Ok(format!("https://{host}{path}").parse()?)
}

fn allowed(url: &tauri::Url) -> bool {
    if url.username().is_empty()
        && url.password().is_none()
        && url.port().is_none()
        && url.query().is_none()
        && matches!(url.path(), "" | "/" | "/index.html")
        && matches!(
            (url.scheme(), url.host_str()),
            ("tauri", Some("localhost")) | ("http", Some("tauri.localhost"))
        )
    {
        return true;
    }
    let Some(host) = url.host_str() else {
        return false;
    };
    if url.scheme() != "https"
        || url.port_or_known_default() != Some(443)
        || !url.username().is_empty()
        || url.password().is_some()
        || !valid_host(host)
    {
        return false;
    }
    let mut selected = SERVER.lock().unwrap();
    if selected.is_none() && url.path() == "/desktop/login" && url.query().is_none() {
        *selected = Some(host.to_owned());
    }
    selected.as_deref() == Some(host)
}

fn desktop_script(nonce: &str) -> String {
    format!(
        "if (window.top === window && location.protocol === 'https:' && location.hostname.endsWith('.ts.net')) {{
           const terminalNonce = {nonce:?};
           const loginCSS = {:?};
           const panelCSS = {:?};
           {}
        }}",
        include_str!("../ui/screen.css"),
        include_str!("desktop.css"),
        include_str!("desktop.js")
    )
}

fn main() {
    tauri::Builder::default()
        .setup(|app| {
            let mut navigation = SubmenuBuilder::new(app, "Разделы");
            for &(id, label, _) in SECTIONS {
                navigation = navigation.text(id, label);
            }
            let reload = MenuItemBuilder::with_id("reload", "Обновить")
                .accelerator("CmdOrCtrl+R")
                .build(app)?;
            let navigation = navigation
                .separator()
                .item(&reload)
                .text("reconnect", "Сменить сервер")
                .build()?;
            let application = SubmenuBuilder::new(app, "HyperPanel").quit().build()?;
            let menu = MenuBuilder::new(app).item(&application);
            #[cfg(target_os = "macos")]
            let menu = {
                let edit = SubmenuBuilder::new(app, "Правка")
                    .undo_with_text("Отменить")
                    .redo_with_text("Повторить")
                    .separator()
                    .cut_with_text("Вырезать")
                    .copy_with_text("Скопировать")
                    .paste_with_text("Вставить")
                    .select_all_with_text("Выделить всё")
                    .build()?;
                menu.item(&edit)
            };
            let menu = menu.item(&navigation).build()?;
            app.set_menu(menu)?;
            let nonce = if cfg!(target_os="macos"){uuid::Uuid::new_v4().to_string()}else{String::new()};
            #[cfg(target_os="macos")]
            let handle = app.handle().clone();
            WebviewWindowBuilder::new(app, "main", WebviewUrl::App("index.html".into()))
                .title("HyperPanel")
                .inner_size(1160.0, 760.0)
                .min_inner_size(400.0, 420.0)
                .center()
                .background_color(tauri::window::Color(9, 15, 24, 255))
                .initialization_script(desktop_script(&nonce))
                 .on_navigation(move |url|{
                    #[cfg(target_os="macos")]
                    if url.path().starts_with("/_mac/ssh/") {
                        if allowed(url) && ssh::target(url.path(),&nonce).is_some(){
                            let path=url.path().to_owned(); let host=url.host_str().unwrap().to_owned();
                            let token=nonce.clone();
                            let app=handle.clone();
                            std::thread::spawn(move || {
                                let ok=ssh::launch(&path,&token,&host).is_ok();
                                if let Some(window)=app.get_webview_window("main"){
                                    let _=window.eval(format!("window.dispatchEvent(new CustomEvent('hp-terminal',{{detail:{ok}}}))"));
                                }
                            });
                        }
                        return false;
                    }
                    allowed(url)
                })
                .on_new_window(|_, _| NewWindowResponse::Deny)
                .build()?;
            Ok(())
        })
        .on_menu_event(|app, event| {
            let Some(window) = app.get_webview_window("main") else {
                return;
            };
            let id = event.id().as_ref();
            // Reloading a failed login POST can silently resubmit the password.
            let on_login = window.url().is_ok_and(|url| url.path() == "/desktop/login");
            let result = if id == "reload" && on_login {
                let Ok(url) = route("/desktop/login") else {
                    return;
                };
                window.navigate(url)
            } else if id == "reload" {
                window.reload()
            } else if id == "reconnect" {
                *SERVER.lock().unwrap()=None;
                let Ok(url) = LAUNCHER.parse() else {
                    return;
                };
                window.navigate(url)
            } else if let Some(&(_, _, path)) = SECTIONS.iter().find(|&&(key, _, _)| key == id) {
                let Ok(url) = route(path) else {
                    return;
                };
                window.navigate(url)
            } else {
                return;
            };
            if let Err(error) = result {
                eprintln!("Не удалось открыть раздел HyperPanel: {error}");
            }
        })
        .run(tauri::generate_context!())
        .expect("Не удалось запустить HyperPanel");
}

#[test]
fn desktop_routes() {
    assert!(allowed(&LAUNCHER.parse().unwrap()));
    assert!(allowed(
        &"https://server.example.ts.net/desktop/login"
            .parse()
            .unwrap()
    ));
    assert!(!allowed(
        &"https://other.example.ts.net/desktop/login"
            .parse()
            .unwrap()
    ));
    assert!(!valid_host("bad;host.example.ts.net"));
    for &(_, _, path) in SECTIONS {
        assert!(allowed(&route(path).unwrap()));
    }
    assert!(allowed(&route("/console?id=demo").unwrap()));
    assert!(!allowed(&"https://example.org/".parse().unwrap()));
    assert!(!allowed(&"http://server.example.ts.net/".parse().unwrap()));
}

#[test]
fn launcher_only_accepts_local_entry_pages() {
    for path in ["index.html", ""] {
        assert!(allowed(&format!("{LAUNCHER}{path}").parse().unwrap()));
    }
    for path in ["other", "?next=external"] {
        assert!(!allowed(&format!("{LAUNCHER}{path}").parse().unwrap()));
    }
}

#[test]
fn menu_paths_are_unique_and_include_desktop() {
    let mut paths = std::collections::HashSet::new();
    assert!(allowed(
        &"https://server.example.ts.net/desktop/login"
            .parse()
            .unwrap()
    ));
    assert!(!allowed(
        &"https://other.example.ts.net/desktop/login"
            .parse()
            .unwrap()
    ));
    assert!(!valid_host("bad;host.example.ts.net"));
    for &(_, _, path) in SECTIONS {
        assert!(paths.insert(path));
    }
    assert!(paths.contains("/host-desktop"));
}
