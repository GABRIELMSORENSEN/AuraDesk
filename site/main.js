import gsap from "gsap";
import { ScrollTrigger } from "gsap/ScrollTrigger";
import { SplitText } from "gsap/SplitText";
import Lenis from "lenis";
import { animate, hover } from "motion";
gsap.registerPlugin(ScrollTrigger, SplitText);
const $ = (s) => document.querySelector(s);
const el = $("#model"),
  hero = $(".art"),
  dock = $(".dock");
const reduced = matchMedia("(prefers-reduced-motion:reduce)").matches;
const state = { slide: 0, x: 0, y: 0, progress: 0, reduced };
let current = 0;
const set = (i) => {
  if (state.slide === i) return;
  state.slide = i;
  el.querySelector("img").src =
    "/" + ["screen", "editor", "aura", "gallery"][i] + ".webp";
};
document.querySelectorAll(".caption button").forEach(
  (b, i) =>
    (b.onclick = () => {
      current = (current + (i ? 1 : 2)) % 3;
      set([0, 3, 2][current]);
      $(".caption strong").textContent = "0" + (current + 1);
      $(".caption span").textContent = ["Eclipse", "Widgets", "Original"][
        current
      ];
      if (!reduced)
        gsap.fromTo(el, { rotationY: 28 }, { rotationY: 0, duration: 0.55 });
    }),
);
function update() {
  const box = $("#experimente").getBoundingClientRect();
  const story = box.top < innerHeight * 0.41;
  if (el.parentNode !== (story ? dock : hero)) (story ? dock : hero).append(el);
  state.progress = Math.max(
    0,
    Math.min(1, (-box.top + innerHeight * 0.4) / box.height),
  );
  set(
    story
      ? [2, 3, 0][Math.min(2, Math.floor(state.progress * 3))]
      : [0, 3, 2][current],
  );
}
addEventListener("scroll", update, { passive: true });
addEventListener("resize", update);
update();
if (!reduced) {
  const lenis = new Lenis({ anchors: true, autoRaf: true });
  lenis.on("scroll", ScrollTrigger.update);
  document.fonts.ready.then(() => {
    const split = SplitText.create("h1", { type: "chars" });
    gsap.from(split.chars, {
      yPercent: 18,
      opacity: 0,
      stagger: 0.025,
      duration: 0.55,
      ease: "power3.out",
    });
    ScrollTrigger.refresh();
  });
  gsap.to(".marquee div", {
    xPercent: -50,
    duration: 23,
    repeat: -1,
    ease: "none",
  });
  gsap.from("article", {
    y: 42,
    opacity: 0,
    stagger: 0.09,
    scrollTrigger: { trigger: ".grid", start: "top 92%" },
  });
  document
    .querySelectorAll(".number")
    .forEach((e) =>
      gsap.from(e, {
        innerText: 0,
        snap: { innerText: 1 },
        duration: 1,
        scrollTrigger: { trigger: e, start: "top 94%" },
      }),
    );
  hover("article", (e) => {
    animate(e, { scale: 1.015 });
    return () => animate(e, { scale: 1 });
  });
  addEventListener("pointermove", (e) => {
    gsap.to(state, {
      x: e.clientX / innerWidth - 0.5,
      y: e.clientY / innerHeight - 0.5,
      overwrite: true,
      duration: 0.5,
    });
  });
}
window.addEventListener("load", () =>
  import("./phone.js")
    .then((m) => m.init(el, state))
    .catch(() => {
      el.classList.add("fallback");
    }),
);
