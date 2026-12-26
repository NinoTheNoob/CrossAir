# crossAir

crossAir is a Windows desktop app for creating and displaying customizable crosshair overlays. Build a shape from scratch, import a transparent PNG or animated GIF, and save setups for different games.

## Download and start

1. Open [Releases](../../releases) and choose **crossAir-v1.00-Setup.exe** for a per-user installation with a Start menu shortcut, or **crossAir-v1.00.zip** for portable use.
2. For the ZIP, extract the full archive and open **crossAir.exe**. Keep **MintPulse.gif** alongside it.
3. Click **Show overlay** or press **Ctrl+Shift+X**. You can change the shortcut and select a monitor in **Settings**.

![Home with the current crosshair and recent Library saves](layout0.png)

## Create a crosshair

**Customize** controls arm length, gap, thickness, center dot, outline and color. Start with **Classic**, **Dot** or **Compact**. Use **Import PNG / GIF** for your own image or **Try GIF** to preview the included Mint Pulse animation.

![Customize with the live preview, shape sliders and import controls](layout2.png)

**Advanced** adds a color picker, HEX input, opacity, rotation and glow. The preview background menu helps you check contrast without changing the overlay. **Shape +** opens circles, squares, T shapes, separate arm lengths, rainbow color, GIF speed and X/Y offsets. Use **Undo**, **Redo** or **Random** at the top.

![Advanced color, opacity, rotation and glow controls](layout3.png)

![Shape panel with per-arm lengths, GIF speed and position offsets](layout6.png)

## Save and switch designs

**Save to Library** keeps a named copy. In **Library**, use search, sorting, favorites and grid view to find designs. **Collection** loads built-in presets. **More** offers rename, duplicate and share codes. Image share codes include the original image bytes.

![Library in grid view with search, favorites and actions](layout8.png)

**Profiles** saves your current design, effects and preview background under a game or setup name. Select **Switch** to load it manually, or **Update** to save your current setup over it. Profiles and Library saves keep independent copies.

![Profiles with Switch, Update and Delete controls](layout4.png)

## Settings and compatibility

Settings controls the overlay shortcut, monitor, animation FPS, appearance, Windows startup and tray behavior. Your data lives in the crossAir folder under your local Windows application data. Uninstalling keeps that data.

![Settings with shortcut, display, FPS and appearance controls](layout5.png)

Game compatibility varies. If the overlay is hidden in exclusive fullscreen, try borderless or windowed mode where overlays are allowed.

## Build from source

On 64-bit Windows with the .NET Framework compiler available, run these commands from PowerShell.

```powershell

.\build.cmd
.\crossAir.exe --test | Out-Null
.\build-setup.cmd
```

The app build produces **crossAir.exe**. The second build embeds the app, sample GIF and quick-start guide in **crossAir-v1.00-Setup.exe**.

