# Проверка подсказок SSH

Из каталога `tests` с Node.js 24 выполните

```sh
npm ci --ignore-scripts
npx --no-install playwright install chromium webkit
npm test
```

В Linux для установки системных зависимостей добавьте `--with-deps` после `install`.

Тест подставляет локальную разметку и имитирует ответы оболочки. Он проверяет восемь состояний в Chromium и WebKit. Сервер HyperPanel и SSH не запускаются. Ошибка проверки завершает команду с ненулевым кодом.
