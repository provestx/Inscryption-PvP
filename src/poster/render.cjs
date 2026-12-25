const { chromium } = require('playwright-core');
const { readFileSync } = require('node:fs');

(async () => {
  const chrome = process.env.CHROME_PATH;
  const browser = await chromium.launch(chrome ? { executablePath: chrome } : { channel: 'chrome' });
  try {
    const page = await browser.newPage({ viewport: { width: 1080, height: 900 } });
    const hero = readFileSync('hero.png').toString('base64');
    await page.setContent(readFileSync('index.html', 'utf8').replace('url(hero.png)', 'url(data:image/png;base64,' + hero + ')'));
    await page.evaluate(() => document.fonts.ready);
    await page.screenshot({ path: '../../update-1.2.png', fullPage: true });
  } finally {
    await browser.close();
  }
})();
