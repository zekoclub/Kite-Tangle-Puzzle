# Phone screenshots

Put 2 to 8 portrait screenshots here (PNG or JPG). Play's rules: each side 320 to 3840 px, and the long side at most **twice** the short side.

- Your Galaxy A16 takes 1080 x 2340, which is a little too tall (2340 > 2 x 1080). Crop it to 1080 x 2160 or 1080 x 1920, or ask Claude to crop them.
- Take them over adb while the phone is connected:

      adb exec-out screencap -p > Store/screenshots/1-home.png

- Good picks: the home screen, a tangled level on a day sky, a hint pulsing, a night level, the "Bo Kata!" win screen.

**Current set (2026-12-13), upload these 8 in this order:** `1-home`, `2-level8-dusk`, `3-win`, `4-level13-night`, `5-lock-level`, `6-ice`, `7-double-string`, `8-skins`. All 1080 x 1920 PNG from the 1.3 code, with no ads, taken by the desktop screenshot tour on a virtual 1200x2000 screen (see `projects-docs/kite-tangle/02-local-setup.md`). The old `draft-*.png` files (540 x 923, October) were deleted.
