![HyperPanel Client](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/client-hero.png)

<p align="center"><a href="https://github.com/ArtyomMedved/HyperPanel">Все компоненты</a>　 /　 <a href="https://artyommedved.github.io/HyperPanel/">Инструкция</a>　 /　 <a href="https://artyommedved.github.io/HyperPanel/#trust">Проверить файл</a>　 /　 <a href="https://github.com/ArtyomMedved/HyperPanel-Client/releases">Релизы</a></p>

## Версия 0.3.0-beta.3

[Изменения](CHANGELOG.md). Перед распаковкой сверьте SHA-256 архива с контрольной суммой для вашей платформы.

## Выберите компьютер для подключения

Открывайте рабочий стол, запускайте виртуальные машины и проверяйте нагрузку удалённого ПК. Для работы нужен [HyperPanel Server на Windows](https://github.com/ArtyomMedved/HyperPanel-Server) и один аккаунт Tailscale на обоих устройствах.

<a href="https://github.com/ArtyomMedved/HyperPanel-Client/releases/download/v0.3.0-beta.3/HyperPanel-Client-0.3.0-beta.3-Windows-x64.zip"><img width="49%" src="https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/pc-zip.png" alt="Клиент Windows"></a> <a href="https://github.com/ArtyomMedved/HyperPanel-Client/releases/download/v0.3.0-beta.3/HyperPanel-Client-0.3.0-beta.3-macOS-arm64.zip"><img width="49%" src="https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/apple-zip.png" alt="Клиент macOS"></a>

| Платформа | Скачать | Проверить |
| --- | --- | --- |
| Windows 11 x64 | [β 3 · ZIP · без установки](https://github.com/ArtyomMedved/HyperPanel-Client/releases/download/v0.3.0-beta.3/HyperPanel-Client-0.3.0-beta.3-Windows-x64.zip) | [SHA-256](https://github.com/ArtyomMedved/HyperPanel-Client/releases/download/v0.3.0-beta.3/HyperPanel-Client-0.3.0-beta.3-Windows-x64.zip.sha256) |
| macOS · Apple Silicon | [β 3 · ZIP · приложение](https://github.com/ArtyomMedved/HyperPanel-Client/releases/download/v0.3.0-beta.3/HyperPanel-Client-0.3.0-beta.3-macOS-arm64.zip) | [SHA-256](https://github.com/ArtyomMedved/HyperPanel-Client/releases/download/v0.3.0-beta.3/HyperPanel-Client-0.3.0-beta.3-macOS-arm64.zip.sha256) |

## От адреса сервера до консоли

![Обзор хоста, меню ВМ и выбор ресурсов в HyperPanel beta.3 на демонстрационных данных](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/tour.gif)

**Windows**　Распакуйте ZIP целиком и запустите **HyperPanel.exe** из папки HyperPanel. Сохраните рядом все DLL, папку ui и помощник SSH. Нужны .NET Framework 4.8 и [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). Для запуска клиента права администратора не нужны.

**macOS**　Распакуйте ZIP и перенесите **HyperPanel.app** в «Программы».

Войдите в Tailscale под тем же аккаунтом, что и на сервере. Вставьте адрес из мастера, нажмите «Подключиться» и введите пароль панели. Чтобы подключиться к другому ПК, откройте **Разделы → Сменить сервер**.

> Windows-сборка без подписи издателя. В тестовой сборке Windows beta.3 проверены вход, видео и перетаскивание в WebView2. Проверка SSH с отдельной гостевой системой остаётся открытой. Сборка Mac с локальной подписью без нотариализации Apple. [Сверить файл с релизом](https://artyommedved.github.io/HyperPanel/#trust)

## Что можно делать

Откройте снимок в полном размере, чтобы рассмотреть графики или меню машины. Данные в примерах вымышлены.

| [Обзор хоста](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/host.png) | [Виртуальные машины](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/vms.png) |
| --- | --- |
| [![Графики процессора, памяти и видеокарты](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/host.png)](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/host.png) | [![Поиск и сортировка виртуальных машин](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/vms.png)](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/vms.png) |
| Проверяйте процессор, память и диски. | Управляйте питанием и открывайте консоль. |

[Адрес сервера на Mac](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/start.png)　·　[История нагрузки](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/history.png)　·　[Действия с ВМ](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/actions.png)　·　[Настройка ресурсов](https://raw.githubusercontent.com/ArtyomMedved/HyperPanel/main/media/resources.png)

## Подключение по SSH

Для SSH укажите имя пользователя гостевой ОС с учётом регистра. В Windows потребуется компонент «Клиент OpenSSH», на Mac — OpenSSH и системный Ruby. Сначала введите пароль HyperPanel для туннеля. Сверьте отпечаток ключа и войдите в гостевую систему.

### Если SSH на Mac не подключается

Кнопка «Подключиться по SSH» открывает Терминал: клиент сам создаёт временные `relay.rb` и `HyperPanel.command` в `/private/tmp/hyperpanel-…` и удаляет их после выхода. При ручном подключении из панели скопируйте команду `ssh` с `ProxyCommand` и держите скачанный `hyperpanel-ssh-v2.rb` в `~/Downloads` под этим именем.

- **Скрипт не найден.** `ruby: No such file or directory -- .../hyperpanel-ssh-v2.rb (LoadError)`, после чего `ssh` пишет `Connection closed by UNKNOWN port 65535` или `kex_exchange_identification`. Значит, нет `~/Downloads/hyperpanel-ssh-v2.rb`: скачайте его кнопкой «Скачать скрипт для Mac» в панели (или ссылкой `curl` из «Скопировать команду установки») и не переименовывайте. Для кнопки в клиенте помощник создаётся заново при каждом нажатии; если Терминал не открылся, проверьте `/usr/bin/ruby` и `/usr/bin/ssh`.
- **401 панели.** `HyperPanel SSH: HTTPS tunnel refused (401). Incorrect HyperPanel password.` — неверный пароль HyperPanel в приглашении `HyperPanel password:`. Это пароль панели сервера, а не гостевой ОС; ввод не отображается. Проверьте раскладку и регистр и повторите подключение. Отказ `403` означает, что SSH через HTTPS выключен для этой ВМ или нет доступа, `503` — ВМ выключена, SSH недоступен или заняты все туннели.
- **`Permission denied` гостевой ОС.** `Permission denied, please try again.` или `Permission denied (publickey,password).` — туннель до сервера уже открыт, но SSH-сервер гостевой ОС отклонил вход. Проверьте пароль и имя пользователя гостевой ОС, а также что в гостевой системе запущен SSH-сервер. В Ubuntu имя входа чувствительно к регистру: `guest`, `Guest` и `GUEST` — разные учётные записи. Сверьте точное имя командой `whoami` в консоли гостя и введите его с тем же регистром.

[Первая ВМ](https://artyommedved.github.io/HyperPanel/#vm)　·　[Помощь](https://artyommedved.github.io/HyperPanel/#faq)　·　[Сообщить об ошибке](https://github.com/ArtyomMedved/HyperPanel-Client/issues/new)

<details>
<summary>Сборка клиента из исходников</summary>

**Windows x64.** На Mac с Mono выполните `python3 windows/build.py`, на Windows с .NET Framework 4.8 и Python 3 выполните `py -3 windows/build.py`. Скрипт проверяет SHA-256 WebView2 SDK, собирает приложение и помощник SSH и создаёт ZIP в dist. В Windows аргумент `--smoke` загружает локальную форму с отдельным профилем TestProfile и завершает процесс.

В Windows-сборке beta.3 после успешного перехода по HTTPS заголовок окна показывает имя сервера. Перед вводом пароля сверьте его с адресом из мастера установки. При смене сервера или ошибке заголовок возвращается к «HyperPanel».

Для проверки на Windows выполните `py -3 windows/build.py --test-window`. Отдельное тестовое приложение открывает WebView2 с локальными ответами и сверяет заголовок и имя окна в UI Automation при отправке формы кнопкой и Enter, смене сервера и ошибке HTTP. Оно не входит в ZIP. Реальное подключение и сертификат сервера проверяются отдельно.

**macOS.**

На Mac с Xcode Command Line Tools, Rust на Apple Silicon выполните

```sh
cargo test --locked
cargo clippy --locked --all-targets -- -D warnings
cargo build --locked --release --features tauri/custom-protocol
bash tests/package-mac.sh
```

Архив и контрольная сумма появятся в dist. Основной интерфейс загружается с выбранного сервера. За стартовый экран отвечает ui, за интеграцию macOS — src.

</details>

Бета доступна для скачивания, установки, использования и тестирования. [Сторонние компоненты](THIRD-PARTY.txt)

<p align="center"><a href="https://github.com/ArtyomMedved/HyperPanel-Client/commits/main"><img alt="Последний коммит" src="https://img.shields.io/github/last-commit/ArtyomMedved/HyperPanel-Client?style=flat-square&color=75e5ce&label=commit"></a> <a href="https://github.com/ArtyomMedved/HyperPanel-Client/stargazers"><img alt="Звёзды GitHub" src="https://img.shields.io/github/stars/ArtyomMedved/HyperPanel-Client?style=flat-square&color=ffd08b&label=stars"></a> <a href="https://github.com/ArtyomMedved/HyperPanel-Client/issues"><img alt="Открытые вопросы" src="https://img.shields.io/github/issues/ArtyomMedved/HyperPanel-Client?style=flat-square&color=8ab8fc&label=issues"></a></p>

### Проверка входа Windows в WebView2

Windows CI после распаковки переносимого ZIP выполняет
`python tests/windows-flow.py <папка HyperPanel из временной распаковки> <папка HyperPanel-Server>`.
Используйте одноразовую копию и ревизию Server из `.github/workflows/checks.yml`.
Тест компилируется рядом с распакованным EXE, открывает его обычную форму
с отдельным профилем и перехватывает запросы WebView2 локально.
После получения ресурсов и сборки приложению не нужен доступ в сеть.

Проверяются маскировка пароля, отказ и повторная отправка формы, обзор,
два обновления CPU, сохранение последнего замера при HTTP 503,
восстановление связи, список двух ВМ, выход и повторный вход.
Ответы на POST заданы по порядку, содержимое полей не читается.
При ошибке или превышении лимита 150 секунд процесс завершается с ошибкой.
Проверка не охватывает реальную авторизацию, TLS, Tailscale или Hyper-V.

## Обновление формы входа в Windows

В сборке beta.3 команда **Разделы → Обновить** на форме входа загружает её заново. Пока идёт запрос, предыдущая форма скрыта. При ошибке или отсутствии ответа за 9 секунд проверьте сеть и Tailscale, затем нажмите **Повторить**. Пароль повторно не отправляется. Для другого адреса выберите **Разделы → Сменить сервер**.

Windows CI проверяет обновление и восстановление через WebView2 в распакованном клиенте. Ответы сервера в тесте имитируются, подключение к реальному хосту проверяется отдельно.

## Команда HyperPanel

- [ArtyomMedved](https://github.com/ArtyomMedved) — руководитель проекта, тестирование и оформление.
- [susan-martinez624](https://github.com/susan-martinez624) и [quartz-kestrel](https://github.com/quartz-kestrel) — разработчики.
