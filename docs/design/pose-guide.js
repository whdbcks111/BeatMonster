"use strict";
(() => {
  const $ = id => document.getElementById(id);
  const actions = {
    Duel: ["거리 재기", 2, "뒷발을 축으로 씁니다. 앞발을 거뒀다가 다시 내딛는 동안 어깨와 검 끝이 한 장씩 늦게 움직입니다."],
    Brace: ["검 받치기", 2, "양발을 디딘 채 무릎을 굽힙니다. 두 손으로 검을 세웠다가 앞발에 체중을 싣습니다."],
    Step: ["내딛기", 1.12, "06에서 앞발이 닿고 11에서 뒷발이 따라옵니다. 물레방앗간의 두 박 간격으로 보여 줍니다. 바로 다음 박에 칠 때는 이보다 빨리 걷습니다."],
    Run: ["달리기", 2, "한 걸음에 한 박을 씁니다. 발이 닿은 동안 반대쪽 무릎이 먼저 나가고, 칼과 자유로운 팔이 엇갈립니다."],
    Idle: ["대기", 2, "달리기를 끈 구간의 호흡입니다. 발바닥과 눈높이를 기준으로 옷자락의 흔들림을 맞춰 보세요."],
    Draw: ["준비", .34, "홀수 번째 공격 직전의 네 장입니다. 어깨 위로 당긴 검이 Slash00에서 한 번에 탄을 만납니다."],
    Slash: ["내려베기", .69, "첫째와 셋째 공격입니다. 00과 01에서 충격을 받습니다. 앞발로 파고든 뒤 칼이 무릎 아래로 빠집니다."],
    Rise: ["올려베기", .69, "두 번째 공격입니다. 검 끝을 땅에 붙여 낮게 들어가고 02에서 접촉합니다. 뒷발로 밀면서 상체를 펴 주세요."],
    Cross: ["회전베기", .69, "네 번째 공격과 마무리입니다. 03에서 맞히고 검이 화면 앞으로 튀어나옵니다. 06과 07에서 짧고 두꺼워진 칼날을 살려 주세요."],
    Guard: ["튕기기", .67, "00과 01에서 양손을 모으고 02에서 받아냅니다. 무게를 앞 무릎으로 받은 뒤 밀어냅니다. 원래 파란 물결은 게임이 덧씌웁니다."],
    Hold: ["맞대기", .5, "반 박마다 검을 다시 밀어 올립니다. 손이 눌려도 양발과 칼날의 접점은 그대로 두세요."],
    Push: ["밀어내기", .45, "버티기 끝박에 팔과 앞다리를 같이 폅니다. 반격에 맞춰 체중과 칼이 위로 빠집니다."],
    Recoil: ["피격", .45, "맞은 순간 상체가 먼저 뒤로 가고, 다시 달릴 수 있게 무게중심을 되찾습니다."],
    Recover: ["깃발로 복귀", 0, "뒤로 밀릴 때는 양발을 들어 올리고, 09에서 무릎을 굽혀 착지합니다. 마지막 두 장에서 몸을 일으킵니다."]
  };
  const buttons = {}, imported = new Map();
  const base = "../../Assets/Resources/BeatArt/Poses/";
  let action = "Hold", current = 0, running = false, stamp = 0, playStart = 0;
  const size = () => motionFrames[action];
  const name = i => action + String(i).padStart(2, "0");
  const src = i => imported.get(name(i)) || base + name(i) + ".png";
  const bpm = () => Math.max(30, Math.min(300, Number($("bpm").value) || 120));
  const contact = {Rise:2, Cross:3, Guard:2};
  const span = () => {
    if (action === "Recover") return {before:0, after:640 * 12 / 9};
    const period = 60000 / bpm(), prep = Math.min(146, Math.max(85, period * .34));
    const guard = ["Guard", "Push"].includes(action);
    const after = Math.min(guard ? 255 : 265, Math.max(guard ? 175 : 170, period * (guard ? .67 : .69)));
    const ms = action === "Draw" ? prep : ["Idle","Run","Hold","Duel","Brace","Step"].includes(action) ?
      actions[action][1] * period : after;
    return {before:contact[action] ? prep : 0, after:ms};
  };
  const duration = () => span().before + span().after;
  function speed() {
    $("seconds").textContent = Math.round(duration()) + " ms";
    stamp = performance.now();
    playStart = current;
  }
  function pause() {
    running = false;
    $("play").textContent = "재생";
  }
  function paint(i) {
    current = (i + size()) % size();
    const stem = name(current);
    $("count").textContent = stem + ".png";
    $("index").textContent = (current + 1) + " / " + size();
    $("position").value = current;
    $("prev").hidden = $("next").hidden = !$("ghost").checked;
    $("prev").src = src((current + size() - 1) % size());
    $("next").src = src((current + 1) % size());
    $("pose").src = src(current);
    $("pose").alt = actions[action][0] + " " + (current + 1) + "번째 프레임";
    $("original").hidden = !imported.has(stem) || !$("under").checked;
    $("original").src = base + stem + ".png";
    $("png").href = base + stem + ".png";
    $("png").download = stem + ".png";
    $("axes").hidden = !$("guide").checked;
    for (const [j, el] of Array.from($("frames").children).entries()) {
      el.setAttribute("aria-pressed", String(j === current));
    }
  }
  function jump(i) { pause(); paint(i); }
  function choose(key, index = 0) {
    action = key;
    for (const [k, button] of Object.entries(buttons)) button.setAttribute("aria-pressed", String(k === key));
    $("name").textContent = key + "   /   " + size();
    $("title").textContent = actions[key][0];
    $("description").textContent = actions[key][2];
    $("psd").href = "../poses/" + action + ".psd";
    $("psd").download = action + ".psd";
    $("psd").textContent = key + ".psd";
    $("position").max = size() - 1;
    $("frames").replaceChildren();
    for (let i = 0; i < size(); i++) {
      const button = document.createElement("button"), image = new Image(), label = document.createElement("span");
      image.alt = name(i); image.src = src(i);
      const local = imported.has(name(i));
      const hit = i === (action === "Slash" ? 0 : contact[action]);
      label.textContent = String(i).padStart(2,"0") + (hit ? "  접촉" : "") + (local ? "  내 그림" : "");
      button.classList.toggle("local", local);
      button.append(image,label); button.onclick = () => jump(i); $("frames").append(button);
    }
    jump(index);
    speed();
  }
  function tick(now) {
    if (!running) return;
    const {before, after} = span(), pivot = contact[action] || 0;
    const start = playStart < pivot ? before * playStart / pivot :
      before + after * (playStart - pivot) / (size() - pivot);
    const t = (start + (now - stamp) * Number($("rate").value)) % (before + after);
    const i = Math.floor(t < before ? t / before * pivot : pivot + (t - before) / after * (size() - pivot));
    if (current !== i) paint(i);
    requestAnimationFrame(tick);
  }
  for (const [k, values] of Object.entries(actions)) {
    const b = document.createElement("button");
    b.textContent = values[0]; b.onclick = () => choose(k); b.id = "show" + k;
    $("modes").append(b); buttons[k] = b;
  }
  $("play").onclick = () => {
    if (running) return pause();
    running = true; speed(); $("play").textContent = "멈춤"; requestAnimationFrame(tick);
  };
  $("position").oninput = e => jump(+e.target.value);
  $("back").onclick = () => jump(current - 1);
  $("forward").onclick = () => jump(current + 1);
  $("rate").onchange = speed;
  $("bpm").onchange = () => { $("bpm").value = bpm(); speed(); };
  for (const id of ["ghost","guide","under"]) $(id).onchange = () => paint(current);
  $("paper").onchange = e => $("stage").className = "stage " + e.target.value;
  document.addEventListener("keydown", e => {
    if (e.target.matches("input,select") || e.altKey || e.ctrlKey || e.metaKey) return;
    if (e.code === "Space") { e.preventDefault(); if (!e.repeat) $("play").click(); }
    if (e.code === "ArrowLeft") { e.preventDefault(); jump(current - 1); }
    if (e.code === "ArrowRight") { e.preventDefault(); jump(current + 1); }
  });
  $("import").onclick = () => $("images").click();
  $("images").onchange = async e => {
    let skipped = 0, first;
    const files = Array.from(e.target.files);
    e.target.value = "";
    for (const file of files) {
      const parts = /^([a-zA-Z]+)(\d{2})\.png$/.exec(file.name);
      if (!parts || !Object.hasOwn(actions, parts[1]) || +parts[2] >= motionFrames[parts[1]]) { skipped++; continue; }
      const url = URL.createObjectURL(file), image = new Image();
      try {
        image.src = url; await image.decode();
        if (image.naturalWidth !== 768 || image.naturalHeight !== 640) throw Error();
      } catch { URL.revokeObjectURL(url); skipped++; continue; }
      const id = parts[1] + parts[2];
      if (imported.has(id)) URL.revokeObjectURL(imported.get(id));
      imported.set(id, url);
      first ??= [parts[1], +parts[2]];
    }
    if (first) choose(...first);
    $("reset").hidden = !imported.size;
    $("importStatus").textContent = "그림 " + imported.size + "장을 불러왔습니다." +
      (skipped ? " " + skipped + "장은 읽지 못했습니다. Hold00.png처럼 이름과 크기를 맞춰 주세요." : "");
  };
  $("reset").onclick = () => {
    for (const url of imported.values()) URL.revokeObjectURL(url);
    imported.clear(); $("reset").hidden = true;
    $("importStatus").textContent = "원래 러프로 돌아왔습니다.";
    choose(action,current);
  };
  choose(Object.hasOwn(actions,location.hash.slice(1)) ? location.hash.slice(1) : action);
})();
