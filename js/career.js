import { STARTER_CAR } from './cars.js';

export const SAVE_KEY = '2-5-racer.street.v1';
export function defaultSave() {
  return {
    v: 1, credits: 0, owned: { [STARTER_CAR]: 1 }, car: STARTER_CAR, paint: {}, street: {}, stamp: 0,
    set: { vol: .8, music: 1, cam: 'chase', auto: 0, vib: 1, gfx: 1, mph: 0 },
  };
}
export const Save = {
  d: defaultSave(), ok: true, cloud: null,
  load() {
    try {
      const s = localStorage.getItem(SAVE_KEY);
      if (s) this.merge(JSON.parse(s));
    } catch (e) { this.ok = false; }
  },
  merge(o) {
    if (!o || o.v !== 1) return;
    const defaults = defaultSave();
    this.d = { ...defaults, ...o, set: { ...defaults.set, ...o.set } };
  },
  store() {
    this.d.stamp = Date.now();
    try { localStorage.setItem(SAVE_KEY, JSON.stringify(this.d)); this.ok = true; } catch (e) { this.ok = false; }
    if (this.cloud) this.cloud.push();
  },
  // optional account save: each player's own private document, when the page is granted a database
  async initCloud(onPull) {
    try {
      if (!window.claude || !window.claude.use) return;
      const [db, user] = await Promise.all([window.claude.use('db'), window.claude.use('user')]);
      if (!db || !user) return;
      const id = await user.id(); if (!id) return;
      const ref = db.doc('data/users/' + id + '/street');
      const c = { on: false, busy: false, dirty: false, timer: 0 };
      c.push = () => { if (!c.on) return; c.dirty = true; clearTimeout(c.timer); c.timer = setTimeout(c.flush, 1500); };
      c.flush = async () => {
        if (c.busy || !c.dirty) return;
        c.busy = true; c.dirty = false;
        try { await ref.set(JSON.parse(JSON.stringify(Save.d))); } catch (e) { if (e && (e.code === 'invalid_argument' || e.code === 'revoked' || e.code === 'not_granted' || e.code === 'quota_exceeded')) c.on = false; }
        c.busy = false; if (c.dirty && c.on) c.push();
      };
      const snap = await ref.get();
      c.on = true; this.cloud = c;
      const o = snap.exists ? snap.data() : null;
      if (o && o.v === 1 && (o.stamp || 0) > (this.d.stamp || 0)) {
        this.merge(JSON.parse(JSON.stringify(o)));
        try { localStorage.setItem(SAVE_KEY, JSON.stringify(this.d)); } catch (e) { /* local copy is optional here */ }
        if (onPull) onPull();
      } else if (this.d.stamp) c.push();
    } catch (e) { /* no account save in this view */ }
  },
  reset() {
    const set = this.d.set;
    this.d = defaultSave(); this.d.set = set; this.store();
  },
};
