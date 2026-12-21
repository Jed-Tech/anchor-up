(function () {
  var stage = document.getElementById("stage");
  var button = document.getElementById("replayBtn");
  var status = document.getElementById("diagramStatus");
  if (!stage || !button || !status) return;

  var placedText = "Client 1 was launched first, so it takes the first slot on Screen 1. Client 3 starts Screen 2. Order follows launch order.";
  var scatteredText = "Clients open wherever Windows puts them. In the app they stay there until you click. This button only replays the picture.";

  button.addEventListener("click", function () {
    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
      status.textContent = placedText;
      return;
    }
    stage.classList.add("scattered");
    status.textContent = scatteredText;
    button.disabled = true;
    window.setTimeout(function () {
      stage.classList.remove("scattered");
      status.textContent = placedText;
      button.disabled = false;
    }, 1100);
  });
})();
