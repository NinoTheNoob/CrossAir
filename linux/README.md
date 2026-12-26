# crossAir on Linux

Experimental X11 build for Debian and Arch Linux. Use a composited X11 desktop. The editor supports drawn crosshairs, transparent PNGs, animated GIFs, Library, manual Profiles, and CA1 share codes. Use **Show overlay** to toggle it.

## Install

Download the package or kit from [v1.OS](../releases/tag/v1.OS).

- Debian: run `sudo apt install ./crossair_1.1.0-1_all.deb`.
- Arch: extract `crossair-1.1.0-arch-kit.tar.gz` into an empty directory and run `makepkg -si`.

Launch with `crossair`. Wayland and global shortcuts are currently unsupported. Desktop installation and click-through still need verification on Linux.

## Build

Run `python3 linux/build-packages.py` from the repository root. Check share codes with `python3 linux/crossair.py --test`.
