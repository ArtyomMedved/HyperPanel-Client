# HyperPanel Client · macOS
Управление Hyper-V с Mac через собственный [HyperPanel Server](https://github.com/ArtyomMedved/HyperPanel-Server). В приложении доступны мониторинг хоста, консоль ВМ, SSH и рабочий стол при включённом агенте.

## Первый запуск
1. Настрой сервер и войди в Tailscale на Mac под той же учётной записью владельца.
2. Скачай ZIP для Apple Silicon и файл SHA256 из [Releases](https://github.com/ArtyomMedved/HyperPanel-Client/releases). В папке загрузки выполни `shasum -a 256 -c HyperPanel-Client-0.3.0-beta.1-macOS-arm64.zip.sha256`. При несовпадении прекрати установку.
3. Распакуй ZIP и перенеси HyperPanel.app в «Программы». Подпись локальная, нотариализации Apple нет. macOS может заблокировать запуск. Для доверенной копии после проверки используй разрешение для конкретного приложения в настройках конфиденциальности и безопасности.
4. Введи полное DNS-имя своего сервера вида `node.example.ts.net` и пароль панели. Адрес запоминается локально. Выбрать другой хост можно через «Разделы → Сменить сервер».

Для SSH укажи точное имя пользователя гостевой ОС с учётом регистра. Кнопка подключения открывает Terminal. Нужны /usr/bin/ruby и OpenSSH. Сначала введи пароль панели для туннеля, затем пройди авторизацию в гостевой ОС. Сверь отпечаток сервера при первом подключении.

## Разработка
На Mac с Xcode Command Line Tools, Rust и Tauri CLI 2 выполни

```sh
cargo test --locked
cargo clippy --locked --all-targets -- -D warnings
CARGO_TARGET_AARCH64_APPLE_DARWIN_RUSTFLAGS="--remap-path-prefix=$HOME=/build" cargo tauri build --bundles app
codesign --force --sign - target/release/bundle/macos/HyperPanel.app
codesign --verify --deep --strict target/release/bundle/macos/HyperPanel.app
```

Сборка появится в target/release/bundle/macos. Основной интерфейс загружается с выбранного сервера. За стартовый экран отвечает ui, за интеграцию macOS — src.

## Версии
Ветка develop предназначена для изменений, main — для выпусков. Для новой версии обнови номер и инструкции, прогони тесты, перенеси изменения в main и поставь тег вида v0.3.0-beta.1. Публикуй ZIP с контрольной суммой SHA-256 как GitHub Pre-release. Сообщения об ошибках принимаются через Issues без паролей, адресов и личных данных.

Бета доступна для скачивания, установки, использования и тестирования. Условия сторонних компонентов перечислены в THIRD-PARTY.txt.
