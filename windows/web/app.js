'use strict';
const $ = id => document.getElementById(id);
const store = {
  get: key => { try { return localStorage.getItem('linkdrop-' + key); } catch { return null; } },
  set: (key, value) => { try { localStorage.setItem('linkdrop-' + key, value); return true; } catch { return false; } },
  drop: key => { try { localStorage.removeItem('linkdrop-' + key); } catch {} }
};
let token = '', online = false, busy = false;

// The key arrives after #, which browsers never send to a server. Keep it out of the address bar.
function readKey() {
  if (/^#[0-9A-F]{64}$/.test(location.hash)) {
    token = location.hash.slice(1);
    store.set('key', token);
  } else token = token || store.get('key') || '';
  if (location.hash) history.replaceState(null, '', '/');
}

function deviceId() {
  let id = store.get('device');
  if (!id) {
    const b = crypto.getRandomValues(new Uint8Array(16));
    b[6] = b[6] & 15 | 64; b[8] = b[8] & 63 | 128;
    const hex = Array.from(b, x => x.toString(16).padStart(2, '0')).join('');
    id = hex.replace(/^(.{8})(.{4})(.{4})(.{4})(.{12})$/, '$1-$2-$3-$4-$5');
    store.set('device', id);
  }
  return id;
}
function deviceName() {
  const agent = navigator.userAgent;
  if (/iPhone/.test(agent)) return 'iPhone';
  if (/iPad/.test(agent) || /Macintosh/.test(agent) && navigator.maxTouchPoints > 1) return 'iPad';
  if (/Android/.test(agent)) return 'Android browser';
  if (/Macintosh/.test(agent)) return 'Mac';
  if (/Windows/.test(agent)) return 'Windows browser';
  return /Linux/.test(agent) ? 'Linux browser' : 'Browser';
}

async function call(path, options = {}) {
  const stop = new AbortController();
  const timer = setTimeout(() => stop.abort(), 5000);
  try {
    const response = await fetch(path, {...options, cache: 'no-store', signal: stop.signal,
      headers: {...options.headers, Authorization: 'Bearer ' + token}});
    return {status: response.status, text: await response.text()};
  } finally { clearTimeout(timer); }
}

function show() {
  $('pair').hidden = !!token;
  $('app').hidden = $('leave').hidden = !token;
  $('send').disabled = !online || busy;
}
function setState(text, ready) {
  online = ready;
  $('state').textContent = text;
  $('state').classList.toggle('ready', ready);
  show();
}
function disconnect(message) {
  token = '';
  store.drop('key');
  setState(message, false);
}

function showBrowsers(lines) {
  const list = lines.map(line => line.split('|')).filter(f => f.length === 4);
  const select = $('browser');
  // Do not rebuild the list while someone is choosing from it.
  if (document.activeElement === select) return;
  const wanted = store.get('browser') || '';
  const usual = list.find(f => f[3] === 'default');
  const active = list.find(f => f[2] === 'active');
  const options = [['', 'Default browser' + (usual ? ' (' + usual[1] + ')' : '')],
    ['active', 'Active browser' + (active ? ' (' + active[1] + ')' : ' (none open)')],
    ...list.map(f => [f[0], f[1] + ' – ' + f[2]])];
  select.replaceChildren(...options.map(([value, text]) => new Option(text, value)));
  select.value = options.some(o => o[0] === wanted) ? wanted : '';
  $('browsers').textContent = list.map(f => (f[2] === 'closed' ? '○ ' : '● ') + f[1] + ' ' + f[2]).join('   ');
}

async function refresh() {
  if (!token || busy) return show();
  const used = token;
  try {
    const {status, text} = await call('/status');
    if (used !== token) return;
    if (status === 401) return disconnect('This device was disconnected');
    if (status !== 200) return setState('PC is not ready', false);
    const lines = text.split('\n');
    $('pc').textContent = lines[0].split('|')[1] || 'Your PC';
    showBrowsers(lines.slice(1));
    setState('Ready', true);
  } catch { if (used === token) setState('PC is offline', false); }
}

function readLink() {
  const found = $('url').value.match(/https?:\/\/[^\s<>"]+/i);
  let link = '';
  try { if (found) link = new URL(found[0]).href; } catch {}
  const problem = !link ? 'Enter one web link that starts with http:// or https://' :
    link.length > 8000 ? 'This link is too long.' : '';
  $('problem').textContent = problem;
  $('problem').hidden = !problem;
  return problem ? '' : link;
}

function savedLinks() {
  try {
    const list = JSON.parse(store.get('saved') || '[]');
    return Array.isArray(list) ? list.filter(x => /^https?:\/\//i.test(x)) : [];
  } catch { return []; }
}
function setSaved(list) {
  const ok = store.set('saved', JSON.stringify(list));
  showSaved();
  return ok;
}
function showSaved() {
  const list = savedLinks();
  $('none').hidden = list.length > 0;
  $('saved').replaceChildren(...list.map(link => {
    const item = document.createElement('li');
    const name = document.createElement('b');
    const text = document.createElement('p');
    const row = document.createElement('div');
    const use = document.createElement('button');
    const remove = document.createElement('button');
    try { name.textContent = new URL(link).hostname; } catch { name.textContent = 'Link'; }
    text.textContent = link;
    row.className = 'row';
    use.textContent = 'Choose';
    remove.textContent = 'Remove';
    use.onclick = () => {
      $('url').value = link;
      $('problem').hidden = true;
      $('result').textContent = '';
      scrollTo({top: 0, behavior: 'smooth'});
    };
    remove.onclick = () => setSaved(savedLinks().filter(x => x !== link));
    row.append(use, remove);
    item.append(name, text, row);
    return item;
  }));
}

$('keep').onclick = () => {
  const link = readLink();
  if (!link) return;
  const list = savedLinks().filter(x => x !== link);
  if (list.length >= 50) return void ($('result').textContent = 'You have 50 saved links. Send or remove some first.');
  const ok = setSaved([link, ...list]);
  if (ok) $('url').value = '';
  $('result').textContent = ok ? 'Saved on this device' : 'This browser is blocking storage, so the link was not saved.';
};
$('paste').onclick = async () => {
  try { $('url').value = await navigator.clipboard.readText(); readLink(); }
  catch { $('url').focus(); $('result').textContent = 'Press and hold the box above, then tap Paste.'; }
};
$('send').onclick = async () => {
  const link = readLink();
  if (!link || busy || !online) return;
  const open = document.querySelector('[name=mode]:checked').value === 'open';
  busy = true;
  show();
  $('result').textContent = 'Sending…';
  try {
    const {status} = await call('/send', {method: 'POST', body: link, headers: {
      'Content-Type': 'text/plain', 'X-Linkdrop-Phone': deviceId(), 'X-Linkdrop-Name': deviceName(),
      'X-Linkdrop-Mode': open ? 'open' : 'pending', 'X-Linkdrop-Target': $('browser').value}});
    if (status === 201 || status === 202) {
      $('result').textContent = status === 201 ? 'Opened on your PC' : open ? 'Sent. Allow it on your PC to open.' : 'Saved on your PC';
      $('url').value = '';
      setSaved(savedLinks().filter(x => x !== link));
    } else if (status === 401) disconnect('This device was disconnected');
    else $('result').textContent = status === 409 ? 'Your PC has too many links waiting. Open or remove some there first.' :
      status === 400 ? 'Your PC could not read this link.' : 'Could not send the link. Try again.';
  } catch { $('result').textContent = 'Could not confirm the link arrived. Check your PC before sending again.'; }
  busy = false;
  show();
};
$('browser').onchange = () => { store.set('browser', $('browser').value); $('browser').blur(); };
$('leave').onclick = () => {
  if (confirm('Disconnect this device? You will need to scan the code again. Links saved here are kept.')) disconnect('Not connected');
};
for (const input of document.querySelectorAll('[name=mode]')) {
  input.checked = input.value === (store.get('mode') || 'pending');
  input.onchange = () => store.set('mode', input.value);
}
function paint(theme) {
  if (theme === 'system') delete document.documentElement.dataset.theme;
  else document.documentElement.dataset.theme = theme;
}
for (const input of document.querySelectorAll('[name=theme]')) {
  input.checked = input.value === (store.get('theme') || 'system');
  input.onchange = () => { store.set('theme', input.value); paint(input.value); };
}
paint(store.get('theme') || 'system');
readKey();
showSaved();
showBrowsers([]);
setState(token ? 'Connecting…' : 'Not connected', false);
refresh();
setInterval(() => { if (!document.hidden) refresh(); }, 5000);
addEventListener('visibilitychange', () => { if (!document.hidden) refresh(); });
addEventListener('hashchange', () => { readKey(); refresh(); });
