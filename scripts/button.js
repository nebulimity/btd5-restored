document.getElementById("load-game-btn").addEventListener("click", function () {
  var container = document.getElementById("game-container");

  container.style.boxShadow = "none";
  container.style.backgroundImage = "none";
  container.style.borderRadius = "0px";

  container.innerHTML =
    '<iframe src="game/btd5-restored.html" width="800" height="600" style="border: 0" allow="fullscreen"></iframe>';

  var iframe = container.querySelector("iframe");
  iframe.addEventListener("load", function () {
    iframe.contentWindow.focus();
  });
});
