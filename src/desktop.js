// Runs only in the top-level серверу document, before its deferred scripts.
window.__HYPERPANEL_DESKTOP__ = true
document.addEventListener('DOMContentLoaded', () => {
  const login = location.pathname === '/desktop/login' && document.querySelector('.screen form')
  const sidebar = document.querySelector('.shell .sidebar')
  const consoleView = document.querySelector('#display') && document.querySelector('.toolbar')
  if (!login && !sidebar && !consoleView) return

  // Keep the server styles as a fallback for older webviews.
  if (typeof CSSStyleSheet !== 'undefined' && CSSStyleSheet.prototype.replaceSync && document.adoptedStyleSheets) {
    const sheet = new CSSStyleSheet()
    sheet.replaceSync(login ? loginCSS : panelCSS)
    document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet]
  }
  if (login) {
    const hint = document.querySelector('.screen h1 + p:not(.error)')
    if (hint) hint.textContent = 'Введи логин и пароль HyperPanel для подключения к серверу.'
    return
  }

  if (consoleView) {
    document.body.classList.add('desktop-view')
    const telemetry = document.createElement('div')
    telemetry.className = 'telemetry'
    for (const id of ['fps','latency','inputMode','startup']) {
      const field = document.getElementById(id)
      if (field) telemetry.append(field)
    }
    consoleView.after(telemetry)
    return
  }
  if(location.pathname==='/') document.body.classList.add('host-overview')
  if(location.pathname==='/history') document.body.classList.add('host-history')
  const paths = {
    '/': 'M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z',
    '/history': 'M2 12h5l3-8 4 16 3-8h5',
    '/vms': 'M3 3h18v13H3z M12 16v5 M7 21h10',
    '/connections': 'M3 4h18v16H3z M7 9l3 3-3 3 M13 15h4',
    '/storage': 'M6 4h12l4 10v6H2v-6z M2 14h20 M16 17h2',
    '/network': 'M9 3h6v6H9z M3 16h6v5H3z M15 16h6v5h-6z M12 9v4 M6 16v-3h12v3',
    '/archives': 'M3 3h18v5H3z M5 8v13h14V8 M10 12h4',
    '/activity': 'M5 3h14v18H5z M9 8h6 M9 12h6 M9 16h3'
  }
  for (const link of sidebar.querySelectorAll('.nav a')) {
    const path = paths[link.pathname]
    if (!path) continue
    const ns = 'http://www.w3.org/2000/svg'
    const icon = document.createElementNS(ns, 'svg')
    icon.setAttribute('viewBox', '0 0 24 24')
    icon.setAttribute('aria-hidden', 'true')
    icon.setAttribute('width', '18')
    icon.setAttribute('height', '18')
    const line = document.createElementNS(ns, 'path')
    line.setAttribute('d', path)
    line.setAttribute('fill', 'none')
    line.setAttribute('stroke', 'currentColor')
    line.setAttribute('stroke-width', '1.65')
    line.setAttribute('stroke-linejoin', 'round')
    line.setAttribute('stroke-linecap', 'round')
    icon.append(line)
    link.prepend(icon)
  }
  const current = sidebar.querySelector('.nav [aria-current]')
  if (current) current.scrollIntoView({block:'nearest',inline:'nearest'})
}, {once:true})

// Enhance only the relay offered by серверу for this guest. Manual SSH remains available.
if (typeof terminalNonce === 'string' && terminalNonce && location.pathname === '/vm') {
  document.addEventListener('DOMContentLoaded', () => {
    const content = document.querySelector('#content')
    const vm = new URLSearchParams(location.search).get('id')?.toLowerCase()
    if (!content || !/^[a-f0-9]{8}-(?:[a-f0-9]{4}-){3}[a-f0-9]{12}$/.test(vm || '')) return
    const key = 'hp.ssh.login.' + vm
    const enhance = () => {
      for (const link of content.querySelectorAll('a[href="/downloads/hyperpanel-ssh-v2.rb"]')) {
        const card = link.closest('.item')
        if (!card || card.dataset.terminal) continue
        const row = card.querySelector('.row')
        const input = row?.querySelector('input')
        const label = input?.closest('label')
        if (!label || !row.querySelector('code')) continue
        card.dataset.terminal = 'true'
        const manual = document.createElement('details')
        const summary = document.createElement('summary')
        summary.textContent = 'Команда для ручного запуска'
        manual.append(summary, ...card.children)
        const form = document.createElement('form')
        form.className = 'ssh-terminal'
        const open = document.createElement('button')
        open.type = 'submit'
        open.className = 'primary'
        open.textContent = 'Подключиться по SSH'
        const status = document.createElement('p')
        status.className = 'muted'
        status.setAttribute('role','status')
        const hint = 'В Терминале введи пароль HyperPanel, затем пароль гостевой ОС, если SSH его запросит.'
        status.textContent = hint
        input.required = true
        input.autocapitalize = 'none'
        input.spellcheck = false
        input.placeholder = 'Логин в гостевой ОС'
        form.append(label,open)
        card.append(form,status,manual)
        try { input.value = localStorage.getItem(key) || input.value } catch {}
        input.dispatchEvent(new Event('input'))
        input.addEventListener('input',()=>{ status.textContent = hint })
        let timer
        const done = result => {
          clearTimeout(timer)
          open.disabled = false
          switch (result) {
            case true:
            case 'started': status.textContent = hint; break
            case 'pending': status.textContent = 'Проверь окно подтверждения запуска SSH в HyperPanel.'; break
            case 'cancelled': status.textContent = 'Запуск SSH отменён.'; break
            case 'missing-ssh': status.textContent = 'В дополнительных компонентах Windows установи «Клиент OpenSSH».'; break
            case 'missing-proxy': status.textContent = 'Не найден HyperPanelProxy.exe. Распакуй весь ZIP в одну папку и запусти HyperPanel.exe из неё.'; break
            case 'failed': status.textContent = 'Windows не удалось запустить SSH. Проверь установку OpenSSH.'; break
            default: status.textContent = 'Не удалось открыть Терминал. Используй команду ниже.'
          }
        }
        window.addEventListener('hp-terminal',event=>done(event.detail))
        form.addEventListener('submit',event=>{
          event.preventDefault()
          if (!event.isTrusted || !navigator.userActivation.isActive || open.disabled) return
          const login = input.value
          if (!/^[A-Za-z_][A-Za-z0-9_.-]{0,47}$/.test(login)) {
            status.textContent = 'Проверь логин. Используй латинские буквы, цифры, точку, дефис или подчёркивание.'
            input.focus()
            return
          }
          try { localStorage.setItem(key,login) } catch {}
          open.disabled = true
          status.textContent = 'Открываем Терминал…'
          timer = setTimeout(()=>done(manual.isConnected ? false : 'pending'),6000)
          location.assign('/_mac/ssh/'+terminalNonce+'/'+vm+'/'+login)
        })
      }
    }
    enhance()
    new MutationObserver(enhance).observe(content,{childList:true,subtree:true})
  },{once:true})
}
