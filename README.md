![HyperPanel Client · macOS](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/apple.png)

<p align="center"><a href="https://artyommedved.github.io/HyperPanel/"><b>Документация</b></a>　·　<a href="https://artyommedved.github.io/HyperPanel/#trust">Проверить файл</a>　·　<a href="https://artyommedved.github.io/HyperPanel/#faq">Помощь</a>　·　<a href="https://artyommedved.github.io/HyperPanel/#activity">История звёзд ↗</a></p>

<p align="center"><a href="https://github.com/ArtyomMedved/HyperPanel-Client/commits/main"><img alt="Последний коммит" src="https://img.shields.io/github/last-commit/ArtyomMedved/HyperPanel-Client?style=flat-square&color=75e5ce&label=commit"></a> <a href="https://github.com/ArtyomMedved/HyperPanel-Client/stargazers"><img alt="Звёзды GitHub" src="https://img.shields.io/github/stars/ArtyomMedved/HyperPanel-Client?style=flat-square&color=ffd08b&label=stars"></a> <a href="https://github.com/ArtyomMedved/HyperPanel-Client/issues"><img alt="Открытые вопросы" src="https://img.shields.io/github/issues/ArtyomMedved/HyperPanel-Client?style=flat-square&color=8ab8fc&label=issues"></a></p>

[← HyperPanel](https://github.com/ArtyomMedved/HyperPanel)　 /　 [Сервер для Windows →](https://github.com/ArtyomMedved/HyperPanel-Server)

Управляйте компьютером с Hyper-V с Mac. В одном окне доступны состояние хоста, виртуальные машины, консоль и подключение по SSH.

<a href="https://github.com/ArtyomMedved/HyperPanel-Client/releases/download/v0.3.0-beta.1/HyperPanel-Client-0.3.0-beta.1-macOS-arm64.zip"><img width="55%" src="https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/download-mac.png" alt="Скачать клиент macOS"></a>

**0.3.0-beta.1**　[SHA-256](https://github.com/ArtyomMedved/HyperPanel-Client/releases/download/v0.3.0-beta.1/HyperPanel-Client-0.3.0-beta.1-macOS-arm64.zip.sha256) · [Релизы](https://github.com/ArtyomMedved/HyperPanel-Client/releases) · [Код приложения](src/)

> Для Mac с чипом Apple. Локальная подпись без нотариализации Apple. [Проверьте архив до установки](https://artyommedved.github.io/HyperPanel/#trust).

## Первый запуск

1. Настройте [сервер на Windows](https://artyommedved.github.io/HyperPanel/#windows). На Mac войдите в [Tailscale](https://tailscale.com/download/mac) под тем же аккаунтом.
2. Распакуйте ZIP и перенесите HyperPanel в «Программы».
3. Введите адрес из мастера Windows, нажмите **Подключиться** и введите пароль панели. Приложение запомнит адрес. Для смены выберите «Разделы → Сменить сервер».

![Экран подключения к серверу](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/start.png)

## Подключение по SSH

Откройте карточку ВМ и введите имя пользователя гостевой ОС с учётом регистра. Кнопка подключения откроет Terminal. Первый пароль откроет туннель HyperPanel. Затем сверьте отпечаток ключа и войдите в гостевую систему. Для подключения нужны OpenSSH и /usr/bin/ruby.

[Создать первую ВМ](https://artyommedved.github.io/HyperPanel/#vm) · [Сообщить об ошибке](https://github.com/ArtyomMedved/HyperPanel-Client/issues/new)

<details>
<summary>Сборка клиента из исходников</summary>

На Mac с Xcode Command Line Tools, Rust и Tauri CLI 2 выполните

```sh
cargo test --locked
cargo clippy --locked --all-targets -- -D warnings
CARGO_TARGET_AARCH64_APPLE_DARWIN_RUSTFLAGS="--remap-path-prefix=$HOME=/build" cargo tauri build --bundles app
codesign --force --sign - target/release/bundle/macos/HyperPanel.app
codesign --verify --deep --strict target/release/bundle/macos/HyperPanel.app
```

Сборка появится в target/release/bundle/macos. Основной интерфейс загружается с выбранного сервера. За стартовый экран отвечает ui, за интеграцию macOS — src.

</details>

Бета доступна для скачивания, установки, использования и тестирования. [Сторонние компоненты](THIRD-PARTY.txt)
