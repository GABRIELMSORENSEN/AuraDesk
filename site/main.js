import gsap from "gsap";
import { ScrollTrigger } from "gsap/ScrollTrigger";
import { SplitText } from "gsap/SplitText";
import Lenis from "lenis";
import { animate, hover } from "motion";
gsap.registerPlugin(ScrollTrigger, SplitText);
const $ = (s) => document.querySelector(s);
const el = $("#model"),
  dock = $(".dock");
const reduced = matchMedia("(prefers-reduced-motion:reduce)").matches;
const state = { slide: 0, x: 0, y: 0, progress: 0, reduced };

const set = (i) => {
  if (state.slide === i) return;
  state.slide = i;
  el.querySelector("img").src =
    "/" + ["screen", "editor", "aura", "gallery"][i] + ".webp";
};
const tabs = [...document.querySelectorAll(".steps [data-shot]")],
  shots = [...document.querySelectorAll(".showcase img")];
let index = 0,
  playing = !reduced,
  active = false,
  timer;
function schedule() {
  clearTimeout(timer);
  $("#play").textContent = playing
    ? "Ⅱ  Pausar demonstração"
    : "▶  Continuar demonstração";
  if (playing && active && !document.hidden)
    timer = setTimeout(() => show((index + 1) % tabs.length), 4800);
}
function show(n) {
  index = n;
  tabs.forEach((button, i) => {
    button.setAttribute("aria-pressed", i === n);
    gsap.to(shots[i], {
      autoAlpha: i === n ? 1 : 0,
      scale: i === n ? 1 : 0.91,
      rotationY: i === n ? 0 : -12,
      duration: reduced ? 0 : 0.55,
      overwrite: true,
    });
  });
  schedule();
}
tabs.forEach(
  (button, i) =>
    (button.onclick = () => {
      playing = false;
      show(i);
    }),
);
$("#play").onclick = () => {
  playing = !playing;
  schedule();
};
new IntersectionObserver(
  ([e]) => {
    active = e.isIntersecting;
    schedule();
  },
  { threshold: 0.25 },
).observe($(".tour"));
document.addEventListener("visibilitychange", schedule);
show(0);
if (!reduced) {
  gsap.from(".monitor", {
    rotationY: -38,
    y: 60,
    opacity: 0,
    duration: 1.05,
    ease: "power3.out",
  });
  gsap.to(".art", {
    yPercent: 9,
    scrollTrigger: {
      trigger: "#inicio",
      start: "top top",
      end: "bottom top",
      scrub: true,
    },
  });
  $(".art").onpointermove = (e) => {
    const r = e.currentTarget.getBoundingClientRect();
    gsap.to(".monitor", {
      rotationY: ((e.clientX - r.left) / r.width - 0.5) * 18,
      rotationX: ((e.clientY - r.top) / r.height - 0.5) * -14,
      overwrite: "auto",
    });
  };
  $(".art").onpointerleave = () =>
    gsap.to(".monitor", { rotationX: 0, rotationY: -7 });
}
function update() {
  const box = $("#experimente").getBoundingClientRect();
  state.progress = Math.max(
    0,
    Math.min(1, (-box.top + innerHeight * 0.4) / box.height),
  );
  set([2, 3, 0][Math.min(2, Math.floor(state.progress * 3))]);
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
    xPercent: -25,
    duration: 14,
    repeat: -1,
    ease: "none",
  });
  gsap.from("article", {
    y: 42,
    opacity: 0,
    stagger: 0.09,
    scrollTrigger: { trigger: ".grid", start: "top 92%" },
  });
  document.querySelectorAll(".number").forEach((e) =>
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

$(".demo").addEventListener("click", () =>
  $("#filme video")
    .play()
    .catch(() => {}),
);
