const befehl = document.getElementById('befehl');
const knopf = document.getElementById('kopieren');
const meldung = document.getElementById('meldung');

knopf.hidden = false;
knopf.addEventListener('click', async () => {
  try {
    await navigator.clipboard.writeText(befehl.textContent);
    meldung.textContent = 'Kopiert. Füge den Befehl in PowerShell ein.';
  } catch {
    getSelection().selectAllChildren(befehl);
    meldung.textContent = 'Der Befehl ist markiert. Kopiere ihn mit Strg+C.';
  }
});
