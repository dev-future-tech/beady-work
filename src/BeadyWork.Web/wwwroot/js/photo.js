// Stops an oversized photo before it is uploaded, so nothing typed is lost.
(() => {
  for (const input of document.querySelectorAll("input[type=file][data-max-bytes]")) {
    input.addEventListener("change", () => {
      const tooLarge = input.files[0] && input.files[0].size > Number(input.dataset.maxBytes);
      input.setCustomValidity(tooLarge ? "The photo must be 10 MB or smaller." : "");
      input.reportValidity();
    });
  }
})();
