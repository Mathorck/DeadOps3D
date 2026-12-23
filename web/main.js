import { dotnet } from './_framework/dotnet.js';
import { isNetworkBlocked, isTouch, listenTouch } from './touch.js';

const canvas = document.getElementById('canvas');
const message = document.getElementById('message');
const SAVED_FILES = ['nickname.txt', 'settings.json'];
const MAX_PIXEL_RATIO = 2; // more would only slow a phone down

document.body.classList.toggle('touch', isTouch);

function show(text, isHint = false) {
    message.textContent = text;
    message.className = isHint ? 'hint' : '';
    message.hidden = text === '';
}

function fail(error) {
    console.error(error);
    show('Le jeu s\'est arrêté.\nRechargez la page. Si cela continue, essayez avec Chrome ou Edge.');
}

// The browser may refuse to keep data, for example in a private window: the game works without it
function load(name) {
    try { return localStorage.getItem('deadops.' + name); } catch { return null; }
}

function save(name, text) {
    try { localStorage.setItem('deadops.' + name, text); } catch { }
}

// In pixels of the game
function getSize() {
    const { clientWidth, clientHeight } = canvas.parentElement;
    if (!isTouch) return [clientWidth, clientHeight];
    const ratio = Math.min(devicePixelRatio, MAX_PIXEL_RATIO), sides = [clientWidth * ratio, clientHeight * ratio].map(Math.round);
    return [Math.max(...sides), Math.min(...sides)]; // the game is hidden while the phone is upright
}

async function start() {
    const { getAssemblyExports, getConfig, runMain } = await dotnet.create();
    const host = (await getAssemblyExports(getConfig().mainAssemblyName)).DeadOpsArcade3D.Web.Host;
    dotnet.instance.Module.canvas = canvas; // Raylib draws there
    await runMain();

    const saved = {};
    for (const name of SAVED_FILES) {
        saved[name] = load(name) ?? '';
        if (saved[name] !== '') host.WriteFile(name, saved[name]);
    }

    const address = new URLSearchParams(location.search).get('join') ?? '';
    const updateTouch = isTouch ? listenTouch(canvas, document.getElementById('keyboard'), document.getElementById('rotate'), host) : () => { };
    host.Start(...getSize(), address.slice(0, 20), isTouch, isNetworkBlocked);
    setInterval(() => {
        for (const name of SAVED_FILES) {
            const text = host.ReadFile(name);
            if (text === '' || text === saved[name]) continue;
            saved[name] = text;
            save(name, text);
        }
    }, 1000);

    // The browser only gives the mouse after a click, and takes it back with Escape
    let hadMouse = false;
    const askMouse = () => canvas.requestPointerLock()?.catch?.(() => { });
    canvas.addEventListener('pointerdown', () => {
        if (isTouch) return; // no mouse to give, and the text field must keep the keyboard
        canvas.focus();
        if (host.WantsMouse() && !document.pointerLockElement) askMouse();
    });

    function updateMouse() {
        const wants = host.WantsMouse(), has = document.pointerLockElement === canvas;
        host.SetMouseLost(wants && hadMouse && !has);
        hadMouse = wants && (has || hadMouse);
        show(wants && !has ? 'Cliquez pour jouer' : '', true);
    }

    function frame() {
        try {
            // Checked every time: the full screen also changes the size of the canvas by itself
            const [width, height] = getSize();
            if (canvas.width !== width || canvas.height !== height) host.Resize(width, height);
            updateMouse();
            updateTouch();
            host.Frame();
        } catch (error) {
            fail(error);
            return;
        }
        requestAnimationFrame(frame);
    }

    show('');
    canvas.focus();
    requestAnimationFrame(frame);
}

start().catch(fail);
