// Plays a few seconds of the web version in Chrome, then on a phone imitated by Chrome, with a real game hosted on this machine.
// Usage: node web-test.mjs <folder of the page> <folder for the screenshots>
// At the same time, WebPageTests.cs plays in the same game: it checks that these players are there, walk, fire and leave.
import { createServer } from 'node:http';
import { readFile } from 'node:fs/promises';
import { extname, join, normalize } from 'node:path';
import { chromium } from 'playwright-core';

const [folder, shots] = process.argv.slice(2);
const TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.wasm': 'application/wasm', '.json': 'application/json' };

const server = createServer(async (request, response) => {
    const asked = normalize(new URL(request.url, 'http://localhost').pathname);
    const path = asked === '/' ? '/index.html' : asked;
    try {
        const data = await readFile(join(folder, path));
        response.writeHead(200, { 'Content-Type': TYPES[extname(path)] ?? 'application/octet-stream' }).end(data);
    } catch {
        response.writeHead(404).end();
    }
});
await new Promise(done => server.listen(8080, done));

const browser = await chromium.launch({ channel: 'chrome', args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] });
const page = await browser.newPage({ viewport: { width: 960, height: 540 } });
const errors = [];
function listen(page) {
    page.on('console', message => console.log(`[${message.type()}] ${message.text()}`));
    page.on('pageerror', error => errors.push(error.message));
}
listen(page);

const check = (isRight, problem) => { if (!isRight) errors.push(problem); };
const wait = seconds => new Promise(done => setTimeout(done, seconds * 1000));
const shoot = (name, from = page) => from.screenshot({ path: join(shots, `${name}.png`) });
const message = from => from.evaluate(() => document.getElementById('message').textContent);

async function open(page) {
    const start = Date.now();
    await page.goto('http://localhost:8080/?join=127.0.0.1');
    await page.waitForFunction(() => document.getElementById('message').textContent !== 'Chargement du jeu...', null, { timeout: 120_000 });
    console.log(`Ready after ${((Date.now() - start) / 1000).toFixed(1)} s`);
    check(await message(page) === '', `the page shows "${await message(page)}"`);
}

/** True once this is true in the page, false if it never is */
const becomes = (page, condition) => page.waitForFunction(condition, null, { timeout: 60_000 }).then(() => true, () => false);

await open(page);
await wait(3);
await shoot('web-1-nickname');
await page.keyboard.type('webby', { delay: 120 });
await page.keyboard.press('Enter', { delay: 120 });
await wait(3);
await shoot('web-2-launcher');
await page.keyboard.press('Enter', { delay: 120 });
// Chrome may give the mouse to the game at once: the message is then never shown
check(await becomes(page, () => document.getElementById('message').textContent === 'Cliquez pour jouer' || document.pointerLockElement !== null), 'the game has not started');
await wait(3); // the first images are slow
await shoot('web-3-game');
await page.mouse.click(480, 270, { delay: 120 }); // gives the mouse to the game
check(await becomes(page, () => document.pointerLockElement === document.getElementById('canvas')), 'the game has not received the mouse');
for (const key of 'wsad') { // there may be a wall on one side
    await page.keyboard.down(key);
    await wait(1);
    await page.keyboard.up(key);
}
await shoot('web-4-walk');
const fps = await page.evaluate(() => new Promise(done => {
    let frames = 0;
    const count = () => { frames++; requestAnimationFrame(count); };
    requestAnimationFrame(count);
    setTimeout(() => done(frames / 3), 3000);
}));
console.log(`${fps.toFixed(0)} images per second, without a graphics card`);

let text = await message(page);
await page.close();
if (!text.startsWith('Le jeu s')) text = await playOnPhone();
await browser.close();
server.close();
if (errors.length > 0 || text.startsWith('Le jeu s')) {
    console.error('The page has failed:', text, errors);
    process.exit(1);
}

/** Positions are in CSS pixels, for a screen of 844x390 */
async function playOnPhone() {
    const context = await browser.newContext({ viewport: { width: 844, height: 390 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true });
    const phone = await context.newPage();
    listen(phone);
    const chrome = await context.newCDPSession(phone);
    // For the end of a touch, the points are the fingers that are lifted
    const touch = (type, ...points) => chrome.send('Input.dispatchTouchEvent', { type, touchPoints: points.map(([id, x, y]) => ({ id, x, y })) });

    await open(phone);
    await wait(3);
    await phone.touchscreen.tap(100, 175); // the field: opens the keyboard
    await phone.keyboard.type('mobile', { delay: 60 });
    check(await phone.evaluate(() => document.getElementById('keyboard').value) === 'mobile', 'phone: the keyboard does not write');
    await wait(1);
    await shoot('mobile-1-nickname', phone);
    await phone.keyboard.press('Enter');
    await wait(3);
    check(await phone.evaluate(() => localStorage.getItem('deadops.nickname.txt')) === 'mobile', 'phone: the nickname is not saved');
    await shoot('mobile-2-launcher', phone);
    await phone.touchscreen.tap(420, 236); // "Rejoindre"
    await wait(12);
    check(await phone.evaluate(() => document.getElementById('canvas').width) === 1688, 'phone: the canvas has the wrong size');
    await shoot('mobile-3-game', phone);

    // Walks with one finger, turns the camera with another, and fires with a third one
    await touch('touchStart', [0, 120, 250]);
    await touch('touchMove', [0, 120, 190]);
    await touch('touchStart', [0, 120, 190], [1, 500, 120]);
    for (let x = 500; x <= 560; x += 10) {
        await touch('touchMove', [0, 120, 190], [1, x, 120]);
        await wait(0.1);
    }
    await touch('touchStart', [0, 120, 190], [1, 560, 120], [2, 770, 260]);
    await wait(1);
    await shoot('mobile-4-walk', phone);
    await touch('touchEnd', [1, 560, 120]);
    await touch('touchEnd', [2, 770, 260]);
    await touch('touchEnd', [0, 120, 190]);
    await wait(1);

    const text = await message(phone);
    await context.close();
    return text;
}
