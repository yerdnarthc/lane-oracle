// Atmospheric Dota 2 Draft Desk Backdrop — zero-dependency WebGL2/WebGL1 shader
// True 2D Simplex Gradient Noise + fluid cursor-wake vapor + pinpoint Forge Gold embers.

const instances = new WeakMap();

const VERTEX_SHADER = `
attribute vec2 aPos;
varying vec2 vUv;
void main() {
  vUv = aPos * 0.5 + 0.5;
  gl_Position = vec4(aPos, 0.0, 1.0);
}
`;

const FRAGMENT_SHADER = `
#ifdef GL_FRAGMENT_PRECISION_HIGH
precision highp float;
#else
precision mediump float;
#endif

varying vec2 vUv;

uniform vec2 uResolution;
uniform float uTime;
uniform vec2 uMouse;
uniform vec2 uMouseDir; // Smoothed 2D cursor velocity vector for smoke advection
uniform vec3 uZone;     // x: Radiant hover, y: Dire hover, z: Top Pick gold hover
uniform vec3 uGust;     // xy: click origin, z: decaying thermal updraft strength
uniform float uScroll;

// True 2D Simplex Gradient Noise (Ashima / Gustavson) — zero grid-aligned blobs
vec3 mod289(vec3 x) { return x - floor(x * (1.0 / 289.0)) * 289.0; }
vec2 mod289(vec2 x) { return x - floor(x * (1.0 / 289.0)) * 289.0; }
vec3 permute(vec3 x) { return mod289(((x * 34.0) + 1.0) * x); }

float snoise(vec2 v) {
  const vec4 C = vec4(
    0.211324865405187,   // (3.0 - sqrt(3.0)) / 6.0
    0.366025403784439,   // 0.5 * (sqrt(3.0) - 1.0)
   -0.577350269189626,   // -1.0 + 2.0 * C.x
    0.024390243902439    // 1.0 / 41.0
  );
  vec2 i  = floor(v + dot(v, C.yy));
  vec2 x0 = v - i + dot(i, C.xx);
  vec2 i1 = (x0.x > x0.y) ? vec2(1.0, 0.0) : vec2(0.0, 1.0);
  vec4 x12 = x0.xyxy + C.xxzz;
  x12.xy -= i1;
  i = mod289(i);
  vec3 p = permute(permute(i.y + vec3(0.0, i1.y, 1.0)) + i.x + vec3(0.0, i1.x, 1.0));
  vec3 m = max(0.5 - vec3(dot(x0, x0), dot(x12.xy, x12.xy), dot(x12.zw, x12.zw)), 0.0);
  m = m * m;
  m = m * m;
  vec3 x = 2.0 * fract(p * C.www) - 1.0;
  vec3 h = abs(x) - 0.5;
  vec3 ox = floor(x + 0.5);
  vec3 a0 = x - ox;
  m *= 1.79284291400159 - 0.85373472095314 * (a0 * a0 + h * h);
  vec3 g;
  g.x  = a0.x  * x0.x  + h.x  * x0.y;
  g.yz = a0.yz * x12.xz + h.yz * x12.yw;
  return 130.0 * dot(m, g);
}

float fbm2(vec2 p) {
  float value = (snoise(p) * 0.5 + 0.5) * 0.65;
  p = mat2(0.80, -0.60, 0.60, 0.80) * p * 2.03 + vec2(11.3, 27.9);
  value += (snoise(p) * 0.5 + 0.5) * 0.35;
  return value;
}

float hash21(vec2 p) {
  p = fract(p * vec2(234.34, 435.345));
  p += dot(p, p + 34.23);
  return fract(p.x * p.y);
}

// Crisp pinpoint atmospheric embers in pixel-consistent space (never oversized blobs)
float pinpointEmbers(vec2 fragCoord, float cellSize, float t, float speed, vec2 mousePx, vec2 mouseDir, vec3 gustPx) {
  vec2 pos = fragCoord;
  pos.y -= t * speed;
  pos.x += sin(pos.y * 0.012 + t * 0.45) * 14.0;

  // Subtle swirl away from moving cursor wake
  vec2 toMouse = fragCoord - mousePx;
  float md = length(toMouse);
  float wake = exp(-(md * md) / 26000.0);
  pos -= mouseDir * wake * 28.0;

  // Subtle thermal updraft scatter on click (no circular ring)
  if (gustPx.z > 0.001) {
    vec2 toGust = fragCoord - gustPx.xy;
    float gd = length(toGust);
    float gustField = exp(-(gd * gd) / 38000.0) * gustPx.z;
    pos.y -= gustField * 26.0;
    pos += normalize(toGust + vec2(0.001)) * gustField * 12.0;
  }

  vec2 cell = floor(pos / cellSize);
  vec2 local = fract(pos / cellSize) - 0.5;
  float rnd = hash21(cell);

  // Sparse, organic distribution
  if (rnd < 0.78) return 0.0;

  vec2 offset = vec2(fract(rnd * 19.1) - 0.5, fract(rnd * 43.7) - 0.5) * 0.68;
  float distPx = length(local - offset) * cellSize;
  float radiusPx = mix(0.85, 1.85, fract(rnd * 71.3));
  float core = smoothstep(radiusPx, 0.0, distPx);
  float halo = exp(-(distPx * distPx) / (radiusPx * radiusPx * 5.5)) * 0.35;
  float twinkle = 0.55 + 0.45 * sin(t * (1.8 + fract(rnd * 13.7) * 3.2) + rnd * 6.2831);

  return (core + halo) * twinkle;
}

void main() {
  vec2 uv = vUv;
  float aspect = uResolution.x / max(uResolution.y, 1.0);
  vec2 p = (uv - 0.5) * vec2(aspect, 1.0);
  vec2 m = (uMouse - 0.5) * vec2(aspect, 1.0);

  // Organic cursor-wake smoke advection + vertical scroll descent
  float mouseDist = length(p - m);
  float wakeField = exp(-mouseDist * mouseDist * 7.0);
  vec2 advected = p - uMouseDir * wakeField * 0.14 + vec2(0.0, -uScroll * 0.28);

  // Smooth domain-warped Simplex vapor (3 snoise calls/pixel — silky & fast)
  float warp = snoise(advected * 1.35 + vec2(uTime * 0.028, -uTime * 0.022));
  float vapor = fbm2(advected * 1.75 + vec2(warp * 0.55, -warp * 0.45) + vec2(uTime * 0.015, -uTime * 0.018));

  // Gruvbox Dark atmospheric palette
  vec3 abyss       = vec3(0.114, 0.125, 0.129); // #1d2021
  vec3 radiantSage = vec3(0.408, 0.616, 0.416); // #689d6a
  vec3 direCrimson = vec3(0.800, 0.141, 0.114); // #cc241d
  vec3 forgeGold   = vec3(0.843, 0.600, 0.129); // #d79921
  vec3 forgeBright = vec3(0.980, 0.741, 0.184); // #fabd2f
  vec3 forgeEmber  = vec3(0.839, 0.365, 0.055); // #d65d0e

  // Wide, soft corner polarity washes (calm smoothly as you scroll into analytical data)
  float topCalm     = mix(1.0, 0.58, uScroll);
  float radiantWash = smoothstep(1.25, 0.05, length(uv - vec2(0.06, 0.18))) * topCalm;
  float direWash    = smoothstep(1.25, 0.05, length(uv - vec2(0.94, 0.84))) * topCalm;
  float forgeWash   = smoothstep(0.95, 0.0, uv.y) * smoothstep(0.95, 0.15, abs(uv.x - 0.5));

  vec3 col = abyss;
  col += radiantSage * radiantWash * vapor * (0.065 + 0.055 * uZone.x);
  col += direCrimson * direWash    * vapor * (0.065 + 0.055 * uZone.y);
  col += mix(forgeEmber, forgeGold, warp * 0.5 + 0.5) * forgeWash * vapor * (0.055 + 0.055 * uZone.z);

  // Whisper-quiet warm breath in the cursor wake & click thermal gust (no ring)
  float speed = clamp(length(uMouseDir) * 2.2, 0.0, 1.0);
  col += forgeGold * wakeField * (0.032 + 0.028 * speed) * (0.55 + 0.45 * vapor);

  if (uGust.z > 0.001) {
    vec2 gp = (uGust.xy - 0.5) * vec2(aspect, 1.0);
    float gustGlow = exp(-dot(p - gp, p - gp) * 9.0) * uGust.z;
    col += mix(forgeEmber, forgeGold, vapor) * gustGlow * 0.035;
  }

  // 2 parallax layers of crisp pinpoint golden-amber embers with differential scroll depth
  vec2 mousePx = uMouse * uResolution;
  vec3 gustPx = vec3(uGust.xy * uResolution, uGust.z);
  float eFar  = pinpointEmbers(gl_FragCoord.xy + vec2(0.0, uScroll * 45.0), 78.0, uTime, 14.0, mousePx, uMouseDir, gustPx) * 0.45;
  float eNear = pinpointEmbers(gl_FragCoord.xy + vec2(53.0, 37.0 + uScroll * 110.0), 124.0, uTime, 28.0, mousePx, uMouseDir, gustPx) * 0.72;
  float emberSum = (eFar + eNear) * (0.48 + 0.52 * wakeField + 0.25 * uZone.z);
  col += mix(forgeEmber, forgeBright, clamp(eNear, 0.0, 1.0)) * emberSum * 0.65;

  // Soft outer vignette + strict luminance cap to preserve razor text contrast
  float vig = smoothstep(1.38, 0.22, length(p * vec2(0.75, 0.92)));
  col = mix(abyss * 0.88, col, 0.42 + 0.58 * vig);
  col = min(col, vec3(0.30, 0.27, 0.22));

  gl_FragColor = vec4(col, 1.0);
}
`;

function compileShader(gl, type, source) {
  const shader = gl.createShader(type);
  if (!shader) return null;
  gl.shaderSource(shader, source);
  gl.compileShader(shader);
  if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) {
    gl.deleteShader(shader);
    return null;
  }
  return shader;
}

function buildProgram(gl) {
  const vs = compileShader(gl, gl.VERTEX_SHADER, VERTEX_SHADER);
  const fs = compileShader(gl, gl.FRAGMENT_SHADER, FRAGMENT_SHADER);
  if (!vs || !fs) {
    if (vs) gl.deleteShader(vs);
    if (fs) gl.deleteShader(fs);
    return null;
  }

  const program = gl.createProgram();
  if (!program) {
    gl.deleteShader(vs);
    gl.deleteShader(fs);
    return null;
  }

  gl.attachShader(program, vs);
  gl.attachShader(program, fs);
  gl.linkProgram(program);
  gl.deleteShader(vs);
  gl.deleteShader(fs);

  if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
    gl.deleteProgram(program);
    return null;
  }

  return program;
}

export function initDraftShader(canvas) {
  if (!canvas || instances.has(canvas)) return;

  let gl = null;
  let program = null;
  let buffer = null;
  let uniforms = null;
  let rafId = 0;
  let disposed = false;
  let contextLost = false;
  let bootTimer = 0;
  let bootIdleId = 0;
  let booted = false;

  const reducedMotionQuery = window.matchMedia("(prefers-reduced-motion: reduce)");
  let reducedMotion = reducedMotionQuery.matches;

  let elapsed = 0;
  let lastTs = 0;
  let lastDrawTs = 0;

  const state = {
    targetX: 0.5,
    targetY: 0.5,
    mouseX: 0.5,
    mouseY: 0.5,
    dirX: 0,
    dirY: 0,
    targetZone: [0, 0, 0],
    zone: [0, 0, 0],
    gustX: 0.5,
    gustY: 0.5,
    gust: 0,
    targetScroll: 0,
    scroll: 0,
  };

  function setupGlResources() {
    program = buildProgram(gl);
    if (!program) return false;

    buffer = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);

    const posLoc = gl.getAttribLocation(program, "aPos");
    gl.enableVertexAttribArray(posLoc);
    gl.vertexAttribPointer(posLoc, 2, gl.FLOAT, false, 0, 0);

    uniforms = {
      resolution: gl.getUniformLocation(program, "uResolution"),
      time: gl.getUniformLocation(program, "uTime"),
      mouse: gl.getUniformLocation(program, "uMouse"),
      mouseDir: gl.getUniformLocation(program, "uMouseDir"),
      zone: gl.getUniformLocation(program, "uZone"),
      gust: gl.getUniformLocation(program, "uGust"),
      scroll: gl.getUniformLocation(program, "uScroll"),
    };

    gl.useProgram(program);
    return true;
  }

  function resize() {
    if (disposed || contextLost || !gl) return;
    const width = Math.min(1280, Math.max(320, Math.floor(window.innerWidth * 0.75)));
    const height = Math.min(720, Math.max(180, Math.floor(window.innerHeight * 0.75)));
    if (canvas.width !== width || canvas.height !== height) {
      canvas.width = width;
      canvas.height = height;
      gl.viewport(0, 0, width, height);
    }
  }

  function updateScroll() {
    const maxScroll = Math.max(1, document.documentElement.scrollHeight - window.innerHeight);
    state.targetScroll = Math.min(1, Math.max(0, window.scrollY / maxScroll));
  }

  function drawFrame() {
    if (disposed || contextLost || !program || !uniforms) return;
    gl.useProgram(program);
    gl.uniform2f(uniforms.resolution, canvas.width, canvas.height);
    gl.uniform1f(uniforms.time, elapsed);
    gl.uniform2f(uniforms.mouse, state.mouseX, state.mouseY);
    gl.uniform2f(uniforms.mouseDir, state.dirX, state.dirY);
    gl.uniform3f(uniforms.zone, state.zone[0], state.zone[1], state.zone[2]);
    gl.uniform3f(uniforms.gust, state.gustX, state.gustY, state.gust);
    gl.uniform1f(uniforms.scroll, state.scroll);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
  }

  function tick(ts) {
    rafId = 0;
    if (disposed || contextLost || document.hidden || reducedMotion) return;

    const dt = lastTs ? Math.min(0.05, (ts - lastTs) / 1000) : 0.016;
    lastTs = ts;
    elapsed += dt;

    const lerpRate = 1 - Math.exp(-dt * 8.0);
    const dx = state.targetX - state.mouseX;
    const dy = state.targetY - state.mouseY;
    state.mouseX += dx * lerpRate;
    state.mouseY += dy * lerpRate;

    const dirLerp = 1 - Math.exp(-dt * 5.5);
    state.dirX += (dx * 6.0 - state.dirX) * dirLerp;
    state.dirY += (dy * 6.0 - state.dirY) * dirLerp;

    const zoneLerp = 1 - Math.exp(-dt * 4.5);
    for (let i = 0; i < 3; i += 1) {
      state.zone[i] += (state.targetZone[i] - state.zone[i]) * zoneLerp;
    }

    if (state.gust > 0.001) {
      state.gust = Math.max(0, state.gust - dt * 1.4);
    }

    const scrollLerp = 1 - Math.exp(-dt * 7.5);
    state.scroll += (state.targetScroll - state.scroll) * scrollLerp;

    const isScrolling = Math.abs(state.targetScroll - state.scroll) > 0.002;
    const isInteractive =
      Math.hypot(state.dirX, state.dirY) > 0.02 || state.gust > 0.001 || isScrolling;
    if (isInteractive || !lastDrawTs || ts - lastDrawTs >= 33) {
      lastDrawTs = ts;
      drawFrame();
    }

    rafId = window.requestAnimationFrame(tick);
  }

  function start() {
    if (disposed || contextLost) return;
    resize();
    updateScroll();
    if (reducedMotion) {
      drawFrame();
      return;
    }
    if (!rafId && !document.hidden) {
      lastTs = 0;
      rafId = window.requestAnimationFrame(tick);
    }
  }

  function stop() {
    if (rafId) {
      window.cancelAnimationFrame(rafId);
      rafId = 0;
    }
  }

  const onPointerMove = (e) => {
    const w = Math.max(1, window.innerWidth);
    const h = Math.max(1, window.innerHeight);
    state.targetX = e.clientX / w;
    state.targetY = 1 - e.clientY / h;

    const target = e.target instanceof Element ? e.target : null;
    state.targetZone[0] = target?.closest('[data-testid="allied-team"]') ? 1 : 0;
    state.targetZone[1] = target?.closest('[data-testid="enemy-team"]') ? 1 : 0;
    state.targetZone[2] = target?.closest('[data-testid="top-pick"]') ? 1 : 0;
  };

  const onPointerDown = (e) => {
    const w = Math.max(1, window.innerWidth);
    const h = Math.max(1, window.innerHeight);
    state.gustX = e.clientX / w;
    state.gustY = 1 - e.clientY / h;
    state.gust = 1.0;
  };

  const onResize = () => {
    resize();
    if (reducedMotion) drawFrame();
  };

  const onVisibilityChange = () => {
    if (document.hidden) {
      stop();
    } else {
      start();
    }
  };

  const onReducedMotionChange = (e) => {
    reducedMotion = e.matches;
    if (reducedMotion) {
      stop();
      drawFrame();
    } else {
      start();
    }
  };

  const onContextLost = (e) => {
    e.preventDefault();
    contextLost = true;
    stop();
  };

  const onContextRestored = () => {
    contextLost = false;
    if (setupGlResources()) {
      start();
    }
  };

  const boot = () => {
    bootTimer = 0;
    bootIdleId = 0;
    if (disposed || booted) return;
    booted = true;

    const opts = {
      alpha: false,
      antialias: false,
      depth: false,
      stencil: false,
      failIfMajorPerformanceCaveat: true,
      powerPreference: "low-power",
      preserveDrawingBuffer: false,
    };

    gl =
      canvas.getContext("webgl2", opts) ||
      canvas.getContext("webgl", opts) ||
      canvas.getContext("experimental-webgl", opts);

    if (!gl || !setupGlResources()) {
      canvas.style.display = "none";
      return;
    }

    window.addEventListener("pointermove", onPointerMove, { passive: true });
    window.addEventListener("pointerdown", onPointerDown, { passive: true });
    window.addEventListener("resize", onResize, { passive: true });
    window.addEventListener("scroll", updateScroll, { passive: true });
    document.addEventListener("visibilitychange", onVisibilityChange);
    reducedMotionQuery.addEventListener("change", onReducedMotionChange);
    canvas.addEventListener("webglcontextlost", onContextLost);
    canvas.addEventListener("webglcontextrestored", onContextRestored);
    start();
    canvas.style.opacity = "1";
  };

  if (typeof window.requestIdleCallback === "function") {
    bootIdleId = window.requestIdleCallback(boot, { timeout: 350 });
  } else {
    bootTimer = window.setTimeout(boot, 180);
  }

  instances.set(canvas, () => {
    disposed = true;
    if (bootIdleId && typeof window.cancelIdleCallback === "function") {
      window.cancelIdleCallback(bootIdleId);
    }
    if (bootTimer) {
      window.clearTimeout(bootTimer);
    }
    stop();
    if (booted && gl) {
      window.removeEventListener("pointermove", onPointerMove);
      window.removeEventListener("pointerdown", onPointerDown);
      window.removeEventListener("resize", onResize);
      window.removeEventListener("scroll", updateScroll);
      document.removeEventListener("visibilitychange", onVisibilityChange);
      reducedMotionQuery.removeEventListener("change", onReducedMotionChange);
      canvas.removeEventListener("webglcontextlost", onContextLost);
      canvas.removeEventListener("webglcontextrestored", onContextRestored);
      if (buffer) gl.deleteBuffer(buffer);
      if (program) gl.deleteProgram(program);
    }
  });
}

export function disposeDraftShader(canvas) {
  const cleanup = instances.get(canvas);
  if (cleanup) {
    cleanup();
    instances.delete(canvas);
  }
}

// Auto-mount cleanly after Blazor WASM hydrates so startup & shortcuts stay instant.
function autoMountDraftShader() {
  const canvas = document.getElementById("draft-shader-canvas");
  if (!canvas) return;

  let mounted = false;
  const mountNow = () => {
    if (mounted) return;
    mounted = true;
    observer.disconnect();
    initDraftShader(canvas);
  };

  const observer = new MutationObserver(() => {
    if (document.querySelector('[data-testid="draft-arena"]')) {
      mountNow();
    }
  });

  if (document.querySelector('[data-testid="draft-arena"]')) {
    mountNow();
  } else {
    observer.observe(document.body, { childList: true, subtree: true });
  }
}

if (document.readyState === "complete") {
  autoMountDraftShader();
} else {
  window.addEventListener("load", autoMountDraftShader, { once: true });
}
