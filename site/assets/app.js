// Uninstaller Lellox - sito ufficiale
// Unico script: anteprima degli screenshot (lightbox) con l'elemento <dialog>.
(function () {
  "use strict";

  var dialog = document.getElementById("lightbox");
  if (!dialog || typeof dialog.showModal !== "function") return;

  var image = document.getElementById("lightbox-img");
  var caption = document.getElementById("lightbox-caption");
  var closeButton = dialog.querySelector(".lightbox-close");
  var triggers = document.querySelectorAll("[data-lightbox]");
  var i;

  for (i = 0; i < triggers.length; i++) {
    triggers[i].addEventListener("click", function () {
      var source = this.querySelector("img");
      if (!source) return;
      image.src = source.currentSrc || source.src;
      image.alt = source.alt || "";
      caption.textContent = this.getAttribute("data-caption") || source.alt || "";
      dialog.showModal();
    });
  }

  closeButton.addEventListener("click", function () {
    dialog.close();
  });

  // Clic sullo sfondo scuro: chiude l'anteprima.
  dialog.addEventListener("click", function (event) {
    if (event.target === dialog) dialog.close();
  });

  dialog.addEventListener("close", function () {
    image.removeAttribute("src");
    image.alt = "";
  });
})();
