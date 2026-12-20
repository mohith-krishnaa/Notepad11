/* ==========================================================================
   Notepad 11 — application logic
   ========================================================================== */
(() => {
  'use strict';

  /* ------------------------------------------------------------------------
     Constants & tiny helpers
     ------------------------------------------------------------------------ */

  const STORAGE_KEY = 'notepad11.state.v1';
  const HANDLE_DB = 'notepad11-handles';
  const HANDLE_STORE = 'handles';
  const ZOOM_MIN = 50, ZOOM_MAX = 300, ZOOM_STEP = 10;
  const FONT_MIN = 10, FONT_MAX = 32;
  const MAX_PERSIST_CHARS = 1_500_000; // localStorage safety limit (UTF-16 chars)

  const FONT_STACKS = {
    segoe: '"Segoe UI Variable", "Segoe UI", system-ui, -apple-system, sans-serif',
    mono: '"Cascadia Mono", "Cascadia Code", Consolas, "Courier New", monospace',
    consolas: 'Consolas, "Courier New", monospace',
    georgia: 'Georgia, "Times New Roman", serif',
    times: '"Times New Roman", Times, serif',
    comic: '"Comic Sans MS", "Segoe Print", cursive',
  };

  const $ = (sel, root = document) => root.querySelector(sel);
  const $$ = (sel, root = document) => Array.from(root.querySelectorAll(sel));
  const uid = () => 't' + Date.now().toString(36) + Math.random().toString(36).slice(2, 7);
  const clamp = (n, lo, hi) => Math.min(hi, Math.max(lo, n));
  const params = new URLSearchParams(location.search);
  const isFreshWindow = params.has('fresh');
  // Add ?fallback=1 to the URL to force the download / file-input fallback (also used by browsers without the API).
  const hasFSAccess = !params.has('fallback') && typeof window.showOpenFilePicker === 'function' && typeof window.showSaveFilePicker === 'function';

  const SVG_NS = 'http://www.w3.org/2000/svg';

  /* ------------------------------------------------------------------------
     DOM references
     ------------------------------------------------------------------------ */

  const els = {
    tabs: $('#tabs'),
    newTabBtn: $('#newTabBtn'),
    settingsBtn: $('#settingsBtn'),
    menubar: $('#menubar'),
    workspace: $('#workspace'),
    findBar: $('#findBar'),
    findInput: $('#findInput'),
    findCount: $('#findCount'),
    findPrevBtn: $('#findPrevBtn'),
    findNextBtn: $('#findNextBtn'),
    findCaseBtn: $('#findCaseBtn'),
    findReplaceToggle: $('#findReplaceToggle'),
    findCloseBtn: $('#findCloseBtn'),
    replaceRow: $('#replaceRow'),
    replaceInput: $('#replaceInput'),
    replaceOneBtn: $('#replaceOneBtn'),
    replaceAllBtn: $('#replaceAllBtn'),
    panes: $('#panes'),
    emptyState: $('#emptyState'),
    statusBar: $('#statusBar'),
    statusPos: $('#statusPos'),
    statusChars: $('#statusChars'),
    statusWords: $('#statusWords'),
    zoomBtn: $('#zoomBtn'),
    eolBtn: $('#eolBtn'),
    wrapLabel: $('#wrapLabel'),
    settingsPanel: $('#settingsPanel'),
    settingsScrim: $('#settingsScrim'),
    settingsCloseBtn: $('#settingsCloseBtn'),
    themeCards: $('#themeCards'),
    fontFamilySelect: $('#fontFamilySelect'),
    fontSizeInput: $('#fontSizeInput'),
    fontDecBtn: $('#fontDecBtn'),
    fontIncBtn: $('#fontIncBtn'),
    wrapToggle: $('#wrapToggle'),
    statusToggle: $('#statusToggle'),
    restoreToggle: $('#restoreToggle'),
    tabContextMenu: $('#tabContextMenu'),
    modalLayer: $('#modalLayer'),
    modalBackdrop: $('#modalBackdrop'),
    modal: $('#modalLayer .modal'),
    modalTitle: $('#modalTitle'),
    modalMessage: $('#modalMessage'),
    modalActions: $('#modalActions'),
    toastRegion: $('#toastRegion'),
    filePickerFallback: $('#filePickerFallback'),
    themeColorMeta: $('#themeColorMeta'),
  };

  /* ------------------------------------------------------------------------
     State
     ------------------------------------------------------------------------ */

  const defaultSettings = () => ({
    theme: 'system',
    fontFamily: 'segoe',
    fontSize: 15,
    wordWrap: true,
    statusBar: true,
    restoreTabs: true,
  });

  const state = {
    tabs: [],          // runtime tabs: { id, title, content, savedContent, eol, handle, el, pane }
    activeId: null,
    settings: defaultSettings(),
    zoom: 100,
  };

  const find = { matches: [], matchCase: false, showReplace: false };
  let persistenceEnabled = !isFreshWindow;
  let settingsOpen = false;
  let modalResolver = null;
  let persistWarned = false;

  const getActiveTab = () => state.tabs.find((t) => t.id === state.activeId) || null;
  const getTab = (id) => state.tabs.find((t) => t.id === id) || null;
  const isDirty = (tab) => tab.content !== tab.savedContent;

  /* ------------------------------------------------------------------------
     Persistence — localStorage (tabs + settings) and IndexedDB (file handles)
     ------------------------------------------------------------------------ */

  let persistTimer = null;

  function schedulePersist() {
    if (!persistenceEnabled) return;
    clearTimeout(persistTimer);
    persistTimer = setTimeout(persistNow, 350);
  }

  function persistNow() {
    clearTimeout(persistTimer);
    persistTimer = null;
    if (!persistenceEnabled) return;
    try {
      const tabs = state.settings.restoreTabs
        ? state.tabs.map((t) => ({
            id: t.id,
            title: t.title,
            content: t.content,
            savedContent: t.savedContent === null ? null : t.savedContent,
            eol: t.eol,
            handleBacked: !!t.handle,
          }))
        : [];
      const payload = {
        v: 1,
        activeId: state.settings.restoreTabs ? state.activeId : null,
        zoom: state.zoom,
        settings: state.settings,
        tabs,
      };
      // Trim oldest tabs if the payload is too large for localStorage.
      const serializedLength = () => JSON.stringify(payload).length;
      while (tabs.length > 1 && tabs.reduce((n, t) => n + (t.content ? t.content.length : 0), 0) > MAX_PERSIST_CHARS) {
        tabs.shift();
      }
      const json = JSON.stringify(payload);
      if (json.length > MAX_PERSIST_CHARS * 2 + 100_000) {
        payload.tabs = [];
        localStorage.setItem(STORAGE_KEY, JSON.stringify(payload));
      } else {
        localStorage.setItem(STORAGE_KEY, json);
      }
      void serializedLength;
    } catch (err) {
      if (!persistWarned) {
        persistWarned = true;
        toast('Autosave is unavailable: browser storage is full or blocked.', 'error');
      }
    }
  }

  function loadPersisted() {
    let raw = null;
    try { raw = localStorage.getItem(STORAGE_KEY); } catch { return null; }
    if (!raw) return null;
    try {
      const data = JSON.parse(raw);
      if (!data || typeof data !== 'object' || data.v !== 1) return null;
      return data;
    } catch { return null; }
  }

  function sanitizeSettings(input) {
    const s = defaultSettings();
    if (!input || typeof input !== 'object') return s;
    if (['system', 'light', 'dark'].includes(input.theme)) s.theme = input.theme;
    if (typeof input.fontFamily === 'string' && FONT_STACKS[input.fontFamily]) s.fontFamily = input.fontFamily;
    if (Number.isFinite(Number(input.fontSize))) s.fontSize = clamp(Math.round(Number(input.fontSize)), FONT_MIN, FONT_MAX);
    if (typeof input.wordWrap === 'boolean') s.wordWrap = input.wordWrap;
    if (typeof input.statusBar === 'boolean') s.statusBar = input.statusBar;
    if (typeof input.restoreTabs === 'boolean') s.restoreTabs = input.restoreTabs;
    return s;
  }

  // IndexedDB helpers so reopened files keep their "Save" association across reloads.
  let handleDbPromise = null;
  function openHandleDb() {
    if (handleDbPromise) return handleDbPromise;
    handleDbPromise = new Promise((resolve, reject) => {
      if (!('indexedDB' in window)) { reject(new Error('IndexedDB unavailable')); return; }
      const req = indexedDB.open(HANDLE_DB, 1);
      req.onupgradeneeded = () => {
        if (!req.result.objectStoreNames.contains(HANDLE_STORE)) req.result.createObjectStore(HANDLE_STORE);
      };
      req.onsuccess = () => resolve(req.result);
      req.onerror = () => reject(req.error || new Error('IndexedDB error'));
    }).catch((err) => { handleDbPromise = null; throw err; });
    return handleDbPromise;
  }

  async function handleDbOp(mode, fn) {
    try {
      const db = await openHandleDb();
      return await new Promise((resolve, reject) => {
        let result;
        const tx = db.transaction(HANDLE_STORE, mode);
        const req = fn(tx.objectStore(HANDLE_STORE));
        if (req) req.onsuccess = () => { result = req.result; };
        tx.oncomplete = () => resolve(result);
        tx.onerror = () => reject(tx.error);
        tx.onabort = () => reject(tx.error || new Error('aborted'));
      });
    } catch { return undefined; }
  }

  const storeHandle = (id, handle) => handleDbOp('readwrite', (store) => store.put(handle, id));
  const loadHandle = (id) => handleDbOp('readonly', (store) => store.get(id));
  const deleteHandle = (id) => handleDbOp('readwrite', (store) => store.delete(id));

  /* ------------------------------------------------------------------------
     Theme, zoom and text settings
     ------------------------------------------------------------------------ */

  const darkMq = window.matchMedia('(prefers-color-scheme: dark)');

  function effectiveTheme() {
    const pref = state.settings.theme;
    if (pref === 'light' || pref === 'dark') return pref;
    return darkMq.matches ? 'dark' : 'light';
  }

  function applyTheme() {
    const theme = effectiveTheme();
    document.documentElement.dataset.theme = theme;
    els.themeColorMeta.setAttribute('content', theme === 'dark' ? '#1b1b1f' : '#e9e9ee');
  }

  function applyTextSettings() {
    const s = state.settings;
    const root = document.documentElement.style;
    root.setProperty('--font-editor', FONT_STACKS[s.fontFamily] || FONT_STACKS.segoe);
    root.setProperty('--editor-font-size', (s.fontSize * state.zoom / 100).toFixed(2) + 'px');
    for (const tab of state.tabs) {
      tab.pane.classList.toggle('nowrap', !s.wordWrap);
      tab.pane.wrap = s.wordWrap ? 'soft' : 'off';
    }
    els.statusBar.hidden = !s.statusBar;
    els.wrapLabel.textContent = s.wordWrap ? 'Word wrap' : 'No wrap';
    els.zoomBtn.textContent = state.zoom + '%';
    syncSettingsUI();
  }

  function syncSettingsUI() {
    const s = state.settings;
    $$('.theme-card', els.themeCards).forEach((card) => {
      const on = card.dataset.themeChoice === s.theme;
      card.setAttribute('aria-checked', on ? 'true' : 'false');
      card.tabIndex = on ? 0 : -1;
    });
    els.fontFamilySelect.value = s.fontFamily;
    if (document.activeElement !== els.fontSizeInput) els.fontSizeInput.value = String(s.fontSize);
    els.wrapToggle.setAttribute('aria-checked', String(s.wordWrap));
    els.statusToggle.setAttribute('aria-checked', String(s.statusBar));
    els.restoreToggle.setAttribute('aria-checked', String(s.restoreTabs));

    const checks = {
      'toggle-wrap': s.wordWrap,
      'toggle-status': s.statusBar,
      'theme-system': s.theme === 'system',
      'theme-light': s.theme === 'light',
      'theme-dark': s.theme === 'dark',
    };
    for (const [action, on] of Object.entries(checks)) {
      const item = els.menubar.querySelector(`[data-action="${action}"]`);
      if (item) {
        item.classList.toggle('checked', on);
        item.setAttribute('aria-checked', String(on));
      }
    }
  }

  function setTheme(theme) {
    state.settings.theme = theme;
    applyTheme();
    syncSettingsUI();
    schedulePersist();
  }

  function setZoom(value) {
    state.zoom = clamp(Math.round(value), ZOOM_MIN, ZOOM_MAX);
    applyTextSettings();
    updateStatus();
    schedulePersist();
  }

  function updateSetting(key, value) {
    state.settings[key] = value;
    applyTextSettings();
    if (key === 'theme') applyTheme();
    if (!els.findBar.hidden) { refreshFindMatchesForPane(); updateFindCount(); }
    schedulePersist();
  }

  darkMq.addEventListener('change', () => {
    if (state.settings.theme === 'system') applyTheme();
  });

  /* ------------------------------------------------------------------------
     Toasts
     ------------------------------------------------------------------------ */

  function toast(message, type = 'info') {
    const el = document.createElement('div');
    el.className = 'toast' + (type === 'error' ? ' error' : '');
    const svg = document.createElementNS(SVG_NS, 'svg');
    svg.setAttribute('class', 'icon');
    const use = document.createElementNS(SVG_NS, 'use');
    use.setAttribute('href', type === 'error' ? '#i-warning' : '#i-check');
    svg.appendChild(use);
    const span = document.createElement('span');
    span.textContent = message;
    el.append(svg, span);
    els.toastRegion.appendChild(el);
    while (els.toastRegion.children.length > 3) els.toastRegion.firstElementChild.remove();
    setTimeout(() => {
      el.classList.add('out');
      setTimeout(() => el.remove(), 260);
    }, 2400);
  }

  /* ------------------------------------------------------------------------
     Tabs — creation, activation, closing, reordering
     ------------------------------------------------------------------------ */

  function createTabElement(tab) {
    const el = document.createElement('div');
    el.className = 'tab';
    el.dataset.id = tab.id;
    el.setAttribute('role', 'tab');
    el.setAttribute('aria-selected', 'false');
    el.draggable = true;
    el.tabIndex = -1;

    const title = document.createElement('span');
    title.className = 'tab-title';
    title.textContent = tab.title;

    const dot = document.createElement('span');
    dot.className = 'tab-dirty';
    dot.title = 'Unsaved changes';
    dot.setAttribute('aria-hidden', 'true');

    const close = document.createElement('button');
    close.type = 'button';
    close.className = 'tab-close';
    close.title = 'Close tab (Ctrl+W)';
    const icon = document.createElementNS(SVG_NS, 'svg');
    icon.setAttribute('class', 'icon');
    const use = document.createElementNS(SVG_NS, 'use');
    use.setAttribute('href', '#i-close');
    icon.appendChild(use);
    close.appendChild(icon);

    el.append(title, dot, close);
    return el;
  }

  function createPane(tab) {
    const pane = document.createElement('textarea');
    pane.className = 'editor';
    pane.spellcheck = false;
    pane.autocapitalize = 'off';
    pane.autocomplete = 'off';
    pane.setAttribute('autocorrect', 'off');
    pane.setAttribute('wrap', state.settings.wordWrap ? 'soft' : 'off');
    pane.value = tab.content;
    pane.placeholder = 'Start typing…';
    pane.hidden = true;
    if (!state.settings.wordWrap) pane.classList.add('nowrap');
    return pane;
  }

  function addTab(opts = {}) {
    const content = typeof opts.content === 'string' ? opts.content : '';
    const tab = {
      id: opts.id || uid(),
      title: opts.title || 'Untitled',
      content,
      savedContent: opts.savedContent !== undefined ? opts.savedContent : content,
      eol: opts.eol === 'lf' ? 'lf' : 'crlf',
      handle: opts.handle || null,
      el: null,
      pane: null,
    };

    tab.el = createTabElement(tab);
    tab.pane = createPane(tab);
    els.panes.appendChild(tab.pane);

    wireTabEvents(tab);

    let index = state.tabs.length;
    if (opts.afterId) {
      const afterIdx = state.tabs.findIndex((t) => t.id === opts.afterId);
      if (afterIdx !== -1) index = afterIdx + 1;
    }
    state.tabs.splice(index, 0, tab);
    const nextTab = state.tabs[index + 1];
    els.tabs.insertBefore(tab.el, nextTab ? nextTab.el : null);

    refreshTab(tab);
    if (opts.activate !== false) activateTab(tab.id);
    else { schedulePersist(); updateEmptyState(); }
    return tab;
  }

  function wireTabEvents(tab) {
    const { el, pane } = tab;

    el.addEventListener('click', (e) => {
      if (e.target.closest('.tab-close')) {
        e.stopPropagation();
        requestCloseTabs([tab.id]);
        return;
      }
      activateTab(tab.id);
    });
    el.addEventListener('auxclick', (e) => {
      if (e.button === 1) { e.preventDefault(); requestCloseTabs([tab.id]); }
    });
    el.addEventListener('contextmenu', (e) => {
      e.preventDefault();
      showTabContextMenu(tab.id, e.clientX, e.clientY);
    });
    el.addEventListener('keydown', (e) => {
      if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); activateTab(tab.id); }
    });

    // Drag to reorder
    el.addEventListener('dragstart', (e) => {
      dragTabId = tab.id;
      e.dataTransfer.effectAllowed = 'move';
      try { e.dataTransfer.setData('text/plain', tab.id); } catch { /* ignore */ }
      setTimeout(() => { if (dragTabId === tab.id) el.classList.add('dragging'); }, 0);
      closeMenus();
    });
    el.addEventListener('dragend', finishDrag);

    pane.addEventListener('input', () => {
      tab.content = pane.value;
      refreshTab(tab);
      scheduleStatus();
      schedulePersist();
      if (!els.findBar.hidden) {
        refreshFindMatchesForPane();
        updateFindCount();
      }
    });
    for (const evt of ['keyup', 'mouseup', 'click', 'focus', 'select']) {
      pane.addEventListener(evt, scheduleStatus);
    }
  }

  function refreshTab(tab) {
    const dirty = isDirty(tab);
    tab.el.classList.toggle('dirty', dirty);
    const titleEl = tab.el.querySelector('.tab-title');
    titleEl.textContent = tab.title;
    titleEl.title = tab.title + (dirty ? ' — Unsaved changes' : '');
    tab.el.querySelector('.tab-close').setAttribute('aria-label', `Close ${tab.title}`);
    tab.pane.setAttribute('aria-label', tab.title);
    if (tab.id === state.activeId) updateWindowTitle();
  }

  function updateWindowTitle() {
    const tab = getActiveTab();
    if (!tab) { document.title = 'Notepad'; return; }
    document.title = `${isDirty(tab) ? '● ' : ''}${tab.title} - Notepad`;
  }

  function updateEmptyState() {
    const empty = state.tabs.length === 0;
    els.emptyState.hidden = !empty;
    els.statusBar.classList.toggle('is-empty', empty);
    if (empty) {
      els.statusPos.textContent = '';
      els.statusChars.textContent = '';
      els.statusWords.textContent = '';
    }
  }

  function activateTab(id, { focusPane = true } = {}) {
    if (!state.tabs.some((t) => t.id === id)) {
      id = state.tabs.length ? state.tabs[0].id : null;
    }
    state.activeId = id;
    for (const tab of state.tabs) {
      const active = tab.id === id;
      tab.pane.hidden = !active;
      tab.el.classList.toggle('active', active);
      tab.el.setAttribute('aria-selected', active ? 'true' : 'false');
      tab.el.tabIndex = active ? 0 : -1;
    }
    updateEmptyState();
    const tab = getActiveTab();
    if (tab) {
      if (focusPane) tab.pane.focus({ preventScroll: true });
      try { tab.el.scrollIntoView({ block: 'nearest', inline: 'nearest' }); } catch { /* ignore */ }
      updateStatus();
      if (!els.findBar.hidden) { refreshFindMatchesForPane(); updateFindCount(); }
    }
    updateWindowTitle();
    closeMenus();
    hideContextMenu();
    schedulePersist();
  }

  function cycleTab(dir) {
    if (state.tabs.length < 2) return;
    const idx = state.tabs.findIndex((t) => t.id === state.activeId);
    const next = (idx + dir + state.tabs.length) % state.tabs.length;
    activateTab(state.tabs[next].id);
  }

  function removeTab(tab) {
    const idx = state.tabs.indexOf(tab);
    if (idx === -1) return;
    const wasActive = state.activeId === tab.id;
    state.tabs.splice(idx, 1);
    tab.el.remove();
    tab.pane.remove();
    deleteHandle(tab.id);
    tab.handle = null;

    if (wasActive) {
      const neighbor = state.tabs[idx] || state.tabs[idx - 1] || null;
      if (neighbor) activateTab(neighbor.id);
      else {
        state.activeId = null;
        updateEmptyState();
        updateWindowTitle();
        if (!els.findBar.hidden) { refreshFindMatchesForPane(); updateFindCount(); }
      }
    } else {
      updateEmptyState();
    }
    schedulePersist();
  }

  // Returns true when the tab was closed.
  async function requestCloseTab(id) {
    const tab = getTab(id);
    if (!tab) return true;
    if (!isDirty(tab)) { removeTab(tab); return true; }
    activateTab(tab.id, { focusPane: false });
    const choice = await showModal({
      title: 'Notepad',
      message: `Do you want to save changes to ${tab.title}?`,
      buttons: [
        { label: 'Save', value: 'save', variant: 'accent', primary: true },
        { label: "Don't save", value: 'discard' },
        { label: 'Cancel', value: 'cancel' },
      ],
    });
    if (choice === 'save') {
      const saved = await saveTab(tab);
      if (!saved) return false;
      if (getTab(id)) removeTab(tab);
      return true;
    }
    if (choice === 'discard') {
      if (getTab(id)) removeTab(tab);
      return true;
    }
    return false;
  }

  async function requestCloseTabs(ids) {
    for (const id of ids) {
      if (!getTab(id)) continue;
      // requestCloseTab activates a dirty tab first so the prompt refers to it.
      const closed = await requestCloseTab(id);
      if (!closed) break;
    }
  }

  /* ------------------------------------------------------------------------
     File operations — open, save, save as
     ------------------------------------------------------------------------ */

  function readFileText(file) {
    if (typeof file.text === 'function') return file.text().then((t) => t.replace(/^\uFEFF/, ''));
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onload = () => resolve(String(reader.result || '').replace(/^\uFEFF/, ''));
      reader.onerror = () => reject(reader.error || new Error('Read failed'));
      reader.readAsText(file);
    });
  }

  function detectEol(text) {
    if (/\r\n/.test(text)) return 'crlf';
    if (/\n/.test(text)) return 'lf';
    return 'crlf';
  }

  function addOpenedTab(name, rawText, handle) {
    const eol = detectEol(rawText);
    const content = rawText.replace(/\r\n?/g, '\n');
    const tab = addTab({ title: name || 'Untitled', content, savedContent: content, eol, handle: handle || null });
    if (handle) storeHandle(tab.id, handle);
    return tab;
  }

  async function openFile() {
    if (!hasFSAccess) {
      els.filePickerFallback.click();
      return;
    }
    try {
      const handles = await window.showOpenFilePicker({
        multiple: true,
        types: [{
          description: 'Text documents',
          accept: {
            'text/plain': ['.txt', '.md', '.markdown', '.log', '.csv', '.json', '.xml', '.html', '.htm', '.css', '.js', '.ts', '.py', '.java', '.c', '.cpp', '.h', '.cs', '.ini', '.yml', '.yaml', '.sql'],
          },
        }],
      });
      for (const handle of handles) {
        try {
          const file = await handle.getFile();
          if (file.size > 8 * 1024 * 1024 && !window.confirm(`${file.name} is large (${(file.size / 1048576).toFixed(1)} MB). Open it anyway?`)) continue;
          const raw = await readFileText(file);
          addOpenedTab(file.name, raw, handle);
        } catch (err) {
          if (err && err.name === 'AbortError') continue;
          toast(`Could not open file: ${err && err.message ? err.message : err}`, 'error');
        }
      }
    } catch (err) {
      if (err && err.name === 'AbortError') return;
      toast(`Could not open file: ${err && err.message ? err.message : err}`, 'error');
    }
  }

  els.filePickerFallback.addEventListener('change', async () => {
    const files = Array.from(els.filePickerFallback.files || []);
    els.filePickerFallback.value = '';
    for (const file of files) {
      try {
        const raw = await readFileText(file);
        addOpenedTab(file.name, raw, null);
      } catch (err) {
        toast(`Could not open ${file.name}`, 'error');
      }
    }
  });

  const suggestFileName = (title) => (!title || /^untitled$/i.test(title.trim()) ? 'Untitled.txt' : title);

  // The textarea always holds "\n" newlines; convert to the tab's chosen EOL when writing.
  const serializeForDisk = (tab) => (tab.eol === 'crlf' ? tab.content.replace(/\n/g, '\r\n') : tab.content.replace(/\r/g, ''));

  async function saveTab(tab = getActiveTab(), { saveAs = false } = {}) {
    if (!tab) return false;
    const data = serializeForDisk(tab);
    try {
      if (hasFSAccess) {
        let handle = tab.handle;
        let pickedNew = false;
        if (!handle || saveAs) {
          handle = await window.showSaveFilePicker({
            suggestedName: suggestFileName(tab.title),
            types: [{ description: 'Text documents', accept: { 'text/plain': ['.txt'] } }],
          });
          pickedNew = true;
        }
        const writable = await handle.createWritable();
        await writable.write(data);
        await writable.close();
        if (pickedNew || !tab.handle) {
          tab.handle = handle;
          storeHandle(tab.id, handle);
        }
        if (pickedNew) tab.title = handle.name || tab.title;
        tab.savedContent = tab.content;
        refreshTab(tab);
        updateStatus();
        schedulePersist();
        toast(`Saved ${tab.title}`);
        return true;
      }

      // Fallback for browsers without the File System Access API: download the file.
      const blob = new Blob([data], { type: 'text/plain;charset=utf-8' });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = suggestFileName(tab.title);
      document.body.appendChild(a);
      a.click();
      a.remove();
      setTimeout(() => URL.revokeObjectURL(url), 2000);
      tab.savedContent = tab.content;
      refreshTab(tab);
      schedulePersist();
      toast(`Downloaded ${suggestFileName(tab.title)}`);
      return true;
    } catch (err) {
      if (err && err.name === 'AbortError') return false;
      toast('Could not save: ' + (err && err.message ? err.message : err), 'error');
      return false;
    }
  }

  /* ------------------------------------------------------------------------
     Text insertion helpers
     ------------------------------------------------------------------------ */

  function insertTextAtCaret(text) {
    const tab = getActiveTab();
    if (!tab) return;
    const pane = tab.pane;
    pane.focus({ preventScroll: true });
    let ok = false;
    try { ok = document.execCommand('insertText', false, text); } catch { ok = false; }
    if (!ok) {
      const start = pane.selectionStart, end = pane.selectionEnd;
      pane.setRangeText(text, start, end, 'end');
      pane.dispatchEvent(new Event('input', { bubbles: true }));
    }
  }

  function replaceRange(pane, start, end, text) {
    pane.focus({ preventScroll: true });
    pane.setSelectionRange(start, end);
    let ok = false;
    try { ok = document.execCommand('insertText', false, text); } catch { ok = false; }
    if (!ok) {
      pane.setRangeText(text, start, end, 'end');
      pane.dispatchEvent(new Event('input', { bubbles: true }));
    }
  }

  function insertDateTime() {
    if (!getActiveTab()) return;
    const d = new Date();
    const stamp = `${d.toLocaleTimeString([], { hour: 'numeric', minute: 'numeric' })} ${d.toLocaleDateString()}`;
    insertTextAtCaret(stamp);
  }

  /* ------------------------------------------------------------------------
     Modal dialog
     ------------------------------------------------------------------------ */

  function showModal({ title, message, buttons, warning = false }) {
    closeMenus();
    hideContextMenu();
    if (modalResolver) closeModal('cancel');
    return new Promise((resolve) => {
      modalResolver = resolve;
      els.modalTitle.textContent = title;
      els.modalMessage.textContent = message;
      els.modalMessage.hidden = !message;
      els.modal.classList.toggle('warning', warning);
      els.modalActions.innerHTML = '';
      for (const b of buttons) {
        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'btn' + (b.variant ? ' ' + b.variant : '');
        btn.textContent = b.label;
        if (b.primary) btn.dataset.primary = '1';
        btn.addEventListener('click', () => closeModal(b.value));
        els.modalActions.appendChild(btn);
      }
      els.modalLayer.hidden = false;
      const focusBtn = els.modalActions.querySelector('[data-primary]') || els.modalActions.querySelector('button:last-child');
      if (focusBtn) focusBtn.focus();
    });
  }

  function closeModal(value) {
    if (els.modalLayer.hidden) return;
    els.modalLayer.hidden = true;
    const resolve = modalResolver;
    modalResolver = null;
    if (resolve) resolve(value);
    const tab = getActiveTab();
    if (tab && !settingsOpen) tab.pane.focus({ preventScroll: true });
  }

  els.modalBackdrop.addEventListener('click', () => closeModal('cancel'));

  function trapFocus(e, container) {
    const items = $$('button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])', container)
      .filter((el) => !el.disabled && el.offsetParent !== null);
    if (!items.length) return;
    const first = items[0], last = items[items.length - 1];
    if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
    else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
  }

  /* ------------------------------------------------------------------------
     Tab context menu
     ------------------------------------------------------------------------ */

  let ctxTabId = null;

  function showTabContextMenu(tabId, x, y) {
    const tab = getTab(tabId);
    if (!tab) return;
    closeMenus();
    ctxTabId = tabId;
    const idx = state.tabs.indexOf(tab);
    const menu = els.tabContextMenu;
    const items = $$('[data-ctx]', menu);
    const setDisabled = (name, disabled) => {
      const item = menu.querySelector(`[data-ctx="${name}"]`);
      if (item) { item.classList.toggle('disabled', disabled); item.setAttribute('aria-disabled', String(disabled)); }
    };
    setDisabled('close-others', state.tabs.length < 2);
    setDisabled('close-right', idx === state.tabs.length - 1);

    menu.hidden = false;
    menu.style.left = '0px';
    menu.style.top = '0px';
    const rect = menu.getBoundingClientRect();
    const left = clamp(x, 8, Math.max(8, window.innerWidth - rect.width - 8));
    const top = clamp(y, 8, Math.max(8, window.innerHeight - rect.height - 8));
    menu.style.left = left + 'px';
    menu.style.top = top + 'px';
    const firstEnabled = items.find((i) => !i.classList.contains('disabled'));
    if (firstEnabled) firstEnabled.focus({ preventScroll: true });
  }

  function hideContextMenu() {
    if (!els.tabContextMenu.hidden) els.tabContextMenu.hidden = true;
    ctxTabId = null;
  }

  els.tabContextMenu.addEventListener('click', (e) => {
    const item = e.target.closest('[data-ctx]');
    if (!item || item.classList.contains('disabled')) return;
    const tab = getTab(ctxTabId);
    const action = item.dataset.ctx;
    hideContextMenu();
    if (!tab) return;
    const idx = state.tabs.indexOf(tab);
    switch (action) {
      case 'rename': {
        const name = window.prompt('Rename tab', tab.title);
        if (name && name.trim()) { tab.title = name.trim(); refreshTab(tab); schedulePersist(); }
        break;
      }
      case 'duplicate': {
        addTab({ title: tab.title, content: tab.content, savedContent: null, eol: tab.eol, afterId: tab.id, handle: null });
        break;
      }
      case 'close':
        requestCloseTabs([tab.id]);
        break;
      case 'close-others':
        requestCloseTabs(state.tabs.filter((t) => t.id !== tab.id).map((t) => t.id));
        break;
      case 'close-right':
        requestCloseTabs(state.tabs.slice(idx + 1).map((t) => t.id));
        break;
    }
  });

  /* ------------------------------------------------------------------------
     Tab drag & drop reordering
     ------------------------------------------------------------------------ */

  let dragTabId = null;
  let dragTarget = null;

  function clearDragMarks() {
    for (const t of state.tabs) t.el.classList.remove('drag-over-left', 'drag-over-right');
  }

  function finishDrag() {
    const dragging = dragTabId ? getTab(dragTabId) : null;
    if (dragging) dragging.el.classList.remove('dragging');
    dragTabId = null;
    dragTarget = null;
    clearDragMarks();
  }

  els.tabs.addEventListener('dragover', (e) => {
    if (!dragTabId) return;
    e.preventDefault();
    if (e.dataTransfer) e.dataTransfer.dropEffect = 'move';
    const targetEl = e.target.closest('.tab');
    clearDragMarks();
    if (!targetEl || targetEl.dataset.id === dragTabId) { dragTarget = null; return; }
    const r = targetEl.getBoundingClientRect();
    const after = e.clientX > r.left + r.width / 2;
    targetEl.classList.add(after ? 'drag-over-right' : 'drag-over-left');
    dragTarget = { id: targetEl.dataset.id, after };
  });

  els.tabs.addEventListener('drop', (e) => {
    if (!dragTabId) return;
    e.preventDefault();
    const sourceId = dragTabId;
    const target = dragTarget;
    finishDrag();
    if (!target || target.id === sourceId) return;
    const from = state.tabs.findIndex((t) => t.id === sourceId);
    if (from === -1) return;
    const [moved] = state.tabs.splice(from, 1);
    let to = state.tabs.findIndex((t) => t.id === target.id);
    if (target.after) to += 1;
    state.tabs.splice(to, 0, moved);
    for (const t of state.tabs) els.tabs.appendChild(t.el);
    schedulePersist();
  });

  // Vertical wheel scrolls the tab strip horizontally when tabs overflow.
  els.tabs.addEventListener('wheel', (e) => {
    if (els.tabs.scrollWidth <= els.tabs.clientWidth) return;
    if (Math.abs(e.deltaY) > Math.abs(e.deltaX)) {
      els.tabs.scrollLeft += e.deltaY;
      e.preventDefault();
    }
  }, { passive: false });

  /* ------------------------------------------------------------------------
     Menu bar
     ------------------------------------------------------------------------ */

  function closeMenus() {
    for (const menu of $$('.menu', els.menubar)) {
      menu.classList.remove('open');
      const trigger = menu.querySelector('.menu-trigger');
      if (trigger) trigger.setAttribute('aria-expanded', 'false');
    }
  }

  function openMenu(menu) {
    closeMenus();
    hideContextMenu();
    menu.classList.add('open');
    menu.querySelector('.menu-trigger')?.setAttribute('aria-expanded', 'true');
  }

  els.menubar.addEventListener('click', (e) => {
    const trigger = e.target.closest('.menu-trigger');
    if (!trigger) return;
    const menu = trigger.closest('.menu');
    if (menu.classList.contains('open')) closeMenus();
    else openMenu(menu);
  });

  els.menubar.addEventListener('mouseover', (e) => {
    const trigger = e.target.closest('.menu-trigger');
    if (!trigger) return;
    const menu = trigger.closest('.menu');
    if (els.menubar.querySelector('.menu.open') && !menu.classList.contains('open')) openMenu(menu);
  });

  // Keep keyboard focus in the editor while using menus so Undo/Redo/Cut/Copy/Paste apply to it.
  els.menubar.addEventListener('mousedown', (e) => {
    if (e.target.closest('.menu-trigger, .menu-item')) e.preventDefault();
  });

  document.addEventListener('pointerdown', (e) => {
    if (!e.target.closest('.menu')) closeMenus();
    if (!e.target.closest('#tabContextMenu')) hideContextMenu();
  });
  window.addEventListener('blur', () => { closeMenus(); hideContextMenu(); });
  window.addEventListener('resize', () => { hideContextMenu(); });

  /* ------------------------------------------------------------------------
     Status bar
     ------------------------------------------------------------------------ */

  let statusFrame = 0;
  function scheduleStatus() {
    if (statusFrame) return;
    statusFrame = requestAnimationFrame(() => { statusFrame = 0; updateStatus(); });
  }

  function updateStatus() {
    const tab = getActiveTab();
    if (!tab) {
      els.statusPos.textContent = '';
      els.statusChars.textContent = '';
      els.statusWords.textContent = '';
      return;
    }
    const pane = tab.pane;
    const text = tab.content;
    const selStart = pane.selectionStart ?? 0;

    // Line / column of the caret (1-based), scanning newline by newline.
    let line = 1, lastNl = -1;
    for (let i = 0; i < selStart; i++) {
      const nl = text.indexOf('\n', i);
      if (nl === -1 || nl >= selStart) break;
      line++;
      lastNl = nl;
      i = nl;
    }
    const col = selStart - lastNl;
    els.statusPos.textContent = `Ln ${line}, Col ${col}`;
    els.statusChars.textContent = `${text.length.toLocaleString()} ${text.length === 1 ? 'character' : 'characters'}`;
    const words = text.trim() ? (text.match(/\S+/g) || []).length : 0;
    els.statusWords.textContent = `${words.toLocaleString()} ${words === 1 ? 'word' : 'words'}`;
    els.eolBtn.textContent = tab.eol === 'crlf' ? 'Windows (CRLF)' : 'Unix (LF)';
    els.eolBtn.title = 'Click to switch line endings (applied when saving)';
    els.zoomBtn.textContent = state.zoom + '%';
    els.wrapLabel.textContent = state.settings.wordWrap ? 'Word wrap' : 'No wrap';
  }

  els.eolBtn.addEventListener('click', () => {
    const tab = getActiveTab();
    if (!tab) return;
    tab.eol = tab.eol === 'crlf' ? 'lf' : 'crlf';
    updateStatus();
    schedulePersist();
    toast('Line endings: ' + (tab.eol === 'crlf' ? 'Windows (CRLF)' : 'Unix (LF)'));
  });

  els.zoomBtn.addEventListener('click', () => {
    if (state.zoom !== 100) {
      setZoom(100);
      toast('Zoom reset to 100%');
    } else {
      toast('Zoom 100% — use Ctrl + / Ctrl − or Ctrl + mouse wheel');
    }
  });

  // Ctrl + mouse wheel zoom (like Notepad)
  els.workspace.addEventListener('wheel', (e) => {
    if (!e.ctrlKey) return;
    e.preventDefault();
    if (e.deltaY === 0) return;
    setZoom(state.zoom + (e.deltaY < 0 ? ZOOM_STEP : -ZOOM_STEP));
  }, { passive: false });

  /* ------------------------------------------------------------------------
     Find & replace
     ------------------------------------------------------------------------ */

  function computeMatches(text, query, matchCase) {
    const result = [];
    if (!query) return result;
    const haystack = matchCase ? text : text.toLowerCase();
    const needle = matchCase ? query : query.toLowerCase();
    if (!needle) return result;
    let from = 0;
    for (;;) {
      const i = haystack.indexOf(needle, from);
      if (i === -1) break;
      result.push({ start: i, end: i + needle.length });
      from = i + needle.length;
    }
    return result;
  }

  function refreshFindMatchesForPane() {
    const tab = getActiveTab();
    const pane = tab ? tab.pane : null;
    const query = els.findInput.value;
    find.matches = pane && query ? computeMatches(pane.value, query, find.matchCase) : [];
    return find.matches;
  }

  function revealIndex(pane, index) {
    const text = pane.value;
    let line = 0;
    for (let i = 0; i < index; i++) {
      const nl = text.indexOf('\n', i);
      if (nl === -1 || nl >= index) break;
      line++;
      i = nl;
    }
    const cs = getComputedStyle(pane);
    const lineHeight = parseFloat(cs.lineHeight) || parseFloat(cs.fontSize) * 1.55 || 22;
    const padTop = parseFloat(cs.paddingTop) || 18;
    const y = padTop + line * lineHeight;
    const top = pane.scrollTop;
    const bottom = top + pane.clientHeight;
    if (y < top + lineHeight) pane.scrollTop = Math.max(0, y - lineHeight * 2);
    else if (y + lineHeight > bottom - lineHeight) pane.scrollTop = y - pane.clientHeight + lineHeight * 4;
  }

  function selectMatchAt(pane, match) {
    pane.setSelectionRange(match.start, match.end);
    revealIndex(pane, match.start);
  }

  function updateFindCount() {
    const tab = getActiveTab();
    const pane = tab ? tab.pane : null;
    const query = els.findInput.value;
    const n = find.matches.length;
    els.findCount.classList.remove('no-results');
    if (!query) { els.findCount.textContent = ''; return; }
    if (n === 0) {
      els.findCount.textContent = 'No results';
      els.findCount.classList.add('no-results');
      return;
    }
    let label = `${n} ${n === 1 ? 'match' : 'matches'}`;
    if (pane) {
      const idx = find.matches.findIndex((m) => m.start === pane.selectionStart && m.end === pane.selectionEnd);
      if (idx !== -1) label = `${idx + 1} of ${n}`;
    }
    els.findCount.textContent = label;
  }

  function refreshFind({ select = false } = {}) {
    const tab = getActiveTab();
    const pane = tab ? tab.pane : null;
    const matches = refreshFindMatchesForPane();
    if (select && pane && matches.length) {
      // Preview the first match at or after the caret (wrapping to the first match).
      let idx = matches.findIndex((m) => m.start >= pane.selectionStart);
      if (idx === -1) idx = 0;
      selectMatchAt(pane, matches[idx]);
    }
    updateFindCount();
  }

  function findNavigate(forward) {
    if (els.findBar.hidden) return;
    const tab = getActiveTab();
    if (!tab) return;
    const pane = tab.pane;
    const matches = refreshFindMatchesForPane();
    if (!matches.length) { updateFindCount(); return; }
    let idx;
    if (forward) {
      idx = matches.findIndex((m) => m.start >= pane.selectionEnd);
      if (idx === -1) idx = 0;
    } else {
      idx = -1;
      for (let i = matches.length - 1; i >= 0; i--) {
        if (matches[i].end <= pane.selectionStart) { idx = i; break; }
      }
      if (idx === -1) idx = matches.length - 1;
    }
    selectMatchAt(pane, matches[idx]);
    updateFindCount();
  }

  function openFind(mode) {
    if (!getActiveTab()) addTab();
    const tab = getActiveTab();
    if (!tab) return;
    const pane = tab.pane;
    const selected = pane.value.slice(pane.selectionStart, pane.selectionEnd);
    const seed = selected && !selected.includes('\n') && selected.length <= 200 ? selected : null;
    find.showReplace = mode === 'replace';
    els.replaceRow.hidden = !find.showReplace;
    els.findReplaceToggle.classList.remove('hidden');
    els.findReplaceToggle.setAttribute('aria-expanded', String(find.showReplace));
    els.findBar.hidden = false;
    if (seed) els.findInput.value = seed;
    refreshFind({ select: true });
    els.findInput.focus();
    els.findInput.select();
  }

  function closeFind() {
    els.findBar.hidden = true;
    find.matches = [];
    const tab = getActiveTab();
    if (tab && !settingsOpen) tab.pane.focus({ preventScroll: true });
  }

  function replaceOne() {
    const tab = getActiveTab();
    if (!tab) return;
    const pane = tab.pane;
    const replacement = els.replaceInput.value;
    const matches = refreshFindMatchesForPane();
    if (!matches.length) { updateFindCount(); return; }
    let idx = matches.findIndex((m) => m.start === pane.selectionStart && m.end === pane.selectionEnd);
    if (idx === -1) idx = matches.findIndex((m) => m.start >= pane.selectionEnd);
    if (idx === -1) idx = 0;
    const m = matches[idx];
    replaceRange(pane, m.start, m.end, replacement);
    refreshFindMatchesForPane();
    const caret = pane.selectionEnd;
    let next = find.matches.findIndex((x) => x.start >= caret);
    if (next === -1) next = 0;
    if (find.matches.length) selectMatchAt(pane, find.matches[next]);
    updateFindCount();
    els.replaceInput.focus();
  }

  function replaceAll() {
    const tab = getActiveTab();
    if (!tab) return;
    const pane = tab.pane;
    const replacement = els.replaceInput.value;
    const matches = refreshFindMatchesForPane();
    if (!matches.length) { updateFindCount(); return; }
    const text = pane.value;
    let out = '';
    let last = 0;
    for (const m of matches) {
      out += text.slice(last, m.start) + replacement;
      last = m.end;
    }
    out += text.slice(last);
    const count = matches.length;
    replaceRange(pane, 0, text.length, out);
    refreshFindMatchesForPane();
    updateFindCount();
    els.replaceInput.focus();
    toast(`Replaced ${count} ${count === 1 ? 'occurrence' : 'occurrences'}`);
  }

  els.findInput.addEventListener('input', () => refreshFind({ select: true }));
  els.findInput.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') { e.preventDefault(); findNavigate(!e.shiftKey); }
    else if (e.key === 'Escape') { e.preventDefault(); closeFind(); }
  });
  els.replaceInput.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') { e.preventDefault(); if (e.ctrlKey || e.altKey) replaceAll(); else replaceOne(); }
    else if (e.key === 'Escape') { e.preventDefault(); closeFind(); }
  });
  els.findPrevBtn.addEventListener('click', () => findNavigate(false));
  els.findNextBtn.addEventListener('click', () => findNavigate(true));
  els.findCaseBtn.addEventListener('click', () => {
    find.matchCase = !find.matchCase;
    els.findCaseBtn.setAttribute('aria-pressed', String(find.matchCase));
    refreshFind({ select: true });
  });
  els.findReplaceToggle.addEventListener('click', () => {
    find.showReplace = !find.showReplace;
    els.replaceRow.hidden = !find.showReplace;
    els.findReplaceToggle.setAttribute('aria-expanded', String(find.showReplace));
    refreshFind({ select: true });
    if (find.showReplace) els.replaceInput.focus();
  });
  els.findCloseBtn.addEventListener('click', closeFind);
  els.replaceOneBtn.addEventListener('click', replaceOne);
  els.replaceAllBtn.addEventListener('click', replaceAll);

  /* ------------------------------------------------------------------------
     Settings panel
     ------------------------------------------------------------------------ */

  function openSettings() {
    settingsOpen = true;
    closeMenus();
    hideContextMenu();
    syncSettingsUI();
    els.settingsPanel.classList.add('open');
    els.settingsPanel.setAttribute('aria-hidden', 'false');
    els.settingsScrim.hidden = false;
    setTimeout(() => { if (settingsOpen) els.settingsCloseBtn.focus({ preventScroll: true }); }, 30);
  }

  function closeSettings() {
    if (!settingsOpen) return;
    settingsOpen = false;
    els.settingsPanel.classList.remove('open');
    els.settingsPanel.setAttribute('aria-hidden', 'true');
    els.settingsScrim.hidden = true;
    const tab = getActiveTab();
    if (tab && els.modalLayer.hidden) tab.pane.focus({ preventScroll: true });
  }

  els.settingsBtn.addEventListener('click', openSettings);
  els.settingsCloseBtn.addEventListener('click', closeSettings);
  els.settingsScrim.addEventListener('click', closeSettings);

  els.themeCards.addEventListener('click', (e) => {
    const card = e.target.closest('.theme-card');
    if (card) setTheme(card.dataset.themeChoice);
  });
  els.themeCards.addEventListener('keydown', (e) => {
    if (!['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown'].includes(e.key)) return;
    const order = ['system', 'light', 'dark'];
    const step = e.key === 'ArrowRight' || e.key === 'ArrowDown' ? 1 : -1;
    const idx = (order.indexOf(state.settings.theme) + step + order.length) % order.length;
    setTheme(order[idx]);
    const card = els.themeCards.querySelector(`[data-theme-choice="${order[idx]}"]`);
    if (card) card.focus();
    e.preventDefault();
  });

  els.fontFamilySelect.addEventListener('change', () => {
    updateSetting('fontFamily', els.fontFamilySelect.value);
    scheduleStatus();
  });
  els.fontSizeInput.addEventListener('change', () => {
    const n = parseInt(els.fontSizeInput.value, 10);
    const size = Number.isFinite(n) ? clamp(n, FONT_MIN, FONT_MAX) : state.settings.fontSize;
    els.fontSizeInput.value = String(size);
    updateSetting('fontSize', size);
    scheduleStatus();
  });
  els.fontDecBtn.addEventListener('click', () => {
    updateSetting('fontSize', clamp(state.settings.fontSize - 1, FONT_MIN, FONT_MAX));
    scheduleStatus();
  });
  els.fontIncBtn.addEventListener('click', () => {
    updateSetting('fontSize', clamp(state.settings.fontSize + 1, FONT_MIN, FONT_MAX));
    scheduleStatus();
  });
  els.wrapToggle.addEventListener('click', () => updateSetting('wordWrap', !state.settings.wordWrap));
  els.statusToggle.addEventListener('click', () => updateSetting('statusBar', !state.settings.statusBar));
  els.restoreToggle.addEventListener('click', () => updateSetting('restoreTabs', !state.settings.restoreTabs));

  /* ------------------------------------------------------------------------
     Actions (menus, empty state)
     ------------------------------------------------------------------------ */

  function runOnPane(fn) {
    const tab = getActiveTab();
    if (!tab) return;
    fn(tab.pane);
    scheduleStatus();
    schedulePersist();
  }

  async function pasteFromClipboard() {
    const tab = getActiveTab();
    if (!tab) return;
    const pane = tab.pane;
    try {
      if (navigator.clipboard && typeof navigator.clipboard.readText === 'function') {
        const text = await navigator.clipboard.readText();
        replaceRange(pane, pane.selectionStart, pane.selectionEnd, text);
        return;
      }
    } catch { /* permission denied or insecure context */ }
    pane.focus({ preventScroll: true });
    toast('Press Ctrl+V to paste into the editor.');
  }

  const actions = {
    'new-tab': () => addTab(),
    'new-window': () => {
      const url = new URL(location.href);
      url.search = '?fresh=1';
      url.hash = '';
      window.open(url.href, '_blank');
    },
    'open': openFile,
    'save': () => saveTab(),
    'save-as': () => saveTab(getActiveTab(), { saveAs: true }),
    'close-tab': () => {
      const tab = getActiveTab();
      if (tab) requestCloseTabs([tab.id]);
    },
    'open-settings': openSettings,
    'undo': () => runOnPane((pane) => { pane.focus({ preventScroll: true }); document.execCommand('undo'); }),
    'redo': () => runOnPane((pane) => { pane.focus({ preventScroll: true }); document.execCommand('redo'); }),
    'cut': () => runOnPane(() => document.execCommand('cut')),
    'copy': () => runOnPane(() => document.execCommand('copy')),
    'paste': pasteFromClipboard,
    'select-all': () => runOnPane((pane) => { pane.focus({ preventScroll: true }); pane.select(); }),
    'find': () => openFind('find'),
    'replace': () => openFind('replace'),
    'insert-date': insertDateTime,
    'zoom-in': () => setZoom(state.zoom + ZOOM_STEP),
    'zoom-out': () => setZoom(state.zoom - ZOOM_STEP),
    'zoom-reset': () => setZoom(100),
    'toggle-wrap': () => updateSetting('wordWrap', !state.settings.wordWrap),
    'toggle-status': () => updateSetting('statusBar', !state.settings.statusBar),
    'theme-system': () => setTheme('system'),
    'theme-light': () => setTheme('light'),
    'theme-dark': () => setTheme('dark'),
  };

  document.addEventListener('click', (e) => {
    const actionEl = e.target.closest('[data-action]');
    if (!actionEl) return;
    const fn = actions[actionEl.dataset.action];
    if (!fn) return;
    e.preventDefault();
    closeMenus();
    fn();
  });

  els.newTabBtn.addEventListener('click', () => addTab());

  /* ------------------------------------------------------------------------
     Global keyboard shortcuts
     ------------------------------------------------------------------------ */

  document.addEventListener('keydown', (e) => {
    // Modal dialog takes priority.
    if (!els.modalLayer.hidden) {
      if (e.key === 'Escape') { e.preventDefault(); closeModal('cancel'); }
      else if (e.key === 'Tab') trapFocus(e, els.modal);
      return;
    }

    const ctrl = e.ctrlKey || e.metaKey;
    const key = e.key.length === 1 ? e.key.toLowerCase() : e.key;
    const tab = getActiveTab();

    // Context menu keyboard navigation.
    if (!els.tabContextMenu.hidden) {
      const items = $$('[data-ctx]:not(.disabled)', els.tabContextMenu);
      const idx = items.indexOf(document.activeElement);
      if (e.key === 'Escape') {
        e.preventDefault();
        hideContextMenu();
        if (tab) tab.pane.focus({ preventScroll: true });
        return;
      }
      if (e.key === 'ArrowDown') { e.preventDefault(); items[(idx + 1) % items.length]?.focus(); return; }
      if (e.key === 'ArrowUp') { e.preventDefault(); items[(idx - 1 + items.length) % items.length]?.focus(); return; }
    }

    // Open menu-bar dropdown keyboard navigation.
    const openMenuEl = els.menubar.querySelector('.menu.open');
    if (openMenuEl && (e.key === 'ArrowDown' || e.key === 'ArrowUp')) {
      e.preventDefault();
      const items = $$('.menu-item:not(.disabled)', openMenuEl);
      let idx = items.indexOf(document.activeElement);
      idx = e.key === 'ArrowDown' ? (idx + 1) % items.length : (idx - 1 + items.length) % items.length;
      if (items[idx]) items[idx].focus();
      return;
    }

    if (e.key === 'Escape') {
      if (settingsOpen) { closeSettings(); e.preventDefault(); return; }
      if (openMenuEl) { closeMenus(); if (tab) tab.pane.focus({ preventScroll: true }); e.preventDefault(); return; }
      if (!els.findBar.hidden) { closeFind(); e.preventDefault(); return; }
      return;
    }

    if (e.key === 'F3') {
      e.preventDefault();
      if (els.findBar.hidden) openFind('find');
      else findNavigate(!e.shiftKey);
      return;
    }
    if (e.key === 'F5') { e.preventDefault(); insertDateTime(); return; }

    if (ctrl && !e.altKey) {
      switch (key) {
        case 'n': e.preventDefault(); if (e.shiftKey) actions['new-window'](); else addTab(); return;
        case 'o': e.preventDefault(); openFile(); return;
        case 's': e.preventDefault(); saveTab(tab, { saveAs: e.shiftKey }); return;
        case 'w': e.preventDefault(); if (tab) requestCloseTabs([tab.id]); return;
        case 'f': e.preventDefault(); openFind('find'); return;
        case 'h': e.preventDefault(); openFind('replace'); return;
        case 'Tab': e.preventDefault(); cycleTab(e.shiftKey ? -1 : 1); return;
        case 'PageDown': e.preventDefault(); cycleTab(1); return;
        case 'PageUp': e.preventDefault(); cycleTab(-1); return;
        case '=': case '+': e.preventDefault(); setZoom(state.zoom + ZOOM_STEP); return;
        case '-': case '_': e.preventDefault(); setZoom(state.zoom - ZOOM_STEP); return;
        case '0': e.preventDefault(); setZoom(100); return;
        default: break;
      }
    }

    // Tab inserts a real tab character in the editor (Shift+Tab still moves focus).
    if (e.key === 'Tab' && !ctrl && !e.altKey && !e.shiftKey && e.target instanceof HTMLTextAreaElement && e.target.classList.contains('editor')) {
      e.preventDefault();
      insertTextAtCaret('\t');
    }
  });

  /* ------------------------------------------------------------------------
     Session lifecycle
     ------------------------------------------------------------------------ */

  window.addEventListener('beforeunload', (e) => {
    persistNow();
    if (state.tabs.some(isDirty)) {
      e.preventDefault();
      e.returnValue = '';
    }
  });
  window.addEventListener('pagehide', persistNow);
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'hidden') persistNow();
  });

  /* ------------------------------------------------------------------------
     Init
     ------------------------------------------------------------------------ */

  async function init() {
    const saved = persistenceEnabled ? loadPersisted() : null;
    let restoredEmptySession = false;

    if (saved) {
      state.settings = sanitizeSettings(saved.settings);
      const z = Number(saved.zoom);
      state.zoom = clamp(Number.isFinite(z) ? Math.round(z) : 100, ZOOM_MIN, ZOOM_MAX);

      if (Array.isArray(saved.tabs) && state.settings.restoreTabs) {
        restoredEmptySession = saved.tabs.length === 0;
        for (const item of saved.tabs) {
          if (!item || typeof item !== 'object') continue;
          const originalId = typeof item.id === 'string' ? item.id : uid();
          let handle = null;
          if (item.handleBacked && hasFSAccess) {
            handle = await loadHandle(originalId);
            if (typeof FileSystemHandle !== 'undefined' && !(handle instanceof FileSystemHandle)) handle = null;
          }
          const id = getTab(originalId) ? uid() : originalId;
          const content = typeof item.content === 'string' ? item.content : '';
          // A null savedContent marks a duplicated/unsaved copy, so keep it dirty across restores.
          const savedContent = item.savedContent === null ? null : (typeof item.savedContent === 'string' ? item.savedContent : content);
          addTab({
            id,
            title: typeof item.title === 'string' && item.title ? item.title : 'Untitled',
            content,
            savedContent,
            eol: item.eol === 'lf' ? 'lf' : 'crlf',
            handle: handle || null,
            activate: false,
          });
        }
      }
      state.activeId = saved.activeId && getTab(saved.activeId) ? saved.activeId : null;
    }

    applyTheme();
    applyTextSettings();

    if (state.tabs.length === 0 && !restoredEmptySession) {
      addTab({ activate: true });
    } else if (state.tabs.length > 0) {
      activateTab(state.activeId || state.tabs[0].id);
    } else {
      updateEmptyState();
      updateWindowTitle();
    }
  }

  init();
})();
