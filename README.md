<img src="brand/EPUB_Dude_Master_MaskSafe_1024.png" width="112" alt="EPUB Dude icon">

# EPUB Dude

**A page-based EPUB reader for Windows: it reads like a PDF viewer, and everything stays on your PC.**

Developed by **Ambrose Tong**.

![EPUB Dude showing a two-page spread with the table of contents](windows-app/store/screenshots/02-two-page-view.png)

Most EPUB readers show a book as one endless reflowing column. EPUB Dude lays the book out as real, numbered
pages that keep their shape when you zoom, the way Acrobat shows a PDF. It adds the tools you'd expect from a
desktop reader: thumbnails, search, bookmarks, highlights with notes, a library and reading styles.

## Download

**[⬇ Download the latest version for Windows](https://github.com/GreggDispenza/epub-dude/releases/latest)**: unzip it, open the
**EPUB Dude** folder and double-click **Install.cmd**. No administrator rights needed. Works on Windows 10 and 11.

If Windows shows "Windows protected your PC", click **More info → Run anyway** (the download isn't code-signed yet).
A Microsoft Store version is on its way.

## Features

**Reading**
- Real pages with page numbers; zooming never makes the text reflow
- Four views: single page, continuous scrolling, two-page spread, two-page scrolling
- Page thumbnails, a clickable table of contents, back navigation after following links
- Footnotes and endnotes pop up next to the text, so you never lose your place
- Fixed-layout (pre-paginated) EPUB 3 books, images and the book's own fonts

**Tools**
- Search the whole book, with every match highlighted, plus match case and whole words
- Bookmarks, and highlights in three colours with notes
- Export highlights, notes and bookmarks as Markdown, a web page or plain text
- Print, or save as PDF, all pages, the current page, a chapter or a page range, exactly as laid out
- Reopens every book on the page where you left off

**Library**
- Library built from folders you choose, with covers
- Shelves (Reading, Not started, Finished) and your own collections
- "Continue reading" card on the home screen

**Personal reading styles**
- Light, sepia and dark pages; font, size, line spacing, margins, justification and page size
- Built-in and saved style presets; a style can be saved for one book only

**A proper Windows app**
- Double-click `.epub` files to open them; listed in *Open with* and *Default apps*; drag and drop
- Native menu bar with full keyboard access (Alt, F10, access keys) and shortcuts familiar from PDF readers
- Light and dark app theme that follows Windows. On Windows 11 the title bar and menus match the app's colours
- One window: opening another book from Explorer reuses the running window
- Remembers window size and position, supports full screen, and stays sharp on high-DPI and mixed-DPI monitors
- No account, no ads, no tracking, no network access to books

<p>
  <img src="windows-app/store/screenshots/01-home.png" width="49%" alt="Home screen with continue reading, shelves and library">
  <img src="docs/images/dark-theme.png" width="49%" alt="Dark app theme with the contents panel">
</p>
<p>
  <img src="windows-app/store/screenshots/04-highlights.png" width="49%" alt="Highlights with notes">
  <img src="windows-app/store/screenshots/06-reading-styles.png" width="49%" alt="Reading styles panel">
</p>

## How it's built

EPUB Dude has two parts.

### 1. The reader engine: [`epub-reader.html`](epub-reader.html)
A single self-contained HTML/JavaScript file with no frameworks and no third-party code. It also runs in a
normal browser (`Open in browser.cmd`).

- **EPUB parsing from scratch.** It reads the ZIP container with the browser's `DecompressionStream`, then
  the OPF package (manifest and spine) and the navigation (EPUB 3 nav or the EPUB 2 NCX).
- **Pagination.** Each chapter is laid out in CSS multi-column layout at a fixed logical page size (for
  example 6 × 9 in). Zoom is a transform on the finished pages, so pages never reflow. An off-screen measurer,
  serialised by a promise mutex, counts pages and resolves link targets to page numbers.
- **Isolation and safety.** Every page is rendered in its own Shadow DOM with constructed stylesheets. The
  book's CSS is rewritten (`html`/`body` selectors, `@font-face`, `url()` mapped to blob URLs). Scripts,
  event-handler attributes, `javascript:` URLs and remote resources are removed.
- **Highlights.** Search results and annotations use the CSS Custom Highlight API. They are anchored by
  text offsets, so they survive any change of font, size or page layout.
- **Storage.** Reading data is kept in `localStorage` and IndexedDB on the user's own PC.

### 2. The Windows host: [`windows-app/src/Program.cs`](windows-app/src/Program.cs)
A C# WinForms application that hosts the engine in Microsoft Edge **WebView2**.

- **Two-way bridge.** JSON messages pass between the page and the native code (`PostWebMessageAsJson` /
  `WebMessageReceived`). Book files are streamed to the page through a virtual host, with no local web server.
- **Single instance.** A named mutex plus a named pipe; a second launch passes its file to the running window.
- **Windows integration.** File association and *Default apps* registration (`RegisteredApplications`),
  `SHAddToRecentDocs`, and a per-monitor-v2 DPI manifest.
- **Native theming.** A custom `ToolStripRenderer` draws the menus. DWM window attributes give a dark
  title bar, caption colours and Windows 11 rounded menus. The theme follows the Windows setting live
  (`UserPreferenceChanged`) and is passed to the page via WebView2's `PreferredColorScheme`.
- **Robust start-up.** It retries if a previous instance still holds the browser profile, shows a start-up
  message instead of an empty window, and writes a local crash log with a friendly error message.
- **Microsoft Store packaging.** An MSIX package (full-trust desktop app) with scaled tile assets and a
  resource index ([`windows-app/store`](windows-app/store)).

## Build and install

Requirements: Windows 10 or 11 and the WebView2 Runtime (included with Windows 11). The app is compiled
with the C# compiler that ships with Windows' .NET Framework 4.8, so no SDK or Visual Studio is needed.

```powershell
# build into windows-app\EPUB Dude\
powershell -ExecutionPolicy Bypass -File windows-app\src\build.ps1

# install for the current user (Start menu, desktop shortcut, .epub association, uninstall entry)
windows-app\EPUB Dude\Install.cmd
```

Uninstall it from *Settings → Apps → Installed apps*. Your reading data is kept in `%LOCALAPPDATA%\EpubDude`.

To build the Microsoft Store package, see [`windows-app/store/SUBMISSION-GUIDE.md`](windows-app/store/SUBMISSION-GUIDE.md).

## Project layout

| Path | What it is |
|---|---|
| `epub-reader.html` | The reader engine and user interface |
| `windows-app/src/` | Windows host (`Program.cs`), build, install and uninstall scripts, Store image generator |
| `windows-app/store/` | Microsoft Store package manifest, packaging script, listing text, screenshots, logos |
| `brand/` | The EPUB Dude icon: master artwork, Windows .ico, and an atlas of every Android / iPhone / Windows size |
| `samples/` | Original sample books for testing (written for this project, free of copyright issues) |
| `docs/` | Privacy policy (for GitHub Pages) and README images |

## Privacy

EPUB Dude collects nothing. Books, reading positions, bookmarks, highlights and settings never leave your
computer. See the [privacy policy](docs/privacy-policy.html).

## Author

**Ambrose Tong**: design and development.

## Licence

Released under the [MIT License](LICENSE). © 2026 Ambrose Tong.
