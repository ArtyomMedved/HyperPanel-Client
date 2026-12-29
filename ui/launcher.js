'use strict'
const field=document.querySelector('#server')
const message=document.querySelector('#connection')
const retry=document.querySelector('#retry')
const foot=document.querySelector('.foot')
const hint=message.textContent
const key='hp.server'
let stalledHost=''
let attempt=0

function show(state,text,button='Подключиться'){
  const busy=state==='checking'||state==='opening'
  retry.disabled=field.disabled=busy
  retry.textContent=button
  message.dataset.state=state
  message.textContent=text
  foot.dataset.state=state==='invalid'?'idle':state
  field.setAttribute('aria-invalid',String(state==='invalid'))
}

try {field.value=localStorage.getItem(key)||''} catch {}
field.oninput=()=>{if(!field.disabled)show('idle',hint)}
document.querySelector('form').onsubmit=event=>{
  event.preventDefault()
  if(retry.disabled)return
  const host=field.value.trim().toLowerCase().replace(/^https:\/\//,'').replace(/\/$/,'')
  if(host.length>253||!/^([a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.){2,}ts\.net$/.test(host)){
    show('invalid','Введи адрес вида server.example.ts.net без порта и пути.')
    field.focus()
    return
  }
  show('checking','Проверяем связь с сервером…','Проверяем…')
  const probe=new Image()
  let timer
  function reset(){
    clearTimeout(timer)
    probe.onload=probe.onerror=null
    probe.removeAttribute('src')
  }
  function failed(text){
    reset()
    show('offline',text,'Повторить')
    field.focus()
  }
  const loginFailed=()=>failed('Сервер ответил, но страница входа не открылась. Попробуй ещё раз.')
  timer=setTimeout(()=>{
    stalledHost=host
    failed('Сервер не ответил за 9 секунд. Проверь Tailscale на обоих устройствах.')
  },9000)
  // WebKit can reuse an unfinished image request even after clearing its src.
  const endpoint='https://'+host+'/desktop/ready.png'
  let fresh=host===stalledHost
  probe.onerror=()=>{
    if(fresh){
      // Older servers only recognize the exact path.
      fresh=false
      probe.src=endpoint
      return
    }
    failed('Нет связи с сервером. Проверь адрес, Tailscale и службу HyperPanel.')
  }
  probe.onload=()=>{
    reset()
    stalledHost=''
    show('opening','Сервер на связи. Открываем страницу входа…','Открываем…')
    try {localStorage.setItem(key,host)} catch {}
    timer=setTimeout(loginFailed,10000)
    try {location.replace('https://'+host+'/desktop/login')} catch {loginFailed()}
  }
  probe.src=fresh?endpoint+'?attempt='+(++attempt):endpoint
}
