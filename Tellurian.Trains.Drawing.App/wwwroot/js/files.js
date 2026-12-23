// Opening and saving files (ADR 0002). Chromium browsers use the File System Access API, so files can be
// saved in place and re-opened from stored handles. Other browsers upload and download.
// Results cross the interop boundary as JSON strings; a cancelled picker returns null.

import { putHandle, getHandle } from './workbench.js';

export function capabilities() {
    return JSON.stringify({
        fileSystemAccess: 'showOpenFilePicker' in window && 'showSaveFilePicker' in window,
        directoryPicker: 'showDirectoryPicker' in window,
        launchQueue: 'launchQueue' in window,
        browser: browserKind(),
    });
}

// The browser, for advice that depends on it. Edge and other Chromium browsers also say 'Chrome' in the user agent,
// so they are recognised first; Chromium browsers that aren't Chrome or Edge get the general advice.
function browserKind() {
    const brands = navigator.userAgentData?.brands?.map(b => b.brand) ?? [];
    const agent = navigator.userAgent;
    if (brands.includes('Microsoft Edge') || /Edg\//.test(agent)) return 'Edge';
    if (/Firefox\//.test(agent)) return 'Firefox';
    if (brands.some(b => /Brave|Opera|Vivaldi/.test(b)) || /OPR\/|Vivaldi\//.test(agent)) return 'Other';
    if (brands.includes('Google Chrome') || /Chrome\//.test(agent)) return 'Chrome';
    if (/Safari\//.test(agent)) return 'Safari';
    return 'Other';
}

function pickerTypes(extensions) {
    return [{ description: 'Module Draw', accept: { 'application/json': extensions } }];
}

function isAbort(e) {
    return e?.name === 'AbortError';
}

async function newHandleId(handle) {
    const id = crypto.randomUUID();
    return (await putHandle(id, handle)) ? id : null;
}

async function hasPermission(handle, mode) {
    return (await handle.queryPermission({ mode })) === 'granted' || (await handle.requestPermission({ mode })) === 'granted';
}

// ---------- File System Access API ----------

export async function openFiles(extensions, multiple) {
    try {
        const handles = await window.showOpenFilePicker({ types: pickerTypes(extensions), multiple });
        const files = [];
        for (const handle of handles) {
            const file = await handle.getFile();
            files.push({ name: file.name, text: await file.text(), handleId: await newHandleId(handle) });
        }
        return JSON.stringify(files);
    } catch (e) {
        if (isAbort(e)) return null;
        throw e;
    }
}

export async function openArchive() {
    try {
        const [handle] = await window.showOpenFilePicker({ types: [{ description: 'ZIP', accept: { 'application/zip': ['.zip'] } }] });
        return new Uint8Array(await (await handle.getFile()).arrayBuffer());
    } catch (e) {
        if (isAbort(e)) return null;
        throw e;
    }
}

export async function reopen(handleId) {
    const handle = await getHandle(handleId);
    if (!handle || !(await hasPermission(handle, 'read'))) return null;
    const file = await handle.getFile();
    return JSON.stringify({ name: file.name, text: await file.text(), handleId });
}

export async function save(text, suggestedName, extension, handleId, saveAs) {
    try {
        const stored = !saveAs && handleId ? await getHandle(handleId) : null;
        if (stored) {
            try {
                await writeInPlace(stored, text);
                return JSON.stringify({ name: stored.name, handleId });
            } catch (e) {
                // The file was moved or deleted on disk since it was opened, or still can't be written: save it anew instead.
                if (!isStale(e)) throw e;
                suggestedName = stored.name;
            }
        }
        const handle = await window.showSaveFilePicker({ suggestedName, types: pickerTypes([extension]) });
        await write(handle, text);
        return JSON.stringify({ name: handle.name, handleId: await newHandleId(handle) });
    } catch (e) {
        if (isAbort(e)) return null;
        throw e;
    }
}

function isStale(e) {
    return e?.name === 'InvalidStateError' || e?.name === 'NotFoundError';
}

// The browser keeps the state of a file as it was when it was last read, and refuses to write it (InvalidStateError)
// when the file has changed on disk since then, e.g. when a cloud folder such as OneDrive has synced it. Reading the
// file again brings that state up to date, so the write is tried once more before giving up.
async function writeInPlace(handle, text) {
    try {
        await write(handle, text);
    } catch (e) {
        if (e?.name !== 'InvalidStateError') throw e;
        await handle.getFile();
        await write(handle, text);
    }
}

async function write(handle, text) {
    if (!(await hasPermission(handle, 'readwrite'))) throw new Error('Permission to write the file was denied.');
    const writable = await handle.createWritable();
    await writable.write(text);
    await writable.close();
}

export async function pickFolder(extensions) {
    try {
        const folder = await window.showDirectoryPicker({ mode: 'read' });
        return await readFolder(folder, await newHandleId(folder), extensions);
    } catch (e) {
        if (isAbort(e)) return null;
        throw e;
    }
}

export async function rereadFolder(handleId, extensions) {
    const folder = await getHandle(handleId);
    if (!folder || !(await hasPermission(folder, 'read'))) return null;
    return await readFolder(folder, handleId, extensions);
}

function hasExtension(name, extensions) {
    const lower = name.toLowerCase();
    return extensions.some(e => lower.endsWith(e));
}

async function readFolder(folder, handleId, extensions) {
    const files = [];
    for await (const [name, handle] of folder.entries()) {
        if (handle.kind !== 'file' || !hasExtension(name, extensions)) continue;
        const file = await handle.getFile();
        files.push({ name, text: await file.text() });
    }
    return JSON.stringify({ name: folder.name, handleId, files });
}

// ---------- Upload and download ----------

// The input is in the page while the dialog is open: Safari may discard one that isn't, and then neither 'change' nor
// 'cancel' is raised and the app waits forever.
function pick(accept, options = {}) {
    return new Promise(resolve => {
        const input = document.createElement('input');
        input.type = 'file';
        input.accept = accept;
        input.multiple = !!options.multiple;
        if (options.folder) input.webkitdirectory = true;
        input.style.display = 'none';
        const finish = files => {
            input.remove();
            resolve(files);
        };
        input.addEventListener('change', () => finish([...input.files]));
        input.addEventListener('cancel', () => finish([]));
        document.body.appendChild(input);
        input.click();
    });
}

export async function uploadFiles(extensions, multiple) {
    const files = await pick(extensions.join(','), { multiple });
    if (files.length === 0) return null;
    return JSON.stringify(await Promise.all(files.map(async f => ({ name: f.name, text: await f.text() }))));
}

export async function uploadArchive() {
    const [file] = await pick('.zip');
    return file ? new Uint8Array(await file.arrayBuffer()) : null;
}

export async function uploadFolder(extensions) {
    const files = (await pick('', { folder: true })).filter(f => hasExtension(f.name, extensions));
    if (files.length === 0) return null;
    const name = files[0].webkitRelativePath.split('/')[0];
    return JSON.stringify({ name, files: await Promise.all(files.map(async f => ({ name: f.webkitRelativePath || f.name, text: await f.text() }))) });
}

export function download(text, fileName) {
    const url = URL.createObjectURL(new Blob([text], { type: 'application/json' }));
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 10_000);
    return JSON.stringify({ name: fileName });
}
