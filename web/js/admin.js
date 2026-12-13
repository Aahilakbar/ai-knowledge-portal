// Staff area (BRD modules 08–12). Every screen here is backed by /api/admin endpoints that check the role on the server.
import { $, esc, fdate, opts, state, api, toast, bars, statusPill, LANGS, AUD, LVL, isStaff } from './core.js';
import { T } from './i18n.js';
import { icon } from './icons.js';

const ROLE = { content: 'Content administrator', super: 'Super administrator', coordinator: 'Reporting coordinator' };
const PERM = { content: ['dash', 'content', 'edit', 'paths', 'quiz', 'assessment', 'requests', 'analytics'], super: ['dash', 'content', 'edit', 'paths', 'quiz', 'assessment', 'requests', 'analytics', 'users', 'settings'], coordinator: ['analytics'] };
const TABS = [['dash', 'Dashboard', 'home'], ['content', 'Courses & content', 'file'], ['edit', 'Add content', 'plus'], ['paths', 'Learning paths', 'layers'], ['quiz', 'Quizzes & questions', 'quiz'], ['assessment', 'AI Literacy Check', 'check'], ['requests', 'Requests', 'inbox'], ['analytics', 'Analytics', 'chart'], ['users', 'Users & audit', 'users'], ['settings', 'Settings', 'gear']];
const QUESTION_TYPES = [['mc', 'Multiple choice'], ['tf', 'True / false'], ['scenario', 'Scenario']];
const DOMAINS = [['c', 'AI concepts'], ['p', 'Practical use'], ['s', 'Safety and responsible use']];
const optionLines = value => String(value ?? '').split('\n').map(s => s.trim()).filter(Boolean);
const en = k => T.en[k] || k;
const labelKeys = (o, f) => Object.fromEntries(Object.entries(o || {}).map(([k, v]) => [f(k), v]));

let tab = 'dash', ED = null, edHist = [], edErr = '', PE = null, CF = '', AR = 0, busy = '', all = null;
let QS = { rid: 0, notes: '', tstat: 'text', visual: false, n: 4, diff: 'beg', types: ['mc', 'tf'], langs: [] }, qErr = '';
let bankEditTarget = null;
const can = k => isStaff() && PERM[state.me.role].includes(k);
const allResources = async force => (all && !force) ? all : (all = (await api('/admin/resources?pageSize=200')).items);

export async function adminView() {
  if (!can(tab)) tab = PERM[state.me.role][0];
  const body = await ({ dash: aDash, content: aContent, edit: aEdit, paths: aPaths, quiz: aQuiz, assessment: aAssessment, requests: aRequests, analytics: aAnalytics, users: aUsers, settings: aSettings })[tab]();
  return `<main class="wrap"><div class="head"><h1>Admin Portal</h1><span class="sub">${esc(state.me.name)} · ${ROLE[state.me.role]}</span></div><div class="admin"><nav class="rail" aria-label="Admin sections">${TABS.filter(x => can(x[0])).map(([k, l, ic]) => `<button data-a="tab" data-v="${k}"${tab === k ? ' aria-current="page"' : ''}>${icon(ic, 18)}${l}</button>`).join('')}</nav><div class="stack">${body}</div></div></main>`;
}

export function focusQuestionEditor() {
  if (!bankEditTarget) return;
  const { id, assessment } = bankEditTarget;
  bankEditTarget = null;
  const editor = $(assessment ? `[data-assessment-id="${id}"]` : `[data-qid="${id}"]`);
  if (!editor) { toast('This question has changed. Open the Question Bank again.', 'bad'); return; }
  const english = assessment ? $('details[data-language="en"]', editor) : null;
  if (english) english.open = true;
  const question = english ? $('[data-key="q"]', english) : $('[data-k="q"]', editor);
  question.focus({ preventScroll: true });
  question.scrollIntoView({ block: 'center' });
}

async function aDash() {
  const d = await api('/admin/summary');
  return `<div class="tiles">${[['file', 'ok', d.total, 'Total resources'], ['check', 'ok', d.published, 'Published'], ['clock', 'warn', d.drafts, 'Drafts / in review'], ['alert', 'bad', d.overdue, 'Review overdue']].map(([ic, kind, n, l]) => `<div class="tile with-ic"><span class="disc ${kind}">${icon(ic, 24)}</span><span><b>${n}</b><small>${l}</small></span></div>`).join('')}</div>
  <div class="two"><div class="panel stack"><h3>Published content by audience</h3>${bars(labelKeys(d.byAudience, k => en('a_' + k)))}</div><div class="panel stack"><h3>Published content by topic</h3>${bars(d.byTopic)}</div></div>
  <div class="panel stack"><h3>Needs attention</h3>${d.attention.map(x => `<div class="row"><button class="btn sm ghost" data-a="editRes" data-v="${x.id}">Open</button><span>${esc(x.title)}</span>${statusPill(x.status)}${x.overdue ? '<span class="pill bad">review overdue</span>' : ''}${x.dup ? '<span class="pill warn">possible duplicate</span>' : ''}</div>`).join('') || '<p class="sub">Nothing needs attention.</p>'}</div>`;
}

async function aContent() {
  const d = await api('/admin/resources?pageSize=200' + (CF ? '&filter=' + CF : ''));
  return `<div class="row"><label>Show<select id="cf" data-c="cfilter">${opts([['draft', 'Draft'], ['review', 'In review'], ['published', 'Published'], ['unpublished', 'Unpublished'], ['archived', 'Archived'], ['overdue', 'Review overdue'], ['dup', 'Possible duplicates']], CF, 'All')}</select></label><button class="btn" data-a="newRes">Add content</button><button class="btn ghost" data-a="fetchImages">Fetch missing course images</button><span class="sub">${d.total} resources</span></div>
  <div class="scroll"><table><tr><th>Title</th><th>Language</th><th>Topic</th><th>Level</th><th>Status</th><th>Review due</th><th></th></tr>${d.items.map(r => `<tr><td>${esc(r.title)}${r.dup ? ' <span class="pill warn">possible duplicate</span>' : ''}</td><td>${esc(r.lang.toUpperCase())}</td><td>${esc(r.topic)}</td><td>${en(r.lvl)}</td><td>${statusPill(r.status)}</td><td>${fdate(r.due)}${r.overdue ? ' <span class="pill bad">overdue</span>' : ''}</td><td><div class="row"><button class="btn sm ghost" data-a="editRes" data-v="${r.id}">Edit</button><button class="btn sm ghost" data-a="feat" data-v="${r.id}">${r.feat ? '★ Featured' : '☆ Feature'}</button></div></td></tr>`).join('')}</table></div>`;
}

const blank = () => ({ id: 0, fam: 0, title: '', sum: '', url: '', body: '', file: '', fmt: '', topic: '', aud: [], lvl: '', lang: '', len: '', org: '', owner: state.me.name, tags: [], status: 'draft', img: '', imgUrl: '', inst: false, intake: 'url', aiF: [], due: new Date(Date.now() + 365 * 864e5).toISOString() });
function readRes(f) {
  const fd = new FormData(f), d = ED;
  for (const k of ['title', 'sum', 'url', 'body', 'fmt', 'topic', 'lvl', 'lang', 'len', 'org', 'owner']) if (fd.has(k)) d[k] = String(fd.get(k)).trim();
  d.aud = fd.getAll('aud'); d.tags = String(fd.get('tags') || '').split(',').map(s => s.trim()).filter(Boolean);
  d.due = fd.get('due') ? new Date(fd.get('due')).toISOString() : null; d.intake = fd.get('intake') || 'url'; d.inst = fd.has('inst'); d.famSel = +fd.get('fam') || 0;
}
async function aEdit() {
  if (!ED) { ED = blank(); edHist = []; }
  const d = ED, ai = k => d.aiF?.includes(k) ? ' class="ai"' : '', list = await allResources(), c = state.cfg;
  return `<form class="stack" data-f="res"><div class="head"><h2>${d.id ? 'Edit content' : 'Add content'}</h2>${statusPill(d.status)}</div>
  ${d.note ? `<p class="note">${esc(d.note)}</p>` : ''}${d.dup ? '<p class="note">Possible duplicate: another resource has the same link or title. Review before publishing.</p>' : ''}${d.aiF?.length ? `<p class="note info">Highlighted fields were suggested by ${esc(d.aiBy || 'AI')}. Check and edit them before saving.</p>` : ''}${edErr ? `<p class="note bad">${esc(edErr)}</p>` : ''}
  <fieldset><legend>Source</legend><div class="stack"><div class="row">${[['url', 'External link'], ['upload', 'File upload'], ['native', 'Write in the portal']].map(([v, l]) => `<label class="opt"><input type="radio" name="intake" id="in_${v}" value="${v}"${d.intake === v ? ' checked' : ''} data-c="intake"><span>${l}</span></label>`).join('')}</div>
  ${d.intake === 'url' ? `<label>Link<input id="e_url" name="url" type="url" value="${esc(d.url || '')}" placeholder="https://"></label>` : d.intake === 'upload' ? `<label>File (PDF, Office, text, MP3, MP4, image; up to 50 MB)<input id="e_file" type="file" data-c="file"></label>${d.file ? `<p class="hint">Uploaded: ${esc(d.file.slice(d.file.indexOf('_') + 1))}</p>` : ''}` : ''}
  <label>Text of the content, a transcript or notes ${d.intake === 'native' ? '(shown to learners)' : '(optional; helps AI suggestions and quiz drafting)'}<textarea id="e_body" name="body">${esc(d.body || '')}</textarea></label>
  <div class="row"><button type="button" class="btn ghost" data-a="suggest"${busy ? ' disabled' : ''}>${busy === 'suggest' ? 'Thinking…' : 'Suggest metadata with AI'}</button><span class="hint">Suggestions are drafts. Nothing is saved until you save.${c.aiModel ? '' : ' No AI model is configured, so a simple rule-based suggestion is used.'}</span></div></div></fieldset>
  <fieldset><legend>Thumbnail</legend><div class="row">${d.img ? `<img class="cover preview" src="/api/files/${encodeURIComponent(d.img)}" alt="Uploaded thumbnail">` : d.imgUrl ? `<img class="cover preview" src="${esc(d.imgUrl)}" alt="Preview image from the provider" referrerpolicy="no-referrer">` : '<span class="sub">No image yet. A cover in the topic colour is drawn automatically.</span>'}<div class="stack"><div class="row"><button type="button" class="btn sm ghost" data-a="thumbFetch"${busy ? ' disabled' : ''}>${busy === 'thumb' ? 'Looking…' : 'Fetch image from link'}</button>${d.img || d.imgUrl ? '<button type="button" class="btn sm ghost" data-a="thumbClear">Remove image</button>' : ''}</div><label>Or upload your own (PNG, JPG or WebP, 16:9 works best)<input id="e_img" type="file" accept=".png,.jpg,.jpeg,.webp" data-c="thumb"></label></div></div><p class="hint">${d.img ? 'Showing your uploaded image.' : d.imgUrl ? 'Showing the preview image the provider publishes for this link. It is loaded from their site, not copied.' : 'Fetching uses the picture the provider publishes for link previews.'} Only upload images you have the right to use.</p></fieldset>
  <label>Title *<input id="e_title" name="title" maxlength="300" value="${esc(d.title)}"${ai('title')}></label><label>Summary *<textarea id="e_sum" name="sum" maxlength="2000"${ai('sum')}>${esc(d.sum)}</textarea></label>
  <div class="filters"><label>Format *<select id="e_fmt" name="fmt"${ai('fmt')}>${opts(c.formats, d.fmt, 'Choose')}</select></label><label>Topic *<select id="e_topic" name="topic"${ai('topic')}>${opts(c.topics, d.topic, 'Choose')}</select></label><label>Level *<select id="e_lvl" name="lvl"${ai('lvl')}>${opts(LVL.map(l => [l, en(l)]), d.lvl, 'Choose')}</select></label><label>Actual content language *<select id="e_lang" name="lang"${ai('lang')}>${opts(Object.entries(LANGS), d.lang, 'Choose')}</select></label><label>Duration<input id="e_len" name="len" value="${esc(d.len || '')}"></label><label>Source / owner of content *<input id="e_org" name="org" value="${esc(d.org || '')}"></label><label>Review due *<input id="e_due" name="due" type="date" value="${d.due ? d.due.slice(0, 10) : ''}"></label><label>Portal owner<input id="e_owner" name="owner" value="${esc(d.owner || '')}"></label></div>
  <fieldset><legend>Audience *</legend><div class="row">${AUD.map(a => `<label class="opt"><input type="checkbox" name="aud" id="e_aud_${a}" value="${a}"${d.aud.includes(a) ? ' checked' : ''}><span>${en('a_' + a)}</span></label>`).join('')}</div></fieldset>
  <label>Tags (comma separated)<input id="e_tags" name="tags" value="${esc(d.tags.join(', '))}"${ai('tags')}></label>
  <label>Language variant of (same learning topic in another language or format)<select id="e_fam" name="fam">${opts(list.filter(r => r.id !== d.id && r.id === r.fam).map(r => [r.id, `${r.title} (${r.lang.toUpperCase()})`]), d.fam && d.fam !== d.id ? d.fam : '', 'None: this is its own resource')}</select></label>
  <label class="chk"><input type="checkbox" id="e_inst" name="inst"${d.inst ? ' checked' : ''}><span>Show in the institutions section</span></label>
  <div class="row"><button class="btn" name="go" value="draft">Save draft</button><button class="btn ghost" name="go" value="review">Send to review</button><button class="btn ghost" name="go" value="published">Publish</button>${d.id ? `<button class="btn ghost" name="go" value="unpublished">Unpublish</button><button class="btn danger" name="go" value="archived">Archive</button>` : ''}</div>
  ${edHist.length ? `<details><summary>Change history</summary><div class="scroll"><table>${edHist.map(h => `<tr><td>${fdate(h.at)}</td><td>${esc(h.by)}</td><td>${esc(h.what)}</td></tr>`).join('')}</table></div></details>` : ''}</form>`;
}

async function aPaths() {
  if (PE) {
    const p = PE, list = (await allResources()).filter(r => r.status === 'published' && !p.items.some(i => i.id === r.id));
    return `<form class="stack" data-f="path"><h2>${p.id ? 'Edit path' : 'New path'}</h2><label>Title<input id="p_title" name="title" value="${esc(p.title)}" required></label><label>Description<textarea id="p_desc" name="desc">${esc(p.desc)}</textarea></label><label>Level<select id="p_lvl" name="lvl">${opts(LVL.map(l => [l, en(l)]), p.lvl)}</select></label>
    <ol class="steps">${p.items.map((i, n) => `<li><a>${esc(i.title || '')}</a><button type="button" class="btn sm ghost" data-a="pUp" data-v="${n}" aria-label="Move up">↑</button><button type="button" class="btn sm ghost" data-a="pDown" data-v="${n}" aria-label="Move down">↓</button><button type="button" class="btn sm danger" data-a="pDel" data-v="${n}">Remove</button></li>`).join('')}</ol>
    <div class="row"><label>Add a published resource<select id="p_add">${opts(list.map(r => [r.id, r.title]), '')}</select></label><button type="button" class="btn ghost" data-a="pAdd">Add</button></div>
    <div class="row"><button class="btn" name="go" value="draft">Save draft</button><button class="btn ghost" name="go" value="published">Publish</button><button type="button" class="btn ghost" data-a="pCancel">Cancel</button></div></form>`;
  }
  const ps = await api('/admin/paths'); aPaths.cache = ps;
  return `<div class="row"><button class="btn" data-a="pNew">New learning path</button></div><div class="scroll"><table><tr><th>Path</th><th>Steps</th><th>Status</th><th></th></tr>${ps.map(p => `<tr><td>${esc(p.title)}</td><td>${p.items.length}</td><td>${statusPill(p.status)}</td><td><button class="btn sm ghost" data-a="pEdit" data-v="${p.id}">Edit</button></td></tr>`).join('')}</table></div>`;
}

const qCard = q => `<fieldset data-qid="${q.id}"><legend>${statusPill(q.status)} ${esc(q.type.toUpperCase())}</legend><div class="stack">
  ${q.weak && !q.verified ? '<p class="note bad">Insufficient evidence in the source. Edit the question and confirm it against the source before approval.</p>' : ''}${!q.expl || q.ans == null ? '<p class="note bad">Incomplete: needs a correct answer and an explanation.</p>' : ''}
  <label>Question<textarea id="q_q${q.id}" data-k="q">${esc(q.q)}</textarea></label><label>Options (one per line)<textarea id="q_o${q.id}" data-k="opts">${esc(q.opts.join('\n'))}</textarea></label>
  <div class="filters"><label>Correct option number<input id="q_a${q.id}" type="number" min="1" max="${Math.max(q.opts.length, 1)}" data-k="ans" value="${q.ans == null ? '' : q.ans + 1}"></label><label>Source reference<input id="q_r${q.id}" data-k="ref" value="${esc(q.ref || '')}" placeholder="page, section or timestamp"></label></div>${q.ref ? '' : '<p class="hint">No source reference recorded.</p>'}
  <label>Explanation<textarea id="q_x${q.id}" data-k="expl">${esc(q.expl || '')}</textarea></label>
  ${Object.entries(q.tr || {}).map(([l, x]) => `<details data-l="${l}"><summary>${esc(LANGS[l])} version ${x.ok ? '<span class="pill ok">reviewed</span>' : '<span class="pill warn">needs language review</span>'}</summary><div class="stack" style="margin-top:8px"><label>Question<textarea id="q_tq${l}${q.id}" data-k="q">${esc(x.q || '')}</textarea></label><label>Options (same order as English)<textarea id="q_to${l}${q.id}" data-k="opts">${esc((x.opts || []).join('\n'))}</textarea></label><label>Explanation<textarea id="q_tx${l}${q.id}" data-k="expl">${esc(x.expl || '')}</textarea></label><label class="chk"><input type="checkbox" id="q_tk${l}${q.id}" data-k="ok"${x.ok ? ' checked' : ''}><span>I reviewed the meaning and the correct answer in this language</span></label></div></details>`).join('')}
  <label class="chk"><input type="checkbox" id="q_v${q.id}" data-k="verified"${q.verified ? ' checked' : ''}><span>I checked this question and answer against the source</span></label>
  <p class="hint">Generated by: ${esc(q.gen)} · ${fdate(q.genAt)} · requested by ${esc(q.genBy)}${q.edited ? ' · edited by ' + esc(q.edited) : ''}${q.approvedBy ? ' · approved by ' + esc(q.approvedBy) : ''}</p>
  <div class="row"><button class="btn sm ghost" data-a="qSave" data-v="${q.id}">Save edits</button>${q.status === 'approved' ? `<button class="btn sm ghost" data-a="qUnapprove" data-v="${q.id}">Withdraw approval</button>` : `<button class="btn sm" data-a="qApprove" data-v="${q.id}">Save and approve</button>`}<button class="btn sm ghost" data-a="qRegen" data-v="${q.id}"${busy ? ' disabled' : ''}>Regenerate</button><button class="btn sm danger" data-a="qRemove" data-v="${q.id}">Remove</button></div></div></fieldset>`;
function readQ(id) {
  const box = $(`[data-qid="${id}"]`), val = (root, k) => root.querySelector(`:scope > .stack > label > [data-k="${k}"], :scope > .stack > .filters [data-k="${k}"], :scope > .stack > .chk > [data-k="${k}"]`);
  const lines = el => optionLines(el.value);
  const a = val(box, 'ans').value, tr = {};
  box.querySelectorAll('details[data-l]').forEach(dt => { tr[dt.dataset.l] = { q: val(dt, 'q').value, opts: lines(val(dt, 'opts')), expl: val(dt, 'expl').value, ok: val(dt, 'ok').checked }; });
  return { q: val(box, 'q').value, opts: lines(val(box, 'opts')), ans: a ? +a - 1 : null, expl: val(box, 'expl').value, ref: val(box, 'ref').value, verified: val(box, 'verified').checked, tr };
}
const genBody = () => ({ notes: QS.notes, tstat: QS.tstat, visual: QS.visual, n: Math.max(1, Math.min(10, +QS.n || 4)), diff: en(QS.diff), types: QS.types, langs: QS.langs });
const manualQuestion = () => `<details class="panel question-draft"><summary>Add question</summary>
  <form class="stack" data-f="manualQuestion">
    <label>Question type<select name="type">${opts(QUESTION_TYPES, 'mc')}</select></label>
    <label>Question<textarea name="q" required></textarea></label>
    <label>Options (one per line)<textarea name="opts" required></textarea></label>
    <div class="filters"><label>Correct option number<input name="answer" type="number" min="1" step="1" required></label>
    <label>Source reference<input name="ref" maxlength="200" placeholder="Page, section or timestamp"></label></div>
    <label>Explanation<textarea name="expl" required></textarea></label>
    <div class="row"><button class="btn">Save as draft</button></div>
  </form></details>`;
async function aQuiz() {
  const list = await allResources();
  let r = QS.rid ? list.find(x => x.id === QS.rid) : null;
  if (QS.rid && !r) r = (await api(`/admin/resources/${QS.rid}`)).resource;
  const choices = list.filter(x => x.status !== 'archived' || x.id === QS.rid);
  if (r && !choices.some(x => x.id === r.id)) choices.unshift(r);
  const [z, bank] = await Promise.all([r ? api(`/admin/quiz/${r.id}`) : null, api('/admin/bank')]);
  return `<h2>Quizzes &amp; questions</h2>
  <label>Resource<select id="qs_rid" data-c="qsRid">${opts(choices.map(x => [x.id, `${x.title} (${x.lang.toUpperCase()})`]), QS.rid || '', 'Choose a resource')}</select></label>
  ${r ? manualQuestion() : ''}
  <div class="panel stack"><p class="hint">Only approved questions appear in a published quiz.</p>
  ${r ? `<label>Source text, transcript or notes (use [mm:ss] marks for video timestamps)${z.hasBody ? ' — leave empty to use the content text stored for this resource' : ''}<textarea id="qs_notes" data-i="qsNotes" style="min-height:120px">${esc(QS.notes)}</textarea></label>
  <div class="filters"><label>Transcript / text status<select id="qs_tstat" data-c="qs" data-k="tstat">${opts([['text', 'Text or captions available'], ['stt', 'Transcribed by speech-to-text'], ['none', 'Unsupported: no text obtained']], QS.tstat)}</select></label><label>Questions<input id="qs_n" type="number" min="1" max="10" value="${QS.n}" data-c="qs" data-k="n"></label><label>Difficulty<select id="qs_diff" data-c="qs" data-k="diff">${opts(LVL.map(l => [l, en(l)]), QS.diff)}</select></label></div>
  <div class="row">${[['mc', 'Multiple choice'], ['tf', 'True / false'], ['scenario', 'Scenario']].map(([v, l]) => `<label class="opt"><input type="checkbox" id="qs_t_${v}" data-c="qsArr" data-k="types" value="${v}"${QS.types.includes(v) ? ' checked' : ''}><span>${l}</span></label>`).join('')}<span class="sub">Also draft in:</span>${['ur', 'gu'].map(l => `<label class="opt"><input type="checkbox" id="qs_l_${l}" data-c="qsArr" data-k="langs" value="${l}"${QS.langs.includes(l) ? ' checked' : ''}><span>${LANGS[l]}</span></label>`).join('')}</div>
  <label class="chk"><input type="checkbox" id="qs_vis" data-c="qs" data-k="visual"${QS.visual ? ' checked' : ''}><span>The source relies on visual demonstrations (screens, diagrams)</span></label>
  ${QS.visual ? '<p class="note">Text-only analysis may miss what is shown on screen. Add source notes about the visuals or review them yourself.</p>' : ''}${QS.tstat === 'none' ? '<p class="note">No text was obtained, so drafts will rest on catalogue details only and will be flagged as weak evidence.</p>' : ''}
  ${qErr ? `<p class="note bad">${esc(qErr)}</p>` : ''}<div class="row"><button class="btn" data-a="qGen"${busy ? ' disabled' : ''}>${busy === 'gen' ? 'Generating…' : 'Generate draft questions'}</button>${z.questions.length ? `<button class="btn ghost" data-a="qPublish" data-v="${z.published ? 0 : 1}">${z.published ? 'Unpublish quiz' : 'Publish approved questions'}</button><span class="pill ${z.published ? 'ok' : 'warn'}">${z.published ? 'Quiz is live' : 'Quiz not published'}</span>` : ''}</div>` : ''}</div>
  ${z ? z.questions.map(qCard).join('') : ''}
  <details><summary>Question bank (${bank.length} approved)</summary><div class="scroll"><table><tr><th>Question</th><th>Used in</th><th>Purpose</th><th>Languages</th><th scope="col">Actions</th></tr>${bank.map(b => `<tr><td>${esc(b.q)}</td><td>${esc(b.usedIn || '')}</td><td>${b.purpose === 'assessment' ? 'Literacy assessment' : 'Content quiz'}</td><td>${b.languages}</td><td><button class="btn sm ghost" type="button" data-a="bankEdit" data-v="${b.id}" data-resource="${b.resourceId ?? ''}" aria-label="Edit: ${esc(b.q)}">Edit</button></td></tr>`).join('')}</table></div></details>`;
}

const assessmentQuestion = (question = {}) => `<fieldset class="assessment-question" data-assessment-question data-assessment-id="${question.id ?? ''}">
  <legend>Question</legend><div class="stack">
    <div class="filters"><label>Domain<select data-key="domain">${opts(DOMAINS, question.domain || 'c')}</select></label>
    <label>Type<select data-key="type">${opts(QUESTION_TYPES, question.type || 'mc')}</select></label>
    <label>Correct option number<input data-key="answer" type="number" min="1" step="1" value="${question.ans == null ? '' : question.ans + 1}" required></label></div>
    ${Object.entries(LANGS).map(([lang, label]) => {
      const item = question.texts?.[lang];
      return `<details data-language="${lang}"><summary>${esc(label)}</summary><div class="stack" lang="${lang}" dir="${lang === 'ur' ? 'rtl' : 'ltr'}">
        <label>Question<textarea data-key="q">${esc(item?.q)}</textarea></label>
        <label>Options (one per line)<textarea data-key="opts">${esc(item?.opts?.join('\n'))}</textarea></label>
        <label>Explanation<textarea data-key="expl">${esc(item?.expl)}</textarea></label>
      </div></details>`;
    }).join('')}
    <div class="row"><button type="button" class="btn sm danger" data-a="assessmentRemove">Remove from this version</button></div>
  </div></fieldset>`;

async function aAssessment() {
  const { version, questions } = await api('/admin/assessment');
  return `<h2>AI Literacy Check</h2>
    <form class="stack" data-f="assessment">
      <input name="version" type="hidden" value="${esc(version)}">
      <p class="note info">Review the English, Urdu and Gujarati versions before publishing. Keep the options in the same order across languages.</p>
      <div class="stack" id="assessment-questions">${questions.map(question => assessmentQuestion(question)).join('')}</div>
      <div class="row"><button type="button" class="btn ghost" data-a="assessmentAdd">Add question</button><button class="btn">Publish assessment</button></div>
    </form>`;
}

async function aRequests() {
  const rs = await api('/admin/requests');
  return `<h2>Institutional requests</h2>${rs.length ? `<div class="scroll"><table><tr><th>Ref</th><th>Date</th><th>Organisation</th><th>Request</th><th>Reply to</th><th>Status</th></tr>${rs.map(q => `<tr><td>${esc(q.ref)}</td><td>${fdate(q.at)}</td><td>${esc(q.org)}</td><td>${esc(q.purpose)}</td><td>${esc(q.reply)}</td><td><select id="rq${q.id}" data-c="reqStat" data-v="${q.id}" aria-label="Status">${opts(['New', 'In progress', 'Closed'], q.status)}</select></td></tr>`).join('')}</table></div>` : '<p class="sub">No requests yet.</p>'}`;
}

async function aAnalytics() {
  const m = await api('/admin/analytics?days=' + AR), src = s => `<p class="hint">Source: ${s}</p>`, L = m.literacy, pts = v => v == null ? '—' : (v >= 0 ? '+' : '') + v + ' pts', pc = v => v == null ? '—' : v + '%';
  return `<div class="head"><h2>Analytics</h2><div class="row"><label>Period<select id="ar" data-c="arange">${opts([[7, 'Last 7 days'], [30, 'Last 30 days'], [90, 'Last 90 days']], AR || '', 'All time')}</select></label><a class="btn ghost" href="/api/admin/analytics.csv?days=${AR}" download>Export CSV</a></div></div>
  <p class="note info">Aggregates only. No individual learner is shown, and location is never inferred from network address.</p>
  <div class="panel stack"><h3>Reach <span class="pill">raw engagement</span></h3><div class="tiles">${Object.entries(m.reach).map(([k, v]) => `<div class="tile"><b>${v}</b><small>${esc(k)}</small></div>`).join('')}<div class="tile"><b>${m.guestViews}</b><small>Views by guests</small></div></div>${src('anonymous page events. Reach does not equal learning improvement.')}</div>
  <div class="two"><div class="panel stack"><h3>Views by topic</h3>${bars(m.byTopic)}</div><div class="panel stack"><h3>Views by content language</h3>${bars(labelKeys(m.byLanguage, k => LANGS[k] || k))}</div></div>
  <div class="two"><div class="panel stack"><h3>Views by content level</h3>${bars(labelKeys(m.byLevel, en))}</div><div class="panel stack"><h3>Learners by audience segment</h3>${bars(labelKeys(m.bySegment, k => T.en['a_' + k] || k))}${src('voluntary profile answers; unanswered stays “Not supplied”.')}</div></div>
  <div class="two"><div class="panel stack"><h3>Learners by country</h3>${bars(m.byCountry)}${src('country chosen by the learner.')}</div><div class="panel stack"><h3>Learners by literacy level</h3>${bars(labelKeys(m.byLiteracy, en))}</div></div>
  <div class="panel stack"><h3>Literacy results</h3><div class="tiles"><div class="tile"><b>${pc(L.baselineAvg)}</b><small>Average baseline (n=${L.baselineN})</small></div><div class="tile"><b>${pc(L.followAvg)}</b><small>Average latest follow-up (n=${L.followN})</small></div><div class="tile"><b>${pts(L.change)}</b><small>Average change, learners with both (n=${L.followN})</small></div></div>${src('Literacy check attempts, all time. Follow-up comparisons use the same version as the learner’s baseline.')}</div>
  <div class="two"><div class="panel stack"><h3>Content quizzes <span class="pill">comprehension</span></h3><div class="tiles"><div class="tile"><b>${m.quiz.attempts}</b><small>Attempts by registered learners</small></div><div class="tile"><b>${pc(m.quiz.avg)}</b><small>Average score</small></div></div>${src('quiz attempts. Not a literacy measure.')}</div>
  <div class="panel stack"><h3>Feedback <span class="pill warn">self-reported</span></h3><div class="tiles"><div class="tile"><b>${m.feedback.avg ?? '—'}</b><small>Average rating of 5 (n=${m.feedback.n})</small></div></div>${m.feedback.lowest.length ? `<p class="sub">Lowest rated:</p>${m.feedback.lowest.map(x => `<p>${esc(x.title)} · ${x.avg.toFixed(1)} (n=${x.n})</p>`).join('')}` : ''}${src('optional ratings; may reflect who chooses to respond.')}</div></div>
  <div class="panel stack"><h3>Review backlog</h3>${m.stale.length ? m.stale.map(r => `<p>${esc(r.title)} · due ${fdate(r.due)}</p>`).join('') : '<p class="sub">No resources are past their review date.</p>'}<p class="sub">Drafts awaiting review: ${m.awaitingReview}</p></div>`;
}

async function aUsers() {
  const [staff, dr, audit] = await Promise.all([api('/admin/staff'), api('/admin/deletion-requests'), api('/admin/audit?take=100')]);
  return `<h2>Staff accounts</h2><div class="scroll"><table><tr><th>Name</th><th>Email</th><th>Role</th><th>Status</th><th></th></tr>${staff.map(a => `<tr><td>${esc(a.name)}</td><td>${esc(a.email)}</td><td><select id="ar${a.id}" data-c="aRole" data-v="${a.id}" aria-label="Role"${a.id === state.me.id ? ' disabled' : ''}>${opts(Object.entries(ROLE), a.role)}</select></td><td>${a.active ? '<span class="pill ok">active</span>' : '<span class="pill bad">disabled</span>'}</td><td>${a.id === state.me.id ? '' : `<button class="btn sm ghost" data-a="aToggle" data-v="${a.id}:${a.active ? 0 : 1}">${a.active ? 'Disable' : 'Enable'}</button>`}</td></tr>`).join('')}</table></div>
  <form class="filters" data-f="addAdmin"><label>Name<input id="na_name" name="name" required></label><label>Email<input id="na_email" name="email" type="email" required></label><label>Role<select id="na_role" name="role">${opts(Object.entries(ROLE), 'content')}</select></label><label>Initial password (12+ characters)<input id="na_pw" name="password" type="password" minlength="12" autocomplete="new-password" required></label><button class="btn ghost">Provision account</button></form>
  <h2>Learner deletion requests</h2>${dr.length ? dr.map(a => `<div class="row"><span>Account created ${fdate(a.created)} · requested ${fdate(a.requested)}</span><button class="btn sm danger" data-a="delDo" data-v="${a.id}">Delete account and data</button></div>`).join('') : '<p class="sub">None pending.</p>'}
  <h2>Audit log</h2><div class="scroll"><table><tr><th>When</th><th>Who</th><th>Action</th><th>Detail</th></tr>${audit.map(a => `<tr><td>${new Date(a.at).toLocaleString('en-GB')}</td><td>${esc(a.who)}</td><td>${esc(a.action)}</td><td>${esc(a.detail || '')}</td></tr>`).join('')}</table></div>`;
}

async function aSettings() {
  const c = await api('/admin/settings');
  return `<form class="stack" data-f="settings"><h2>Settings</h2>
  <label>Topics (one per line)<textarea id="s_topics" name="topics">${esc(c.topics.join('\n'))}</textarea></label><label>Tag suggestions (one per line)<textarea id="s_tags" name="tags">${esc(c.tags.join('\n'))}</textarea></label>
  <div class="filters"><label>Intermediate from (%)<input id="s_t0" name="t0" type="number" min="1" max="99" value="${c.intermediateFrom}"></label><label>Advanced from (%)<input id="s_t1" name="t1" type="number" min="2" max="100" value="${c.advancedFrom}"></label><label>Assessment version label<input id="s_av" name="av" value="${esc(c.assessmentVersion)}"></label><label>Review cycle (months)<input id="s_rm" name="rm" type="number" min="1" max="36" value="${c.reviewMonths}"></label><label>Reassessment prompt (months)<input id="s_ram" name="ram" type="number" min="1" max="24" value="${c.reassessMonths}"></label><label>Privacy notice version<input id="s_pv" name="pv" value="${esc(c.privacyVersion)}"></label></div>
  <label>Privacy notice text<textarea id="s_pt" name="pt">${esc(c.privacyText)}</textarea></label><label>Email template: verification ({name}, {code})<textarea id="s_m1" name="m1">${esc(c.mailVerify)}</textarea></label><label>Email template: request received ({ref})<textarea id="s_m2" name="m2">${esc(c.mailRequest)}</textarea></label>
  <p class="hint">Changes take effect within 30 seconds and are written to the audit log.</p><div><button class="btn">Save settings</button></div></form>`;
}

/* ---------- handlers ---------- */
export const adminActions = {
  tab(v) { tab = v; ED = null; PE = null; edErr = ''; qErr = ''; },
  bankEdit(id, el) {
    const resourceId = Number(el.dataset.resource);
    bankEditTarget = { id: Number(id), assessment: !resourceId };
    tab = resourceId ? 'quiz' : 'assessment';
    if (resourceId && QS.rid !== resourceId) { QS.rid = resourceId; QS.notes = ''; qErr = ''; }
  },
  newRes() { ED = null; edErr = ''; tab = 'edit'; },
  async editRes(v) { const d = await api('/admin/resources/' + v); ED = { ...d.resource, aiF: [], intake: d.resource.file ? 'upload' : d.resource.body && !d.resource.url ? 'native' : 'url' }; edHist = d.history; edErr = ''; tab = 'edit'; },
  async feat(v) { await api(`/admin/resources/${v}/feature`, { method: 'POST' }); all = null; },
  async suggest() {
    readRes($('[data-f="res"]')); const d = ED;
    busy = 'suggest'; edErr = '';
    try {
      const { suggestion: m, generator } = await api('/admin/ai/metadata', { method: 'POST', body: { url: d.url, text: d.body } });
      d.aiF = []; d.aiBy = generator;
      for (const k of ['title', 'sum', 'fmt', 'topic', 'lvl', 'lang']) if (m[k] && !d[k]) { d[k] = String(m[k]); d.aiF.push(k); }
      if (m.tags?.length && !d.tags.length) { d.tags = m.tags.slice(0, 5); d.aiF.push('tags'); }
      if (!d.aiF.length) toast('All fields already have values, so nothing was changed.', 'info');
    } catch (e) { edErr = e.message; } finally { busy = ''; }
  },
  thumbClear() { readRes($('[data-f="res"]')); ED.img = ''; ED.imgUrl = ''; },
  async thumbFetch() {
    readRes($('[data-f="res"]')); busy = 'thumb'; edErr = '';
    try { ED.imgUrl = (await api('/admin/preview-image', { method: 'POST', body: { url: ED.url } })).imgUrl; } catch (e) { edErr = e.message; } finally { busy = ''; }
  },
  async fetchImages() {
    toast('Fetching preview images. This can take a minute…', 'info');
    const d = await api('/admin/resources/fetch-images', { method: 'POST' });
    toast(`Found ${d.found} image(s) for ${d.checkedCount} resources without one.${d.missing.length ? ' ' + d.missing.length + ' pages publish no preview image.' : ''}`);
    all = null;
  },
  pNew() { PE = { id: 0, title: '', desc: '', lvl: 'beg', items: [] }; },
  pEdit(v) { PE = structuredClone(aPaths.cache.find(p => p.id === +v)); },
  pCancel() { PE = null; },
  async pAdd() { const v = +$('#p_add').value; if (v) PE.items.push({ id: v, title: (await allResources()).find(r => r.id === v)?.title }); },
  pDel(v) { PE.items.splice(+v, 1); },
  pUp(v) { v = +v; if (v > 0) [PE.items[v - 1], PE.items[v]] = [PE.items[v], PE.items[v - 1]]; },
  pDown(v) { v = +v; if (v < PE.items.length - 1) [PE.items[v + 1], PE.items[v]] = [PE.items[v], PE.items[v + 1]]; },
  assessmentAdd() {
    const list = $('#assessment-questions');
    list.insertAdjacentHTML('beforeend', assessmentQuestion());
    list.lastElementChild.querySelector('select').focus();
    return false;
  },
  assessmentRemove(v, el) {
    el.closest('[data-assessment-question]').remove();
    return false;
  },
  async qGen() { busy = 'gen'; qErr = ''; try { const d = await api(`/admin/quiz/${QS.rid}/generate`, { method: 'POST', body: genBody() }); toast(`${d.added} draft question(s) added. ${d.generator}.`); } catch (e) { qErr = e.message; } finally { busy = ''; } },
  async qSave(v) { qErr = ''; try { await api('/admin/questions/' + v, { method: 'PUT', body: readQ(v) }); toast('Question saved.'); } catch (e) { qErr = e.message; } },
  async qApprove(v) { qErr = ''; try { await api('/admin/questions/' + v, { method: 'PUT', body: readQ(v) }); await api(`/admin/questions/${v}/approve`, { method: 'POST' }); toast('Question approved.'); } catch (e) { qErr = e.message; toast(e.message, 'bad'); } },
  async qUnapprove(v) { await api(`/admin/questions/${v}/unapprove`, { method: 'POST' }); },
  async qRegen(v) { busy = 'regen'; qErr = ''; try { await api(`/admin/questions/${v}/regenerate`, { method: 'POST', body: genBody() }); } catch (e) { qErr = e.message; } finally { busy = ''; } },
  async qRemove(v) { await api('/admin/questions/' + v, { method: 'DELETE' }); },
  async qPublish(v) { qErr = ''; try { await api(`/admin/quiz/${QS.rid}/publish`, { method: 'POST', body: { published: v === '1' } }); } catch (e) { qErr = e.message; } },
  async aToggle(v) { const [id, on] = v.split(':'); await api('/admin/staff/' + id, { method: 'PUT', body: { active: on === '1' } }); },
  async delDo(v) { await api(`/admin/deletion-requests/${v}/process`, { method: 'POST' }); toast('Account and its data were deleted.'); },
};

export const adminForms = {
  async manualQuestion(fd) {
    const body = { type: fd.get('type'), q: fd.get('q'), opts: optionLines(fd.get('opts')), ans: +fd.get('answer') - 1, expl: fd.get('expl'), ref: fd.get('ref') };
    await api(`/admin/quiz/${QS.rid}/questions`, { method: 'POST', body });
    toast('Question saved as a draft. Review and approve it before publishing.');
  },
  async assessment(fd, form) {
    const questions = [...form.querySelectorAll('[data-assessment-question]')].map(box => {
      const value = (root, key) => root.querySelector(`[data-key="${key}"]`).value;
      const texts = Object.fromEntries([...box.querySelectorAll('[data-language]')].map(section => [section.dataset.language, {
        q: value(section, 'q'), opts: optionLines(value(section, 'opts')), expl: value(section, 'expl')
      }]));
      return { type: value(box, 'type'), domain: value(box, 'domain'), ans: +value(box, 'answer') - 1, texts };
    });
    await api('/admin/assessment', { method: 'PUT', body: { version: fd.get('version'), questions } });
    toast('The updated literacy assessment is live.');
  },
  async res(fd, f, sub) {
    readRes(f); const d = ED; edErr = '';
    const body = { title: d.title, sum: d.sum, body: d.body, url: d.url, file: d.file, fmt: d.fmt, topic: d.topic, lvl: d.lvl, lang: d.lang, len: d.len, org: d.org, owner: d.owner, aud: d.aud, tags: d.tags, due: d.due, fam: d.famSel || null, inst: d.inst, intake: d.intake, go: sub?.value || 'draft', board: d.board, img: d.img || null, imgUrl: d.imgUrl || null };
    try {
      const out = await api('/admin/resources' + (d.id ? '/' + d.id : ''), { method: d.id ? 'PUT' : 'POST', body });
      toast(`Saved “${d.title}” as ${out.status}.${out.dup ? ' Flagged as a possible duplicate.' : ''}`);
      ED = null; all = null; tab = 'content';
    } catch (e) { edErr = e.message; }
  },
  async path(fd, f, sub) {
    const body = { title: String(fd.get('title')).trim(), desc: String(fd.get('desc')).trim(), lvl: fd.get('lvl'), status: sub?.value || 'draft', items: PE.items.map(i => i.id) };
    await api('/admin/paths' + (PE.id ? '/' + PE.id : ''), { method: PE.id ? 'PUT' : 'POST', body });
    toast('Path saved.'); PE = null;
  },
  async addAdmin(fd) { await api('/admin/staff', { method: 'POST', body: { name: fd.get('name'), email: fd.get('email'), role: fd.get('role'), password: fd.get('password') } }); toast('Staff account provisioned.'); },
  async settings(fd) {
    const lines = k => String(fd.get(k)).split('\n').map(s => s.trim()).filter(Boolean);
    await api('/admin/settings', { method: 'PUT', body: { topics: lines('topics'), tags: lines('tags'), languages: ['en', 'ur', 'gu'], intermediateFrom: +fd.get('t0'), advancedFrom: +fd.get('t1'), assessmentVersion: fd.get('av'), reviewMonths: +fd.get('rm'), reassessMonths: +fd.get('ram'), privacyVersion: fd.get('pv'), privacyText: fd.get('pt'), mailVerify: fd.get('m1'), mailRequest: fd.get('m2') } });
    state.cfg = await api('/config'); toast('Settings saved.');
  },
};

export const adminChanges = {
  cfilter(el) { CF = el.value; },
  arange(el) { AR = +el.value || 0; },
  intake(el) { readRes(el.form); ED.intake = el.value; },
  async file(el) {
    if (!el.files[0]) return false;
    readRes(el.form);
    const form = new FormData(); form.append('file', el.files[0]);
    try { ED.file = (await api('/admin/uploads', { method: 'POST', form })).file; edErr = ''; } catch (e) { edErr = e.message; }
  },
  async thumb(el) {
    if (!el.files[0]) return false;
    readRes(el.form);
    const form = new FormData(); form.append('file', el.files[0]);
    try { ED.img = (await api('/admin/uploads', { method: 'POST', form })).file; edErr = ''; } catch (e) { edErr = e.message; }
  },
  qsRid(el) { QS.rid = +el.value; QS.notes = ''; qErr = ''; },
  qs(el) { QS[el.dataset.k] = el.type === 'checkbox' ? el.checked : el.type === 'number' ? +el.value : el.value; },
  qsArr(el) { const a = QS[el.dataset.k], i = a.indexOf(el.value); if (el.checked) { if (i < 0) a.push(el.value); } else if (i >= 0) a.splice(i, 1); return false; },
  async reqStat(el) { await api('/admin/requests/' + el.dataset.v, { method: 'PUT', body: { status: el.value } }); return false; },
  async aRole(el) { await api('/admin/staff/' + el.dataset.v, { method: 'PUT', body: { role: el.value } }); toast('Role changed.'); },
};

export const adminInputs = { qsNotes(el) { QS.notes = el.value; } };
