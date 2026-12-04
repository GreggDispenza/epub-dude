# Publishing EPUB Dude to the Microsoft Store — step by step

Everything technical is prepared in this `store` folder. The steps below are the ones only you can do,
because they are tied to your identity and your Microsoft account.

## What's in this folder

| File | What it is |
|---|---|
| `EpubDude_1.5.5.0_x64.msix` | The Store package, built with your Partner Center identity — upload this |
| `identity.json` | Your app's Store identity from Partner Center (filled in) |
| `make_msix.ps1` | Rebuilds the package |
| `AppxManifest.template.xml` | Package manifest: name, logos, `.epub` file association, full-trust desktop app |
| `listing.md` | All the text for the Store page — copy and paste |
| `screenshots/` | Six 1584 × 992 screenshots, numbered in the order to upload |
| `listing/store-logo-*.png` | Store logos (300 px and 1080 px) |
| `../../docs/privacy-policy.html` | Privacy policy — needs to be online at a public address (step 5) |
| `package-assets/` | Tile and taskbar icons used inside the package |
| `../src/make_store_assets.ps1`, `make_sample_book.py`, `tools/` | Scripts that generated the above (logos come from the artwork in `/brand`) |

## 1. Create your developer account (free)

1. Go to **https://storedeveloper.microsoft.com** and choose **Get started** → **Individual**.
2. Sign in with your Microsoft account and verify your identity (Microsoft asks for ID; it can take a day or two).
3. Registration for individual developers is free in most countries. If the page asks for a fee, you
   entered through an older flow — go back to the link above.

## 2. Reserve the name

Partner Center → **Apps and games** → **New product** → **MSIX or PWA app** → reserve **EPUB Dude**.
If it's taken, try e.g. "EPUB Dude Reader" — then also change `DisplayName` in `AppxManifest.template.xml`.

## 3. Put your identity into the package

1. In Partner Center open the app → **Product management** → **Product identity**.
2. Copy these three values into `identity.json`:
   - `Package/Identity/Name` → `"Name"`
   - `Package/Identity/Publisher` → `"Publisher"` (starts with `CN=`)
   - `Package/Properties/PublisherDisplayName` → `"PublisherDisplayName"`
3. Rebuild the app and the package (PowerShell, in the `windows-app` folder):
   ```powershell
   powershell -ExecutionPolicy Bypass -File src\build.ps1
   powershell -ExecutionPolicy Bypass -File store\make_msix.ps1 -Tools "<folder with makeappx.exe>"
   ```
   `makeappx.exe` comes with the Windows SDK, or from the NuGet package `Microsoft.Windows.SDK.BuildTools`
   (`bin\<version>\x64`). You don't need to sign the package — the Store signs it for you.

## 4. Fill in the submission

**Pricing and availability:** Free · all markets · public.

**Properties:** Category **Books & reference**. Privacy policy URL: https://greggdispenza.github.io/epub-dude/privacy-policy.html
"Does this product access, collect, or transmit personal information?" → **No**.

**Age ratings:** answer the questionnaire — no violence, no user interaction, no purchases, no data
sharing → it should come out as 3+ / Everyone.

**Packages:** upload `EpubDude_1.5.5.0_x64.msix`. Device family: **Windows 10/11 Desktop**.

**Store listings → English:** paste from `listing.md` (description, short description, what's new,
features, search terms, copyright). Upload the six screenshots in order, and the 300 px / 1080 px logos.

**Submission options → restricted capabilities:** the package declares `runFullTrust`. When asked why,
write: *"EPUB Dude is a desktop (Win32) app packaged as MSIX. runFullTrust is required to run its
WinForms/WebView2 host process."* This is the normal answer for packaged desktop apps.

**Notes for certification (optional but helpful):** *"Open any .epub file (File → Open, or drag onto the
window). A sample book is not bundled; any DRM-free EPUB works, e.g. from Project Gutenberg."*

## 5. Put the privacy policy online

The Store needs a public web address for the privacy policy. It is already in the repository's `docs/` folder,
so once the project is on GitHub, enable **GitHub Pages** (Settings → Pages →
branch `main`, folder `/docs`). The address will look like
`https://<your-github-name>.github.io/epub-dude/privacy-policy.html`.
Its contact link points to the GitHub issues page.

## 6. Submit

Click **Submit for certification**. Certification usually takes 1–3 working days. If it fails, the report
lists the exact reason; send it to me and we fix it.

**Windows App Certification Kit:** version 1.5.5.0 passed locally on 4 December 2026 (overall PASS, 23 of 24
tests passed). The one flag is the optional "Blocked executables" test. It notes that the app can open web
links and Explorer windows, and it matches the word "cmd" in the app's internal names. That test is
informational and does not block certification.

## Before you submit — test the package yourself (recommended)

Windows only installs signed packages, so to try the MSIX on your own PC first:
1. Settings → System → **For developers** → turn on **Developer Mode**.
2. `make_msix.ps1` leaves the unpacked package in `store\layout`. Register it, in PowerShell:
   ```powershell
   Add-AppxPackage -Register "<path>\store\layout\AppxManifest.xml"
   ```
3. EPUB Dude (Store version) appears in Start. Remove it again with
   `Get-AppxPackage *EPUBDude* | Remove-AppxPackage`.

## Updates later

Raise the version in `identity.json` (e.g. `1.3.1.0`), in `src\Program.cs` and `src\install.ps1`,
rebuild both, and create a new submission with the new `.msix`.
