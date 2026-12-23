import { ENTRIES } from '../game/catalog/Catalog.js';
import { viewport } from '../core/viewport.js';

const $ = (id) => document.getElementById(id);
const fmtNum = (n) => (n >= 1e6 ? (n / 1e6).toFixed(2) + 'M' : n >= 1e4 ? Math.round(n / 1e3) + 'k' : n >= 1e3 ? (n / 1e3).toFixed(1) + 'k' : String(n));

// DOM side of the model catalog: model list, animation controls, views and tools.
export class CatalogUI {
  constructor(app) {
    this.app = app;
    this.el = $('catalog');
    window.addEventListener('resize', () => { if (!this.el.classList.contains('hidden') && this.catalog) { this.measure(); } });
    $('catBack').onclick = () => { app.audio.uiClick(); app.closeCatalog(); };
    this._buildList();
    this._buildTools();
  }

  get catalog() { return this.app.catalog; }

  // tell the 3D view which part of the screen the panels leave free
  measure() {
    // in stage units (the UI is laid out on the scaled 1080p stage)
    const r = (sel) => viewport.rectToStage(document.querySelector(sel).getBoundingClientRect());
    const side = r('.cat-side'), panel = r('.cat-panel'), bottom = r('.cat-bottom');
    this.catalog.setSafeArea({ left: side.right, right: viewport.width - panel.left, top: 0, bottom: viewport.height - bottom.top + 8 });
  }

  show(v) { this.el.classList.toggle('hidden', !v); }

  _buildList() {
    const list = $('catList');
    list.innerHTML = '';
    let models = 0;
    let group = null;
    for (const e of ENTRIES) {
      if (e.group !== group) {
        group = e.group;
        const h = document.createElement('div');
        h.className = 'cat-group'; h.textContent = group;
        list.appendChild(h);
      }
      models += e.variants ? e.variants.length : 1;
      const b = document.createElement('button');
      b.className = 'cat-item';
      b.dataset.id = e.id;
      b.innerHTML = `<b>${e.name}</b><span>${e.sub}${e.variants ? ` · ${e.variants.length} variants` : ''}</span>`;
      b.onclick = () => { this.app.audio.uiMove(); this.select(e.id, 0); };
      list.appendChild(b);
    }
    $('catCount').textContent = `${models} models · ${ENTRIES.length} entries`;
  }

  _buildTools() {
    const seg = (id, items, get, set) => {
      const el = $(id);
      el.innerHTML = '';
      for (const [value, label] of items) {
        const b = document.createElement('button');
        b.textContent = label;
        b.onclick = () => { set(value); this.app.audio.uiClick(); refresh(); };
        b.dataset.v = value;
        el.appendChild(b);
      }
      const refresh = () => el.querySelectorAll('button').forEach((b) => b.classList.toggle('active', String(get()) === b.dataset.v));
      this.refreshers.push(refresh);
      refresh();
    };
    this.refreshers = [];
    seg('catLight', [['studio', 'Studio'], ['night', 'Night']], () => this.catalog?.ctx.lighting, (v) => this.catalog.setLighting(v));
    seg('catSpeed', [[1, '1x'], [0.5, '½x'], [0.2, 'Slow-mo']], () => this.catalog?.timeScale, (v) => { this.catalog.timeScale = v; });
    $('catWire').onclick = () => { const c = this.catalog; c.setWireframe(!c.wireframe); $('catWire').classList.toggle('active', c.wireframe); this.app.audio.uiClick(); };
    $('catRotate').onclick = () => {
      const c = this.catalog;
      const v = !(c.autoRotateEnabled !== false);
      c.setAutoRotate(v);
      $('catRotate').classList.toggle('active', v);
      this.app.audio.uiClick();
    };
  }

  select(id, variant) {
    const c = this.catalog;
    this.measure();
    c.select(id, variant);
    this.render();
  }

  _renderStats() {
    const c = this.catalog, s = c.stats;
    this._statsV = c.statsVersion;
    $('catStats').innerHTML = [['Triangles', fmtNum(s.tris)], ['Meshes', s.meshes], ['Materials', s.materials], ['Textures', s.textures]]
      .map(([k, v]) => `<div><b>${v}</b><span>${k}</span></div>`).join('');
  }

  // rebuild the panel for the current exhibit
  render() {
    const c = this.catalog, e = c.entry, ex = c.exhibit;
    document.querySelectorAll('.cat-item').forEach((b) => b.classList.toggle('active', b.dataset.id === e.id));
    $('catName').textContent = e.variants ? `${e.name}` : e.name;
    $('catSub').textContent = e.variants ? e.variants[c.variant].label : e.sub;
    $('catInfo').textContent = ex.info;
    this._renderStats();

    // variants
    const vw = $('catVariantWrap');
    vw.classList.toggle('hidden', !e.variants);
    if (e.variants) {
      const el = $('catVariants');
      el.innerHTML = '';
      e.variants.forEach((v, i) => {
        const b = document.createElement('button');
        b.className = 'chip' + (i === c.variant ? ' active' : '');
        b.textContent = v.label;
        b.onclick = () => { this.app.audio.uiMove(); this.select(e.id, i); };
        el.appendChild(b);
      });
    }

    // animation buttons (toggles + one-shot actions)
    const anims = $('catAnims');
    anims.innerHTML = '';
    this.animEls = [];
    for (const ctl of ex.controls) {
      if (ctl.kind !== 'toggle' && ctl.kind !== 'action') continue;
      const b = document.createElement('button');
      b.className = 'cat-anim' + (ctl.id === 'demo' ? ' demo' : '');
      b.innerHTML = `${ctl.kind === 'toggle' ? '<i class="dot"></i>' : '<i class="play"></i>'}<span>${ctl.label}</span>${ctl.kind === 'action' ? '<i class="prog"></i>' : ''}`;
      if (ctl.desc) b.title = ctl.desc;
      b.onclick = () => {
        this.app.audio.uiClick();
        if (ctl.kind === 'toggle') ex.userSet(ctl.id, !ctl.value);
        else ex.userTrigger(ctl.id);
      };
      anims.appendChild(b);
      this.animEls.push({ ctl, b, prog: b.querySelector('.prog') });
    }

    // parameters: sliders, choices, colour swatches
    const params = $('catParams');
    params.innerHTML = '';
    this.paramEls = [];
    for (const ctl of ex.controls) {
      if (ctl.kind === 'slider') {
        const w = document.createElement('div');
        w.className = 'cat-param';
        w.innerHTML = `<div class="ptop"><span>${ctl.label}</span><b></b></div><input type="range" min="${ctl.min}" max="${ctl.max}" step="${ctl.step}">`;
        const inp = w.querySelector('input'), val = w.querySelector('b');
        inp.value = ctl.value;
        inp.oninput = () => ex.userSet(ctl.id, parseFloat(inp.value));
        params.appendChild(w);
        this.paramEls.push({ ctl, sync: () => { if (document.activeElement !== inp) inp.value = ctl.value; val.textContent = `${ctl.step < 1 ? Math.round(ctl.value * 100) + '%' : ctl.value}${ctl.unit ? ' ' + ctl.unit : ''}`; } });
      } else if (ctl.kind === 'choice' || ctl.kind === 'swatch') {
        const w = document.createElement('div');
        w.className = 'cat-param';
        w.innerHTML = `<div class="ptop"><span>${ctl.label}</span></div><div class="${ctl.kind === 'choice' ? 'chips' : 'swatches small'}"></div>`;
        const box = w.lastChild;
        const items = ctl.kind === 'choice' ? ctl.options : ctl.colors.map((c) => ({ value: c, label: '' }));
        const btns = items.map((o) => {
          const b = document.createElement('button');
          if (ctl.kind === 'choice') { b.className = 'chip'; b.textContent = o.label; } else { b.className = 'swatch'; b.style.background = o.value; }
          b.onclick = () => { this.app.audio.uiClick(); ex.userSet(ctl.id, o.value); };
          box.appendChild(b);
          return [o.value, b];
        });
        params.appendChild(w);
        this.paramEls.push({ ctl, sync: () => btns.forEach(([v, b]) => b.classList.toggle('active', v === ctl.value)) });
      }
    }

    // camera views
    const views = $('catViews');
    views.innerHTML = '';
    this.viewEls = ex.views.map((v, i) => {
      const b = document.createElement('button');
      b.textContent = v.label;
      b.onclick = () => { this.app.audio.uiMove(); c.setView(i); };
      views.appendChild(b);
      return b;
    });
    this.refreshers.forEach((f) => f());
    this.sync();
  }

  // per-frame: reflect animation state (demo mode changes toggles on its own)
  sync() {
    const c = this.catalog;
    if (!c?.exhibit) return;
    const ex = c.exhibit;
    for (const { ctl, b, prog } of this.animEls) {
      if (ctl.kind === 'toggle') b.classList.toggle('on', !!ctl.value);
      else {
        const p = ex.progress(ctl.id);
        b.classList.toggle('on', p !== null);
        prog.style.width = p === null ? '0' : `${p * 100}%`;
      }
    }
    for (const p of this.paramEls) p.sync();
    if (c.statsVersion !== this._statsV) this._renderStats();
    this.viewEls.forEach((b, i) => b.classList.toggle('active', i === c.view));
    this.refreshers.forEach((f) => f());
    $('catRotate').classList.toggle('active', c.autoRotateEnabled !== false);
    $('catWire').classList.toggle('active', !!c.wireframe);
    const cap = $('catCaption');
    if (ex.caption) {
      cap.classList.remove('hidden');
      cap.firstChild.textContent = ex.caption.title;
      cap.lastChild.textContent = ex.caption.text;
      cap.style.opacity = Math.min(1, ex.caption.t * 2);
    } else cap.classList.add('hidden');
  }
}
