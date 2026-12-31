"use strict";

const $ = id => document.getElementById(id);
const movie = $("movie"), old = $("old"), slider = $("seek");
const fps = 60, firstBeat = 64, framesPerBeat = 20, lastFrame = Number(slider.max);
const currentFrame = () => Math.min(lastFrame, Math.floor(movie.currentTime * fps + 0.001));
let requestId = 0;
let earlier = false;

function selectTrack(useOriginal) {
  earlier = useOriginal && !$("original").disabled;
  movie.muted = earlier;
  old.muted = !earlier;
  $("stripe").classList.toggle("top", earlier);
  $("stripe").hidden = false;
  $("original").setAttribute("aria-pressed", String(earlier));
  $("revised").setAttribute("aria-pressed", String(!earlier));
}

function useDefaultSound() {
  $("original").disabled = true;
  selectTrack(false);
  $("note").textContent = "원본 소리를 열지 못했습니다. 영상 파일의 두 번째 오디오 트랙을 이용해 주세요.";
}

function showFrame() {
  const frame = currentFrame();
  slider.value = String(frame);
  const caption = (firstBeat + frame / framesPerBeat).toFixed(2) + "박";
  $("readout").textContent = caption;
  slider.setAttribute("aria-valuetext", caption);
}

// 위쪽 소리는 MP4의 두 번째 스트림을 그대로 분리했다. 영상의 시간을 두 소리의 기준으로 쓴다.
function syncSound(force = false) {
  if ($("original").disabled || !old.readyState || movie.ended) return;
  if (force || (!old.seeking && Math.abs(old.currentTime - movie.currentTime) > 0.046)) {
    old.currentTime = movie.currentTime;
  }
}

function update() {
  showFrame();
  if (!movie.paused) {
    syncSound();
    requestId = requestAnimationFrame(update);
  }
}

function pause() {
  movie.pause();
  old.pause();
  cancelAnimationFrame(requestId);
  $("toggle").textContent = "재생";
  showFrame();
}

function inspect(frame) {
  if (!movie.readyState) return;
  pause();
  const safe = Math.max(0, Math.min(lastFrame, frame));
  movie.currentTime = (safe + 0.2) / fps;
  syncSound(true);
  showFrame();
}

function play() {
  if ($("toggle").disabled) return;
  if (movie.ended || currentFrame() === lastFrame) movie.currentTime = 0;
  syncSound(true);
  movie.play().catch(error => {
    if (error.name === "AbortError") return;
    pause();
    $("note").textContent = "브라우저에서 영상이 열리지 않습니다. 아래 영상 파일을 이용해 주세요.";
  });
  if (!$("original").disabled) old.play().catch(error => {
    if (error.name !== "AbortError") useDefaultSound();
  });
}

function toggle() {
  if (movie.paused) play();
  else pause();
}

movie.onplay = () => {
  if (movie.paused) return;
  $("toggle").textContent = "정지";
  cancelAnimationFrame(requestId);
  update();
};
movie.onpause = () => {
  if (movie.paused) pause();
};
movie.onended = () => { if ($("loop").checked) play(); };
movie.onseeked = () => { syncSound(); showFrame(); };
movie.onloadeddata = () => { $("toggle").disabled = false; showFrame(); };
movie.onerror = () => {
  pause();
  $("toggle").disabled = true;
  $("note").textContent = "녹화 파일을 확인해 주세요. 저장소의 docs 폴더 전체가 필요합니다.";
};
old.onerror = useDefaultSound;
movie.controls = false;
movie.onclick = $("toggle").onclick = toggle;
$("original").onclick = () => selectTrack(true);
$("revised").onclick = () => selectTrack(false);
$("speed").onchange = event => {
  movie.playbackRate = old.playbackRate = Number(event.target.value);
  syncSound();
};
slider.oninput = () => inspect(Number(slider.value));
for (const button of document.querySelectorAll("[data-beat]")) {
  button.onclick = () => inspect((Number(button.dataset.beat) - firstBeat) * framesPerBeat);
}
document.addEventListener("keydown", event => {
  if (event.altKey || event.ctrlKey || event.metaKey || event.target.matches("select")) return;
  switch (event.code) {
    case "Space":
      if (event.target === $("loop")) return;
      if (!event.repeat) toggle();
      break;
    case "Digit1": selectTrack(true); break;
    case "Digit2": selectTrack(false); break;
    case "Comma": inspect(currentFrame() - 1); break;
    case "Period": inspect(currentFrame() + 1); break;
    default: return;
  }
  event.preventDefault();
});

selectTrack(false);
if (movie.readyState >= 2) movie.onloadeddata();
if (old.error) useDefaultSound();
if (movie.error) movie.onerror();
