// Inline SVG icons, generated course covers and the hero artwork. Everything is drawn in code,
// so there are no image files to license or download. Staff can replace any cover by uploading a thumbnail.

const P = {
  book: 'M4 5a2 2 0 0 1 2-2h13v16H6a2 2 0 0 0-2 2z M4 19V5 M8 7h7',
  chart: 'M4 20V10 M10 20V4 M16 20v-7 M22 20H2',
  users: 'M16 19v-1a4 4 0 0 0-4-4H7a4 4 0 0 0-4 4v1 M9.5 10a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7z M21 19v-1a4 4 0 0 0-3-3.9 M15.5 3.2a3.5 3.5 0 0 1 0 6.6',
  briefcase: 'M3 8h18v11H3z M9 8V5h6v3 M3 13h18',
  bulb: 'M9 18h6 M10 21h4 M12 3a6 6 0 0 0-4 10.5c.7.7 1 1.5 1 2.5h6c0-1 .3-1.8 1-2.5A6 6 0 0 0 12 3z',
  home: 'M3 11l9-8 9 8 M5 10v10h14V10 M10 20v-6h4v6',
  user: 'M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8z M4 21a8 8 0 0 1 16 0',
  heart: 'M12 20s-7-4.4-9-9a5 5 0 0 1 9-3 5 5 0 0 1 9 3c-2 4.6-9 9-9 9z',
  shield: 'M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z M9 12l2 2 4-4',
  globe: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18z M3 12h18 M12 3c3 3 3 15 0 18 M12 3c-3 3-3 15 0 18',
  cap: 'M2 9l10-5 10 5-10 5z M6 11v5c3 2.5 9 2.5 12 0v-5 M22 9v6',
  code: 'M8 7l-5 5 5 5 M16 7l5 5-5 5 M14 4l-4 16',
  bolt: 'M13 2L4 14h7l-1 8 9-12h-7z',
  chip: 'M7 7h10v10H7z M10 2v5 M14 2v5 M10 17v5 M14 17v5 M2 10h5 M2 14h5 M17 10h5 M17 14h5',
  file: 'M6 3h8l4 4v14H6z M14 3v4h4 M9 13h6 M9 17h6',
  check: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18z M8 12l3 3 5-6',
  clock: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18z M12 7v5l3 2',
  alert: 'M12 3l10 18H2z M12 10v5 M12 18h.01',
  plus: 'M12 5v14 M5 12h14',
  layers: 'M12 3l9 5-9 5-9-5z M3 13l9 5 9-5',
  inbox: 'M3 13l3-8h12l3 8v6H3z M3 13h5l1 3h6l1-3h5',
  quiz: 'M9 9a3 3 0 1 1 4.5 2.6c-.9.5-1.5 1.2-1.5 2.4 M12 18h.01 M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18z',
  gear: 'M12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6z M12 2v3 M12 19v3 M2 12h3 M19 12h3 M5 5l2 2 M17 17l2 2 M5 19l2-2 M17 7l2-2',
  arrow: 'M5 12h14 M13 6l6 6-6 6',
  play: 'M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18z M10 8l6 4-6 4z',
  link: 'M10 14a4 4 0 0 0 6 0l3-3a4 4 0 0 0-6-6l-1 1 M14 10a4 4 0 0 0-6 0l-3 3a4 4 0 0 0 6 6l1-1',
};

export const icon = (name, size = 20) =>
  `<svg class="ic" width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="${P[name] || P.book}"/></svg>`;

export const AUD_ICON = { youth: 'users', pro: 'briefcase', ent: 'bulb', fam: 'home', sen: 'user', vol: 'heart', edu: 'cap' };
const AUD_HUE = { youth: 205, pro: 222, ent: 38, fam: 18, sen: 150, vol: 340, edu: 268 };

// Topic → [icon, hue]. Topics added later in Settings fall back to a neutral cover.
const TOPIC = {
  'General AI Knowledge': ['globe', 186], 'AI Engineering': ['code', 232], 'AI Ethics': ['shield', 268], 'AI for Business': ['briefcase', 34],
  'Personal Productivity': ['bolt', 152], 'AI for Information Technology': ['chip', 208], 'AI for Education': ['cap', 338], 'AI for Healthcare': ['heart', 4],
};
const FORMAT_ICON = { Video: 'play', 'Tutorial': 'code', 'Document / guide': 'file', 'External AI tool / website': 'link', 'Audio / podcast': 'play', 'Slides': 'layers' };

/** A deterministic 16:9 cover: topic colour, a network motif that varies with the id, and the topic icon. */
function drawCover(seed, hue, iconName) {
  let s = (seed * 2654435761) >>> 0;
  const rnd = () => ((s = (s * 1664525 + 1013904223) >>> 0) / 4294967296);
  const pts = Array.from({ length: 7 }, () => [20 + rnd() * 200, 15 + rnd() * 150]);
  const lines = pts.slice(1).map((p, i) => `<line x1="${pts[i][0].toFixed(0)}" y1="${pts[i][1].toFixed(0)}" x2="${p[0].toFixed(0)}" y2="${p[1].toFixed(0)}"/>`).join('');
  const dots = pts.map(p => `<circle cx="${p[0].toFixed(0)}" cy="${p[1].toFixed(0)}" r="${(2.5 + rnd() * 3).toFixed(1)}"/>`).join('');
  const g = 'g' + seed + '_' + hue;
  return `<svg class="cover" viewBox="0 0 320 180" preserveAspectRatio="xMidYMid slice" aria-hidden="true"><defs><linearGradient id="${g}" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="hsl(${hue} 62% 26%)"/><stop offset="1" stop-color="hsl(${(hue + 28) % 360} 58% 46%)"/></linearGradient></defs>
  <rect width="320" height="180" fill="url(#${g})"/><g stroke="#fff" stroke-opacity=".28" stroke-width="1.2" fill="none">${lines}</g><g fill="#fff" fill-opacity=".5">${dots}</g>
  <circle cx="252" cy="92" r="44" fill="#fff" fill-opacity=".14"/><g transform="translate(228 68) scale(2)" fill="none" stroke="#fff" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"><path d="${P[iconName] || P.book}"/></g></svg>`;
}

const attr = s => String(s ?? '').replace(/[&<>"']/g, c => '&#' + c.charCodeAt(0) + ';');

export function cover(r) {
  if (r.img) return `<img class="cover" src="/api/files/${encodeURIComponent(r.img)}" alt="" loading="lazy">`;
  // The provider's own preview image, loaded from their site. If it fails to load, the drawn cover takes its place.
  if (r.imgUrl) return `<img class="cover" src="${attr(r.imgUrl)}" alt="" loading="lazy" referrerpolicy="no-referrer" data-fb="${r.id}|${attr(r.topic)}|${attr(r.fmt)}">`;
  const [topicIcon, hue] = TOPIC[r.topic] || ['book', 200];
  return drawCover(r.id, hue, FORMAT_ICON[r.fmt] || topicIcon);
}
export const audienceCover = (key, n) => drawCover(n + 900, AUD_HUE[key] ?? 200, AUD_ICON[key]);
export const pathCover = p => drawCover(p.id + 500, { beg: 172, int: 214, adv: 262 }[p.lvl] ?? 200, 'layers');

/** Hero artwork: dusk over the Margalla Hills with a mosque silhouette, echoing the BRD landing-page mockup. */
export const heroScene = `<svg class="scene" viewBox="0 0 900 460" preserveAspectRatio="xMaxYMax slice" aria-hidden="true">
<defs><linearGradient id="sky" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#0b2545"/><stop offset=".55" stop-color="#28507e"/><stop offset=".82" stop-color="#d98a52"/><stop offset="1" stop-color="#f3c178"/></linearGradient>
<radialGradient id="sun" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#ffe2a8" stop-opacity=".95"/><stop offset="1" stop-color="#ffe2a8" stop-opacity="0"/></radialGradient></defs>
<rect width="900" height="460" fill="url(#sky)"/><circle cx="790" cy="250" r="150" fill="url(#sun)"/>
<path d="M0 300 L120 215 L210 262 L330 170 L450 250 L560 185 L690 262 L800 205 L900 250 V460 H0z" fill="#22466f" opacity=".85"/>
<path d="M0 345 L150 285 L300 330 L470 270 L640 325 L780 285 L900 318 V460 H0z" fill="#17365a"/>
<g fill="#f1f5fa">
  <path d="M556 392 L640 292 L724 392z"/><path d="M640 292 L640 392 M598 392 L640 292 L682 392" stroke="#b9c8d9" stroke-width="2" fill="none"/>
  <path d="M520 392 L526 190 L532 392z"/><path d="M582 392 L587 232 L592 392z"/><path d="M688 392 L693 232 L698 392z"/><path d="M748 392 L754 190 L760 392z"/>
  <rect x="540" y="386" width="200" height="8"/>
</g>
<path d="M0 418 Q60 402 120 412 T240 408 T360 414 T480 406 T600 412 T720 406 T840 412 T900 408 V460 H0z" fill="#12402f"/>
<path d="M0 442 Q90 428 180 438 T360 436 T540 440 T720 434 T900 438 V460 H0z" fill="#0c2e22"/></svg>`;

document.addEventListener('error', e => {
  const el = e.target;
  if (el.tagName !== 'IMG' || !el.dataset.fb) return;
  const [id, topic, fmt] = el.dataset.fb.split('|');
  el.outerHTML = cover({ id: +id, topic, fmt });
}, true);
