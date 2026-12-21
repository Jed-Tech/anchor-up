(function () {
  var stage = document.getElementById("stage");
  var mon1 = document.getElementById("mon1");
  var mon2 = document.getElementById("mon2");
  if (!stage || !mon1 || !mon2) return;

  var wins = stage.querySelectorAll(".ewin");
  var reduce = window.matchMedia("(prefers-reduced-motion: reduce)");
  var timers = [];
  var phase = "arranged";
  var tile = 0.8;

  function clearTimers() {
    for (var i = 0; i < timers.length; i++) window.clearTimeout(timers[i]);
    timers = [];
  }

  function later(ms, fn) {
    timers.push(window.setTimeout(fn, ms));
  }

  function pct(rect, box) {
    return {
      left: ((rect.left - box.left) / box.width) * 100,
      top: ((rect.top - box.top) / box.height) * 100,
      width: (rect.width / box.width) * 100,
      height: (rect.height / box.height) * 100
    };
  }

  function place(el, left, top, width, height, z) {
    el.style.left = left + "%";
    el.style.top = top + "%";
    el.style.width = width + "%";
    el.style.height = height + "%";
    el.style.zIndex = String(z);
  }

  function work(el) {
    return pct(el.getBoundingClientRect(), stage.getBoundingClientRect());
  }

  function scatter() {
    var m1 = work(mon1);
    var i;
    var w1 = m1.width * (0.42 + Math.random() * 0.06);
    var h1 = m1.height * (0.44 + Math.random() * 0.1);
    var l1 = m1.left + m1.width * (0.04 + Math.random() * 0.08);
    var t1 = m1.top + m1.height * (0.08 + Math.random() * 0.1);
    place(wins[0], l1, t1, w1, h1, 1);

    var w2 = w1 + m1.width * 0.08;
    var h2 = h1 * (0.94 + Math.random() * 0.08);
    var overlap = m1.width * 0.07;
    var l2 = l1 + w1 - overlap;
    var t2 = t1 + m1.height * 0.05;
    if (l2 + w2 > m1.left + m1.width) l2 = m1.left + m1.width - w2;
    if (t2 + h2 > m1.top + m1.height) t2 = m1.top + m1.height - h2;
    place(wins[1], l2, t2, w2, h2, 4);

    for (i = 2; i < wins.length; i++) {
      var w = m1.width * (0.36 + Math.random() * 0.18);
      var h = m1.height * (0.34 + Math.random() * 0.18);
      var left = m1.left + Math.random() * Math.max(1, m1.width - w);
      var top = m1.top + Math.random() * Math.max(1, m1.height - h);
      place(wins[i], left, top, w, h, 1 + Math.floor(Math.random() * wins.length));
    }
  }

  function arranged() {
    var m1 = work(mon1);
    var m2 = work(mon2);
    var halfW = m1.width / 2;
    var w2 = m1.width * 0.54;
    var n = 4;
    var tw = m2.width * tile;
    var th = m2.height * tile;
    var stepX = n <= 1 ? 0 : (m2.width - tw) / (n - 1);
    var stepY = n <= 1 ? 0 : (m2.height - th) / (n - 1);
    var i;

    place(wins[0], m1.left, m1.top, halfW, m1.height, 1);
    place(wins[1], m1.left + m1.width - w2, m1.top, w2, m1.height, 2);

    for (i = 0; i < n; i++) {
      place(
        wins[i + 2],
        m2.left + i * stepX,
        m2.top + i * stepY,
        tw,
        th,
        i + 3
      );
    }
  }

  function loop() {
    clearTimers();
    if (reduce.matches) {
      stage.classList.remove("sliding");
      phase = "arranged";
      arranged();
      return;
    }

    stage.classList.remove("sliding");
    phase = "scatter";
    scatter();
    later(1100, function () {
      stage.classList.add("sliding");
      phase = "arranged";
      arranged();
      later(750 + 4500, loop);
    });
  }

  if (reduce.matches) {
    arranged();
  } else {
    loop();
  }

  window.addEventListener("resize", function () {
    if (phase === "arranged") arranged();
    else scatter();
  });

  if (typeof reduce.addEventListener === "function") {
    reduce.addEventListener("change", loop);
  }
})();
