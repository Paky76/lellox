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

## 2. Configura GitHub Pages

Il workflow `.github/workflows/pages.yml` pubblica automaticamente la cartella `site/` a ogni push sul ramo `main`.

1. Crea il repository su GitHub e carica il progetto (ramo `main`).
2. Nel repository apri **Settings → Pages → Build and deployment** e scegli **Source: GitHub Actions**.
3. Fai un push (o avvia il workflow "Deploy sito su GitHub Pages" da **Actions**).
4. Dopo qualche decina di secondi il sito è online su `https://<utente>.github.io/<repository>/`.

Se il tuo ramo si chiama `master`, cambia `branches: [main]` in `.github/workflows/pages.yml`.

**Alternativa senza GitHub Actions:** copia il contenuto di `site/` nella cartella `docs/` del repository e in **Settings → Pages** scegli `main` / `/docs`.

**Dominio personalizzato (facoltativo):** aggiungi un file `site/CNAME` contenente il dominio (es. `lellox.example.org`) e configura il DNS secondo le istruzioni di GitHub Pages.

## 3. Anteprima in locale

Apri `site/index.html` con doppio clic: il sito funziona anche da `file://`.

## 4. Aggiornare screenshot e contenuti

- Gli screenshot in `assets/screenshots/` sono catture dell'app a 1280×800 (`programmi.png`, `residui.png`, `pulizia.png`, `documentazione.png`).
- Testi di funzionalità, FAQ e privacy sono in `index.html`; lo stile è in `assets/style.css`.

## Licenza

Il contenuto di questa cartella fa parte del progetto Uninstaller Lellox ed è distribuito con licenza MIT (vedi `LICENSE` nella cartella principale).
