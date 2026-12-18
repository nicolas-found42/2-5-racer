import { mulberry32 } from './util.js';
import { getModel } from './models.js';
import { OB_CIRCLE, OB_BOX, OB_KNOCK } from './world_constants.js';

export class SceneryPlacement {
  constructor(W) {
    this.W = W;
    this.rnd = mulberry32(W.seed);
  }

  mIdx(name) {
    const W = this.W;
    let i = W.modelIdx[name];
    if (i === undefined) { i = W.models.length; W.models.push(getModel(name, W.night)); W.modelIdx[name] = i; }
    return i;
  }

  add(name, x, y, rot, o) {
    const W = this.W;
    const m = name ? getModel(name, W.night) : null;
    let fl = 0, r = 0, hx = 0, hy = 0;
    const col = o && o.col !== undefined ? o.col : (m ? m.col : 0);
    if (Array.isArray(col)) { fl |= OB_BOX; hx = col[0]; hy = col[1]; r = Math.hypot(hx, hy); }
    else if (col > 0) { fl |= OB_CIRCLE; r = col; }
    if (m?.knock) fl |= OB_KNOCK;
    W.ox.push(x); W.oy.push(y); W.orot.push(rot); W.om.push(m ? this.mIdx(name) : -1); W.ofl.push(fl); W.or.push(r); W.ohx.push(hx); W.ohy.push(hy);
    return W.ox.length - 1;
  }

  finalize() {
    const W = this.W;
    const n = W.ox.length;
    W.on = n;
    W.ox = Float32Array.from(W.ox); W.oy = Float32Array.from(W.oy); W.orot = Float32Array.from(W.orot); W.om = Int16Array.from(W.om);
    W.ofl = Uint8Array.from(W.ofl); W.or = Float32Array.from(W.or); W.ohx = Float32Array.from(W.ohx); W.ohy = Float32Array.from(W.ohy);
    const GC = 96; W.GC = GC;
    let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
    for (let i = 0; i < n; i++) { x0 = Math.min(x0, W.ox[i]); x1 = Math.max(x1, W.ox[i]); y0 = Math.min(y0, W.oy[i]); y1 = Math.max(y1, W.oy[i]); }
    W.gx0 = x0 - 1; W.gy0 = y0 - 1; W.ggw = Math.ceil((x1 - x0 + 2) / GC) + 1; W.ggh = Math.ceil((y1 - y0 + 2) / GC) + 1;
    const cnt = new Int32Array(W.ggw * W.ggh + 1);
    const cell = (i) => Math.floor((W.oy[i] - W.gy0) / GC) * W.ggw + Math.floor((W.ox[i] - W.gx0) / GC);
    for (let i = 0; i < n; i++) cnt[cell(i) + 1]++;
    for (let i = 0; i < W.ggw * W.ggh; i++) cnt[i + 1] += cnt[i];
    W.gstart = cnt; W.gitems = new Int32Array(n);
    const fill = new Int32Array(W.ggw * W.ggh);
    for (let i = 0; i < n; i++) { const c = cell(i); W.gitems[cnt[c] + fill[c]++] = i; }
  }

}
