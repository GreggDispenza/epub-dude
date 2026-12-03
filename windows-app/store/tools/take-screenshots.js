// Drives a running EPUB Dude (started with --remote-debugging-port=9333 and the sample book) and saves
// the Microsoft Store screenshots.  Usage: node take-screenshots.js <output folder>
const { execFileSync } = require('child_process');
const path = require('path');
const out = path.resolve(process.argv[2] || 'screenshots');
const sleep = ms => new Promise(r => setTimeout(r, ms));

(async () => {
  const pages = await (await fetch('http://127.0.0.1:9333/json')).json();
  const ws = new WebSocket(pages.find(p => p.type === 'page').webSocketDebuggerUrl);
  await new Promise(r => (ws.onopen = r));
  let id = 0; const pending = {};
  ws.onmessage = e => { const m = JSON.parse(e.data); if (pending[m.id]) { pending[m.id](m); delete pending[m.id]; } };
  const js = expr => new Promise(r => { const i = ++id; pending[i] = m => r(m.result?.result?.value); ws.send(JSON.stringify({ id: i, method: 'Runtime.evaluate', params: { expression: `(async()=>{${expr}})()`, awaitPromise: true } })); });
  const shot = name => console.log(execFileSync('powershell', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', path.join(__dirname, 'capture-window.ps1'), '-Out', path.join(out, name), ...(process.env.EPUBDUDE_PID ? ['-ProcessId', process.env.EPUBDUDE_PID] : [])]).toString().trim());

  // wait for the book passed on the command line
  for (let i = 0; i < 40 && !(await js('return !!epubReader.book')); i++) await sleep(250);
  const ch = t => `book.chapters.findIndex(c => c.title.includes(${JSON.stringify(t)}))`;

  // 1. two-page spread at the start of chapter one, contents panel open
  await js(`setStyle(pickStyle(DEFAULTS)); showPanel('toc'); setView('two'); setZoom('fit-page'); epubReader.goTo(book.starts[${ch('Last Ferry')}]);`);
  await sleep(1200); shot('02-two-page-view.png');

  // 2. search with highlighted matches
  await js(`setView('single'); openSearch('light', true);`);
  await sleep(2000); await js(`setResult(2)`); await sleep(900); shot('03-search.png');

  // 3. highlights with a note
  await js(`
    document.querySelector('#searchInput').value = ''; await runSearch('');
    const ci = ${ch('Rules')}; const t = chapterText(ci);
    const add = (s, color, note) => { const a = t.indexOf(s); if (a >= 0) bs().highlights.push({ id: 'h' + a, ci, start: a, end: a + s.length, color, text: s, note, created: Date.now() }); };
    bs().highlights = [];
    add('If the light goes out, do not go down. Wait.', 'yellow', 'The most important rule.');
    add('She learned which step creaked and which one rang.', 'green', '');
    add('She learned to read the sea from the top of the tower', 'pink', 'Lovely image');
    saveBS(); await locateHighlights(); renderHighlights(); showPanel('highlights'); setView('scroll');
    epubReader.goTo(bs().highlights[0].page); redecorateAll();`);
  await sleep(1500); shot('04-highlights.png');

  // 4. night reading style with page thumbnails
  await js(`document.querySelector('#searchInput').value = ''; runSearch('');
    setStyle(pickStyle({ ...settings, ...BUILTIN_PRESETS.find(p => p.name === 'Night').style })); showPanel('thumbs');`);
  await sleep(2500); await js(`epubReader.goTo(book.starts[${ch('Went Out')}]); updateThumbActive(true);`);
  await sleep(1500); shot('05-night-style.png');

  // 5. reading styles panel (Paper)
  await js(`setStyle(pickStyle({ ...settings, ...BUILTIN_PRESETS.find(p => p.name === 'Paper').style })); showPanel('toc'); setView('single');`);
  await sleep(2500); await js(`epubReader.goTo(book.starts[${ch('Morning')}]); document.querySelector('#btnText').click();`);
  await sleep(900); shot('06-reading-styles.png');

  // 6. home: continue reading, shelves, collections and library
  await js(`document.querySelector('#popText').hidden = true; setStyle(pickStyle(DEFAULTS));`);
  await sleep(1500);
  await js(`epubReader.goTo(book.starts[${ch('Went Out')}] + 1); await new Promise(r => setTimeout(r, 600));
    const c1 = newCollection('Favourites'), c2 = newCollection('Short stories'); newCollection('To read');
    toggleInCollection(c1.id, book.key, true); toggleInCollection(c2.id, book.key, true);
    epubReader.command('home');`);
  await sleep(4500); await js(`renderHome(); document.querySelector('#home').scrollTop = 0;`);
  await sleep(800); shot('01-home.png');

  ws.close();
})().catch(e => { console.error(e); process.exit(1); });
