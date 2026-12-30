// Scrolls the panes beside the drawing so that the row of the track element selected in the drawing is seen; no more than
// needed. On a narrow screen the panes are below the drawing and the page scrolls: then nothing moves, to keep the drawing in view.
export function showSelectedRow() {
    const row = document.querySelector('.track-elements tr[aria-current]');
    const side = row?.closest('.editor-side');
    if (!side || getComputedStyle(side).overflowY !== 'auto') return;
    const margin = 8;
    const at = row.getBoundingClientRect();
    const seen = side.getBoundingClientRect();
    if (at.top < seen.top + margin) side.scrollTop -= seen.top + margin - at.top;
    else if (at.bottom > seen.bottom - margin) side.scrollTop += at.bottom - seen.bottom + margin;
}
