// Early sun in a wooden velodrome: six lanes on the banked bowl, one kind of work per lane, one rider per open item (nine at most).
// data: { lanes: [{ color, count }] } from the inside lane outwards
import {
  AdditiveBlending, BoxGeometry, BufferAttribute, BufferGeometry, CapsuleGeometry, Color, CylinderGeometry, DoubleSide, Group, InstancedMesh, Matrix4, Mesh, MeshBasicMaterial, MeshPhysicalMaterial, MeshStandardMaterial, Object3D, PlaneGeometry, Points, PointsMaterial, Quaternion, SphereGeometry, Vector3,
} from 'three';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { clamp, noise, normalsOf, paint, pixels, rnd } from './stage.js';

const L = 9.5; const R = 7.6; const LANES = 6; const LANE = 1.32; const FLAT = 1.1; const MOST = 9; const PER = 4 * L + 2 * Math.PI * R; const SIZE = 1.34;
const turn = (d) => (d * Math.PI) / 180;

/** One place on the inner line: position, outward direction, bank angle. */
const curve = (s0) => {
  const s = ((s0 % PER) + PER) % PER; const bend = Math.PI * R; let x; let z; let nx = 0; let nz; let k = 0;
  if (s < 2 * L) { x = -L + s; z = R; nz = 1; }
  else if (s < 2 * L + bend) { const a = (s - 2 * L) / R; nx = Math.sin(a); nz = Math.cos(a); x = L + R * nx; z = R * nz; k = Math.sin(a); }
  else if (s < 4 * L + bend) { x = L - (s - 2 * L - bend); z = -R; nz = -1; }
  else { const a = (s - 4 * L - bend) / R; nx = -Math.sin(a); nz = -Math.cos(a); x = -L + R * nx; z = R * nz; k = Math.sin(a); }
  return { x, z, nx, nz, bank: turn(13 + 27 * Math.sqrt(Math.max(0, k))) };
};
const onTrack = (s, w, up = 0) => { const p = curve(s); const c = Math.cos(p.bank); const q = Math.sin(p.bank); return [p.x + p.nx * (FLAT + w * c - up * q), 0.05 + w * q + up * c, p.z + p.nz * (FLAT + w * c - up * q), p]; };
const surface = (pos, uv, idx) => { const g = new BufferGeometry(); g.setAttribute('position', new BufferAttribute(new Float32Array(pos), 3)); g.setAttribute('uv', new BufferAttribute(new Float32Array(uv), 2)); g.setIndex(idx); g.computeVertexNormals(); return g; };
const ribbon = (at, rows, N = 220) => {
  const pos = []; const uv = []; const idx = [];
  for (let i = 0; i <= N; i++) for (let j = 0; j <= rows; j++) { pos.push(...at((i / N) * PER, j / rows).slice(0, 3)); uv.push(i / N, j / rows); }
  for (let i = 0; i < N; i++) for (let j = 0; j < rows; j++) { const a = i * (rows + 1) + j; idx.push(a, a + 1, a + rows + 1, a + 1, a + rows + 2, a + rows + 1); }
  return surface(pos, uv, idx);
};
const Y = new Vector3(0, 1, 0);
const link = (a, b, r, k = 10) => { const A = new Vector3(...a); const B = new Vector3(...b); const d = B.clone().sub(A); return new CylinderGeometry(r, r, d.length(), k).applyQuaternion(new Quaternion().setFromUnitVectors(Y, d.clone().normalize())).translate(...A.add(B).multiplyScalar(0.5).toArray()); };
const join = (list) => mergeGeometries(list.map((g) => { const q = g.index ? g.toNonIndexed() : g; q.deleteAttribute('uv'); return q; }));

export function build({ scene, camera, gl, key, redraw }) {
  gl.toneMappingExposure = 1.0; scene.environmentIntensity = 0.42; const hall = new Group(); scene.add(hall);
  scene.children.forEach((o) => { if (o.isHemisphereLight) { o.intensity = 0.5; o.color.set('#fff3d2'); o.groundColor.set('#b98b52'); } });
  key.color.set('#ffdf9f'); key.intensity = 3.7; key.position.set(-17, 21, -16); key.shadow.mapSize.set(2048, 2048); key.shadow.radius = 4; Object.assign(key.shadow.camera, { left: -26, right: 26, top: 22, bottom: -22, far: 70 });
  const S = 512; const soft = noise(S, 6, 5); const fine = noise(S, 96, 2); const o = new Object3D(); const c = new Color();
  const put = (geo, mat, cast = true, into = hall) => { const m = new Mesh(geo, mat); m.castShadow = cast; m.receiveShadow = true; into.add(m); return m; };
  const crowd = (geo, mat, n, cast = true) => { const m = new InstancedMesh(geo, mat, n); m.castShadow = cast; m.receiveShadow = true; m.frustumCulled = false; hall.add(m); return m; };

  /* the boards: narrow pine strips running with the riders, and the painted lines of a real track */
  const wood = paint(4096, 512, (g, w, h) => {
    const rows = 56;
    for (let r = 0; r < rows; r++) {
      let x = -rnd() * 300;
      while (x < w) {
        const len = 240 + rnd() * 420; const k = 0.82 + rnd() * 0.3; g.fillStyle = `rgb(${222 * k},${172 * k},${108 * k})`; g.fillRect(x, (r * h) / rows, len, h / rows + 1);
        for (let i = 0; i < 5; i++) { g.fillStyle = `rgba(120,70,26,${rnd() * 0.2})`; g.fillRect(x + rnd() * len, ((r + rnd()) * h) / rows, 40 + rnd() * 190, 1); }
        g.fillStyle = 'rgba(70,38,14,.55)'; g.fillRect(x, (r * h) / rows, 1.5, h / rows); x += len;
      }
      g.fillStyle = 'rgba(70,38,14,.4)'; g.fillRect(0, (r * h) / rows, w, 1);
    }
    const band = (m, t, f) => { g.fillStyle = f; g.fillRect(0, h - (m / (LANE * LANES)) * h - t, w, t); };
    band(0.05, 5, '#17170f'); band(LANE - 0.04, 5, '#b8271f'); for (let i = 2; i < LANES; i++) band(LANE * i - 0.03, 3, i === 3 ? '#1b4f8a' : 'rgba(255,250,232,.8)');
    g.fillStyle = '#fffbe9'; g.fillRect(w * 0.135 - 14, 0, 40, h); g.fillStyle = '#17170f'; g.fillRect(w * 0.135, 0, 12, h);
    for (let i = 0; i < 110; i++) { g.fillStyle = `rgba(40,26,14,${rnd() * 0.1})`; g.fillRect(rnd() * w, h * (0.4 + rnd() * 0.6), 120 + rnd() * 700, 1 + rnd() * 3); }
  });
  wood.anisotropy = 16; const top = LANE * LANES;
  put(ribbon((s, f) => onTrack(s, top * f), 12), new MeshPhysicalMaterial({ map: wood, roughness: 0.42, clearcoat: 0.55, clearcoatRoughness: 0.28, normalMap: normalsOf(fine, S, 0.25, { repeat: [40, 3] }), side: DoubleSide }));
  put(ribbon((s, f) => { const p = curve(s); return [p.x + p.nx * FLAT * f, 0.03 + 0.02 * f, p.z + p.nz * FLAT * f]; }, 1), new MeshStandardMaterial({ color: '#3d86b4', roughness: 0.6, side: DoubleSide }), false);
  const white = new MeshStandardMaterial({ color: '#f5f1df', roughness: 0.4 }); const olive = new MeshStandardMaterial({ color: '#566605', roughness: 0.5, side: DoubleSide }); const steel = new MeshStandardMaterial({ color: '#b8bbb0', roughness: 0.35, metalness: 0.8 });
  const rail = (up, r, mat) => put(join(Array.from({ length: 150 }, (_, i) => link(onTrack((i / 150) * PER, top + 0.05, up).slice(0, 3), onTrack(((i + 1) / 150) * PER, top + 0.05, up).slice(0, 3), r, 6))), mat); rail(1.0, 0.055, white); rail(0.5, 0.03, steel);
  put(ribbon((s, f) => { const [x, y, z] = onTrack(s, top + 0.02); return [x, y * f, z]; }, 1), olive);
  put(join(Array.from({ length: 90 }, (_, i) => link(onTrack((i / 90) * PER, top + 0.05).slice(0, 3), onTrack((i / 90) * PER, top + 0.05, 1).slice(0, 3), 0.035, 6))), steel);

  /* infield and hall floor */
  const fade = paint(256, 256, (g) => { g.fillStyle = '#000'; g.fillRect(0, 0, 256, 256); g.filter = 'blur(20px)'; g.fillStyle = '#fff'; g.beginPath(); g.ellipse(128, 124, 92, 88, 0, 0, 7); g.fill(); }, { color: false });
  put(new PlaneGeometry(76, 60).rotateX(-Math.PI / 2).translate(0, -0.02, -2), new MeshStandardMaterial({ map: pixels(S, (i) => { const k = 0.82 + soft[i] * 0.26 + (fine[i] - 0.5) * 0.18; return [196 * k, 192 * k, 160 * k]; }, { repeat: [9, 7] }), alphaMap: fade, transparent: true, roughness: 0.7 }), false);
  const pitch = paint(1024, 512, (g, w, h) => {
    g.fillStyle = '#6b7a1a'; g.fillRect(0, 0, w, h); for (let i = 0; i < 5000; i++) { g.fillStyle = `rgba(${rnd() > 0.5 ? '255,255,220' : '20,26,0'},${rnd() * 0.07})`; g.fillRect(rnd() * w, rnd() * h, 2 + rnd() * 5, 2); }
    g.strokeStyle = 'rgba(255,253,236,.85)'; g.lineWidth = 6; g.strokeRect(250, 70, 524, 372); g.beginPath(); g.moveTo(512, 70); g.lineTo(512, 442); g.stroke(); g.beginPath(); g.arc(512, 256, 58, 0, 7); g.stroke();
  });
  { const N = 160; const pos = [0, 0.02, 0]; const uv = [0.5, 0.5]; const idx = []; for (let i = 0; i <= N; i++) { const p = curve((i / N) * PER); pos.push(p.x, 0.02, p.z); uv.push(0.5 + p.x / (2 * (L + R)), 0.5 - p.z / (2 * R)); if (i) idx.push(0, i, i + 1); } put(surface(pos, uv, idx), new MeshStandardMaterial({ map: pitch, roughness: 0.75, side: DoubleSide }), false); }
  // mechanics' benches at both ends
  const bench = new MeshStandardMaterial({ map: wood, roughness: 0.6 }); const red = new MeshStandardMaterial({ color: '#b8271f', roughness: 0.45 });
  for (const [x, z, a] of [[-11.5, -2.4, 0.2], [-12.4, 2.6, -0.3], [11.8, -2.6, -0.25], [12.4, 2.4, 0.3]]) {
    const g = new Group(); g.position.set(x, 0, z); g.rotation.y = a; hall.add(g); put(new BoxGeometry(2.6, 0.09, 0.8).translate(0, 0.82, 0), bench, true, g);
    put(join([[-1.15, -0.3], [1.15, -0.3], [-1.15, 0.3], [1.15, 0.3]].map(([u, v]) => new CylinderGeometry(0.035, 0.035, 0.8, 8).translate(u, 0.4, v))), steel, true, g); put(new BoxGeometry(0.7, 0.34, 0.42).translate(-0.7, 1.04, 0), red, true, g);
    put(join([new CylinderGeometry(0.09, 0.11, 0.24, 14).translate(0.35, 0.99, 0.1), new CylinderGeometry(0.09, 0.11, 0.24, 14).translate(0.68, 0.99, -0.12)]), white, true, g);
  }

  /* stands on the far side, rising into the light */
  const concrete = new MeshStandardMaterial({ map: pixels(S, (i) => { const k = 0.8 + soft[i] * 0.3 + (fine[i] - 0.5) * 0.12; return [214 * k, 206 * k, 178 * k]; }), roughness: 0.9 });
  const seats = []; const arc = (r, a) => [Math.sin(a) * r * 1.42, 0.5 - Math.cos(a) * r]; const step = 2.3 / 39;
  for (let k = 0; k < 7; k++) {
    const r = 17.6 + k * 1.15; const row = [];
    for (let i = 0; i < 39; i++) {
      const a = (i / 39 - 0.5) * 2.3; const [x, z] = arc(r, a); const [x2, z2] = arc(r, a + step); row.push(new BoxGeometry(Math.hypot(x2 - x, z2 - z) + 0.06, 0.62, 1.2).rotateY(-Math.atan2(z2 - z, x2 - x)).translate((x + x2) / 2, 3.3 + k * 0.62, (z + z2) / 2));
      if (i % 10) for (const f of [0.2, 0.7]) { const [sx, sz] = arc(r + 0.1, a + f * step); seats.push([sx, 3.61 + k * 0.62, sz, -a]); }
    }
    put(mergeGeometries(row.map((g) => g.toNonIndexed())), concrete);
  }
  const seat = crowd(join([new BoxGeometry(0.46, 0.06, 0.42).translate(0, 0.28, 0), new BoxGeometry(0.46, 0.44, 0.05).rotateX(-0.16).translate(0, 0.5, -0.22)]), new MeshStandardMaterial({ roughness: 0.55 }), seats.length);
  seats.forEach(([x, y, z, a], i) => { o.position.set(x, y, z); o.rotation.set(0, a, 0); o.updateMatrix(); seat.setMatrixAt(i, o.matrix); seat.setColorAt(i, c.set(['#566605', '#6f8210', '#8d9c33', '#e9e1b8'][(Math.floor(x / 3.1) + 40 + (i % 7 ? 0 : 1)) % 4])); });
  const fans = seats.filter(() => rnd() > 0.58).map((s) => ({ s, p: rnd() * 7 })); const torso = crowd(new CapsuleGeometry(0.16, 0.32, 4, 8).translate(0, 0.56, 0.02), new MeshStandardMaterial({ roughness: 0.9 }), fans.length, false); const face = crowd(new SphereGeometry(0.135, 10, 8).translate(0, 0.98, 0.02), new MeshStandardMaterial({ roughness: 0.8 }), fans.length, false);
  fans.forEach((_, i) => { torso.setColorAt(i, c.set(['#f2e7c4', '#b8271f', '#2c5a86', '#3a3f2a', '#e0a93b', '#8aa0a8'][Math.floor(rnd() * 6)])); face.setColorAt(i, c.set(['#d8a37a', '#b97f55', '#efc9a4', '#8c5a3c'][Math.floor(rnd() * 4)])); });

  /* roof: glulam arches with a glazed end wall; the sun comes through in slabs */
  const beam = new MeshStandardMaterial({ color: '#c99a62', roughness: 0.6 }); const arch = (q) => 9.2 + Math.sin((q / 14) * Math.PI * 0.5) * 6.4;
  put(join(Array.from({ length: 6 * 14 }, (_, n) => { const x = -20 + Math.floor(n / 14) * 8; const k = n % 14; return link([x, arch(k), -27 + k * 1.5], [x, arch(k + 1), -25.5 + k * 1.5], 0.24, 8); })), beam, false);
  put(join(Array.from({ length: 5 }, (_, k) => new CylinderGeometry(0.06, 0.06, 42, 6).rotateZ(Math.PI / 2).translate(0, arch(k * 2.6), -27 + k * 3.9))), steel, false);
  const pane = paint(512, 128, (g, w, h) => { const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, '#fffdf0'); q.addColorStop(1, '#ffe7ad'); g.fillStyle = q; g.fillRect(0, 0, w, h); g.fillStyle = 'rgba(86,72,40,.75)'; for (let i = 0; i <= 16; i++) g.fillRect((i / 16) * w - 2, 0, 4, h); for (let i = 1; i < 3; i++) g.fillRect(0, (i / 3) * h, w, 3); });
  put(new PlaneGeometry(46, 4.4).translate(0, 10.8, -27.5), new MeshBasicMaterial({ map: pane }), false);
  const shaft = paint(64, 256, (g, w, h) => { const q = g.createLinearGradient(0, 0, 0, h); q.addColorStop(0, 'rgba(255,236,178,.75)'); q.addColorStop(1, 'rgba(255,236,178,0)'); g.fillStyle = q; g.fillRect(0, 0, w, h); g.globalCompositeOperation = 'destination-in'; const p = g.createLinearGradient(0, 0, w, 0); p.addColorStop(0, 'rgba(0,0,0,0)'); p.addColorStop(0.5, '#000'); p.addColorStop(1, 'rgba(0,0,0,0)'); g.fillStyle = p; g.fillRect(0, 0, w, h); });
  const shafts = Array.from({ length: 6 }, (_, i) => { const m = new Mesh(new PlaneGeometry(4.6, 26).translate(0, -13, 0), new MeshBasicMaterial({ map: shaft, transparent: true, opacity: 0.2, blending: AdditiveBlending, depthWrite: false, side: DoubleSide })); m.position.set(-22 + i * 7.4, 12, -24); m.rotation.set(-0.95, 0, 0.42, 'ZXY'); hall.add(m); return m; });
  const DUST = 260; const dust = new BufferGeometry(); const dustAt = Float32Array.from({ length: DUST * 3 }, (_, i) => (i % 3 === 0 ? (rnd() - 0.5) * 38 : i % 3 === 1 ? 1 + rnd() * 10 : (rnd() - 0.6) * 26)); dust.setAttribute('position', new BufferAttribute(dustAt, 3));
  const spark = paint(32, 32, (g) => { const q = g.createRadialGradient(16, 16, 0, 16, 16, 16); q.addColorStop(0, '#fff'); q.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = q; g.fillRect(0, 0, 32, 32); }); hall.add(new Points(dust, new PointsMaterial({ map: spark, size: 0.13, color: '#fff0c0', transparent: true, opacity: 0.65, depthWrite: false, blending: AdditiveBlending })));

  /* riders: frame, two disc wheels, body bent over the bars, legs that really turn the cranks */
  const NUM = LANES * MOST; const HIP = [-0.2, 0.99]; const T1 = 0.46; const T2 = 0.47; const skinTone = new MeshStandardMaterial({ color: '#c98f66', roughness: 0.65 });
  const frames = crowd(join([
    link([-0.5, 0.34, 0], [0, 0.29, 0], 0.018), link([0, 0.29, 0], [-0.17, 0.86, 0], 0.026), link([-0.17, 0.86, 0], [0.4, 0.8, 0], 0.024), link([0, 0.29, 0], [0.42, 0.72, 0], 0.036), link([-0.5, 0.34, 0], [-0.15, 0.8, 0], 0.014), link([0.4, 0.84, 0], [0.52, 0.34, 0], 0.022),
    link([0.4, 0.86, 0], [0.55, 0.86, 0], 0.018), link([0.55, 0.86, -0.19], [0.55, 0.86, 0.19], 0.016), link([0.55, 0.86, -0.19], [0.62, 0.7, -0.19], 0.016), link([0.55, 0.86, 0.19], [0.62, 0.7, 0.19], 0.016), new BoxGeometry(0.27, 0.045, 0.12).translate(-0.2, 0.92, 0),
  ]), new MeshStandardMaterial({ color: '#23251c', roughness: 0.3, metalness: 0.5 }), NUM);
  const disc = paint(128, 128, (g) => { g.fillStyle = '#17180f'; g.fillRect(0, 0, 128, 128); g.translate(64, 64); for (let i = 0; i < 5; i++) { g.rotate((Math.PI * 2) / 5); g.fillStyle = '#e9e4c6'; g.fillRect(14, -5, 42, 10); } g.fillStyle = '#c7c39f'; g.beginPath(); g.arc(0, 0, 9, 0, 7); g.fill(); }); const side = new MeshStandardMaterial({ map: disc, roughness: 0.35 });
  const wheels = crowd(new CylinderGeometry(0.34, 0.34, 0.035, 30).rotateX(Math.PI / 2), [new MeshStandardMaterial({ color: '#101108', roughness: 0.8 }), side, side], NUM * 2);
  const jersey = crowd(join([new CapsuleGeometry(0.135, 0.42, 6, 14).rotateZ(-1.17).translate(0.06, 1.1, 0), new SphereGeometry(0.155, 14, 10).scale(1, 0.85, 1.05).translate(-0.2, 1.0, 0), link([0.27, 1.17, 0.14], [0.38, 0.95, 0.17], 0.052), link([0.27, 1.17, -0.14], [0.38, 0.95, -0.17], 0.052)]), new MeshStandardMaterial({ roughness: 0.6 }), NUM);
  const skin = crowd(join([link([0.38, 0.95, 0.17], [0.6, 0.74, 0.19], 0.034), link([0.38, 0.95, -0.17], [0.6, 0.74, -0.19], 0.034), new SphereGeometry(0.095, 12, 10).translate(0.49, 1.24, 0)]), skinTone, NUM);
  const helmet = crowd(join([new SphereGeometry(0.135, 16, 12).scale(1.12, 0.82, 0.9).translate(0.47, 1.31, 0), new SphereGeometry(0.1, 12, 8).scale(1.7, 0.6, 0.7).rotateZ(0.2).translate(0.32, 1.32, 0)]), new MeshPhysicalMaterial({ roughness: 0.25, clearcoat: 1 }), NUM);
  const thigh = crowd(new CapsuleGeometry(0.075, T1 - 0.08, 5, 10).translate(0, -T1 / 2, 0), new MeshStandardMaterial({ color: '#1d1f16', roughness: 0.7 }), NUM * 2);
  const shin = crowd(join([new CapsuleGeometry(0.048, T2 - 0.08, 5, 10).translate(0, -T2 / 2, 0), new BoxGeometry(0.22, 0.07, 0.085).translate(0.05, -T2, 0)]), skinTone, NUM * 2);
  const one = [frames, jersey, skin, helmet]; const two = [wheels, thigh, shin];
  const riders = Array.from({ length: NUM }, (_, n) => { const lane = Math.floor(n / MOST); const k = n % MOST; return { lane, k, s: 15 + lane * 6.1 - k * 2.5 - rnd() * 0.5, side: (rnd() - 0.5) * 0.45, ph: rnd() * 7, on: 0, want: 0, push: 0, x: 0, z: 0, roll: 0, crank: rnd() * 7 }; }); const speed = Array(LANES).fill(1);

  /* lanes: what the mouse touches, lit from the boards when it does */
  const lanes = Array.from({ length: LANES }, (_, i) => { const q = new Mesh(ribbon((s, f) => onTrack(s, (i + 0.03 + f * 0.94) * LANE, 0.03), 2), new MeshBasicMaterial({ color: '#fff2ad', transparent: true, opacity: 0, depthWrite: false, side: DoubleSide })); q.userData.i = i; hall.add(q); return q; });
  const M = new Matrix4(); const A = new Matrix4(); const T = new Vector3(); const U = new Vector3(); const B = new Vector3(); const K = new Vector3(); const hide = new Matrix4().makeScale(0, 0, 0); const narrow = () => camera.aspect < 1.2; let colors = '';
  const limb = (mesh, n, x, y, z, a) => { o.position.set(x, y, z); o.rotation.set(0, 0, a); o.scale.setScalar(1); o.updateMatrix(); mesh.setMatrixAt(n, A.multiplyMatrices(M, o.matrix)); };

  return {
    eye: [0, 17.5, 33], look: [0, 1.7, -1.5], fov: 31, get aspect() { return narrow() ? 1.2 : 1.75; }, sway: 3, hot: lanes,
    setData(d) {
      const list = d?.lanes || []; riders.forEach((r) => { r.want = r.k < Math.min(MOST, list[r.lane]?.count || 0) ? 1 : 0; });
      const id = JSON.stringify(list.map((l) => l.color)); if (id === colors) return; colors = id; const pale = new Color('#ffffff');
      riders.forEach((r, n) => { c.set(list[r.lane]?.color || '#888'); jersey.setColorAt(n, c); helmet.setColorAt(n, c.lerp(pale, r.k % 3 ? 0.12 : 0.75)); }); jersey.instanceColor.needsUpdate = true; helmet.instanceColor.needsUpdate = true;
    },
    update(t, dt, { open, live, mouse, ground }) {
      const e = (r) => 1 - Math.pow(1 - r, dt);
      for (let i = 0; i < LANES; i++) { speed[i] += ((open === i ? 1.75 : open >= 0 ? 0.8 : 1) - speed[i]) * e(0.05); lanes[i].material.opacity += ((open === i ? 0.42 : 0) - lanes[i].material.opacity) * e(0.12); }
      riders.forEach((r, n) => {
        r.on += (r.want - r.on) * e(0.05); const near = live ? Math.exp(-((ground.x - r.x) ** 2 + (ground.z - r.z) ** 2) / 9) : 0; r.push += (near - r.push) * e(0.08);
        const v = 0.115 * speed[r.lane] * (1 + 0.02 * Math.sin(t * 0.4 + r.ph)); r.s += v * dt; r.roll += (v / 0.34 / SIZE) * dt; r.crank += v * 0.92 * dt;
        if (r.on < 0.02) { for (const m of one) m.setMatrixAt(n, hide); for (const m of two) { m.setMatrixAt(n * 2, hide); m.setMatrixAt(n * 2 + 1, hide); } return; }
        const [x, y, z, p] = onTrack(r.s + r.push * 0.8, (r.lane + 0.5) * LANE + r.side * 0.5 + Math.sin(t * 0.5 + r.ph) * 0.12 + r.push * 0.35); r.x = x; r.z = z;
        T.set(p.nz, 0, -p.nx); U.set(-p.nx * Math.sin(p.bank), Math.cos(p.bank), -p.nz * Math.sin(p.bank)); B.crossVectors(T, U); U.addScaledVector(B, Math.sin(r.crank) * 0.035 * speed[r.lane]).normalize(); B.crossVectors(T, U);
        M.makeBasis(T, U, B).scale(K.setScalar(SIZE * r.on)).setPosition(x, y, z); for (const m of one) m.setMatrixAt(n, M);
        limb(wheels, n * 2, -0.5, 0.34, 0, -r.roll); limb(wheels, n * 2 + 1, 0.52, 0.34, 0, -r.roll);
        for (const j of [0, 1]) {
          const a = j * Math.PI - r.crank * 2; const fx = Math.cos(a) * 0.165; const fy = 0.34 + Math.sin(a) * 0.165; const dx = fx - HIP[0]; const dy = fy - HIP[1]; const d = Math.min(Math.hypot(dx, dy), T1 + T2 - 0.005);
          const a1 = Math.atan2(dy, dx) + Math.acos(clamp((T1 * T1 + d * d - T2 * T2) / (2 * T1 * d), -1, 1)); const kx = HIP[0] + Math.cos(a1) * T1; const ky = HIP[1] + Math.sin(a1) * T1; const zz = j ? 0.09 : -0.09;
          limb(thigh, n * 2 + j, HIP[0], HIP[1], zz, a1 + Math.PI / 2); limb(shin, n * 2 + j, kx, ky, zz, Math.atan2(fy - ky, fx - kx) + Math.PI / 2);
        }
      });
      for (const m of one) m.instanceMatrix.needsUpdate = true; for (const m of two) m.instanceMatrix.needsUpdate = true;
      const wave = open >= 0 ? 1.6 : 1; o.scale.setScalar(1);
      fans.forEach(({ s, p }, i) => { o.position.set(s[0], s[1] + Math.max(0, Math.sin(t * 2.4 * wave + s[0] * 0.35 + p * 0.2)) * 0.12 * wave, s[2]); o.rotation.set(0, s[3], 0); o.updateMatrix(); torso.setMatrixAt(i, o.matrix); face.setMatrixAt(i, o.matrix); }); torso.instanceMatrix.needsUpdate = true; face.instanceMatrix.needsUpdate = true;
      for (let i = 0; i < DUST; i++) { dustAt[i * 3] += (Math.sin(t * 0.3 + i) * 0.004 + mouse.x * 0.004) * dt; dustAt[i * 3 + 1] += Math.sin(t * 0.21 + i * 1.7) * 0.003 * dt; } dust.attributes.position.needsUpdate = true;
      shafts.forEach((s, i) => { s.material.opacity = 0.17 + Math.sin(t * 0.35 + i * 1.3) * 0.06; }); redraw();
    },
  };
}
