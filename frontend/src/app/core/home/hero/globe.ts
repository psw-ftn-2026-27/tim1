// The opening animation: the Earth with a satellite image turns to Serbia, the image fades into a
// map in the colours of the application, and the pins come out. Everything is drawn from one
// number, progress 0..1, so the final state is simply progress 1.

const PINS = [
  [19.72, 45.16],
  [22.15, 44.5],
  [19.5, 43.92],
  [20.0, 43.42],
  [22.55, 43.38],
  [20.82, 43.28],
  [21.6, 44.05],
];
const BELGRADE = [20.46, 44.82];
const RADIANS = Math.PI / 180;
const START_DELAY_MS = 300;
const DURATION_MS = 3800;

const VERTEX_SHADER = 'attribute vec2 a; void main() { gl_Position = vec4(a, 0.0, 1.0); }';
// Turns every point of the disc into a place on the sphere and reads its colour from the image.
const FRAGMENT_SHADER = `precision highp float;
uniform sampler2D image; uniform vec2 center; uniform float radius, lon, sinLat, cosLat;
const float PI = 3.14159265;
void main() {
  vec2 q = (gl_FragCoord.xy - center) / radius; float d = dot(q, q);
  if (d > 1.0) {
    float a = clamp(1.0 - (sqrt(d) - 1.0) * 26.0, 0.0, 1.0); a = a * a * .55;
    gl_FragColor = vec4(vec3(.36, .62, 1.0) * a, a); return;
  }
  float z = sqrt(1.0 - d), sf = clamp(q.y * cosLat + z * sinLat, -1.0, 1.0);
  float l = atan(q.x, z * cosLat - q.y * sinLat);
  vec3 k = texture2D(image, vec2(fract((lon + l) / (2.0 * PI) + .5), .5 - asin(sf) / PI)).rgb;
  k = pow(k, vec3(.8)) * 1.12;
  float light = .4 + .72 * clamp(dot(vec3(q, z), normalize(vec3(-.35, .35, .87))), 0.0, 1.0);
  k = mix(k * light, vec3(.45, .7, 1.0), pow(1.0 - z, 3.0) * .5);
  gl_FragColor = vec4(k, 1.0);
}`;

// A country: 1 for Serbia, and its outline as longitude, latitude, longitude, latitude…
type Country = [isSerbia: number, outline: number[]];

interface Satellite {
  canvas: HTMLCanvasElement;
  gl: WebGLRenderingContext;
  uniforms: Record<'center' | 'radius' | 'lon' | 'sinLat' | 'cosLat', WebGLUniformLocation | null>;
}

const easeInOut = (t: number) => (t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2);
const clamp = (x: number) => Math.max(0, Math.min(1, x));

export class Globe {
  private countries: Country[] = [];
  private satellite: Satellite | null = null;
  private progress = 0;
  // 0 at rest, 1 when the camera has dived into Serbia ("Krenimo!").
  private dive = 0;
  private frame = 0;
  private startedAt = 0;
  private stopped = false;
  private readonly calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  private readonly small =
    window.matchMedia('(pointer: coarse)').matches || window.innerWidth <= 860;
  private readonly colors: Record<string, string>;

  constructor(
    private readonly hero: HTMLElement,
    private readonly canvas: HTMLCanvasElement,
    private readonly title: HTMLElement,
  ) {
    const style = getComputedStyle(hero);
    const names = [
      'primary',
      'primary-light',
      'primary-dark',
      'accent',
      'accent-hover',
      'accent-dark',
      'surface',
    ];
    this.colors = Object.fromEntries(
      names.map((name) => [name, style.getPropertyValue(`--color-${name}`).trim()]),
    );
  }

  // "animate" is false when the intro was already seen in this session.
  async start(animate: boolean): Promise<void> {
    const moving = animate && !this.calm;
    this.showTitle(moving ? 0 : 1);
    try {
      const [response, image] = await Promise.all([
        fetch('/data/world.json'),
        moving ? this.loadImage() : null,
      ]);
      if (!response.ok) throw new Error('The map of the world is not available.');
      this.countries = await response.json();
      if (this.stopped) return;
      if (image) this.satellite = this.createSatellite(image);
    } catch {
      // Without the map the title and the button still show, on the background colour.
      this.showTitle(1);
      return;
    }
    if (!moving) {
      this.draw(1);
      return;
    }
    this.startedAt = performance.now();
    const step = (now: number) => {
      const progress = clamp((now - this.startedAt - START_DELAY_MS) / DURATION_MS);
      this.draw(progress);
      if (progress < 1) this.frame = requestAnimationFrame(step);
      else this.releaseSatellite();
    };
    this.frame = requestAnimationFrame(step);
  }

  // A click, a scroll or a key goes straight to the final state.
  skip(): void {
    this.startedAt = -1e9;
  }

  redraw(): void {
    this.draw(this.progress);
  }

  // The camera dives into Serbia; the tour map then continues from the same place.
  diveIn(): Promise<void> {
    if (this.calm || this.countries.length === 0) return Promise.resolve();
    cancelAnimationFrame(this.frame);
    this.releaseSatellite();
    const from = performance.now();
    return new Promise((resolve) => {
      const step = (now: number) => {
        const t = clamp((now - from) / 950);
        this.dive = easeInOut(t);
        this.draw(1);
        if (t < 1 && !this.stopped) this.frame = requestAnimationFrame(step);
        else resolve();
      };
      this.frame = requestAnimationFrame(step);
    });
  }

  destroy(): void {
    this.stopped = true;
    cancelAnimationFrame(this.frame);
    this.releaseSatellite();
  }

  // Without the image the same animation runs in the colours of the map.
  private async loadImage(): Promise<ImageBitmap | null> {
    try {
      const size = this.small ? 2048 : 4096;
      const response = await fetch(`/images/home/redesign/earth-${size}.jpg`);
      return await createImageBitmap(await response.blob());
    } catch {
      return null;
    }
  }

  private createSatellite(image: ImageBitmap): Satellite | null {
    const canvas = document.createElement('canvas');
    const gl = canvas.getContext('webgl', { alpha: true, premultipliedAlpha: true });
    const program = gl?.createProgram();
    if (!gl || !program || gl.getParameter(gl.MAX_TEXTURE_SIZE) < image.width) return null;

    for (const [type, source] of [
      [gl.VERTEX_SHADER, VERTEX_SHADER],
      [gl.FRAGMENT_SHADER, FRAGMENT_SHADER],
    ] as const) {
      const shader = gl.createShader(type);
      if (!shader) return null;
      gl.shaderSource(shader, source);
      gl.compileShader(shader);
      gl.attachShader(program, shader);
    }
    gl.linkProgram(program);
    if (!gl.getProgramParameter(program, gl.LINK_STATUS)) return null;
    gl.useProgram(program);

    gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
    const corner = gl.getAttribLocation(program, 'a');
    gl.enableVertexAttribArray(corner);
    gl.vertexAttribPointer(corner, 2, gl.FLOAT, false, 0, 0);
    gl.bindTexture(gl.TEXTURE_2D, gl.createTexture());
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGB, gl.RGB, gl.UNSIGNED_BYTE, image);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);

    const uniform = (name: string) => gl.getUniformLocation(program, name);
    return {
      canvas,
      gl,
      uniforms: {
        center: uniform('center'),
        radius: uniform('radius'),
        lon: uniform('lon'),
        sinLat: uniform('sinLat'),
        cosLat: uniform('cosLat'),
      },
    };
  }

  private releaseSatellite(): void {
    this.satellite?.gl.getExtension('WEBGL_lose_context')?.loseContext();
    this.satellite = null;
  }

  private showTitle(t: number): void {
    const eased = 1 - Math.pow(1 - t, 3);
    this.title.style.opacity = String(eased);
    this.title.style.visibility = t > 0 ? 'visible' : 'hidden';
    this.title.style.transform = t < 1 ? `translateY(${(1 - eased) * 16}px)` : 'none';
    this.title.classList.toggle('arrived', t > 0);
  }

  private draw(progress: number): void {
    this.progress = progress;
    const phase = (from: number, to: number) => clamp((progress - from) / (to - from));
    this.showTitle(phase(0.7, 0.83));

    const width = this.hero.clientWidth;
    const height = this.hero.clientHeight;
    const g = this.canvas.getContext('2d');
    if (!g || !width || this.countries.length === 0) return;

    const moving = progress < 1 || (this.dive > 0 && this.dive < 1);
    const ratio = Math.min(this.small && moving ? 1.25 : 2, window.devicePixelRatio || 1);
    if (this.canvas.width !== Math.round(width * ratio)) {
      this.canvas.width = Math.round(width * ratio);
    }
    if (this.canvas.height !== Math.round(height * ratio)) {
      this.canvas.height = Math.round(height * ratio);
    }
    const gradient = (x0: number, y0: number, x1: number, y1: number, ...stops: string[]) => {
      const result = g.createLinearGradient(x0, y0, x1, y1);
      stops.forEach((color, index) => result.addColorStop(index / (stops.length - 1), color));
      return result;
    };

    // The room below the title decides how large Serbia is at the end.
    const turn = easeInOut(phase(0, 0.58));
    const zoom = easeInOut(phase(0.2, 0.8));
    const wide = width > 900;
    const top = this.title.offsetTop + this.title.offsetHeight + (wide ? 20 : 16);
    const room = height - top - (wide ? 20 : 48);
    const serbiaHeight = Math.min(room / 1.02, (width - 40) / 0.76);
    const startRadius = Math.max(height, width) * 0.51;
    const radiusAtRest =
      startRadius * Math.pow(Math.max(0.1, serbiaHeight / 0.0757 / startRadius), zoom);
    const radius = radiusAtRest * Math.pow(3.4, this.dive);
    const lon = (-105 + 125.92 * turn) * RADIANS;
    const lat = (15 + 29.04 * turn) * RADIANS;
    const sinLat = Math.sin(lat);
    const cosLat = Math.cos(lat);

    // Orthographic projection: x and y on the disc, z above 0 on the visible half.
    const project = (longitude: number, latitude: number) => {
      const l = longitude * RADIANS - lon;
      const f = latitude * RADIANS;
      const cosF = Math.cos(f);
      const sinF = Math.sin(f);
      return [
        cosF * Math.sin(l),
        cosLat * sinF - sinLat * cosF * Math.cos(l),
        sinLat * sinF + cosLat * cosF * Math.cos(l),
      ];
    };

    let cx = width / 2;
    let cy = height / 2 + (top + room / 2 - height / 2) * zoom;
    if (this.dive > 0) {
      const belgrade = project(BELGRADE[0], BELGRADE[1]);
      const x = cx + belgrade[0] * radiusAtRest;
      const y = cy - belgrade[1] * radiusAtRest;
      const targetX = width * (wide ? 0.66 : 0.5);
      const targetY = height * (wide ? 0.45 : 0.34);
      cx = x + (targetX - x) * this.dive - belgrade[0] * radius;
      cy = y + (targetY - y) * this.dive + belgrade[1] * radius;
      this.title.style.opacity = String(Math.max(0, 1 - this.dive * 3));
      this.title.style.transform = `translateY(${-this.dive * 90}px)`;
    }

    g.setTransform(ratio, 0, 0, ratio, 0, 0);
    g.clearRect(0, 0, width, height);

    const mapVisible = this.satellite ? phase(0.44, 0.6) : 1;
    if (mapVisible > 0) {
      g.beginPath();
      g.arc(cx, cy, radius, 0, 7);
      g.fillStyle = gradient(0, 0, width, height, '#2c6a4c', '#1b4a33', this.colors['primary']);
      g.fill();
      g.save();
      g.clip();
      this.drawGrid(g, project, cx, cy, radius);

      const land = gradient(
        0,
        0,
        width * 0.8,
        height,
        this.colors['primary-light'],
        this.colors['primary'],
        this.colors['primary-dark'],
      );
      g.lineJoin = 'round';
      for (const [isSerbia, outline] of this.countries) {
        if (isSerbia || !this.traceCountry(g, outline, project, cx, cy, radius)) continue;
        g.fillStyle = land;
        g.fill();
        g.strokeStyle = 'rgb(255 255 255 / 0.1)';
        g.lineWidth = 0.6 + zoom;
        g.stroke();
      }
      const serbia = this.countries.find(([isSerbia]) => isSerbia);
      if (serbia && this.traceCountry(g, serbia[1], project, cx, cy, radius)) {
        g.fillStyle = land;
        g.fill();
        const k = radius * 0.038;
        g.globalAlpha = phase(0.54, 0.7);
        g.fillStyle = gradient(
          cx - k * 0.7,
          cy - k,
          cx + k * 0.7,
          cy + k,
          this.colors['accent-hover'],
          this.colors['accent'],
          this.colors['accent-dark'],
        );
        g.fill();
        if (this.dive > 0) {
          // Ends in the ground colour of the tour map.
          g.globalAlpha = Math.min(1, this.dive * 1.25);
          g.fillStyle = '#eaf1eb';
          g.fill();
        }
        g.globalAlpha = 1;
      }
      g.restore();
    }
    if (this.satellite && mapVisible < 1) {
      this.drawSatellite(g, this.satellite, {
        width,
        height,
        ratio,
        cx,
        cy,
        radius,
        lon,
        sinLat,
        cosLat,
        alpha: 1 - mapVisible,
      });
    }
    this.drawPins(g, phase, project, cx, cy, radius, wide);
  }

  private drawGrid(
    g: CanvasRenderingContext2D,
    project: (lon: number, lat: number) => number[],
    cx: number,
    cy: number,
    radius: number,
  ): void {
    g.strokeStyle = 'rgb(255 255 255 / 0.16)';
    g.lineWidth = 1;
    g.beginPath();
    let drawing = false;
    const point = (lon: number, lat: number) => {
      const [x, y, z] = project(lon, lat);
      if (z <= 0) {
        drawing = false;
        return;
      }
      if (drawing) g.lineTo(cx + x * radius, cy - y * radius);
      else g.moveTo(cx + x * radius, cy - y * radius);
      drawing = true;
    };
    for (let lon = -180; lon < 180; lon += 15) {
      drawing = false;
      for (let lat = -80; lat <= 80; lat += 4) point(lon, lat);
    }
    for (let lat = -75; lat <= 75; lat += 15) {
      drawing = false;
      for (let lon = -180; lon <= 180; lon += 4) point(lon, lat);
    }
    g.stroke();
  }

  // Points behind the horizon are pushed to its edge. False when the whole country is behind it.
  private traceCountry(
    g: CanvasRenderingContext2D,
    outline: number[],
    project: (lon: number, lat: number) => number[],
    cx: number,
    cy: number,
    radius: number,
  ): boolean {
    let visible = false;
    g.beginPath();
    for (let index = 0; index < outline.length; index += 2) {
      const [px, py, z] = project(outline[index], outline[index + 1]);
      const edge = z > 0 ? 1 : Math.hypot(px, py) || 1;
      if (z > 0) visible = true;
      const x = cx + (px / edge) * radius;
      const y = cy - (py / edge) * radius;
      if (index === 0) g.moveTo(x, y);
      else g.lineTo(x, y);
    }
    g.closePath();
    return visible;
  }

  private drawSatellite(
    g: CanvasRenderingContext2D,
    { canvas, gl, uniforms }: Satellite,
    view: Record<
      'width' | 'height' | 'ratio' | 'cx' | 'cy' | 'radius' | 'lon' | 'sinLat' | 'cosLat' | 'alpha',
      number
    >,
  ): void {
    const scale = Math.min(view.ratio, 1.5);
    const width = Math.round(view.width * scale);
    const height = Math.round(view.height * scale);
    if (canvas.width !== width || canvas.height !== height) {
      canvas.width = width;
      canvas.height = height;
    }
    gl.viewport(0, 0, width, height);
    gl.uniform2f(uniforms.center, view.cx * scale, height - view.cy * scale);
    gl.uniform1f(uniforms.radius, view.radius * scale);
    gl.uniform1f(uniforms.lon, view.lon);
    gl.uniform1f(uniforms.sinLat, view.sinLat);
    gl.uniform1f(uniforms.cosLat, view.cosLat);
    gl.clearColor(0, 0, 0, 0);
    gl.clear(gl.COLOR_BUFFER_BIT);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
    g.globalAlpha = view.alpha;
    g.drawImage(canvas, 0, 0, view.width, view.height);
    // A shade under the header, so white links stay readable over the clouds.
    const shade = g.createLinearGradient(0, 0, 0, 130);
    shade.addColorStop(0, 'rgb(7 10 18 / 0.7)');
    shade.addColorStop(1, 'rgb(7 10 18 / 0)');
    g.fillStyle = shade;
    g.fillRect(0, 0, view.width, 130);
    g.globalAlpha = 1;
  }

  private drawPins(
    g: CanvasRenderingContext2D,
    phase: (from: number, to: number) => number,
    project: (lon: number, lat: number) => number[],
    cx: number,
    cy: number,
    radius: number,
    wide: boolean,
  ): void {
    PINS.forEach(([lon, lat], index) => {
      const delay = index * 0.018;
      const t = phase(0.8 + delay, 0.89 + delay) * Math.max(0, 1 - this.dive * 2.2);
      if (t === 0) return;
      const [x, y] = project(lon, lat);
      // Overshoots a little and settles.
      const scale = (wide ? 1 : 0.8) * (1 + 1.7 * Math.pow(t - 1, 3) + 0.7 * Math.pow(t - 1, 2));
      g.save();
      g.translate(cx + x * radius, cy - y * radius);
      g.scale(scale, scale);
      g.beginPath();
      g.moveTo(0, 0);
      g.bezierCurveTo(-5, -10, -15, -17, -15, -28);
      g.arc(0, -28, 15, Math.PI, 0);
      g.bezierCurveTo(15, -17, 5, -10, 0, 0);
      g.closePath();
      g.fillStyle = this.colors['primary'];
      g.strokeStyle = this.colors['surface'];
      g.lineWidth = 3;
      g.lineJoin = 'round';
      g.stroke();
      g.fill();
      g.beginPath();
      g.arc(0, -28, 5.5, 0, 7);
      g.fillStyle = this.colors['surface'];
      g.fill();
      g.restore();
    });
  }
}
