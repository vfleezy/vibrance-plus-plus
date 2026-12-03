<div align="center">

**Preview available in /assets/main.png**

<img src="assets/logo.png" width="110" alt="Vibrance Plus Plus Logo">

# Vibrance Plus Plus

A lightweight Windows Vibrance & Color Enhancement Utility

<br>

<a href="https://hiddenswap.com/pay/ukW86z25" target="_blank" rel="noopener">
<img src="https://hiddenswap.com/pay/ukW86z25/button.svg" alt="Support with Crypto" width="170" height="50">
</a>


</div>

> **Use at your own risk.** I am not responsible for game bans, account restrictions,
> errors, damage or any other consequences of using this software. By using Vibrance
> Plus Plus, you confirm that you accept this and that any ban or problem is your own
> responsibility — not mine.

A Windows app that sits on top of the desktop instead of inside your GPU driver.
One profile per game, five sliders, a display map, a glass menu in the tray.

> **Not affiliated** with NVIDIA, AMD, Intel or any other vendor. No driver is read, written or
> modified.


Windows 10 / 11 · .NET 8 · Lightweight · GPL-3.0

---

## What it does

- **Every game gets its own look.** Drop an `.exe` in, tune it, forget it. The profile follows the
  window you are actually looking at, and the desktop drops back to normal when you alt-tab away.
- **Five sliders, two per row, everything centred on 50.** Intensity, punch, lift, warmth and
  shade — plus one separate switch that unlocks the 200 % range. 50 always means *unchanged*.
- **Displays stay where they are.** *Manage* draws your screens at their real positions, so a
  monitor above or beside another lands exactly there. Click one to give it its own sliders,
  right-click for *Customize Only “name”* or *Disable Custom Vibrance*.
- **Your game process stays untouched.** No overlay, no hooks, no DLL inside the game. Windows
  composites the colour layer itself, so anti-cheat has nothing to find and nothing to ban.
- **The tray is home.** The X parks the app next to the clock.

## Install

Needs the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0).

```shell
git clone https://github.com/vfleezy/vibrance-plus-plus.git
cd vibrance-plus-plus
dotnet run --project src/VibrancePlusPlus/VibrancePlusPlus.csproj
```

Standalone build:

```shell
dotnet publish src/VibrancePlusPlus/VibrancePlusPlus.csproj -c Release -o publish
```

## Using it

Four tabs across the top, no controls in the title bar except minimise and close:

| Tab | What lives there |
|---|---|
| **Main** | Colour sliders for the picked profile on the left, the profile table on the right. Drop an `.exe` anywhere on the window, or press *New profile*. Click a row to open it. |
| **Manage** | Your displays drawn at their real positions. Click one to tune it, right-click for *Customize Only “name”* or *Disable Custom Vibrance*. |
| **Settings** | Output, dark or light, language, start-up behaviour, close-to-tray, and maintenance: settings folder and neutralise. |
| **About** | Free on GitHub, the source link, the community Discord, version. |

The master switch and the live status sit in the strip along the bottom.

## Under the hood

The app never talks to a graphics card. It asks Windows to multiply the screen through a 5×5 colour
matrix, rebuilds that matrix whenever a slider moves, and lets the desktop compositor do the actual
painting — which is why a GeForce, a Radeon and an Intel iGPU all get the same picture out of the
same numbers, and why no driver profile is read or written anywhere. A one-second timer watches
which window is in front; the profile whose executable matches it gets applied, a profile limited
to "only in front" beating one that runs for the whole session.

The colour transform itself is desktop-wide, so display rules ride on the pointer: the app asks
Windows which monitor the cursor is on and uses that display's recipe — its own sliders, the shared
desktop look, or nothing at all when the display is switched off.

## Limits

- **Exclusive fullscreen never sees the tint.** Those games draw outside the compositor. Borderless
  or windowed fullscreen fixes it.
- **Above 100 % bright detail clips** — that is exactly why 200 % is a separate switch and not a
  longer slider.
- **HDR screens** change the colour pipeline; the tint can look different or disappear.
- **Windows Colour Filters** (Settings → Accessibility) use the same API. Leave them off or the two
  fight over the screen.
- **The layer is screen-wide.** *Only in front* keeps it tied to the focused game, and *Manage*
  decides which display's recipe is live.

Kill the app and Windows drops the effect immediately. The screen cannot get stuck pink.

## Languages and themes

English, Deutsch and Français, switched in Settings without a restart. Packs are plain JSON: copy
`en.json` into `%AppData%\VibrancePlusPlus\Packs\` to add one, and missing keys fall back to
English. Both palettes are pink — one dark, one light — and the choice is remembered.

Settings live in `%AppData%\VibrancePlusPlus\config.json` as one compact JSON line.

## License

GNU General Public License v3.0 — the full text is in this repository (`LICENSE`) and at
[gnu.org/licenses/gpl-3.0](https://www.gnu.org/licenses/gpl-3.0.html).

**Permissions** commercial use · modification · distribution · patent use · private use
**Limitations** no liability · no warranty
**Conditions** keep notices · state changes · disclose source · same license

Forks stay open and notices stay in place.

## Credits

Built by **vFleezy** — [github.com/vfleezy](https://github.com/vfleezy).
Community: [guns.lol/vfleezy](https://guns.lol/vfleezy).

## Support

Found a bug or a glitch, or have an idea for a feature? Join the vFleezy Discord:

**[Join here](https://discord.gg/fxGwgqunmV)**

