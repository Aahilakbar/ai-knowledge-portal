// Shared helpers: API client, state, formatting. No framework and no build step.
import { T, LANGS } from './i18n.js';
import { cover } from './icons.js';
export { LANGS };

export const $ = (s, r = document) => r.querySelector(s);
export const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
export const fdate = d => d ? new Date(d).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' }) : '';
export const opts = (list, sel, any) => (any !== undefined ? `<option value="">${esc(any)}</option>` : '') +
  list.map(x => { const [v, l] = Array.isArray(x) ? x : [x, x]; return `<option value="${esc(v)}"${String(v) === String(sel ?? '') ? ' selected' : ''}>${esc(l)}</option>`; }).join('');

let savedLang = 'en';
try { savedLang = localStorage.getItem('akp-lang') || 'en'; } catch { /* storage unavailable */ }

export const state = {
  lang: savedLang,
  me: null,          // signed-in user, or null for a guest
  cfg: null,         // /api/config
  progress: {},      // resourceId -> 'ip' | 'done'
  saved: new Map(),  // resourceId -> card (guest: this visit only; learner: mirrored from the server)
  guestAttempts: [], // guest literacy results, this visit only (OD-02)
  flash: '',
};

export const t = k => (T[state.lang] && T[state.lang][k]) || T.en[k] || k;
export const AUD = ['youth', 'pro', 'ent', 'fam', 'sen', 'vol', 'edu'];
export const LVL = ['beg', 'int', 'adv'];
export const DURS = [['short', 'Under a day'], ['medium', 'Days to weeks'], ['long', 'Months'], ['self', 'Self-paced / varies']];
export const isStaff = () => !!state.me && state.me.role !== 'learner';
export const isLearner = () => !!state.me && state.me.role === 'learner';

export async function api(path, { method = 'GET', body, form } = {}) {
  const r = await fetch('/api' + path, {
    method, credentials: 'same-origin',
    headers: body ? { 'Content-Type': 'application/json' } : undefined,
    body: form || (body ? JSON.stringify(body) : undefined),
  });
  if (r.status === 204) return null;
  const data = await r.json().catch(() => null);
  if (!r.ok) {
    throw new Error(data?.error || ({
      401: 'Please sign in to do that.', 403: 'You are not authorised to do that. The attempt was recorded.',
      404: 'That item could not be found.', 429: 'Too many requests. Wait a minute and try again.',
    }[r.status] || 'Something went wrong. Please try again.'));
  }
  return data;
}

let toastTimer;
export function toast(msg, kind = 'ok') {
  const el = $('#toast');
  el.innerHTML = `<p class="note ${kind}">${esc(msg)}</p>`;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { el.innerHTML = ''; }, 6000);
}

export const card = r => `<a class="card has-cover" href="#res-${r.id}"><div class="thumb">${cover(r)}</div><div class="body"><h3>${esc(r.title)}</h3><p>${esc(r.org)}</p><div class="meta"><span class="pill lang">${esc(LANGS[r.lang] || r.lang)}</span><span class="pill">${t(r.lvl)}</span><span class="pill">${esc(r.fmt)}</span>${r.cost ? `<span class="pill">${t(r.cost)}</span>` : ''}${r.len ? `<span class="pill">${esc(r.len.length > 26 ? r.len.slice(0, 24) + '…' : r.len)}</span>` : ''}</div></div></a>`;

export const bars = (o, max) => {
  const e = Object.entries(o || {}).sort((a, b) => b[1] - a[1]);
  if (!e.length) return '<p class="sub">No data yet.</p>';
  const m = max || Math.max(...e.map(x => x[1]), 1);
  return `<div class="bars">${e.map(([k, v]) => `<div><span>${esc(k)}</span><i style="width:${Math.max(1, v / m * 100)}%"></i><span>${v}</span></div>`).join('')}</div>`;
};

export const statusPill = s => `<span class="pill ${s === 'published' || s === 'approved' ? 'ok' : s === 'draft' || s === 'review' ? 'warn' : 'bad'}">${esc(s)}</span>`;

export function applyLang() {
  document.documentElement.lang = state.lang;
  document.documentElement.dir = state.lang === 'ur' ? 'rtl' : 'ltr';
  $('#lang').value = state.lang;
  try { localStorage.setItem('akp-lang', state.lang); } catch { /* storage unavailable */ }
}
