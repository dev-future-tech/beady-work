// Tells the server which time zone this device is in, so purchases get the right local date.
(() => {
  const zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
  if (!zone) return;
  const value = "tz=" + encodeURIComponent(zone);
  if (document.cookie.split("; ").includes(value)) return;
  const first = !document.cookie.split("; ").some((c) => c.startsWith("tz="));
  document.cookie = value + "; path=/; max-age=31536000; samesite=lax";
  // Reload once so the page shows the right date. Never repeat a form submission.
  if (first && document.body.dataset.method === "GET" && document.cookie.includes(value)) location.reload();
})();
