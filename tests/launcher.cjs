// Run with Node and Playwright installed. All requests are intercepted locally.
const assert=require('node:assert/strict')
const path=require('node:path')
const { chromium, webkit }=require('playwright')

async function check(engine, width, height, legacy=false){
  const browser=await engine.launch()
  try {
    const page=await browser.newPage({viewport:{width,height}})
    page.setDefaultTimeout(4000)
    const errors=[]
    page.on('pageerror',err=>errors.push(err.message))
    const local='https://launcher.hyperpanel.invalid/'
    const server='https://server.example.ts.net/'
    const probes=[]
    let mode='offline', stalled
    await page.route('**/*',route=>{
      const url=route.request().url()
      for(const file of ['index.html','launcher.js','screen.css']){
        if(url===local+file)return route.fulfill({path:path.resolve(__dirname,'../ui',file)})
      }
      if(url===server+'desktop/ready.png'||url===server+'desktop/ready.png?attempt=1'){
        probes.push(url)
        if(mode==='timeout'){stalled=route;return}
        if(legacy&&url.includes('?'))return route.abort()
        if(mode==='ready')return route.fulfill({contentType:'image/svg+xml',body:'<svg xmlns="http://www.w3.org/2000/svg" width="1" height="1"/>'})
      }
      if(url===server+'desktop/login')return route.fulfill({contentType:'text/html',body:'<title>Test</title>'})
      return route.abort()
    })
    await page.goto(local+'index.html')
    const input=page.locator('#server')
    const submit=page.locator('#retry')
    async function state(name){
      await page.locator('#connection[data-state="'+name+'"]').waitFor()
      assert.equal(await input.isDisabled(),name==='checking')
      assert.equal(await submit.isDisabled(),name==='checking')
      assert(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth))
    }
    for(const bad of ['localhost','a.ts.net','a.b.ts.net:123','a.b.ts.net/path','https://a.b.ts.net.example.org']){
      await input.fill(bad)
      await submit.click()
      await state('invalid')
      assert.equal(await input.getAttribute('aria-invalid'),'true')
    }
    assert.equal(probes.length,0)
    await input.fill(' HTTPS://Server.Example.TS.NET/ ')
    await state('idle')
    await submit.click()
    await state('offline')
    assert.equal(await submit.textContent(),'Повторить')
    assert.equal(await page.evaluate(()=>localStorage.getItem('hp.server')),null)
    mode='timeout'
    await page.clock.install()
    await submit.click()
    await state('checking')
    await page.evaluate(()=>document.querySelector('form').requestSubmit())
    await page.clock.fastForward(9100)
    await state('offline')
    assert.match(await page.locator('#connection').textContent(),/9 секунд/)
    if(legacy)await stalled.abort().catch(()=>{})
    mode='ready'
    await submit.click()
    await page.waitForURL(server+'desktop/login')
    assert.equal(probes.length,legacy?4:3)
    if(legacy)assert.equal(probes[3],server+'desktop/ready.png')
    assert.equal(probes[2],server+'desktop/ready.png?attempt=1')
    assert.deepEqual(errors,[])
    console.log(engine.name(),width,height,legacy?'legacy OK':'OK')
  } finally {await browser.close()}
}
async function main(){
  for(const engine of [chromium,webkit]){
    await check(engine,420,490)
    await check(engine,1160,760)
    await check(engine,1160,760,true)
  }
}
main().catch(error=>{console.error(error);process.exitCode=1})
