"""Generates the MSIX / Microsoft Store logo images for EPUB Dude from the same artwork as the .ico.

Usage: python make_store_assets.py <Assets folder> [<store listing folder>]
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_icon import render

def save(folder, name, data):
    with open(os.path.join(folder, name), "wb") as f:
        f.write(data)

def main(assets, listing=None):
    os.makedirs(assets, exist_ok=True)
    scales = [100, 200, 400]
    for sc in scales:
        k = sc / 100
        q = f"scale-{sc}"
        # Start menu tile 150x150: artwork ~66% of the tile
        s = round(150 * k); save(assets, f"Square150x150Logo.{q}.png", render(round(s * .66), 3, s, s))
        # Wide tile 310x150
        w, h = round(310 * k), round(150 * k); save(assets, f"Wide310x150Logo.{q}.png", render(round(h * .66), 3, w, h))
        # Taskbar / app list icon 44x44 (artwork fills the square; it has its own margin)
        s = round(44 * k); save(assets, f"Square44x44Logo.{q}.png", render(s, 4, s, s))
        # Package / Store logo 50x50
        s = round(50 * k); save(assets, f"StoreLogo.{q}.png", render(s, 4, s, s))
    # Exact-size taskbar icons (plated + unplated) so Windows never scales a blurry one
    for t in [16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256]:
        png = render(t, 6 if t <= 64 else 3)
        save(assets, f"Square44x44Logo.targetsize-{t}.png", png)
        save(assets, f"Square44x44Logo.targetsize-{t}_altform-unplated.png", png)
        save(assets, f"Square44x44Logo.targetsize-{t}_altform-lightunplated.png", png)
    print("assets ->", assets)
    if listing:
        os.makedirs(listing, exist_ok=True)
        save(listing, "store-logo-300.png", render(300, 3))
        save(listing, "store-logo-1080.png", render(1080, 2))
        print("listing logos ->", listing)

if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None)
