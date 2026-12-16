import * as T from "three";
import { RoundedBoxGeometry } from "three/addons/geometries/RoundedBoxGeometry.js";
import { GLTFExporter } from "three/addons/exporters/GLTFExporter.js";
import { writeFileSync } from "node:fs";
global.FileReader = class {
  async readAsArrayBuffer(blob) {
    this.result = await blob.arrayBuffer();
    this.onloadend();
  }
};
const g = new T.Group();
function box(w, h, d, x, y, z, color, r = 0.032) {
  const m = new T.Mesh(
    new RoundedBoxGeometry(w, h, d, 3, r),
    new T.MeshStandardMaterial({ color, metalness: 0.68, roughness: 0.27 }),
  );
  m.position.set(x, y, z);
  g.add(m);
}
box(1.056, 2.21, 0.135, 0, 0, 0, 0x998eae, 0.114);
box(1.038, 2.196, 0.078, 0, 0, 0.043, 0x100f14, 0.105);
box(0.024, 0.29, 0.055, 0.531, 0.29, 0, 0xeae4ef);
box(0.024, 0.17, 0.055, 0.531, -0.034, 0, 0xeae4ef);
box(0.024, 0.16, 0.055, -0.531, 0.49, 0, 0xeae4ef);
box(0.32, 0.58, 0.087, -0.308, 0.726, -0.09, 0x28272e);
for (let y of [0.612, 0.85]) {
  let lens = new T.Mesh(
    new T.CylinderGeometry(0.1, 0.105, 0.04, 32),
    new T.MeshStandardMaterial({ color: 0x121122 }),
  );
  lens.rotation.x = Math.PI / 2;
  lens.position.set(-0.308, y, -0.145);
  g.add(lens);
}
writeFileSync(
  "phone.glb",
  new Uint8Array(await new GLTFExporter().parseAsync(g, { binary: true })),
);
