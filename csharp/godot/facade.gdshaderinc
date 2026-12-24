// Building walls. A wall is one flat quad; windows are cut into it here by following the view ray into the opening, past
// its reveals to the glass, and on into a furnished room behind it. uv counts bays across and storeys up.
struct Surface { vec3 albedo; vec3 normal; float rough; float metal; float occl; vec3 glow; };

const int CURTAIN = 0, PUNCHED = 1, RIBBON = 2, HOMES = 3, SHED = 4, SHOP = 5, LOBBY = 6;

// Lamp colours inside: mostly 2700-4000 K, now and then a cool screen or a coloured shop.
vec3 roomLight(float r) {
    return r < 0.42 ? vec3(1.0, 0.66, 0.34) : r < 0.74 ? vec3(1.0, 0.80, 0.55) : r < 0.93 ? vec3(0.92, 0.96, 1.0) : vec3(0.48, 0.70, 1.0);
}

// What is seen through a window: p on the glass (metres in the room's face), d the ray into it, room its size.
vec3 interior(vec2 p, vec3 d, vec3 room, vec2 id, float seed, int style, bool lit, vec3 lamp) {
    vec3 inv = 1.0 / max(abs(d), vec3(1e-4));
    float tx = (d.x > 0.0 ? room.x - p.x : p.x) * inv.x, ty = (d.y > 0.0 ? room.y - p.y : p.y) * inv.y, tz = room.z * inv.z;
    float t = min(tx, min(ty, tz));
    vec3 h = vec3(p, 0.0) + d * t;
    vec3 r = hash32(id * 7.31 + seed * 91.7);
    vec3 wall = mix(vec3(0.62, 0.56, 0.48), vec3(0.42, 0.47, 0.52), r.x) * (0.55 + 0.45 * r.y);
    vec3 c; float glow = 0.0;
    if (t == ty) {
        if (d.y > 0.0) { // ceiling, with its lights
            c = vec3(0.72);
            bool office = style == CURTAIN || style == RIBBON || style == LOBBY;
            vec2 q = office ? abs(fract(h.xz / vec2(2.4, 1.8)) - 0.5) : abs(h.xz / room.xz - 0.5);
            glow = office ? step(q.x, 0.26) * step(q.y, 0.10) * 9.0 : exp(-dot(q, q) * 60.0) * 10.0;
        } else c = mix(vec3(0.20, 0.14, 0.10), vec3(0.22, 0.23, 0.25), r.z);
    } else if (t == tz) {
        c = wall;
        // Shelves, pictures and doors on the back wall.
        vec2 g = h.xy / vec2(1.3, 0.62); vec2 gi = floor(g); float k = hash12(gi + id * 3.7 + seed);
        if (style == SHOP && h.y < 2.3) {
            // Shelves of goods: narrow boxes and bottles of uneven height, most of them pale.
            vec2 s = h.xy / vec2(0.17, 0.46), si = floor(s), sf = fract(s); vec3 b = hash32(si + seed * 31.0);
            vec3 goods = mix(vec3(0.55, 0.50, 0.42), hash32(vec2(floor(si.x / 5.0), si.y) + seed * 17.0), 0.45) * (0.25 + 0.75 * b.x);
            float near = clamp(1.6 - fwidth(s.x) * 1.4, 0.0, 1.0); // far off they blend into one row
            float shown = step(sf.y, 0.45 + 0.4 * b.y) * step(abs(sf.x - 0.5), 0.42);
            c = mix(vec3(0.24, 0.22, 0.19), mix(vec3(0.05), goods, shown), near);
            c = mix(c, vec3(0.45), step(0.93, sf.y));
        }
        else if (k > 0.66) c *= 0.30 + 0.5 * hash32(gi + id).x;
    } else c = wall * 0.85;
    // Furniture as a dark band low in the room.
    float desk = hash12(vec2(floor(h.x / 1.6), floor(h.z / 1.5)) + id);
    if (h.y < 0.75 && desk > 0.35 && t != ty) c *= 0.35;
    float fall = 1.0 / (1.0 + 0.10 * dot(h - vec3(room.xy * 0.5, room.z * 0.4), h - vec3(room.xy * 0.5, room.z * 0.4)));
    return lit ? lamp * (c * fall * 1.5 + glow) : c * vec3(0.004, 0.006, 0.010);
}

// v points from the eye to the wall; n is the wall's outward normal, t runs along +uv.x.
Surface facade(vec2 uv, vec2 size, int style, float seed, vec3 v, vec3 n, vec3 t, Surface wall, vec3 tint, float dist, float nightBias) {
    vec2 id = floor(uv), p = fract(uv) * size;
    vec3 d = vec3(dot(v, t), v.z, max(-dot(v, n), 1e-3));
    vec3 rnd = hash32(id + seed * 57.0);
    float W = size.x, H = size.y;
    // The opening, and how it is divided.
    vec4 o; float deep, bar; vec2 panes; vec3 frame; float frameRough = 0.45, frameMetal = 0.0;
    if (style == CURTAIN) { o = vec4(0.03, 0.62, W - 0.03, H - 0.03); deep = 0.06; bar = 0.03; panes = vec2(max(1.0, round(W / 1.5)), 1.0); frame = vec3(0.10); frameMetal = 1.0; frameRough = 0.35; }
    else if (style == RIBBON) { o = vec4(0.0, 0.95, W, H - 0.55); deep = 0.16; bar = 0.03; panes = vec2(max(1.0, round(W / 1.4)), 1.0); frame = vec3(0.14); frameMetal = 1.0; }
    else if (style == PUNCHED) { float w = min(1.35, W * 0.55); o = vec4((W - w) * 0.5, 0.85, (W + w) * 0.5, min(H - 0.45, 2.75)); deep = 0.22; bar = 0.035; panes = vec2(1.0, 2.0); frame = seed < 0.5 ? vec3(0.62, 0.60, 0.55) : vec3(0.05, 0.06, 0.06); }
    else if (style == HOMES) { bool door = rnd.x > 0.55; float w = door ? min(2.4, W * 0.72) : min(1.6, W * 0.5); o = vec4((W - w) * 0.5, door ? 0.08 : 0.95, (W + w) * 0.5, 2.35); deep = 0.14; bar = 0.045; panes = vec2(2.0, 1.0); frame = vec3(0.66, 0.65, 0.62); }
    else if (style == SHED) { o = vec4(0.5, H - 1.6, W - 0.5, H - 0.5); deep = 0.08; bar = 0.03; panes = vec2(max(1.0, round(W / 0.9)), 2.0); frame = vec3(0.12); }
    else if (style == SHOP) { o = vec4(0.14, 0.42, W - 0.14, min(3.15, H - 0.9)); deep = 0.35; bar = 0.03; panes = vec2(2.0, 1.0); frame = vec3(0.07); frameMetal = 1.0; frameRough = 0.35; }
    else { o = vec4(0.06, 0.05, W - 0.06, H - 0.35); deep = 0.45; bar = 0.025; panes = vec2(max(1.0, round(W / 1.6)), 2.0); frame = vec3(0.16); frameMetal = 1.0; }

    Surface s = wall;
    bool open = p.x > o.x && p.x < o.z && p.y > o.y && p.y < o.w && (style != SHED || hash12(vec2(floor(uv.x / 3.0), seed)) > 0.4);
    if (!open) {
        // Mouldings: a sill under each window and a line at each floor.
        if (style == PUNCHED && p.x > o.x - 0.12 && p.x < o.z + 0.12 && p.y > o.y - 0.14 && p.y <= o.y) { s.albedo = vec3(0.52, 0.49, 0.44); s.rough = 0.8; s.occl = 1.0; }
        if (style == PUNCHED && p.x > o.x - 0.10 && p.x < o.z + 0.10 && p.y >= o.w && p.y < o.w + 0.24) { s.albedo *= 0.82; s.occl *= p.y < o.w + 0.03 ? 0.7 : 1.0; }
        if (style == CURTAIN) { s.albedo = mix(vec3(0.035, 0.042, 0.05), tint, 0.25); s.rough = 0.18; s.metal = 0.0; s.normal = n; }
        if (style == SHOP && p.y > o.w) { s.albedo = mix(vec3(0.05), tint, 0.5); s.rough = 0.5; s.normal = n; }
        if (style == RIBBON || style == HOMES) s.occl *= 0.75 + 0.25 * smoothstep(0.0, 0.08, abs(p.y - 0.04));
        // Rain and dust: walls darken under the sills and toward the ground.
        return s;
    }
    vec2 q = p + d.xy * (deep / d.z);
    if (q.x < o.x || q.x > o.z || q.y < o.y || q.y > o.w) {
        // The ray meets the side of the opening before the glass.
        float kx = d.x > 0.0 ? (o.z - p.x) / max(d.x, 1e-4) : (o.x - p.x) / min(d.x, -1e-4);
        float ky = d.y > 0.0 ? (o.w - p.y) / max(d.y, 1e-4) : (o.y - p.y) / min(d.y, -1e-4);
        bool side = kx < ky;
        s.normal = side ? (d.x > 0.0 ? -t : t) : vec3(0.0, 0.0, d.y > 0.0 ? -1.0 : 1.0);
        float in01 = min(kx, ky) * d.z / deep;
        s.occl *= mix(0.95, 0.45, in01) * (!side && d.y > 0.0 ? 0.6 : 1.0);
        if (style == CURTAIN || style == LOBBY || style == SHOP) { s.albedo = frame; s.metal = frameMetal; s.rough = frameRough; }
        else s.albedo = mix(s.albedo, vec3(0.45), 0.25);
        return s;
    }
    // Frame and glazing bars, kept at least a pixel wide so they do not sparkle far away.
    vec2 g = (q - o.xy) / (o.zw - o.xy) * panes, gf = abs(fract(g) - 0.5), cell = (o.zw - o.xy) / panes;
    float px = dist * 0.0011;
    vec2 edge = (0.5 - gf) * cell, wide = vec2(bar) + px * 0.35;
    float barMask = 1.0 - smoothstep(-px * 0.5, px * 0.5 + 1e-4, min(edge.x - wide.x, edge.y - wide.y));
    barMask *= sat(bar * 6.0 / (px + bar * 3.0));

    // Glass, never quite flat: each pane leans a little, so a wall of them breaks up what it mirrors.
    vec2 pane = floor(g) + id * panes; vec3 tilt = hash32(pane + seed * 13.0) - 0.5;
    vec3 gn = normalize(n + (t * tilt.x + vec3(0.0, 0.0, 1.0) * tilt.y) * (style == CURTAIN ? 0.016 : 0.010));
    vec3 roomSize = vec3(W, H, 5.0); vec2 rid = id; vec2 rp = q; float share = 1.0;
    if (style == CURTAIN || style == RIBBON) { share = 3.0; rid.x = floor(id.x / share); rp.x = q.x + (id.x - rid.x * share) * W; roomSize.x = W * share; roomSize.z = 8.0; }
    if (style == SHOP || style == LOBBY) roomSize.z = 7.0;
    vec3 rr = hash32(rid * vec2(1.7, 3.1) + seed * 311.0);
    // Whole storeys tend to be lit or dark together in offices; homes are independent.
    float floorOn = hash12(vec2(id.y, seed * 77.0));
    float chance = style == CURTAIN ? (floorOn > 0.72 ? 0.80 : 0.17) : style == RIBBON ? (floorOn > 0.7 ? 0.7 : 0.14) : style == SHOP ? 0.80 : style == LOBBY ? 1.0 : style == SHED ? 0.12 : 0.36;
    bool lit = rr.x < chance * nightBias;
    vec3 lamp = roomLight(style == CURTAIN || style == RIBBON ? 0.45 + 0.5 * rr.y : rr.y) * mix(0.7, 2.0, rr.z) * (style == SHOP ? 1.7 : style == LOBBY ? 1.3 : 1.0);
    vec3 seen;
    // Blinds and curtains hide the room and glow softly when the light is on.
    float shade = hash12(id * 5.3 + seed * 29.0), drop = style == SHOP || style == LOBBY ? 0.0 : shade < 0.35 ? 1.0 : shade < 0.7 ? shade : 0.0;
    float along = (q.y - o.y) / (o.w - o.y);
    if (along > 1.0 - drop) {
        float slat = style == RIBBON || style == CURTAIN ? 0.82 + 0.18 * sin(q.y * 125.0) * exp(-dist * 0.12) : 0.86 + 0.14 * sin(q.x * 38.0 + shade * 40.0) * exp(-dist * 0.06);
        seen = lit ? lamp * vec3(0.62, 0.54, 0.44) * 0.42 * slat : vec3(0.0035, 0.004, 0.005) * slat;
    } else seen = interior(rp, d, roomSize, rid, seed, style, lit, lamp);
    vec3 pass = style == CURTAIN ? mix(vec3(0.42, 0.55, 0.60), vec3(0.55, 0.50, 0.42), step(0.6, seed)) : vec3(0.78);
    float fres = 0.04 + 0.96 * pow(1.0 - sat(dot(-v, gn)), 5.0);
    s.albedo = mix(vec3(0.0), frame, barMask);
    s.normal = normalize(mix(gn, n, barMask));
    s.rough = mix(style == CURTAIN ? 0.03 : 0.05, frameRough, barMask);
    s.metal = barMask * frameMetal;
    s.occl = mix(1.0, wall.occl, barMask);
    s.glow = 1.5 * seen * pass * (1.0 - fres) * (1.0 - barMask);
    return s;
}
