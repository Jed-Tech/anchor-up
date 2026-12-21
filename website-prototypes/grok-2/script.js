(function () {
  var stage = document.getElementById("stage");
  var replay = document.getElementById("replay");
  if (!stage || !replay) return;

  var wins = stage.querySelectorAll(".demo-win");
  var reduce = window.matchMedia("(prefers-reduced-motion: reduce)");
  var timer;

  // Four slots, fifth client stacks on the last slot.
  var slots = [
    { x: 3, y: 6 },
    { x: 51, y: 6 },
    { x: 3, y: 52 },
    { x: 51, y: 52 },
    { x: 62, y: 64 }
  ];

  var mess = [
    { x: 8, y: 10, r: -8 },
    { x: 28, y: 18, r: 7 },
    { x: 6, y: 42, r: -5 },
    { x: 38, y: 8, r: 10 },
    { x: 22, y: 48, r: -6 }
  ];

  function setWin(el, x, y, r) {
    el.style.transform =
      "translate(" + x + "%, " + y + "%) rotate(" + (r || 0) + "deg)";
  }

  function settled() {
    for (var i = 0; i < wins.length; i++) {
      var s = slots[i];
      setWin(wins[i], s.x, s.y, 0);
    }
  }

  function scattered() {
    for (var i = 0; i < wins.length; i++) {
      var m = mess[i];
      setWin(wins[i], m.x, m.y, m.r);
    }
  }

  function play() {
    window.clearTimeout(timer);
    scattered();
    if (reduce.matches) {
      settled();
      return;
    }
    // Jump, matching the app: windows do not slide.
    timer = window.setTimeout(settled, 700);
  }

  if (reduce.matches) {
    settled();
    replay.disabled = true;
    replay.hidden = true;
  } else {
    play();
  }

  replay.addEventListener("click", function () {
    play();
  });
})();
