// Local DOM only. No process launch or SSH connection.
const { chromium, webkit } = require('playwright')
const assert = require('node:assert/strict')
const path = require('node:path')
const fs = require('node:fs')
const code = fs.readFileSync(path.resolve(__dirname,'../src/desktop.js'),'utf8')

async function check(engine) {
  const browser = await engine.launch()
  try {
    const page = await browser.newPage()
    page.setDefaultTimeout(3000)
    const url = 'https://panel.example.invalid/vm?id=00000000-0000-0000-0000-000000000001'
    await page.route('**/*',route=>route.request().url()===url ?
      route.fulfill({contentType:'text/html',body:`<div id="content"><section class="item">
        <a href="/downloads/hyperpanel-ssh-v2.rb">Mac</a>
        <div class="row"><label><input value="guest"></label><code></code></div>
      </section></div>`}) : route.abort())
    await page.addInitScript({content:"const terminalNonce='test';\n"+code})
    await page.goto(url)
    const status = page.locator('.item [role="status"]')
    const hint = await status.textContent()
    assert.match(hint,/HyperPanel/)
    for (const [result,expected] of [
      ['missing-ssh',/Клиент OpenSSH/], ['missing-proxy',/HyperPanelProxy\.exe/],
      ['pending',/подтверждения/], ['cancelled',/отменён/], ['failed',/не удалось/],
      ['started',hint], [false,/команду ниже/], [true,hint]
    ]) {
      await page.evaluate(detail=>window.dispatchEvent(new CustomEvent('hp-terminal',{detail})),result)
      const actual = await status.textContent()
      if(expected===hint)assert.equal(actual,hint)
      else assert.match(actual,expected)
      assert(await page.locator('.ssh-terminal button').isEnabled())
    }
    console.log(engine.name(),'8 status checks passed')
  } finally { await browser.close() }
}
async function main(){for(const engine of [chromium,webkit])await check(engine)}
main().catch(error=>{console.error(error);process.exitCode=1})
