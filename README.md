<p align="center">
  <img src="Images/blade-icon.png" alt="Blade" width="110" />
</p>

<h1 align="center">BLA:DE</h1>

<p align="center">
  A fast, clean Roblox bootstrapper built for <b>Blade Ball</b>.
</p>

<p align="center">
  <a href="https://github.com/Qpinned/Bla-de/releases/latest">
    <img src="https://img.shields.io/github/v/release/Qpinned/Bla-de?style=for-the-badge&color=7C5CFF&label=download" alt="Latest release" />
  </a>
  <a href="https://github.com/Qpinned/Bla-de/releases">
    <img src="https://img.shields.io/github/downloads/Qpinned/Bla-de/total?style=for-the-badge&color=3ED18A" alt="Downloads" />
  </a>
  <img src="https://img.shields.io/badge/windows-10%20%7C%2011-blue?style=for-the-badge" alt="Windows 10/11" />
  <img src="https://img.shields.io/badge/license-MIT-lightgrey?style=for-the-badge" alt="MIT" />
</p>

<p align="center">
  <a href="https://www.tiktok.com/@qpinned">TikTok</a> ·
  Discord <b>@qpinned</b>
</p>

<p align="center">
  <img src="Images/blade-dashboard.png" alt="Blade dashboard" width="820" />
</p>

---

## What is Blade?

Blade replaces the standard Roblox launcher. It keeps the things that actually
help in a fast game — predictable frame pacing, supported graphics controls,
and quick access to your settings — and leaves out the placebo.

- **Dashboard** — one big launch button, plus live status of what is really applied
- **Ten performance profiles** — built only from Roblox's current FastFlag allowlist
- **My Flags** — add and import your own FastFlags; Blade never overwrites them
- **FPS targets** — 60 through 240, plus Unlimited
- **Region tools** — a safe rejoin helper and a ping test across Roblox datacenters
- **Share codes** — post your entire setup as one code for other people to paste in
- **Repair** — clears stuck Roblox processes and cache when the game won't start
- **Six colourways** — the whole app recolours as one matching set
- **Auto-updates** — pulls new versions straight from this repo

## Install

1. Download **`Blade.exe`** from the [latest release](https://github.com/Qpinned/Bla-de/releases/latest).
2. Run it and click through the installer.
3. Launch Roblox as normal — Blade takes over from there.

Windows 10/11 (64-bit). Nothing else to install; the runtime is bundled.

> [!NOTE]
> Blade isn't code-signed, so Windows SmartScreen may warn you on first run.
> Click **More info → Run anyway**. This is normal for small independent apps.

## Screenshots

<p align="center">
  <img src="Images/blade-region.png" alt="Region page" width="760" />
</p>

## Honest notes

Two things a lot of bootstrappers are dishonest about:

**Region / ping.** Roblox picks your server region **server-side, from your IP**.
No FastFlag or config file can force it, and in Blade Ball a 1v1 duel server
takes the region of whichever player joins it first. Blade's region lock helps
with normal matchmaking by rejoining wrong-region servers — it cannot override a
duel you have already been teleported into. Anything claiming otherwise is
selling you a myth.

**FastFlags.** Since late 2025 Roblox only honours flags on its own allowlist and
silently ignores everything else. Blade's profiles only write allowlisted flags,
so what you set is what you get. You can still add any flag you want under
**My Flags** — it just may do nothing, and that's Roblox's call, not Blade's.

Blade also does **not** touch physics or network flags. Those desync replicated
objects, which in Blade Ball shows up as a laggy, teleporting ball.

## Building from source

```bash
git clone --recurse-submodules https://github.com/Qpinned/Bla-de.git
cd Blade
dotnet publish Qstrap/Qstrap.csproj -c Release -o publish
```

Requires the **.NET 10 SDK**. The output is a single self-contained `.exe`.

## Credits

Blade is a fork of [Voidstrap](https://github.com/voidstrap/Voidstrap), which is
based on [Fishstrap](https://github.com/fishstrap/fishstrap) and
[Bloxstrap](https://github.com/BloxstrapLabs/Bloxstrap). Huge thanks to those
projects and everyone who has contributed to them.

Licensed under the [MIT License](LICENSE). The upstream licenses
([Voidstrap](LICENSE.VOIDSTRAP), [Fishstrap](LICENSE.FISHSTRAP),
[Bloxstrap](LICENSE.BLOXSTRAP)) are included and continue to apply to the code
they cover.

Blade is not affiliated with Roblox Corporation.
