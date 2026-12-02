// Browser plumbing for the divider between an editor's drawing and its panes (EditorSplitter.razor): measuring, setting the
// width on the editor layout, keeping the pointer while dragging, and storing the width. What a drag or a key does, and the
// limits, are decided in .NET (PaneWidth).

// The widths of the editor layout (the divider's parent), its panes and the divider, px.
export function measure(splitter) {
    const layout = splitter.parentElement;
    const side = layout.querySelector(':scope > .editor-side');
    return [layout.getBoundingClientRect().width, side?.getBoundingClientRect().width ?? 0, splitter.getBoundingClientRect().width];
}

// The panes' width on the layout, px, which its CSS keeps within the window; null for the standard width.
export function setWidth(splitter, width) {
    const layout = splitter.parentElement;
    if (width === null || width === undefined) layout.style.removeProperty('--editor-side-width');
    else layout.style.setProperty('--editor-side-width', `${width}px`);
}

// While dragging, the pointer stays on the divider, and the layout shows the resize cursor without selecting text.
export function beginDrag(splitter, pointerId) {
    try {
        splitter.setPointerCapture(pointerId);
    } catch {
        // The pointer may already be up.
    }
    splitter.parentElement.classList.add('resizing');
}

export function endDrag(splitter, pointerId) {
    if (splitter.hasPointerCapture(pointerId)) splitter.releasePointerCapture(pointerId);
    splitter.parentElement.classList.remove('resizing');
}

export function load(key) {
    try {
        const value = Number(localStorage.getItem(key));
        return value > 0 ? value : null;
    } catch {
        return null;
    }
}

export function save(key, value) {
    try {
        if (value === null || value === undefined) localStorage.removeItem(key);
        else localStorage.setItem(key, String(Math.round(value)));
    } catch {
        // Storage may be unavailable (private mode); the width then lasts until the page is left.
    }
}
