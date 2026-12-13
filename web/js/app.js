// Public and learner journeys (BRD modules 01–07). Staff screens live in admin.js.
import { $, esc, fdate, opts, state, t, api, toast, card, bars, applyLang, LANGS, AUD, LVL, DURS, isStaff, isLearner } from './core.js';
import { icon, cover, audienceCover, pathCover, heroScene, AUD_ICON } from './icons.js';
import { adminView, adminActions, adminForms, adminChanges, adminInputs } from './admin.js';

const COUNTRIES = ['Pakistan', 'Afghanistan', 'Bangladesh', 'Canada', 'France', 'India', 'Kenya', 'Portugal', 'Tajikistan', 'Tanzania', 'Uganda', 'United Arab Emirates', 'United Kingdom', 'United States', 'Other'];
const unk = v => v ? esc(v) : `<span class="unk">${t('unk')}</span>`;
const firstName = () => esc((state.me?.name || '').split(' ')[0]);

let pending = null;                       // { email, devCode, login }
let F = { q: '', topic: '', aud: '', level: '', lang: '', format: '', dur: '', cost: '' }, libPage = 1, board = '';
let AS = null;                            // literacy check: { paper } then { result }
let QV = null;                            // content quiz: { rid, paper } then { result }
let dash = null;                          // learner dashboard cache

async function loadSession() {
  const me = await api('/me');
  state.me = me.guest ? null : me;
  dash = null; state.progress = {}; state.saved = new Map();
  if (isLearner()) {
    if (state.me.lang && state.me.lang !== state.lang) { state.lang = state.me.lang; applyLang(); }
    await loadDash();
  }
}
async function loadDash() {
  dash = await api('/me/dashboard?lang=' + state.lang);
  state.progress = Object.fromEntries(dash.progress.map(p => [p.id, p.status]));
  state.saved = new Map(dash.saved.map(c => [c.id, c]));
  return dash;
}
const attempts = () => isLearner() && dash ? dash.assessments : state.guestAttempts;
const curLevel = () => attempts().slice(-1)[0]?.band || state.me?.level || '';

/* ---------- views ---------- */
async function vHome() {
  const d = await api('/home');
  const gs = state.me
    ? `<div class="panel form"><h2>${t('welcome')}, ${firstName()}</h2>${isStaff() ? `<a class="btn" href="#admin">${t('staffArea')}</a>` : `<a class="btn" href="#learn">${t('learn')}</a><a class="btn ghost" href="#assess">${t('aT')}</a>`}</div>`
    : pending && !pending.login
      ? `<form class="panel form" data-f="verify"><h2>${t('vT')}</h2><p class="note info">${pending.devCode ? `${t('devCode')} <b>${esc(pending.devCode)}</b>` : t('sentCode')}</p><label>${t('code')}<input id="vcode" name="code" inputmode="numeric" autocomplete="one-time-code" required></label>${state.flash ? `<p class="note bad">${esc(state.flash)}</p>` : ''}<button class="btn">${t('verify')}</button></form>`
      : `<form class="panel form" data-f="register"><div><h2>${t('gs')}</h2><p class="sub">${t('gsd')}</p></div>
    <label>${t('name')}<input id="rname" name="name" autocomplete="name" maxlength="120" required></label>
    <label>${t('email')}<input id="remail" name="email" type="email" autocomplete="email" required></label>
    <label>${t('country')}<select id="rcountry" name="country">${opts(COUNTRIES, 'Pakistan')}</select><span class="hint" style="font-weight:400">${t('countryHint')}</span></label>
    <label class="chk"><input id="rconsent" type="checkbox" name="consent"><span>${t('consent')}</span></label>
    ${state.flash ? `<p class="note bad">${esc(state.flash)}</p>` : ''}
    <button class="btn">${t('cont')}</button><div class="sep">${t('or')}</div>
    <a class="btn ghost" href="#library">${t('explore')}</a><p class="hint">${t('priv')} ${esc(state.cfg.privacyVersion)}.</p></form>`;
  return `<div class="hero">${heroScene}<div class="shade"></div>
  <div class="wrap"><div><p class="eyebrow">${t('tag')}</p><h1>${t('h1')}<em>${t('h1b')}</em></h1><p class="lead">${t('lead')}</p>
  <div class="trio">${[['book', 'f1'], ['chart', 'f2'], ['users', 'f3']].map(([ic, k]) => `<div><span class="disc">${icon(ic, 24)}</span><span><b>${t(k)}</b>${t(k + 'd')}</span></div>`).join('')}</div></div>${gs}</div></div>
  <main class="wrap">
  <section><div><h2>${t('every')}</h2><p class="sub">${t('everyd')}</p></div><div class="grid aud">${AUD.map((a, n) => `<a class="card has-cover" href="#library" data-a="aud" data-v="${a}"><div class="thumb">${audienceCover(a, n)}</div><div class="body"><h3 class="row">${icon(AUD_ICON[a])}${t('a_' + a)}</h3><p>${d.audiences[a] || 0} ${t('nres')}</p><span class="go">${icon('arrow', 16)}</span></div></a>`).join('')}</div></section>
  <section><div class="head"><h2>${t('feat')}</h2><a href="#library">${t('all')}</a></div><div class="grid">${d.featured.map(card).join('')}</div></section>
  <section><div class="head"><h2>${t('recent')}</h2><a href="#library">${t('all')}</a></div><div class="grid">${d.recent.map(card).join('')}</div></section>
  <div class="band">${[['shield', 'tr1'], ['users', 'tr2'], ['globe', 'tr3']].map(([ic, k]) => `<div class="row">${icon(ic, 34)}<span><b>${t(k)}</b>${t(k + 'd')}</span></div>`).join('')}</div></main>`;
}

async function loadLib(append) {
  const box = $('#libres'); if (!box) return;
  const qs = new URLSearchParams({ pref: state.lang, page: libPage, pageSize: 24 });
  for (const [k, v] of Object.entries(F)) if (v) qs.set(k, v);
  try {
    const d = await api('/resources?' + qs);
    const cards = d.items.map(card).join('');
    if (append) { $('#libgrid').insertAdjacentHTML('beforeend', cards); }
    else box.innerHTML = `<p class="sub"><b>${d.total}</b> ${t('nres')}</p>${d.prefAvailable ? '' : `<p class="note info">${t('noPref')}</p>`}${d.total ? `<div class="grid" id="libgrid">${cards}</div><div id="libmore"></div>` : `<p class="note">${t('none')}</p>`}`;
    const more = $('#libmore'); if (more) more.innerHTML = d.page * d.pageSize < d.total ? `<button class="btn ghost" data-a="libMore">${t('more')}</button>` : '';
  } catch (e) { box.innerHTML = `<p class="note bad">${esc(e.message)}</p>`; }
}
async function vLibrary() {
  const c = state.cfg, sel = (k, list, lab) => `<label>${lab}<select id="f_${k}" data-c="filter" data-k="${k}">${opts(list, F[k], t('any'))}</select></label>`;
  libPage = 1; setTimeout(loadLib);
  return `<main class="wrap"><section><h1>${t('library')}</h1>
  <div class="panel filters"><label class="q">${t('search')}<input id="f_q" type="search" data-i="search" value="${esc(F.q)}"></label>
  ${sel('topic', c.topics, t('topic'))}${sel('aud', AUD.map(a => [a, t('a_' + a)]), t('audience'))}${sel('level', LVL.map(l => [l, t(l)]), t('level'))}${sel('lang', Object.entries(LANGS), t('rlang'))}${sel('format', c.formats, t('format'))}${sel('dur', DURS, t('dur'))}${sel('cost', [['free', t('free')], ['paid', t('paid')]], t('cost'))}
  <button class="btn ghost" data-a="clearF">${t('clear')}</button></div><div id="libres" class="stack"><p class="spin">${t('loading')}</p></div></section></main>`;
}

const qForm = (items, name) => items.map((it, i) => `<fieldset><legend>${i + 1}. ${esc(it.q)}</legend>${it.opts.map((o, j) => `<label class="opt"><input type="radio" name="${name}${i}" id="${name}${i}_${j}" value="${j}" required><span>${esc(o)}</span></label>`).join('')}</fieldset>`).join('');
const qReview = items => items.map((it, i) => `<fieldset><legend>${i + 1}. ${esc(it.q)}</legend><p><span class="pill ${it.correct ? 'ok' : 'bad'}">${it.correct ? t('correct') : t('incorrect')}</span> ${esc(it.answer)}</p><p class="sub">${esc(it.expl)}</p></fieldset>`).join('');
const answers = (fd, name, n) => Array.from({ length: n }, (_, i) => +fd.get(name + i));

async function vRes(id) {
  const d = await api('/resources/' + id), r = d.resource;
  if (QV && QV.rid === r.id) {
    if (QV.result) return `<main class="wrap"><section><a href="#res-${r.id}" data-a="quizClose">← ${esc(r.title)}</a><h1>${t('score')}: ${QV.result.score} / ${QV.result.total}</h1><p class="sub">${t('contentQuiz')}</p>${qReview(QV.result.review)}</section></main>`;
    return `<main class="wrap"><form data-f="quiz" class="stack"><a href="#res-${r.id}" data-a="quizClose">← ${esc(r.title)}</a><h1>${t('quiz')}</h1>${qForm(QV.paper, 'q')}<div><button class="btn">${t('submit')}</button></div></form></main>`;
  }
  const sv = isLearner() ? d.saved : state.saved.has(r.id), pg = (isLearner() ? d.progress : state.progress[r.id]) || '';
  state.current = { id: r.id, title: r.title, org: r.org, lang: r.lang, lvl: r.lvl, fmt: r.fmt, cost: r.cost, len: r.len, topic: r.topic, img: r.img, imgUrl: r.imgUrl };
  return `<main class="wrap"><section><a href="#library">← ${t('library')}</a><h1>${esc(r.title)}</h1>
  <div class="row"><span class="pill lang">${t('clang')}: ${esc(LANGS[r.lang])}</span><span class="pill">${esc(r.fmt)}</span><span class="pill">${t(r.lvl)}</span>${r.status !== 'published' ? `<span class="pill warn">${esc(r.status)}</span>` : ''}</div>
  ${state.lang !== r.lang ? `<p class="note info">${t('clangNote')} <b>${esc(LANGS[r.lang])}</b>.</p>` : ''}
  <div class="two"><div class="stack"><p class="prose">${esc(r.body || r.sum)}</p>
    ${r.url ? `<div><a class="btn" href="${esc(r.url)}" target="_blank" rel="noopener noreferrer" data-a="opened" data-v="${r.id}">${icon('link', 18)}${t('open')}</a><p class="hint">${t('opens')}</p></div>` : ''}
    ${r.file ? `<div><a class="btn" href="/api/files/${encodeURIComponent(r.file)}" data-a="opened" data-v="${r.id}">${t('open')} ↓</a></div>` : ''}
    <div class="panel stack"><h3>${t('variants')}</h3><div class="row">${Object.keys(LANGS).map(l => { const v = d.variants.find(x => x.lang === l); return v ? (v.id === r.id ? `<span class="pill lang">${esc(LANGS[l])} · ${esc(v.fmt)}</span>` : `<a class="pill lang" href="#res-${v.id}">${esc(LANGS[l])} · ${esc(v.fmt)}</a>`) : `<span class="pill">${esc(LANGS[l])}: ${t('na')}</span>`; }).join('')}</div></div>
    ${d.hasQuiz ? `<div><button class="btn ghost" data-a="quizStart" data-v="${r.id}">${t('quiz')}</button></div>` : ''}
    <form class="panel form" data-f="feedback"><h3>${t('rate')}</h3>${state.flash === 'fb' ? `<p class="note ok">${t('thanks')}</p>` : ''}<div class="row" role="radiogroup" aria-label="${t('rate')}">${[1, 2, 3, 4, 5].map(n => `<label class="opt"><input type="radio" name="rating" id="rt${n}" value="${n}" required><span>${n}</span></label>`).join('')}</div><label>${t('comment')}<textarea id="fbc" name="comment" maxlength="500"></textarea></label><div><button class="btn sm">${t('submit')}</button></div></form></div>
  <aside class="stack"><div class="thumb big">${cover(r)}</div><div class="panel"><dl class="kv"><dt>${t('source')}</dt><dd>${esc(r.org)}</dd><dt>${t('topic')}</dt><dd>${esc(r.topic)}</dd><dt>${t('audience')}</dt><dd>${r.aud.map(a => t('a_' + a)).join(', ') || unk('')}${r.lvT ? `<br><span class="hint">${t('providerSays')}: ${esc(r.lvT)}</span>` : ''}</dd><dt>${t('dur')}</dt><dd>${unk(r.len)}</dd><dt>${t('cost')}</dt><dd>${unk(r.costT)}</dd><dt>${t('cert')}</dt><dd>${unk(r.cert)}</dd><dt>${t('prereq')}</dt><dd>${unk(r.pre)}</dd><dt>${t('privacy')}</dt><dd>${r.priv == null ? unk('') : r.priv ? t('yes') : t('no')}</dd><dt>${t('ethics')}</dt><dd>${r.eth ? esc(r.eth === 'Yes' ? t('yes') : r.eth === 'No' ? t('no') : r.eth) : unk('')}</dd></dl></div>
  ${isStaff() ? '' : `<div class="panel stack"><button class="btn ${sv ? '' : 'ghost'}" data-a="save" data-v="${r.id}">${sv ? '✓ ' + t('saved') : t('save')}</button><label>${t('prog')}<select id="pg" data-c="progress" data-v="${r.id}">${opts([['', t('ns')], ['ip', t('ip')], ['done', t('done')]], pg)}</select></label>${state.me ? '' : `<p class="hint">${t('need')}</p>`}</div>`}</aside></div></section></main>`;
}

async function vPaths() {
  const ps = await api('/paths');
  return `<main class="wrap"><section><h1>${t('paths')}</h1><p class="sub">${t('pathsL')}</p><div class="grid">${ps.map(p => { const d = p.items.filter(i => state.progress[i] === 'done').length; return `<a class="card has-cover" href="#path-${p.id}"><div class="thumb">${pathCover(p)}</div><div class="body"><h3>${esc(p.title)}</h3><p>${esc(p.desc)}</p><div class="meta"><span class="pill">${t(p.lvl)}</span><span class="pill">${p.items.length} ${t('steps')}</span>${d ? `<span class="pill ok">${d}/${p.items.length} ${t('pathDone')}</span>` : ''}</div></div></a>`; }).join('')}</div></section></main>`;
}
async function vPath(id) {
  const p = await api('/paths/' + id);
  return `<main class="wrap"><section><a href="#paths">← ${t('paths')}</a><h1>${esc(p.title)}</h1><p class="sub">${esc(p.desc)}</p><ol class="steps">${p.items.map(r => { const g = state.progress[r.id]; return `<li><a href="#res-${r.id}">${esc(r.title)}</a><span class="pill lang">${esc(LANGS[r.lang])}</span>${g ? `<span class="pill ${g === 'done' ? 'ok' : 'warn'}">${t(g)}</span>` : ''}</li>`; }).join('')}</ol></section></main>`;
}

function histTable() {
  const h = attempts(); if (!h.length) return '';
  return `<div class="panel stack"><h3>${t('hist')}</h3><div class="scroll"><table><tr><th>Date</th><th>${t('score')}</th><th>${t('lvl')}</th><th>Change</th></tr>${h.map((a, i) => `<tr><td>${fdate(a.at)}${i === 0 ? ' <span class="pill">baseline</span>' : ''}</td><td>${a.pct}%</td><td>${t(a.band)}</td><td>${i ? ((a.pct - h[i - 1].pct >= 0 ? '+' : '') + (a.pct - h[i - 1].pct) + ' pts' + (a.band !== h[i - 1].band ? ` · ${t(h[i - 1].band)} → ${t(a.band)}` : '')) : '—'}</td></tr>`).join('')}</table></div></div>`;
}
async function vAssess() {
  const tr = state.lang !== 'en' ? `<p class="note">${t('draftTr')}</p>` : '';
  if (AS?.result) {
    const a = AS.result, dom = ['c', 'p', 's'].filter(d => a.dom[d]).map(d => [d, a.dom[d][0] / a.dom[d][1]]), st = dom.filter(x => x[1] >= .67), dv = dom.filter(x => x[1] < .67);
    return `<main class="wrap"><section><h1>${t('lvl')}: ${t(a.band)}</h1><p class="sub">${t('score')}: ${a.score} / ${a.total} (${a.pct}%). ${t('beg')} &lt; ${a.thresholds[0]}% · ${t('int')} ${a.thresholds[0]}–${a.thresholds[1] - 1}% · ${t('adv')} ≥ ${a.thresholds[1]}%</p>${a.stored ? '' : `<p class="note">${t('gnote')}</p>`}
    <div class="two"><div class="stack"><div class="panel stack"><h3>${t('str')}</h3><div class="row">${st.map(x => `<span class="pill ok">${t('d_' + x[0])}</span>`).join('') || '—'}</div><h3>${t('dev')}</h3><div class="row">${dv.map(x => `<span class="pill warn">${t('d_' + x[0])}</span>`).join('') || '—'}</div>${bars(Object.fromEntries(dom.map(x => [t('d_' + x[0]), Math.round(x[1] * 100)])), 100)}</div>${histTable()}<details><summary>${t('correct')} / ${t('incorrect')}</summary><div class="stack" style="margin-top:10px">${qReview(a.review)}</div></details></div>
    <div class="stack"><h2>${t('rec')}</h2>${a.recs.map(card).join('')}<button class="btn ghost" data-a="assessReset">${t('retake')}</button></div></div></section></main>`;
  }
  if (AS?.paper) return `<main class="wrap"><form class="stack" data-f="assess"><h1>${t('aT')}</h1>${tr}${qForm(AS.paper, 'a')}<div class="row"><button class="btn">${t('finish')}</button><a class="btn ghost" href="#library" data-a="assessReset">${t('skip')}</a></div></form></main>`;
  return `<main class="wrap"><section><h1>${t('aT')}</h1><p class="prose">${t('aL')}</p>${tr}<div class="row"><button class="btn" data-a="assessStart">${t('start')}</button><a class="btn ghost" href="#library">${t('skip')}</a></div>${state.me ? '' : `<p class="hint">${t('need')}</p>`}${histTable()}</section></main>`;
}

async function vLearn() {
  if (isStaff()) return adminView();
  const d = isLearner() ? await loadDash() : null, la = attempts().slice(-1)[0];
  const recs = d ? d.recs : await api(`/recommendations?lang=${state.lang}${curLevel() ? '&level=' + curLevel() : ''}`);
  const sv = [...state.saved.values()], ip = d ? d.progress : [], qa = d ? d.quizzes : [];
  const due = la && Date.now() - new Date(la.at) > state.cfg.reassessMonths * 30 * 864e5;
  return `<main class="wrap"><section><h1>${state.me ? `${t('welcome')}, ${firstName()}` : t('learn')}</h1>${state.me ? '' : `<p class="note">${t('need')} <a href="#home">${t('gs')}</a></p>`}
  <div class="tiles"><div class="tile"><b>${la ? t(la.band) : (state.me?.level ? t(state.me.level) : '—')}</b><small>${t('lvl')}${la ? ' · ' + fdate(la.at) : ''}</small></div><div class="tile"><b>${sv.length}</b><small>${t('savedRes')}</small></div><div class="tile"><b>${Object.values(state.progress).filter(x => x === 'done').length}</b><small>${t('done')}</small></div><div class="tile"><b>${qa.length}</b><small>${t('quizAttempts')}</small></div></div>
  ${!la ? `<p class="note info">${t('aL')} <a href="#assess">${t('start')}</a></p>` : due ? `<p class="note info"><a href="#assess">${t('retake')}</a> · ${t('aT')}</p>` : ''}</section>
  <section><div><h2>${t('rec')}</h2><p class="sub">${t('recWhy')}</p></div><div class="grid">${recs.map(card).join('')}</div></section>
  ${ip.length ? `<section><h2>${t('prog')}</h2><ol class="steps">${ip.map(p => `<li><a href="#res-${p.id}">${esc(p.title)}</a><span class="pill ${p.status === 'done' ? 'ok' : 'warn'}">${t(p.status)}</span></li>`).join('')}</ol></section>` : ''}
  <section><h2>${t('savedRes')}</h2>${sv.length ? `<div class="grid">${sv.map(card).join('')}</div>` : `<p class="sub">${t('noSaved')}</p>`}</section>
  ${qa.length ? `<section><h2>${t('quizAttempts')}</h2><div class="scroll"><table><tr><th>Date</th><th>${t('library')}</th><th>${t('score')}</th></tr>${qa.map(a => `<tr><td>${fdate(a.at)}</td><td>${esc(a.title || '')}</td><td>${a.score}/${a.total}</td></tr>`).join('')}</table></div></section>` : ''}</main>`;
}

async function vAccount() {
  const u = state.me; if (!u) return vSignin();
  if (isStaff()) return `<main class="wrap"><section><h1>${esc(u.name)}</h1><p class="sub">${esc(u.email)} · ${esc(u.role)}</p><div class="row"><a class="btn" href="#admin">${t('staffArea')}</a><button class="btn ghost" data-a="signout">${t('out')}</button></div></section></main>`;
  const cb = (name, list, cur, lab) => `<fieldset><legend>${lab}</legend><div class="row">${list.map(([v, l]) => `<label class="opt"><input type="checkbox" name="${name}" id="${name}_${esc(v).replace(/\W/g, '')}" value="${esc(v)}"${cur.includes(v) ? ' checked' : ''}><span>${esc(l)}</span></label>`).join('')}</div></fieldset>`;
  return `<main class="wrap"><section><h1>${t('profile')}</h1>${state.flash === 'saved' ? `<p class="note ok">${t('savedp')}</p>` : ''}<form class="stack" data-f="profile" style="max-width:720px">
  <label>${t('name')}<input id="pname" name="name" value="${esc(u.name)}" maxlength="120" required></label><label>${t('email')}<input id="pemail" value="${esc(u.email)}" disabled></label>
  <label>${t('country')}<select id="pcountry" name="country">${opts(COUNTRIES, u.country)}</select></label><p class="hint">${t('optProfile')}</p>
  <label>${t('age')}<select id="page" name="age">${opts(['Under 18', '18–24', '25–39', '40–59', '60+'], u.age || '', t('any'))}</select></label>
  <label>${t('bg')}<input id="pbg" name="bg" value="${esc(u.bg || '')}" maxlength="120"></label>
  ${cb('segments', AUD.map(a => [a, t('a_' + a)]), u.segments, t('segs'))}${cb('interests', state.cfg.topics.map(x => [x, x]), u.interests, t('interests'))}
  <label>${t('selfLvl')}<select id="plvl" name="level">${opts(LVL.map(l => [l, t(l)]), u.level || '', t('any'))}</select></label>
  <label>${t('plang')}<select id="plang" name="lang">${opts(Object.entries(LANGS), state.lang)}</select></label>
  <fieldset><legend>${t('consentOn').split(' ')[0]}</legend><label class="chk"><input type="checkbox" id="pconsent" name="consent"${u.consent.on ? ' checked' : ''}><span>${t('consent')}</span></label><p class="hint">${u.consent.on ? t('consentOn') : t('consentOff')} · ${fdate(u.consent.at)} · ${esc(u.consent.ver || '')}</p></fieldset>
  <div class="row"><button class="btn">${t('savep')}</button><button type="button" class="btn ghost" data-a="signout">${t('out')}</button>${u.delReq ? `<span class="pill warn">${t('delreq')} ${fdate(u.delReq)}</span>` : `<button type="button" class="btn danger" data-a="delReq">${t('del')}</button>`}</div></form></section></main>`;
}

async function vSignin() {
  if (state.me) return vAccount();
  const step2 = pending?.login;
  return `<main class="wrap"><div class="two"><form class="panel form" data-f="signin"><h2>${t('signin')}</h2>${step2 ? `<p class="note info">${pending.devCode ? `${t('devCode')} <b>${esc(pending.devCode)}</b>` : t('sentCode')}</p><label>${t('code')}<input id="scode" name="code" inputmode="numeric" autocomplete="one-time-code" required></label>` : `<label>${t('email')}<input id="semail" name="email" type="email" autocomplete="email" required></label>`}${state.flash && state.flash !== 'staff' ? `<p class="note bad">${esc(state.flash)}</p>` : ''}<button class="btn">${step2 ? t('verify') : t('cont')}</button></form>
  <form class="panel form" data-f="staffLogin"><h2>${t('staffSignin')}</h2><label>${t('email')}<input id="st_email" name="email" type="email" autocomplete="username" required></label><label>${t('password')}<input id="st_pw" name="password" type="password" autocomplete="current-password" required></label>${state.staffErr ? `<p class="note bad">${esc(state.staffErr)}</p>` : ''}<button class="btn ghost">${t('signin')}</button></form></div></main>`;
}

async function vInst() {
  const qs = new URLSearchParams({ inst: 'true', pageSize: 60, pref: state.lang }); if (board) qs.set('board', board);
  const [d, boards] = await Promise.all([api('/resources?' + qs), api('/boards')]);
  return `<main class="wrap"><section><h1>${t('instT')}</h1><p class="sub">${t('instL')}</p><div class="row"><label>${t('org')}<select id="f_board" data-c="board">${opts(boards, board, t('any'))}</select></label></div><div class="grid">${d.items.map(card).join('')}</div></section>
  <section><form class="panel form" data-f="request" style="max-width:640px"><h2>${t('reqT')}</h2>${state.flash.startsWith('REQ') ? `<p class="note ok">${t('sent')}: <b>${esc(state.flash)}</b></p>` : ''}<label>${t('org')}<input id="qorg" name="org" maxlength="200" required></label><label>${t('purpose')}<textarea id="qpurpose" name="purpose" maxlength="2000" required></textarea></label><label>${t('reply')}<input id="qreply" name="reply" type="email" required></label><p class="hint">${t('pnote')} ${t('priv')} ${esc(state.cfg.privacyVersion)}.</p><div><button class="btn">${t('send')}</button></div></form></section></main>`;
}

async function vAbout() {
  return `<main class="wrap"><section><h1>${t('aboutT')}</h1><p class="prose">The Pakistan AI Knowledge &amp; Literacy Portal curates trusted AI learning resources, offers an optional AI literacy check, recommends what to learn next and tracks progress for learners who choose to register. Browsing never requires an account.</p>
  <h2>Privacy notice (${esc(state.cfg.privacyVersion)})</h2><p class="prose">${esc(state.cfg.privacyText)}</p>
  <h2>How content is managed</h2><p class="prose">Resources are added and reviewed by content administrators. Each one shows its source, its actual language and what is not known about it. AI is used only to draft metadata and quiz questions for staff, and nothing drafted by AI is shown to learners until a person approves it.</p></section></main>`;
}

/* ---------- actions ---------- */
const actions = {
  aud(v) { F = { ...F, aud: v }; },
  clearF() { F = { q: '', topic: '', aud: '', level: '', lang: '', format: '', dur: '', cost: '' }; },
  async libMore() { libPage++; await loadLib(true); return false; },
  opened(v) { api(`/resources/${v}/open`, { method: 'POST' }).catch(() => { }); return false; },
  async save(v) {
    const id = +v, has = state.saved.has(id);
    if (isLearner()) await api('/me/saved/' + id, { method: has ? 'DELETE' : 'PUT' });
    has ? state.saved.delete(id) : state.saved.set(id, state.current);
  },
  async quizStart(v) { QV = { rid: +v, paper: (await api(`/resources/${v}/quiz?lang=${state.lang}`)).questions }; },
  quizClose() { QV = null; },
  async assessStart() { AS = { paper: (await api('/assessment?lang=' + state.lang)).questions }; },
  assessReset() { AS = null; },
  async signout() { await api('/auth/logout', { method: 'POST' }); await loadSession(); location.hash = 'home'; },
  async delReq() { await api('/me/deletion-request', { method: 'POST' }); await loadSession(); },
  ...adminActions,
};

const forms = {
  async register(fd) {
    const email = String(fd.get('email')).trim();
    const d = await api('/auth/register', { method: 'POST', body: { name: String(fd.get('name')).trim(), email, country: fd.get('country'), consent: fd.has('consent') } });
    pending = { email, devCode: d.devCode };
  },
  async verify(fd) {
    await api('/auth/verify', { method: 'POST', body: { email: pending.email, code: String(fd.get('code')).trim() } });
    pending = null; await loadSession(); location.hash = 'learn';
  },
  async signin(fd) {
    if (pending?.login) return forms.verify(fd);
    const email = String(fd.get('email')).trim();
    const d = await api('/auth/login', { method: 'POST', body: { email } });
    pending = { email, devCode: d.devCode, login: true };
  },
  async staffLogin(fd) {
    state.staffErr = '';
    try { await api('/auth/staff-login', { method: 'POST', body: { email: fd.get('email'), password: fd.get('password') } }); }
    catch (e) { state.staffErr = e.message; return; }
    await loadSession(); location.hash = 'admin';
  },
  async profile(fd) {
    await api('/me', { method: 'PUT', body: { name: fd.get('name'), country: fd.get('country'), age: fd.get('age'), bg: fd.get('bg'), segments: fd.getAll('segments'), interests: fd.getAll('interests'), level: fd.get('level'), lang: fd.get('lang'), consent: fd.has('consent') } });
    state.lang = fd.get('lang'); applyLang(); await loadSession(); state.flash = 'saved';
  },
  async feedback(fd) {
    await api(`/resources/${location.hash.slice(5)}/feedback`, { method: 'POST', body: { rating: +fd.get('rating'), comment: fd.get('comment') } });
    state.flash = 'fb';
  },
  async quiz(fd) {
    QV.result = await api(`/resources/${QV.rid}/quiz/submit`, { method: 'POST', body: { lang: state.lang, answers: answers(fd, 'q', QV.paper.length) } });
    scrollTo(0, 0);
  },
  async assess(fd) {
    const result = await api('/assessment/submit', { method: 'POST', body: { lang: state.lang, answers: answers(fd, 'a', AS.paper.length) } });
    if (result.stored) await loadDash(); else state.guestAttempts.push({ at: new Date().toISOString(), pct: result.pct, band: result.band });
    AS = { result }; scrollTo(0, 0);
  },
  async request(fd) {
    const d = await api('/requests', { method: 'POST', body: { org: fd.get('org'), purpose: fd.get('purpose'), reply: fd.get('reply') } });
    state.flash = d.reference;
  },
  ...adminForms,
};

const changes = {
  filter(el) { F[el.dataset.k] = el.value; },
  board(el) { board = el.value; },
  async progress(el) {
    const id = +el.dataset.v;
    if (isLearner()) await api('/me/progress/' + id, { method: 'PUT', body: { status: el.value } });
    if (el.value) state.progress[id] = el.value; else delete state.progress[id];
    return false;
  },
  ...adminChanges,
};

let searchTimer;
const inputs = {
  search(el) { F.q = el.value; clearTimeout(searchTimer); searchTimer = setTimeout(() => { libPage = 1; loadLib(); }, 300); },
  ...adminInputs,
};

/* ---------- routing and wiring ---------- */
const VIEWS = { home: vHome, library: vLibrary, paths: vPaths, path: vPath, res: vRes, assess: vAssess, learn: vLearn, account: vAccount, signin: vSignin, institutions: vInst, about: vAbout, admin: adminView };
let lastHash = null, renderSeq = 0;

export async function render() {
  const h = location.hash.slice(1) || 'home', dash_ = h.indexOf('-'), base = dash_ > 0 ? h.slice(0, dash_) : h, arg = dash_ > 0 ? h.slice(dash_ + 1) : '';
  const seq = ++renderSeq, fresh = h !== lastHash;
  if (fresh) { if (base !== 'res') QV = null; if (!['home', 'signin'].includes(base)) pending = null; }
  $('#nav').innerHTML = [['home', 'home'], ['library', 'library'], ['paths', 'paths'], ['assess', 'assess'], ['institutions', 'inst'], ['learn', 'learn']]
    .filter(([k]) => !(isStaff() && k === 'learn'))
    .map(([k, l]) => `<a href="#${k}"${base === k ? ' aria-current="page"' : ''}>${t(l)}</a>`).join('') + (isStaff() ? `<a href="#admin"${base === 'admin' ? ' aria-current="page"' : ''}>${t('staffArea')}</a>` : '');
  $('#acct').innerHTML = state.me ? `<a class="btn ghost sm" href="#account">${firstName()}</a>` : `<a class="btn ghost sm" href="#signin">${t('signin')}</a>`;
  let html;
  try { html = await (VIEWS[base] || vHome)(arg); }
  catch (e) { html = `<main class="wrap"><p class="note bad">${esc(e.message)}</p><p><a href="#home">${t('home')}</a></p></main>`; }
  if (seq !== renderSeq) return;            // a newer navigation finished first
  $('#app').innerHTML = html;
  if (fresh) { scrollTo(0, 0); lastHash = h; }
  state.flash = '';
}

async function run(fn, ...args) {
  try { if (await fn(...args) !== false) await render(); }
  catch (e) { state.flash = e.message; toast(e.message, 'bad'); await render(); }
}

document.addEventListener('click', e => {
  const el = e.target.closest('[data-a]'); if (!el || !actions[el.dataset.a]) return;
  if (el.tagName !== 'A') e.preventDefault();
  run(actions[el.dataset.a], el.dataset.v, el);
});
document.addEventListener('change', e => {
  const el = e.target;
  if (el.id === 'lang') { state.lang = el.value; applyLang(); AS = AS?.result ? AS : null; QV = null; return render(); }
  if (el.dataset.c && changes[el.dataset.c]) run(changes[el.dataset.c], el);
});
document.addEventListener('input', e => { const fn = inputs[e.target.dataset.i]; if (fn) fn(e.target); });
document.addEventListener('submit', e => {
  const f = e.target.closest('[data-f]'); if (!f || !forms[f.dataset.f]) return;
  e.preventDefault();
  const btn = e.submitter; if (btn) btn.disabled = true;
  run(forms[f.dataset.f], new FormData(f), f, e.submitter).finally(() => { if (btn) btn.disabled = false; });
});
window.addEventListener('hashchange', render);

(async () => {
  applyLang();
  try { [state.cfg] = await Promise.all([api('/config'), loadSession()]); }
  catch (e) { $('#app').innerHTML = `<main class="wrap"><p class="note bad">The portal could not reach its server. ${esc(e.message)}</p></main>`; return; }
  render();
})();
