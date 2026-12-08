# Hover Drone Desktop Pet

An open-source, interactive, always-on-top Windows desktop pet powered by a **60-FPS articulated vector rig** in native C# WPF — zero external dependencies, zero NuGet packages, and compiles in seconds using the built-in Windows .NET compiler.

<p align="center">
  <img src="docs/animations/showcase.svg" alt="Hover Drone animations: Wave, Happy, and Laser Scan" width="600" />
</p>
<p align="center">
  <img src="docs/animations/actions.svg" alt="Hover Drone animations: Speed Dash and Dock & Recharge" width="440" />
</p>

Licensed under the **MIT License** — fork it, reskin the avatar, add your own behaviors, and make it yours!

---

## Features

- **60-FPS Articulated Vector Rig** (`src/DroneRenderer.cs`):
  - Beveled yellow industrial chassis, metallic visor, independent hydraulic rotor arms, spinning turbine blades, volumetric layered thruster flames, and a spring-physics flexible antenna with a mood-reactive LED tip.
  - Razor-sharp anti-aliased rendering at any size (Small / Medium / Large / HiDPI).
- **Live Cursor Eye-Tracking & Natural Blinking**: The optical lens smoothly tracks your mouse cursor across the screen and blinks naturally.
- **Interactive Physics & Emotions** (`src/Program.cs`):
  - **Left-click / rub cursor**: Pet the drone for a happy bounce, `^^` eyes, golden sparkles, and a synthesized retro chirp.
  - **Double-click**: Wave hello or perform a 360° victory spin.
  - **Drag, shake & throw**: Dangling arms while carried, dizzy spiral eyes when shaken, and bounce/crash/smoke/spark recovery when flung hard.
  - **Autonomous AI & Battery**: Patrols with smooth velocity-driven banking, performs speed dashes, sweeps a translucent cyan scanning laser, takes naps, and automatically lands on a retractable charging dock when battery gets low.
- **Built-In Retro Synth Sound Effects** (`src/SoundEffects.cs`): Procedural in-memory PCM WAV beeps and chirps (muteable anytime).

---

## Quick Start (Build & Run on Windows)

No Visual Studio, Python, or Node.js required — only built-in Windows PowerShell & .NET Framework 4.x:

```powershell
git clone https://github.com/zainrehman/hover-drone-pet.git
cd hover-drone-pet
.\build.ps1
.\HoverDronePet.exe
```

### Controls
- **Left-click / Rub mouse**: Pet the drone
- **Double-click**: Wave or Victory Spin
- **Drag & Throw**: Pick up, shake to make dizzy, or fling across the screen
- **Right-click**: Open the pet menu (trigger actions, toggle **Follow Cursor**, **Always on Top**, **Sound Effects**, change **Size**, or **Exit**)
- **System Tray Icon**: Double-click to summon to center, or right-click for quick actions

---

## How to Change the Avatar

All visuals live in a single, well-organized file: **`src/DroneRenderer.cs`**. After any edit, just run `.\build.ps1` and launch `HoverDronePet.exe`!

### 1. Recolor the Drone (Paint Job / Theme)
At the top of `src/DroneRenderer.cs`, edit the cached colors and gradients:
- **Body paint**: `ChassisGrad` (default yellow-gold) — change the `GradientStop` RGB values to make a stealth black, cyber-cyan, cherry-red, or pastel drone.
- **Rotor rings**: `RotorRingGrad`
- **Eye lens color**: `RedEyeGrad` (normal) and `CyanEyeGrad` (scanning)
- **Armor outline & metal trim**: `OutlineBrush`, `DarkMetal`, `MidMetal`, `LightMetal`

### 2. Redesign Shapes, Parts, or Expressions
`DroneRigView.OnRender` draws the character in a clean `200 × 200` coordinate space centered at `(0, 0)`. Each part has its own method you can freely reshape or replace:
- `DrawChassis(dc)` — main body silhouette, bolts, hatches, specular highlights
- `DrawFaceVisor(dc)` — visor frame, cursor-tracking eye, `^^` happy eyes, sleeping line, dizzy spiral
- `DrawRotorArm(dc, ...)` — articulated arms, turbine rings, spinning blades
- `DrawThrusterFlame(dc, ...)` — layered thruster fire colors and shape
- `DrawAntenna(dc)` — flexible spring antenna and blinking LED
- `DrawChargingDock(dc)` — retractable dock pad and battery bars
- `DrawScanBeam(dc)` — holographic laser beam

### 3. Swap in Your Own PNG / Sprite Avatar Instead
Prefer using your own PNG sprites or pixel art?
1. Add an `Image` control (or `dc.DrawImage(bitmapImage, new Rect(-75, -75, 150, 150))` inside `DroneRigView.OnRender`).
2. Load transparent PNGs using `BitmapImage` and choose which PNG to draw based on `_s.State` (`PetState.Idle`, `PetState.Happy`, `PetState.Wave`, `PetState.Sleeping`, etc.).
3. Keep all the existing physics (`_s.BobY`, `_s.BodyTilt`, `_s.SquashX`, `_s.SquashY`) and particle VFX (`EmitAmbientParticles`) automatically!

---

## How to Customize Behavior & Features

- **Add new actions or states**:
  1. Add a value to `enum PetState` in `src/Program.cs`.
  2. Handle its motion in `OnTick(...)` and add a menu item in `OnMouseRightUp(...)`.
  3. Add custom visuals for it in `src/DroneRenderer.cs`.
- **Tune physics & personality**:
  - Edit flight speed, gravity, bounce elasticity, battery drain rate, and autonomous state probabilities in `OnTick` and `ChooseNextAutonomousState` inside `src/Program.cs`.
- **Customize sounds**:
  - Edit frequencies and note durations in `src/SoundEffects.cs` (e.g., `PlayHappy()`, `PlayWave()`, `PlayAlert()`).

---

## Project Structure

```text
hover-drone-pet/
├── build.ps1              # Compiles C# sources into HoverDronePet.exe
├── LICENSE                # MIT License
├── README.md              # Documentation & customization guide
└── src/
    ├── DroneRenderer.cs   # 60-FPS articulated vector rig & expressions
    ├── Program.cs         # Transparent WPF window, AI brain, physics, particles, tray icon
    └── SoundEffects.cs    # Procedural retro robot WAV sound synthesizer
```

---

## License

This project is open-source under the [MIT License](LICENSE). You are free to use, modify, redistribute, and build upon it for personal or commercial projects.
