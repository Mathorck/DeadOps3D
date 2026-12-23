import { dotnet } from './_framework/dotnet.js';

const canvas = document.getElementById('canvas');
const message = document.getElementById('message');
const SAVED_FILES = ['nickname.txt', 'settings.json'];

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
    host.Start(innerWidth, innerHeight, address.slice(0, 20));
    addEventListener('resize', () => host.Resize(innerWidth, innerHeight));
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
            updateMouse();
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
