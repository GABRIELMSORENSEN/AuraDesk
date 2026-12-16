import * as T from "three";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";
import { MeshoptDecoder } from "three/addons/libs/meshopt_decoder.module.js";
import { RoomEnvironment } from "three/addons/environments/RoomEnvironment.js";
export async function init(el, state) {
  const renderer = new T.WebGLRenderer({
    alpha: true,
    antialias: true,
    powerPreference: "low-power",
  });
  const scene = new T.Scene(),
    camera = new T.PerspectiveCamera(32, 1, 0.1, 10);
  camera.position.z = 4.45;
  const model = (
    await new GLTFLoader()
      .setMeshoptDecoder(MeshoptDecoder)
      .loadAsync("/phone.glb")
  ).scene;
  const env = new RoomEnvironment(),
    pm = new T.PMREMGenerator(renderer);
  scene.environment = pm.fromScene(env).texture;
  env.dispose();
  pm.dispose();
  const loader = new T.TextureLoader();
  const maps = await Promise.all(
    ["screen", "editor", "aura", "gallery"].map(async (name) => {
      const t = await loader.loadAsync("/" + name + ".webp");
      t.colorSpace = T.SRGBColorSpace;
      const scale = t.image.height / t.image.width / 2.166;
      if (scale < 1) {
        t.repeat.x = scale;
        t.offset.x = (1 - scale) / 2;
      } else {
        t.repeat.y = 1 / scale;
        t.offset.y = (1 - 1 / scale) / 2;
      }
      return t;
    }),
  );
  // Tela com cantos arredondados e textura da captura do A17.
  const shape = new T.Shape(),
    a = 0.49,
    b = 1.061,
    r = 0.086;
  shape.moveTo(-a + r, -b);
  shape.lineTo(a - r, -b);
  shape.quadraticCurveTo(a, -b, a, -b + r);
  shape.lineTo(a, b - r);
  shape.quadraticCurveTo(a, b, a - r, b);
  shape.lineTo(-a + r, b);
  shape.quadraticCurveTo(-a, b, -a, b - r);
  shape.lineTo(-a, -b + r);
  shape.quadraticCurveTo(-a, -b, -a + r, -b);
  const geo = new T.ShapeGeometry(shape),
    uv = geo.attributes.uv;
  for (let i = 0; i < uv.count; i++)
    uv.setXY(i, uv.getX(i) / 0.98 + 0.5, uv.getY(i) / 2.122 + 0.5);
  const screen = new T.Mesh(geo, new T.MeshBasicMaterial({ map: maps[0] }));
  screen.position.z = 0.084;
  model.add(screen);
  const lens = new T.Mesh(
    new T.CircleGeometry(0.022, 24),
    new T.MeshBasicMaterial({ color: 0x08080b }),
  );
  lens.position.set(0, 1.008, 0.087);
  model.add(lens);
  scene.add(model);
  renderer.setPixelRatio(
    Math.min(devicePixelRatio, innerWidth < 750 ? 1.45 : 2),
  );
  const resize = () => {
    let w = el.clientWidth,
      h = el.clientHeight;
    if (!w || !h) return;
    camera.aspect = w / h;
    camera.updateProjectionMatrix();
    renderer.setSize(w, h, false);
  };
  resize();
  new ResizeObserver(resize).observe(el);
  let last = 0,
    visible = true;
  new IntersectionObserver(([e]) => {
    visible = e.isIntersecting;
  }).observe(el);
  function render(t) {
    requestAnimationFrame(render);
    if (!visible || document.hidden || t - last < 32) return;
    last = t;
    const p = state.progress;
    screen.material.map = maps[state.slide];
    const swing = state.reduced ? 0 : Math.sin(t * 0.001) * 0.028;
    model.rotation.set(
      state.y * 0.14 + 0.035,
      state.x * 0.35 - 0.31 + Math.sin(p * Math.PI) * 0.65 + swing,
      -0.19 + p * 0.25 + swing,
    );
    model.position.y = swing;
    renderer.render(scene, camera);
  }
  render(100);
  el.append(renderer.domElement);
  el.querySelector("img").hidden = true;
  renderer.domElement.addEventListener("webglcontextlost", () => {
    renderer.domElement.hidden = true;
    el.querySelector("img").hidden = false;
  });
}
