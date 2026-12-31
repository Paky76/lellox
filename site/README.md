# Sito web di Uninstaller Lellox

Sito statico (HTML + CSS + un piccolo script per l'anteprima degli screenshot), senza dipendenze esterne, cookie o tracciamenti. Pronto per GitHub Pages.

## Contenuto

```
site/
├─ index.html                 pagina unica: funzionalità, screenshot, download, donazioni, FAQ, privacy
├─ assets/
│  ├─ style.css               stile (tema chiaro/blu ispirato all'app)
│  ├─ app.js                  anteprima screenshot (lightbox)
│  ├─ favicon.svg             icona del sito
│  └─ screenshots/            screenshot dell'applicazione (PNG 1280×800)
└─ README.md                  questo file
```

## 1. Collegamenti configurati

- Repository: [Paky76/lellox](https://github.com/Paky76/lellox)
- Sito ufficiale: [paky76.github.io/lellox](https://paky76.github.io/lellox/)
- Download: [Release](https://github.com/Paky76/lellox/releases/latest)
- Donazioni: link PayPal ufficiale fornito dal proprietario, già configurato nel sito e nel README principale.

Non inserire mai nel sito chiavi segrete o token GitHub/PayPal.

## 2. Pubblicazione su GitHub Pages

Il sito è mantenuto nella cartella `site/` del ramo `main`. Il ramo `gh-pages` contiene una copia pubblicabile della cartella.

In **Settings → Pages**, seleziona **Deploy from a branch**, ramo `gh-pages`, cartella `/ (root)`.

Per aggiornare il sito dopo aver fatto commit delle modifiche a `site/`, da Git Bash o da una shell compatibile:

```sh
git fetch origin gh-pages
git push origin "$(git commit-tree HEAD:site -p origin/gh-pages -m 'Aggiorna sito')":refs/heads/gh-pages
```

Per automatizzare in futuro il deploy, copia il modello `deployment/pages.yml` in `.github/workflows/pages.yml`, usando credenziali autorizzate a modificare i workflow, e seleziona **GitHub Actions** in Settings → Pages.

**Dominio personalizzato (facoltativo):** configura il dominio nelle impostazioni Pages e nel DNS.

## 3. Anteprima in locale

Apri `site/index.html` con doppio clic: il sito funziona anche da `file://`.

## 4. Aggiornare screenshot e contenuti

- Gli screenshot in `assets/screenshots/` sono catture dell'app a 1280×800 (`programmi.png`, `residui.png`, `pulizia.png`, `documentazione.png`).
- Testi di funzionalità, FAQ e privacy sono in `index.html`; lo stile è in `assets/style.css`.

## Licenza

Il contenuto di questa cartella fa parte del progetto Uninstaller Lellox ed è distribuito con licenza MIT (vedi `LICENSE` nella cartella principale).
