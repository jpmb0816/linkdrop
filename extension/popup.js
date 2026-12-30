const state = document.querySelector('#state');
const form = document.querySelector('form');
const forget = document.querySelector('#forget');
form.onsubmit = event => {
  event.preventDefault();
  localStorage.setItem('browserKey', form.querySelector('input').value.trim());
  location.reload();
};
forget.onclick = () => {
  localStorage.removeItem('browserKey');
  location.reload();
};
function connect() {
  state.textContent = 'In Linkdrop on Windows, open Settings and click Copy browser key. Paste it below.';
  form.hidden = false;
  forget.hidden = true;
}
async function inbox(path = '') {
  const response = await fetch('http://127.0.0.1:47322/inbox' + path, {
    method: 'POST', cache: 'no-store', redirect: 'error',
    headers: {'X-Linkdrop-Browser': localStorage.getItem('browserKey')}
  });
  if (response.status === 403) throw Error('Pair');
  if (!response.ok) throw Error('Inbox unavailable');
  return response;
}

async function load() {
  if (!localStorage.getItem('browserKey')) return connect();
  forget.hidden = false;
  const {id: windowId} = await chrome.windows.getCurrent();
  const items = await (await inbox()).json();
  state.textContent = items.length ? 'Choose a link for this window.' : 'No links waiting.';
  for (const {id, url, name: phone} of items.reverse()) {
    const target = new URL(url);
    if (!['http:', 'https:'].includes(target.protocol)) continue;
    const card = document.createElement('article');
    const name = document.createElement('strong');
    const text = document.createElement('p');
    const open = document.createElement('button');
    name.textContent = phone + ' · ' + target.hostname;
    text.textContent = url;
    open.textContent = 'Open in this window';
    open.onclick = async () => {
      open.disabled = true;
      try {
        const tab = await chrome.tabs.create({windowId, url, active: false});
        await inbox('/' + id);
        card.remove();
        await chrome.tabs.update(tab.id, {active: true});
      } catch {
        state.textContent = 'Check your tabs and reopen Linkdrop.';
      }
    };
    card.append(name, text, open);
    document.querySelector('main').append(card);
  }
}
load().catch(error => {
  if (error.message === 'Pair') return connect();
  state.textContent = 'Open Linkdrop on Windows and try again.';
});
