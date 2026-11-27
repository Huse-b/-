(() => {
  'use strict';
  const root = document.querySelector('[data-pet]');
  const left = root.querySelector('[data-hand="left"]');
  const right = root.querySelector('[data-hand="right"]');
  const face = root.querySelector('[data-face]');
  const status = document.querySelector('#pet-status');
  const bubble = document.querySelector('#speech');
  const effectsRoot = document.querySelector('#effects');
  const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');
  reducedMotion.addEventListener('change', event => { if (event.matches) effectsRoot.replaceChildren(); });
  const countEl = document.querySelector('#key-count');
  const speedEl = document.querySelector('#key-speed');
  const meter = document.querySelector('#speed-fill');
  const pauseButton = document.querySelector('#pause');
  const fxButton = document.querySelector('#fx-toggle');
  const soundButton = document.querySelector('#sound-toggle');
  const demoButton = document.querySelector('#demo');
  const lettersLeft = new Set('QWERTASDFGZXCVB12345'.split(''));
  const images = Object.fromEntries([...document.querySelectorAll('.pet-stage img[data-asset]')].map(el => [el.dataset.asset, el.src]));
  const stage = document.querySelector('.pet-stage');
  const galleryImage = document.querySelector('#pose-gallery-image');
  const galleryStatus = document.querySelector('#pose-mode-label');
  const galleryImages = Object.fromEntries([...document.querySelectorAll('.pet-stage img[data-gallery-asset]')].map(el => [el.dataset.galleryAsset, el.src]));
  const poseNames = {front:'正面',side:'侧面',back:'背面',singing:'唱歌','hd-front':'高清正面','hd-smile':'高清笑脸'};
  const poseButtons = [...document.querySelectorAll('[data-pose-choice]')];
  function selectPose(choice) {
    if (choice !== 'live' && !poseNames[choice]) return;
    const live = choice === 'live';
    if (!live) stopDemo();
    stage.dataset.galleryMode = choice;
    galleryImage.hidden = live;
    galleryImage.classList.toggle('high-resolution', !live && choice.startsWith('hd-'));
    galleryImage.alt = live ? '' : `${poseNames[choice]}角色参考图`;
    if (!live) galleryImage.src = galleryImages[choice];
    galleryStatus.textContent = live ? '实时陪伴 · 跟随键盘' : `${poseNames[choice]} · 参考姿势`;
    poseButtons.forEach(button => button.setAttribute('aria-pressed', String(button.dataset.poseChoice === choice)));
  }
  function returnLive() { if (stage.dataset.galleryMode !== 'live') selectPose('live'); }
  poseButtons.forEach(button => button.addEventListener('click', () => selectPose(button.dataset.poseChoice)));
  let paused = false, effects = true, sound = false, demo = false;
  let count = 0, times = [], lastInput = 0, faceUntil = 0;
  let demoId = 0, leftTimer = 0, rightTimer = 0, bubbleTimer = 0, blinkTimer = 0;
  let audio;
  const idleText = '慢慢来，小鲸一直都在。';

  function say(text, duration = 1800) {
    bubble.textContent = text;
    bubble.classList.add('visible');
    clearTimeout(bubbleTimer);
    bubbleTimer = setTimeout(() => bubble.classList.remove('visible'), duration);
  }
  function pose(hand) {
    const el = hand === 'left' ? left : right;
    if (hand === 'left') clearTimeout(leftTimer); else clearTimeout(rightTimer);
    el.dataset.down = 'true';
    el.src = images[`${hand}-down`];
    const timer = setTimeout(() => {
      el.dataset.down = 'false'; el.src = images[`${hand}-up`];
    }, 125);
    if (hand === 'left') leftTimer = timer; else rightTimer = timer;
  }
  function happy() {
    face.src = images.happy; face.dataset.expression = 'happy';
    faceUntil = performance.now() + 1250;
  }
  function water(large = false) {
    if (!effects || reducedMotion.matches) return;
    const num = large ? 8 : 2;
    for (let i = 0; i < num; i++) {
      if (effectsRoot.childElementCount >= 45) break;
      const b = document.createElement('i');
      b.className = 'bubble-particle';
      b.style.setProperty('--x', `${25 + Math.random() * 50}%`);
      b.style.setProperty('--dx', `${(Math.random() - .5) * 150}px`);
      b.style.setProperty('--s', `${large ? 7 + Math.random() * 13 : 5 + Math.random() * 8}px`);
      b.style.setProperty('--t', `${800 + Math.random() * 500}ms`);
      effectsRoot.append(b); b.addEventListener('animationend', () => b.remove(), {once:true});
      setTimeout(() => b.remove(), 1600);
    }
  }
  function clickSound(both) {
    if (!sound) return;
    try {
      audio = audio || new (window.AudioContext || window.webkitAudioContext)();
      if (audio.state === 'suspended') audio.resume().catch(() => {});
      const osc = audio.createOscillator(), gain = audio.createGain();
      osc.type = 'sine'; osc.frequency.setValueAtTime(both ? 710 : 520, audio.currentTime);
      osc.frequency.exponentialRampToValueAtTime(240, audio.currentTime + .045);
      gain.gain.setValueAtTime(.045, audio.currentTime);
      gain.gain.exponentialRampToValueAtTime(.001, audio.currentTime + .06);
      osc.connect(gain); gain.connect(audio.destination); osc.start(); osc.stop(audio.currentTime + .065);
      osc.onended = () => { osc.disconnect(); gain.disconnect(); };
    } catch (_) { /* Audio is optional; input animation continues. */ }
  }
  function react(code, fromDemo = false) {
    if (paused) return;
    const now = performance.now();
    const isEnter = code === 'Enter' || code === 'NumpadEnter';
    const isSpace = code === 'Space';
    const both = isEnter || isSpace;
    const letter = code.replace(/^(Key|Digit)/, '');
    if (both) {pose('left');pose('right');} else pose(lettersLeft.has(letter) ? 'left' : 'right');
    if (isEnter) {happy();say('这一行也完成啦！', 1500);}
    if (isSpace) {water(true);say('呼——冒个小泡泡。', 1100);}
    else if (count % 4 === 0 || isEnter) water(isEnter);
    if (isEnter) {
      root.classList.remove('celebrate'); void root.offsetWidth; root.classList.add('celebrate');
    }
    count++; countEl.textContent = count.toLocaleString('zh-CN');
    times.push(now); lastInput = now;
    root.dataset.state = isEnter ? 'happy' : 'typing';
    status.textContent = fromDemo ? '正在演示 · 双手跟随节奏' : '跟上啦 · 正在陪你敲键盘';
    clickSound(both);
  }
  function stopDemo() {
    demo = false; clearInterval(demoId); demoButton.setAttribute('aria-pressed', 'false');
    demoButton.textContent = '播放敲键盘演示';
  }
  window.addEventListener('keydown', ev => {
    if (ev.ctrlKey || ev.altKey || ev.metaKey || /^(Shift|Control|Alt|Meta|CapsLock|Escape|Tab)/.test(ev.code)) return;
    returnLive(); stopDemo(); react(ev.code || (ev.key === ' ' ? 'Space' : ev.key));
  });
  // A soft keyboard is useful for opening the preview on a phone, too.
  document.querySelectorAll('[data-key]').forEach(button => button.addEventListener('click', () => {
    returnLive(); stopDemo(); react(button.dataset.key);
  }));
  demoButton.addEventListener('click', () => {
    returnLive();
    if (demo) {stopDemo();return;}
    if (paused) pauseButton.click();
    demo = true; demoButton.setAttribute('aria-pressed','true'); demoButton.textContent = '停止演示';
    const seq = ['KeyD','KeyJ','KeyS','KeyK','KeyA','KeyL','Space','KeyW','KeyI','KeyE','KeyO','Enter'];
    let i = 0; react(seq[i++],true);
    demoId = setInterval(() => react(seq[i++ % seq.length], true), 230);
  });
  pauseButton.addEventListener('click', () => {
    paused = !paused; stopDemo();
    pauseButton.setAttribute('aria-pressed',String(paused));
    pauseButton.textContent = paused ? '继续陪伴' : '暂停跟随';
    root.dataset.state = paused ? 'paused' : 'idle';
    status.textContent = paused ? '休息一下 · 已暂停跟随' : '已经准备好 · 等你敲键盘';
    if (paused) {face.src=images.blink;face.dataset.expression='blink';say('休息一下也很好。');}
    else {face.src=images.face;face.dataset.expression='face';say('我回来啦！');lastInput=performance.now();}
  });
  fxButton.addEventListener('click', () => {
    effects = !effects; fxButton.setAttribute('aria-pressed',String(effects));
    if (!effects) effectsRoot.replaceChildren();
  });
  soundButton.addEventListener('click', () => {
    sound = !sound; soundButton.setAttribute('aria-pressed',String(sound));
    if (sound) clickSound(true);
  });
  document.querySelector('#pet-greet').addEventListener('click', () => {
    if (paused) return;
    happy();water(true);say('今天也一起，把灵感敲出来。',2200);
  });
  document.querySelectorAll('button[data-theme]').forEach(button => button.addEventListener('click', () => {
    const theme = button.dataset.theme;
    document.body.dataset.theme = theme;
    document.querySelectorAll('button[data-theme]').forEach(el => el.setAttribute('aria-pressed',String(el === button)));
  }));
  const sizeInput = document.querySelector('#pet-size');
  sizeInput.addEventListener('input', () => {
    root.style.setProperty('--pet-scale',Number(sizeInput.value)/100);
    document.querySelector('#size-label').textContent = `${sizeInput.value}%`;
  });
  document.querySelector('#clear').addEventListener('click', () => {
    count = 0; times = []; countEl.textContent = '0';
    document.querySelector('#typing-area').value = '';
  });
  function blink() {
    if (!paused && performance.now() >= faceUntil) {
      face.src = images.blink; face.dataset.expression = 'blink';
      setTimeout(() => {
        if (!paused && performance.now() >= faceUntil) {face.src = images.face;face.dataset.expression='face';}
      }, 145);
    }
    blinkTimer = setTimeout(blink, 2800 + Math.random()*2200);
  }
  blinkTimer = setTimeout(blink,3200);
  const tick = setInterval(() => {
    const now = performance.now();
    times = times.filter(t => now-t < 10000);
    const kpm = Math.round(times.length * 6);
    speedEl.textContent = kpm;
    meter.style.width = `${Math.min(kpm/360,1)*100}%`;
    if (!paused && now > faceUntil && face.dataset.expression === 'happy') {face.src = images.face;face.dataset.expression='face';}
    if (!paused && now-lastInput > 1600) {
      root.dataset.state = now-lastInput > 15000 ? 'sleepy' : 'idle';
      status.textContent = now-lastInput > 15000 ? '发了一会儿呆 · 也在等你' : '已经准备好 · 等你敲键盘';
    }
  }, 250);
  document.addEventListener('visibilitychange', () => { if (document.hidden) stopDemo(); });
  window.addEventListener('pagehide', () => {clearInterval(tick);clearInterval(demoId);clearTimeout(blinkTimer);if(audio) audio.close();});
  // Deliberately no storage, analytics, network, or reading of textarea contents.
  say(idleText, 3600);
})();
