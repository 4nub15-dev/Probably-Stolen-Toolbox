/* 4nub's PS Toolbox - shared navigation. No remote dependencies. */
(() => {
  'use strict';
  const script = document.currentScript;
  if (!script || !script.src || customElements.get('ps-toolbox-nav')) return;
  const assets = new URL('./', script.src);
  const root = new URL('../', assets);
  // Enable routes as their pages are imported and reviewed.
  const routes = [
    ['home', 'Home', 'index.html', false],
    ['appraisal', 'Appraisal', 'appraisal/index.html', true],
    ['ranching', 'Ranching', 'ranching/index.html', false],
    ['aquaponics', 'Aquaponics', 'aquaponics/index.html', false],
    ['wine', 'Wine', 'wine/index.html', false],
    ['machines', 'Machines', 'machine-stats/index.html', false],
    ['mods', 'Mods', 'mods/index.html', false]
  ];
  const css = `
    :host { display:block; color:#e1eeef; font:14px/1.4 system-ui,-apple-system,"Segoe UI",sans-serif; }
    * { box-sizing:border-box; }
    .shell { background:#101b25; border-bottom:1px solid #344650; }
    .inner { max-width:1170px; width:calc(100% - 36px); margin:auto; }
    .brand { display:flex; align-items:center; justify-content:space-between; gap:12px; padding:12px 0 9px; }
    .brand strong { font-size:18px; font-weight:800; letter-spacing:-.02em; }
    .brand small { display:block; font-size:10px; letter-spacing:.1em; color:#91a8b6; margin-top:2px; }
    .repo { font-size:12px; color:#bdcdd5; text-decoration:none; }
    .repo:hover { color:#75ead3; }
    nav { display:grid; grid-template-columns:repeat(7,minmax(0,1fr)); gap:6px; padding:9px 0 11px; border-top:1px solid #344650; }
    .item { display:flex; flex-direction:column; align-items:center; justify-content:center; gap:4px; min-width:0; min-height:67px; padding:6px 4px; border:1px solid transparent; border-radius:8px; color:#bdcdd5; font-size:12px; font-weight:650; text-decoration:none; }
    .item img { display:block; width:38px; height:38px; object-fit:contain; image-rendering:pixelated; }
    .item[data-key="home"] img { image-rendering:auto; border-radius:6px; }
    .item[href]:hover, .item[aria-current="page"] { border-color:#75ead3; background:#214743; color:#75ead3; }
    .item[aria-disabled="true"] { cursor:default; opacity:.68; }
    .item:focus-visible, .repo:focus-visible { outline:2px solid #ffcb8d; outline-offset:2px; }
    @media(max-width:620px) { .inner { width:calc(100% - 24px); } nav { grid-template-columns:repeat(4,minmax(0,1fr)); gap:4px; } .item { min-height:61px; font-size:11px; } .item img { width:32px; height:32px; } .brand strong { font-size:16px; } .brand small { font-size:9px; } }
    @media(prefers-reduced-motion:no-preference) { .item { transition:background .12s,border-color .12s; } }
  `;
  const make = (tag, className, text) => {
    const el = document.createElement(tag);
    if (className) el.className = className;
    if (text !== undefined) el.textContent = text;
    return el;
  };
  class ToolboxNav extends HTMLElement {
    connectedCallback() {
      if (this.shadowRoot) return;
      const shadow = this.attachShadow({mode:'open'});
      const style = make('style', '', css);
      const shell = make('div','shell');
      const inner = make('div','inner');
      const brand = make('div','brand');
      const heading = make('div');
      heading.append(make('strong','',"4nub's PS Toolbox"), make('small','','PROBABLY STOLEN · COMMUNITY UTILITIES'));
      const repo = make('a','repo','GitHub');
      repo.href = 'https://github.com/4nub15-dev/Probably-Stolen-Toolbox';
      repo.target = '_blank';
      repo.rel = 'noopener noreferrer';
      brand.append(heading, repo);
      const nav = make('nav');
      nav.setAttribute('aria-label','Toolbox navigation');
      const current = this.getAttribute('page');
      for (const [key,label,path,available] of routes) {
        const item = make(available ? 'a' : 'span','item');
        item.dataset.key = key;
        if (available) item.href = new URL(path, root).href;
        else { item.setAttribute('aria-disabled','true'); item.title = 'Not yet available'; }
        if (key === current) item.setAttribute('aria-current','page');
        const img = make('img');
        img.src = new URL('nav-' + key + '.png', assets).href;
        img.alt = '';
        img.width = 38; img.height = 38;
        item.append(img, make('span','',label));
        nav.append(item);
      }
      inner.append(brand,nav); shell.append(inner); shadow.append(style,shell);
    }
  }
  customElements.define('ps-toolbox-nav',ToolboxNav);
})();
