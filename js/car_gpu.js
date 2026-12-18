// A single offscreen WebGL context feeds the 2D sprite compositor. Keep the
// original index order for coplanar faces and draw translucent glazing last.
const vertex = `#version 300 es
layout(location=0) in vec3 pos;
layout(location=1) in vec2 uv;
layout(location=2) in vec4 color;
layout(location=3) in float flags;
layout(location=4) in vec3 normal;
uniform vec4 pose;
uniform vec4 view;
uniform vec2 center;
out vec2 texel;
out vec3 tint;
out vec3 shine;
flat out int material;
void main() {
  mat2 rot = mat2(pose.x, pose.y, -pose.y, pose.x);
  vec2 xy = rot * (pos.xy - center + pose.zw * pos.z);
  vec2 camera = vec2(view.x, sqrt(1. - view.x*view.x));
  vec2 yz = mat2(camera.x, camera.y, -camera.y, camera.x) * vec2(xy.y, pos.z*view.y);
  gl_Position = vec4(xy.x*view.z, -yz.x*view.z, -yz.y/512., 1.);
  vec3 n = vec3(rot * normal.xy, normal.z);
  float light = max(0., dot(n, vec3(-.35, -.38, .86)));
  float facing = abs(dot(n.yz, camera.yx));
  // Mirror the eye ray about the surface, then sample an analytic sky.
  vec3 reflected = reflect(-vec3(0.,camera.y,camera.x), normalize(n));
  float sky = smoothstep(-.16,.5,reflected.z);
  float sun = pow(max(dot(reflected,vec3(-.35,-.38,.86)),0.),32.);
  tint = color.rgb * (.73 + .36*light) / 255.;
  shine = vec3(color.a*(22.*sun + 7.*sky)*(1.-view.w*.7)/65025.,
               .55+.35*pow(1.-min(1.,facing),3.), sky*(1.-view.w*.85));
  material = int(flags);
  texel = uv/1024.;
}`;
const fragment = `#version 300 es
precision highp float;
uniform sampler2D atlas;
uniform vec4 factory;
uniform vec3 paint;
in vec2 texel;
in vec3 tint;
in vec3 shine;
flat in int material;
out vec4 pixel;
void main() {
  int mode = material & 127;
  vec3 rgb = tint;
  if (mode > 0 && mode != 127) {
    vec4 c = texture(atlas, texel);
    if (c.a*255. < float(mode-1)) discard;
    rgb *= c.rgb;
  }
  rgb = min(vec3(1.), rgb + shine.x);
  float peak = max(max(rgb.r, rgb.g), rgb.b);
  if (material >= 128 && paint.r >= 0. && peak > factory.a &&
      all(lessThan(abs(rgb/peak - factory.rgb), vec3(.3)))) {
    rgb = paint * (.38 + dot(rgb, vec3(.3,.59,.11)));
  }
  if (mode == 127) rgb += shine.z * vec3(.045,.095,.145);
  pixel = vec4(rgb, mode == 127 ? shine.y : 1.);
}`;

function createRenderer() {
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = 128;
  const gl = canvas.getContext('webgl2', { antialias: true, preserveDrawingBuffer: false });
  if (!gl) return null;
  canvas.addEventListener('webglcontextlost', e => e.preventDefault());
  canvas.addEventListener('webglcontextrestored', () => { renderer = undefined; });
  const program = gl.createProgram();
  for (const [type, source] of [[gl.VERTEX_SHADER, vertex], [gl.FRAGMENT_SHADER, fragment]]) {
    const shader = gl.createShader(type);
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    gl.attachShader(program, shader);
  }
  gl.linkProgram(program);
  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
    console.warn(gl.getProgramInfoLog(program));
    return null;
  }
  gl.useProgram(program);
  gl.enable(gl.DEPTH_TEST);
  gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
  const loc = key => gl.getUniformLocation(program, key);
  const pose = loc('pose'), view = loc('view'), center = loc('center');
  const factory = loc('factory'), paint = loc('paint');
  const objects = new WeakMap();
  function upload(mesh) {
    const vao = gl.createVertexArray();
    gl.bindVertexArray(vao);
    gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
    gl.bufferData(gl.ARRAY_BUFFER, mesh.vertices, gl.STATIC_DRAW);
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, gl.createBuffer());
    gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, mesh.indices, gl.STATIC_DRAW);
    let offset = 0;
    [3,2,4,1,3].forEach((n,i) => {
      gl.enableVertexAttribArray(i);
      gl.vertexAttribPointer(i,n,gl.FLOAT,false,52,offset);
      offset += n*4;
    });
    const texture = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, texture);
    const palette = new Uint32Array(mesh.palette.slice().buffer);
    const pixels = new Uint32Array(mesh.atlas.length);
    for (let i = 0; i < pixels.length; i++) pixels[i] = palette[mesh.atlas[i]];
    gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,1024,1024,0,gl.RGBA,gl.UNSIGNED_BYTE,new Uint8Array(pixels.buffer));
    gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR);
    objects.set(mesh, { vao, texture });
  }
  return (m, a, {roll=0, pitch=0, spread=1, dark=0}, sq) => {
    if (gl.isContextLost()) return null;
    const mesh = m.asset.mesh;
    if (!objects.has(mesh)) upload(mesh);
    const {vao, texture} = objects.get(mesh);
    gl.bindVertexArray(vao);
    gl.bindTexture(gl.TEXTURE_2D, texture);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    gl.uniform4f(pose, Math.cos(a), Math.sin(a), pitch, roll);
    gl.uniform4f(view, sq, spread, 2*m.worldScale/64, dark);
    gl.uniform2f(center, m.sx/2, m.sy/2);
    const [r,g,b,min] = m.tint;
    gl.uniform4f(factory,r,g,b,min/255);
    gl.uniform3f(paint,m.paint ? (m.paint>>16)/255 : -1, (m.paint>>8&255)/255, (m.paint&255)/255);
    const {indices, opaque} = mesh;
    const type = indices.BYTES_PER_ELEMENT === 4 ? gl.UNSIGNED_INT : gl.UNSIGNED_SHORT;
    gl.drawElements(gl.TRIANGLES,opaque,type,0);
    if (opaque < indices.length) {
      gl.enable(gl.BLEND);
      gl.drawElements(gl.TRIANGLES,indices.length-opaque,type,opaque*indices.BYTES_PER_ELEMENT);
      gl.disable(gl.BLEND);
    }
    return canvas;
  };
}

let renderer;
export function roadSprite(m, ang, options, sq) {
  if (renderer === undefined) renderer = createRenderer();
  return renderer && renderer(m, ang, options, sq);
}
