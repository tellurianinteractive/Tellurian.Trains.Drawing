// Firefox only starts a drag that carries data; which module is dragged is known in C#.
function onDragStart(e) {
    if (!e.target.closest?.('[data-drag-module]')) return;
    e.dataTransfer.setData('text/plain', 'module');
    e.dataTransfer.effectAllowed = 'move';
}

export function attach() {
    document.addEventListener('dragstart', onDragStart);
}

export function detach() {
    document.removeEventListener('dragstart', onDragStart);
}
