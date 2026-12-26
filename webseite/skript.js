// Ohne dieses Skript bleibt alles lesbar: Der Befehl lässt sich markieren.
const $ = id => document.getElementById(id);

const befehl = $('befehl'), kopieren = $('kopieren'), meldung = $('meldung');
kopieren.hidden = false;
kopieren.addEventListener('click', async () => {
  try {
    await navigator.clipboard.writeText(befehl.textContent);
    meldung.textContent = kopieren.dataset.kopiert;
  } catch {
    getSelection().selectAllChildren(befehl);
    meldung.textContent = kopieren.dataset.markiert;
  }
});
