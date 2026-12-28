'use strict'
const field=document.querySelector('#server')
const message=document.querySelector('#connection')
const retry=document.querySelector('#retry')
const key='hp.server'
try {field.value=localStorage.getItem(key)||''} catch {}
document.querySelector('form').onsubmit=event=>{
  event.preventDefault()
  const host=field.value.trim().toLowerCase().replace(/^https:\/\//,'').replace(/\/$/,'')
  if(host.length>253||!/^([a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.){2,}ts\.net$/.test(host)){
    message.textContent='Укажи полное DNS-имя сервера Tailscale без порта и пути.'
    return
  }
  retry.disabled=field.disabled=true
  message.textContent='Проверяем связь с сервером…'
  const probe=new Image()
  const failed=()=>{
    clearTimeout(timer)
    probe.onload=probe.onerror=null
    message.textContent='Проверь адрес сервера, Tailscale и доступность HyperPanel.'
    retry.disabled=field.disabled=false
  }
  let timer=setTimeout(failed,9000)
  probe.onerror=failed
  probe.onload=()=>{
    clearTimeout(timer)
    try {localStorage.setItem(key,host)} catch {}
    timer=setTimeout(failed,10000)
    location.replace('https://'+host+'/desktop/login')
  }
  probe.src='https://'+host+'/desktop/ready.png'
}
