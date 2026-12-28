use std::{fs, io, os::unix::fs::DirBuilderExt, os::unix::fs::PermissionsExt, process::Command};
use uuid::Uuid;

pub fn target(path: &str, nonce: &str) -> Option<(Uuid, String)> {
    let (id, login) = path
        .strip_prefix("/_mac/ssh/")?
        .strip_prefix(nonce)?
        .strip_prefix('/')?
        .split_once('/')?;
    let vm = Uuid::parse_str(id).ok()?;
    if vm.to_string() != id
        || login.len() > 48
        || !login.starts_with(|c: char| c.is_ascii_alphabetic() || c == '_')
        || !login
            .bytes()
            .all(|c| c.is_ascii_alphanumeric() || b"_.-".contains(&c))
    {
        return None;
    }
    Some((vm, login.to_owned()))
}

fn script(vm: Uuid, login: &str, dir: &str, host: &str) -> String {
    format!(
        r#"#!/bin/sh
set -eu
trap '/bin/rm -f {dir}/relay.rb {dir}/HyperPanel.command && /bin/rmdir {dir}' EXIT
echo 'HyperPanel · SSH · {login} · {vm}'
/usr/bin/ssh -o 'ProxyCommand=/usr/bin/ruby {dir}/relay.rb {host} {vm}' -o HostKeyAlias=hyperpanel-{vm} {login}@{host}
"#
    )
}

pub fn launch(path: &str, nonce: &str, host: &str) -> io::Result<()> {
    if !super::valid_host(host) {
        return Err(io::ErrorKind::InvalidInput.into());
    }
    let (vm, login) = target(path, nonce).ok_or(io::ErrorKind::InvalidInput)?;
    let dir = format!("/private/tmp/hyperpanel-{}", Uuid::new_v4());
    fs::DirBuilder::new().mode(0o700).create(&dir)?;
    let result = (|| {
        let file = format!("{dir}/HyperPanel.command");
        fs::write(
            format!("{dir}/relay.rb"),
            include_bytes!("../hyperpanel-ssh.rb"),
        )?;
        fs::write(&file, script(vm, &login, &dir, host))?;
        fs::set_permissions(&file, fs::Permissions::from_mode(0o700))?;
        if !Command::new("/usr/bin/open")
            .args(["-b", "com.apple.Terminal", &file])
            .status()?
            .success()
        {
            return Err(io::Error::other("Terminal"));
        }
        Ok(())
    })();
    if result.is_err() {
        let _ = fs::remove_dir_all(dir);
    }
    result
}

#[test]
fn only_vm_and_login() {
    let id = Uuid::new_v4();
    let prefix = format!("/_mac/ssh/token/{id}");
    for login in [
        "",
        "-o",
        "a b",
        "a;id",
        "a%20",
        "user/name",
        "a$(id)",
        "a\n",
        "guest@host",
    ] {
        assert!(target(&format!("{prefix}/{login}"), "token").is_none());
    }
    assert!(target(&format!("{prefix}/guest"), "other").is_none());
    assert!(target("/_mac/ssh/token/bad/guest", "token").is_none());
    let (vm, user) = target(&format!("{prefix}/Guest_1"), "token").unwrap();
    let host = "server.example.ts.net";
    let cmd = script(vm, &user, "/private/tmp/example", host);
    assert!(cmd.contains(&format!(
        "relay.rb {host} {id}' -o HostKeyAlias=hyperpanel-{id} Guest_1@{host}"
    )));
    assert!(!cmd.contains("Downloads"));
    assert!(Command::new("/bin/sh")
        .args(["-n", "-c", &cmd])
        .status()
        .unwrap()
        .success());
}
