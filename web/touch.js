// Phones and tablets: gives the fingers and the keyboard to the game. Raylib loses track of several fingers, so it never sees them

export const isTouch = matchMedia('(pointer: coarse)').matches && navigator.maxTouchPoints > 0;

// Every browser of an iPhone or of an iPad refuses ws:// from a secure page. An iPad pretends to be a Mac
const isApple = /iPhone|iPad|iPod/.test(navigator.userAgent) || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
export const isNetworkBlocked = isApple && location.protocol === 'https:';

const AWAY = -10_000; // no button is there

/**
 * Call before the start of the game: the first to listen is the first to receive the events
 * @returns Function to call before each frame
 */
export function listenTouch(canvas, input, overlay, host) {
    const fingers = new Map(); // true if the finger plays, false if it is in a menu
    const clicks = []; // what the mouse of the menus still has to do
    let mouse = null; // finger that moves this mouse
    let wasFullScreenAsked = false;

    // Pixels of the page to pixels of the game
    function locate(touch) {
        const area = canvas.getBoundingClientRect();
        return [(touch.clientX - area.left) * canvas.width / area.width, (touch.clientY - area.top) * canvas.height / area.height];
    }

    function press(id, x, y) {
        const plays = host.WantsFingers();
        fingers.set(id, plays);
        if (plays) host.PressFinger(id, x, y);
        else if (mouse === null) {
            mouse = id;
            clicks.push({ x, y, type: 'mousedown' });
        }
    }

    function move(id, x, y) {
        if (fingers.get(id)) host.MoveFinger(id, x, y);
        else if (id === mouse) clicks.push({ x, y });
    }

    function release(id) {
        if (fingers.get(id)) host.ReleaseFinger(id);
        else if (id === mouse) {
            mouse = null;
            clicks.push({ x: AWAY, y: AWAY, type: 'mouseup' });
        }
        fingers.delete(id);
    }

    function onTouch(event) {
        event.preventDefault(); // no zoom, no scroll, no imitation of the mouse
        event.stopImmediatePropagation();

        const tap = event.type === 'touchend' ? [...event.changedTouches].find(touch => touch.identifier === mouse) : undefined;
        const present = [...event.targetTouches];
        for (const id of [...fingers.keys()]) if (!present.some(touch => touch.identifier === id)) release(id);
        for (const touch of present) {
            const act = fingers.has(touch.identifier) ? move : press;
            act(touch.identifier, ...locate(touch));
        }
        // The browser only accepts these two at the end of a touch
        if (event.type === 'touchend' && !(tap && openKeyboard(tap))) {
            input.blur();
            askFullScreen();
        }
    }

    for (const type of ['touchstart', 'touchmove', 'touchend', 'touchcancel'])
        canvas.addEventListener(type, onTouch, { capture: true, passive: false });

    function askFullScreen() {
        if (wasFullScreenAsked) return;
        wasFullScreenAsked = true;
        document.documentElement.requestFullscreen?.({ navigationUI: 'hide' })?.then(() => screen.orientation?.lock?.('landscape')).catch(() => { });
    }

    overlay.addEventListener('click', askFullScreen); // the lock then turns the page

    // A canvas has no keyboard: a hidden field receives the text, and stays where the finger is so that the page shows this place
    function openKeyboard(touch) {
        const text = host.OpenField(...locate(touch));
        if (text === null) return false;
        input.value = text;
        input.style.top = `${touch.clientY - input.offsetHeight / 2}px`;
        input.focus();
        input.setSelectionRange(text.length, text.length);
        return true;
    }

    input.addEventListener('input', () => {
        const accepted = host.WriteField(input.value);
        if (accepted !== input.value) input.value = accepted;
    });
    input.addEventListener('blur', () => scrollTo(0, 0)); // the keyboard may have moved the page

    // The game must not read these keys a second time
    function onKey(event) {
        if (event.target !== input) return;
        event.stopImmediatePropagation();
        if (event.type !== 'keydown' || event.key !== 'Enter') return;
        event.preventDefault();
        input.blur();
        host.SubmitField();
    }

    for (const type of ['keydown', 'keypress', 'keyup']) addEventListener(type, onKey, true);

    // At most one press or one release per frame, otherwise the game would not see a quick tap
    return () => {
        while (clicks.length > 0) {
            const { x, y, type } = clicks.shift();
            host.MoveMouse(x, y);
            if (type === undefined) continue;
            canvas.dispatchEvent(new MouseEvent(type));
            break;
        }
    };
}
