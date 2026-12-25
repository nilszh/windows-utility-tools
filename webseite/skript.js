// Ohne dieses Skript bleibt alles lesbar: Der Befehl lässt sich markieren, die Bilder der Galerie sind normale Links.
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

// Galerie: vergrößertes Bild über der Seite. Auf schmalen Bildschirmen öffnet der Link das Bild selbst, dort lässt es sich mit zwei Fingern zoomen.
const gross = $('gross'), links = [...document.querySelectorAll('.galerie a')];
let hier = 0;
function zeige(i) {
  hier = (i + links.length) % links.length;
  $('grossbild').src = links[hier].href;
  const [name, text] = links[hier].closest('figure').querySelector('figcaption').childNodes;
  $('grosstext').textContent = name.textContent + ':' + text.textContent;
}
links.forEach((link, i) => link.addEventListener('click', e => {
  if (e.ctrlKey || e.shiftKey || e.metaKey || matchMedia('(max-width: 640px)').matches) return;
  e.preventDefault();
  zeige(i);
  gross.showModal();
}));
$('zurueck').addEventListener('click', () => zeige(hier - 1));
$('weiter').addEventListener('click', () => zeige(hier + 1));
$('schliessen').addEventListener('click', () => gross.close());
gross.addEventListener('click', e => { if (e.target === gross) gross.close(); });
gross.addEventListener('keydown', e => {
  if (e.key === 'ArrowLeft') zeige(hier - 1);
  if (e.key === 'ArrowRight') zeige(hier + 1);
});
gross.addEventListener('close', () => links[hier].focus());
