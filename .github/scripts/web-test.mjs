// Plays a few seconds of the web version in Chrome, with a real game hosted on this machine.
// Usage: node web-test.mjs <folder of the page> <folder for the screenshots>
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { extname, join, normalize } from 'node:path';
import { chromium } from 'playwright-core';

const [page_folder, shots] = process.argv.slice(2);
const TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.wasm': 'application/wasm', '.json': 'application/json' };

const server = createServer(async (request, response) => {
    const path = normalize(new URL(request.url, 'http://localhost').pathname);
    try {
        const data = await readFile(join(page_folder, path === '/' ? 'index.html' : path));
        response.writeHead(200, { 'Content-Type': TYPES[extname(path === '/' ? '.html' : path)] ?? 'application/octet-stream' }).end(data);
    } catch {
        response.writeHead(404).end();
    }
});
await new Promise(done => server.listen(8080, done));

const browser = await chromium.launch({ channel: 'chrome', args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const page = await browser.newPage({ viewport: { width: 960, height: 540 } });
const errors = [];
page.on('console', message => console.log(`[${message.type()}] ${message.text()}`));
page.on('pageerror', error => errors.push(error.message));

const wait = seconds => new Promise(done => setTimeout(done, seconds * 1000));
const shoot = name => page.screenshot({ path: join(shots, `${name}.png`) });
const message = () => page.evaluate(() => document.getElementById('message').textContent);

const start = Date.now();
await page.goto('http://localhost:8080/?join=127.0.0.1');
await page.waitForFunction(() => document.getElementById('message').textContent !== 'Chargement du jeu...', null, { timeout: 120_000 });
console.log(`Ready after ${((Date.now() - start) / 1000).toFixed(1)} s`);
await wait(3);
await shoot('web-1-nickname');
await page.keyboard.type('webby', { delay: 120 });
await page.keyboard.press('Enter', { delay: 120 });
await wait(3);
await shoot('web-2-launcher');
await page.keyboard.press('Enter', { delay: 120 });
await wait(12);
await shoot('web-3-game');
await page.mouse.click(480, 270, { delay: 120 }); // gives the mouse to the game
await wait(1);
await page.keyboard.down('w');
await wait(2);
await page.keyboard.up('w');
await shoot('web-4-walk');
const fps = await page.evaluate(() => new Promise(done => {
    let frames = 0;
    const count = () => { frames++; requestAnimationFrame(count); };
    requestAnimationFrame(count);
    setTimeout(() => done(frames / 3), 3000);
}));
console.log(`${fps.toFixed(0)} images per second, without a graphics card`);

const text = await message();
await browser.close();
server.close();
if (errors.length > 0 || text.startsWith('Le jeu s')) {
    console.error('The page has failed:', text, errors);
    process.exit(1);
}
