# Store: everything for the Google Play listing

Put every Play Store file and text for Kite Tangle here. Lines marked **TODO** are yours to fill in.

| File / folder | What it is | Status |
|---|---|---|
| `listing.md` | App name, short and full description, category, contact details | Draft written, **TODO**: final name, check texts |
| `play-console-checklist.md` | Every Play Console step: app content, data safety, content rating, ads, closed test | Ready to follow |
| `privacy-policy.html` | Privacy policy page (AdMob ads, nothing else collected) | Draft, **TODO**: host it on zekoclub.com |
| `app-ads.txt` | Line AdMob checks on your website | **TODO**: confirm the publisher ID, host it on zekoclub.com |
| `play-icon-512.png` | 512 x 512 Play icon (made by `Tools/gen_icon.py`) | Done |
| `feature-graphic-1024x500.png` | Banner at the top of the listing | Done 2026-12-13: made by `python3 Tools/gen_feature_graphic.py ["Title"] ["Tagline"]` (1024 x 500 PNG, no transparency) |
| `screenshots/` | Phone screenshots, 2 to 8 | **TODO**: add the real ones (see `screenshots/README.md`) |

The game itself still uses Google's **test** ads. Before the production release, see "Ads" in `play-console-checklist.md`.
