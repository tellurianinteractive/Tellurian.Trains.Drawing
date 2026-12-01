// The divider between an editor's drawing and its panes (EditorSplitter.razor). It sets the CSS variable
// --editor-side-width on the editor layout, its parent; the layout's CSS keeps the drawing at least its minimum width.
// The width is remembered in localStorage, shared by all editors. Everything happens here, so dragging is smooth and
// nothing is sent to .NET.

const storageKey = 'tellurian-drawing.editor-side-width';
const minimumSide = 240;
const minimumDrawing = 320;
const step = 16;

function stored() {
    try {
        const value = Number(localStorage.getItem(storageKey));
        return value > 0 ? value : null;
    } catch {
        return null;
    }
}

function store(width) {
    try {
        if (width === null) localStorage.removeItem(storageKey);
        else localStorage.setItem(storageKey, String(Math.round(width)));
    } catch {
        // Storage may be unavailable (private mode); the width then lasts until the page is left.
    }
}

export function attach(splitter) {
    const layout = splitter.parentElement;
    const side = () => layout.querySelector(':scope > .editor-side');

    function clamp(width) {
        const available = layout.getBoundingClientRect().width - splitter.getBoundingClientRect().width;
        return Math.max(minimumSide, Math.min(width, available - minimumDrawing));
    }

    function apply(width, clamped = true) {
        if (width === null) layout.style.removeProperty('--editor-side-width');
        else layout.style.setProperty('--editor-side-width', `${clamped ? clamp(width) : width}px`);
    }

    function currentWidth() {
        return side()?.getBoundingClientRect().width ?? minimumSide;
    }

    let dragging = null;

    function pointerDown(e) {
        if (e.button !== 0) return;
        e.preventDefault();
        splitter.setPointerCapture(e.pointerId);
        dragging = { startX: e.clientX, startWidth: currentWidth() };
        layout.classList.add('resizing');
    }

    function pointerMove(e) {
        if (!dragging) return;
        apply(dragging.startWidth + dragging.startX - e.clientX);
    }

    function pointerUp(e) {
        if (!dragging) return;
        dragging = null;
        layout.classList.remove('resizing');
        if (splitter.hasPointerCapture(e.pointerId)) splitter.releasePointerCapture(e.pointerId);
        store(currentWidth());
    }

    function keyDown(e) {
        let width;
        switch (e.key) {
            case 'ArrowLeft': width = currentWidth() + step; break;
            case 'ArrowRight': width = currentWidth() - step; break;
            case 'Home': width = null; break;
            default: return;
        }
        // Taken here, so the editor's shortcuts don't also move a selection with the arrow keys.
        e.preventDefault();
        e.stopPropagation();
        apply(width);
        store(width === null ? null : currentWidth());
    }

    function reset() {
        apply(null);
        store(null);
    }

    // The stored width is the panes' own, counted from the window's right edge. It's applied as is: in a window too
    // narrow for it, the layout's CSS keeps the drawing its minimum width, and the panes get it back when the window grows.
    const initial = stored();
    if (initial !== null) apply(initial, false);

    splitter.addEventListener('pointerdown', pointerDown);
    splitter.addEventListener('pointermove', pointerMove);
    splitter.addEventListener('pointerup', pointerUp);
    splitter.addEventListener('pointercancel', pointerUp);
    splitter.addEventListener('keydown', keyDown);
    splitter.addEventListener('dblclick', reset);

    return {
        detach() {
            splitter.removeEventListener('pointerdown', pointerDown);
            splitter.removeEventListener('pointermove', pointerMove);
            splitter.removeEventListener('pointerup', pointerUp);
            splitter.removeEventListener('pointercancel', pointerUp);
            splitter.removeEventListener('keydown', keyDown);
            splitter.removeEventListener('dblclick', reset);
        },
    };
}
