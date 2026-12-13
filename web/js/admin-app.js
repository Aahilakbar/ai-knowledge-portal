import { $, api, esc, isStaff, state, toast } from './core.js';
import { adminActions, adminChanges, adminForms, adminInputs, adminView, focusQuestionEditor } from './admin.js?v=3';

let loginError = '';

function loginView() {
  return `<main class="admin-login"><form class="panel form" data-f="login">
    <h1>Admin Sign In</h1>
    ${loginError ? `<p class="note bad" role="alert">${esc(loginError)}</p>` : ''}
    <label>Work email<input name="email" type="email" autocomplete="username" required></label>
    <label>Password<input name="password" type="password" autocomplete="current-password" required></label>
    <button class="btn">Sign in</button>
  </form></main>`;
}

async function loadSession() {
  const me = await api('/me');
  state.me = me.guest ? null : me;
  if (isStaff()) state.cfg = await api('/config');
}

async function render() {
  $('#admin-signout').hidden = !isStaff();
  $('#app').innerHTML = isStaff() ? await adminView() : loginView();
  focusQuestionEditor();
}

async function run(fn, ...args) {
  try { if (await fn(...args) !== false) await render(); }
  catch (e) { toast(e.message, 'bad'); }
}

const actions = {
  ...adminActions,
  async signout() {
    await api('/auth/logout', { method: 'POST' });
    location.replace('/admin');
    return false;
  },
};

const forms = {
  ...adminForms,
  async login(fd) {
    try {
      await api('/auth/staff-login', { method: 'POST', body: { email: fd.get('email'), password: fd.get('password') } });
      await loadSession();
      loginError = '';
    } catch (e) {
      loginError = e.message;
      $('#app').innerHTML = loginView();
      $('[name="email"]').value = fd.get('email');
      $('[name="password"]').focus();
      return false;
    }
    return true;
  },
};

document.addEventListener('click', e => {
  const el = e.target.closest('[data-a]');
  const action = el && actions[el.dataset.a];
  if (!action) return;
  e.preventDefault();
  el.disabled = true;
  run(action, el.dataset.v, el).finally(() => { el.disabled = false; });
});
document.addEventListener('change', e => {
  const change = adminChanges[e.target.dataset.c];
  if (change) run(change, e.target);
});
document.addEventListener('input', e => adminInputs[e.target.dataset.i]?.(e.target));
document.addEventListener('submit', e => {
  const form = e.target.closest('[data-f]');
  const submit = form && forms[form.dataset.f];
  if (!submit) return;
  e.preventDefault();
  if (form.dataset.submitting) return;
  form.dataset.submitting = 'true';
  const btn = e.submitter;
  if (btn) btn.disabled = true;
  run(submit, new FormData(form), form, btn).finally(() => {
    delete form.dataset.submitting;
    if (btn) btn.disabled = false;
  });
});

try {
  await loadSession();
  await render();
} catch (e) {
  $('#app').innerHTML = `<main class="wrap"><p class="note bad" role="alert">${esc(e.message)}</p><p><a href="/admin">Try again</a></p></main>`;
}
