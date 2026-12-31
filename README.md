<p align="center">
  <img src="res/Icon.png" alt="SuperRombadil" width="128" />
</p>

<h1 align="center">SuperRombadil</h1>

<p align="center">
  <a href="https://github.com/samuelmasse/SuperRombadil/actions/workflows/ci.yml"><img src="https://github.com/samuelmasse/SuperRombadil/actions/workflows/ci.yml/badge.svg" alt="CI" /></a>
  <img src="https://img.shields.io/badge/.NET-11-512BD4" alt=".NET 11" />
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-blue" alt="MIT License" /></a>
</p>

SuperRombadil is a C# / .NET 11 Super Nintendo Entertainment System (SNES) emulator built on [AlvorKit](https://github.com/samuelmasse/AlvorKit) and Vulkan 1.3 across Windows, macOS, and Linux, serving as the 16-bit companion to [Rombadil](https://github.com/samuelmasse/Rombadil).

It implements the 65C816 CPU, scanline PPU (Modes 0 through 7, HDMA, color math, pseudo-hi-res, interlace, mosaic, dual window masking), Sony SPC700 + 8-voice S-DSP audio, and 8 enhancement chip families inside a controller-first Vulkan 1.3 couch UI. Emulation hot paths allocate `0 B/op` per frame across all synthetic and commercial ROM benchmarks, running commercial titles at `240` to `766 frame/s` (`4x` to `12.7x` real-time).

This repository contains no commercial ROMs or proprietary coprocessor firmware. Supply your own legally owned `.sfc`, `.smc`, or `.zip` images, plus NEC uPD77C25 firmware files (`dsp1.rom`, `dsp1b.rom`, `dsp2.rom`, `dsp4.rom`) placed alongside ROMs that require them.

| Super Mario World (`LoROM`, Mode 1 + HDMA)       | A Link to the Past (Mode 1 color-math rain)       |
| :----------------------------------------------- | :------------------------------------------------ |
| ![Super Mario World](docs/images/game-smw.png)   | ![A Link to the Past](docs/images/game-alttp.png) |
| **Donkey Kong Country (`HiROM`, DMA + BRR)**     | **Chrono Trigger (`HiROM`, clouds + SPC700)**     |
| ![Donkey Kong Country](docs/images/game-dkc.png) | ![Chrono Trigger](docs/images/game-chrono.png)    |

https://github.com/user-attachments/assets/75bd0306-54b9-4790-a12e-282cd61ad8d0

_60 fps capture with live 32 kHz SPC700 / S-DSP stereo audio: Super Mario World (`LoROM`), Super Mario Kart (`HiROM` 2P split-screen Mode 7 + `DSP-1B`), Star Fox (`Super FX` 3D), Kirby Super Star (`SA-1`), and Mega Man X2 (`CX4`)._

## Enhancement chip coprocessors

SuperRombadil auto-detects `LoROM`, `HiROM`, `ExHiROM`, `FastROM`, SMC 512-byte headers, battery SRAM, and enhancement chips directly from the cartridge header.

| Coprocessor       | Implementation                                            | Example titles                                 | External firmware |
| :---------------- | :-------------------------------------------------------- | :--------------------------------------------- | :---------------- |
| **Super FX / 2**  | GSU RISC core, 16-byte cache, pixel plot buffer, `RPIX`   | Star Fox, Yoshi's Island                       | None              |
| **SA-1**          | 10.74 MHz secondary 65C816, I-RAM, BW-RAM, char/math DMA  | Super Mario RPG, Kirby Super Star, Kirby's DL3 | None              |
| **DSP-1/1B/2/4**  | NEC uPD77C25 DSP core with host DR/SR handshake           | Super Mario Kart, Pilotwings, Dungeon Master   | `dsp*.rom`        |
| **Capcom CX4**    | Vector/math instruction set, DMA, wireframe & transform   | Mega Man X2, Mega Man X3                       | None              |
| **S-DD1**         | Bank switching + real-time Golomb-Rice decompression      | Star Ocean, Street Fighter Alpha 2             | None              |
| **SPC7110 + RTC** | 3-mode DCU decompressor, signed ALU, Epson RTC-4513 clock | Tengai Makyou Zero                             | None              |
| **OBC-1**         | OAM sprite table remapping and bit manipulation           | Metal Combat: Falcon's Revenge                 | None              |

| Star Fox (`Super FX` 3D polygons)                          | Yoshi's Island (`Super FX 2`)                                     | Super Mario Kart (`DSP-1B` + 2P Mode 7)                         |
| :--------------------------------------------------------- | :---------------------------------------------------------------- | :-------------------------------------------------------------- |
| ![Star Fox Super FX](docs/images/chip-superfx-starfox.png) | ![Yoshi's Island Super FX 2](docs/images/chip-superfx2-yoshi.png) | ![Super Mario Kart DSP-1B](docs/images/chip-dsp1-smk.png)       |
| **Kirby Super Star (`SA-1` dual 65C816)**                  | **Mega Man X2 (`Capcom CX4`)**                                    | **Street Fighter Alpha 2 (`S-DD1`)**                            |
| ![Kirby Super Star SA-1](docs/images/chip-sa1-kirby.png)   | ![Mega Man X2 CX4](docs/images/chip-cx4-mmx2.png)                 | ![Street Fighter Alpha 2 S-DD1](docs/images/chip-sdd1-sfa2.png) |

## Couch UI and desktop features

Built on `AlvorKit.UI.Blend` and Vulkan 1.3 with a 10-foot keyboard-and-gamepad interface (Super Crimson & Midnight Cobalt theme):

- **Home Library & Sources:** Browse multiple ROM directories and subfolders with a controller, open the native OS picker, or drag-and-drop folders, `.sfc`, `.smc`, and `.zip` files directly onto the window.
- **Hold-to-Open Control Bridge:** Hold `LT` anytime during gameplay to pause, display the live shortcut overlay (`Quick Save`, `Quick Load`, `Fast-Forward`, `Speed`, `Volume`, `Mute`, `Fullscreen`, `Perf Overlay`), and release `LT` to resume.
- **Save States & Battery SRAM:** 5 save-state slots per ROM (`SRBS` binary format stamped with both ROM SHA-256 and payload SHA-256 integrity checks) covering CPU, Bus, PPU, APU/SPC700, and all coprocessor state, plus automatic `.sav` persistence.
- **Audio, Video & Display:** Master volume/mute, `4:3 NTSC (8:7)` vs `1:1` square pixels, 8px overscan crop, integer scaling, Windowed / Maximized / Borderless modes, monitor selection, VSync, foreground/background FPS caps, and built-in performance overlay (`F3`).
- **Inline Controls Remapping:** Full 2-player 12-button SNES controller + emulator shortcut rebinding with multiple bindings per action and Cobalt (keyboard) / Ice Sky (gamepad) pills.

| Home ROM library                                     | Hold-`LT` Control Bridge overlay                             | In-game Pause menu                                   |
| :--------------------------------------------------- | :----------------------------------------------------------- | :--------------------------------------------------- |
| ![Home ROM Library](docs/images/ui-home-library.png) | ![Control Bridge Overlay](docs/images/ui-control-bridge.png) | ![In-Game Pause Menu](docs/images/ui-pause-menu.png) |
| **5-slot Save States (SHA-256 verified)**            | **Audio, Video & Display settings**                          | **Inline keyboard + gamepad rebinding**              |
| ![Save States Menu](docs/images/ui-save-states.png)  | ![Settings Menu](docs/images/ui-settings.png)                | ![Controls Menu](docs/images/ui-controls.png)        |

## Hardware verification and tests

CI runs `85/85` automated tests across `SuperRombadil.Cpu.Emulator.Test`, `SuperRombadil.Snes.Emulator.Test`, and `SuperRombadil.Test`:

| Suite                               | Verified coverage                                                                                                                                                                                                 |
| :---------------------------------- | :---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **65C816 CPU (`cputest-full.bin`)** | `239,581` instructions verified register-by-register against reference hardware trace + edge-case hardening                                                                                                       |
| **Peter Lemon 65C816 & FastROM**    | `23` CPU opcode-family hardware ROMs + `BANKLoROMFastROM` and `BANKHiROMFastROM`                                                                                                                                  |
| **SPC700 & S-DSP Audio**            | `7` Peter Lemon SPC700 test ROMs, Blargg `spc_timer`, and IPL ROM boot/upload handshake                                                                                                                           |
| **PPU Hardware ROMs**               | VRAM, HBlank force-blank sprite suppression, STAT77 `RangeOver`/`TimeOver`, mid-scanline Mode 3/5 `SplitScreen`, `Mode7HDMA`, `WindowMultiHDMA`, `HiColor64PerTileRowPseudoHiRes`, `MosaicMode5`, `InterlaceFont` |
| **Timing, DMA, IRQ, NMI & ALU**     | Hardware multiply/divide behavior & cycle timing + Byuu `test_nmi`, `test_irq`, `test_irq4200`, `test_irq4209`, `test_dma`, `test_dmavalid`                                                                       |
| **Coprocessors & Save States**      | Capcom `cx4test.sfc` (`7/7` PASS), Super FX, SA-1, uPD77C25 DSP, S-DD1, SPC7110 (all 3 modes + RTC-4513), OBC-1, and save-state round-trip/corruption tests                                                       |
| **Host & Persistence**              | `.sfc`/`.smc`/`.zip` ROM validation, TOML settings, battery `.sav` files, and 2-player control rebinding                                                                                                          |

<p align="center">
  <img src="docs/images/chip-spc7110-tengai.png" alt="Tengai Makyou Zero SPC7110 and RTC-4513 self-test passing all checks" width="480" />
</p>

<p align="center"><em>Tengai Makyou Zero built-in SPC7110 + Epson RTC-4513 hardware diagnostic passing all 9 register, SRAM, decompression, ALU, and real-time clock checks.</em></p>

## Performance

Measured with `SuperRombadil.Bench` (`.NET 11`, `Release`, `120` frames per sample on Intel Core Ultra 9 185H). Every benchmark sample verifies framebuffer + audio-sample SHA-256 determinism across runs.

| Workload                | Features exercised                           |      Throughput | Allocation |
| :---------------------- | :------------------------------------------- | --------------: | ---------: |
| `Synthetic/Cpu65C816`   | Native 16-bit ALU / indexed loop             | `1,790 frame/s` |   `0 B/op` |
| `Synthetic/PpuMode1`    | 3-layer scroll, 128 sprites, half color math |   `615 frame/s` |   `0 B/op` |
| `Synthetic/PpuMode7`    | Mode 7 affine rotation, 128 sprites, blend   |   `499 frame/s` |   `0 B/op` |
| **A Link to the Past**  | LoROM Mode 1 + transparency color math       |   `766 frame/s` |   `0 B/op` |
| **Chrono Trigger**      | HiROM + rich SPC700 audio                    |   `655 frame/s` |   `0 B/op` |
| **Super Mario World**   | LoROM Mode 1 + HDMA + SPC700/DSP             |   `638 frame/s` |   `0 B/op` |
| **Super Metroid**       | LoROM scrolling + color math + audio         |   `555 frame/s` |   `0 B/op` |
| **Mega Man X2**         | Capcom CX4 vector/math coprocessor           |   `448 frame/s` |   `0 B/op` |
| **Super Mario Kart**    | Mode 7 split-screen + DSP-1B coprocessor     |   `383 frame/s` |   `0 B/op` |
| **Donkey Kong Country** | HiROM + heavy DMA + 8-voice BRR echo         |   `373 frame/s` |   `0 B/op` |
| **Star Fox**            | Super FX 3D polygon rasterizer + PPU         |   `262 frame/s` |   `0 B/op` |
| **Yoshi's Island**      | Super FX 2 + multi-layer PPU                 |   `256 frame/s` |   `0 B/op` |
| **Kirby Super Star**    | SA-1 10.74 MHz dual-65C816 coprocessor       |   `240 frame/s` |   `0 B/op` |

## Architecture and project layout

The SNES hardware core (`SuperRombadil.Snes.Emulator`, `SuperRombadil.Cpu.Emulator`, `SuperRombadil.Cpu`) has zero dependency on graphics, windowing, or audio APIs, so headless test suites, benchmarks, and the Vulkan desktop host drive the exact same core.

```mermaid
flowchart TD
    Host["SuperRombadil<br/>Vulkan 1.3 + Blend UI"]
    Emu["SuperRombadil.Snes.Emulator<br/>SnesEmulator + Save States"]
    Bus["Bus, DMA, HDMA + I/O"]
    Ppu["SnesPpu<br/>Modes 0-7 + Color Math"]
    Apu["SnesApu<br/>SPC700 + S-DSP Audio"]
    Cart["SnesCartridge + Chips<br/>SuperFX, SA-1, DSP, CX4<br/>S-DD1, SPC7110, OBC-1"]
    CpuEmu["SuperRombadil.Cpu.Emulator<br/>65C816 Execution Core"]
    Cpu["SuperRombadil.Cpu<br/>Opcodes + Addressing"]

    Host --> Emu
    Emu --> Bus
    Emu --> Ppu
    Emu --> Apu
    Emu --> Cart
    Emu --> CpuEmu
    CpuEmu --> Cpu
```

| Path                                                               | Role                                                                         |
| :----------------------------------------------------------------- | :--------------------------------------------------------------------------- |
| [src/SuperRombadil](src/SuperRombadil)                             | Desktop host, Vulkan screen presentation, miniaudio sink, Blend couch UI     |
| [src/SuperRombadil.Snes.Emulator](src/SuperRombadil.Snes.Emulator) | SNES Bus/DMA/HDMA, scanline PPU, SPC700 + S-DSP APU, cartridge chips, states |
| [src/SuperRombadil.Cpu.Emulator](src/SuperRombadil.Cpu.Emulator)   | Cycle-timed 65C816 execution core and trace logger                           |
| [src/SuperRombadil.Cpu](src/SuperRombadil.Cpu)                     | 65C816 opcode tables, addressing modes, and instruction metadata             |
| [scripts/SuperRombadil.Dev](scripts/SuperRombadil.Dev)             | Dev launcher with AlvorBridge live eval/patching and AlvorSense support      |
| [scripts/SuperRombadil.Package](scripts/SuperRombadil.Package)     | Cross-platform self-contained release packager                               |
| [tests](tests)                                                     | CPU trace, 60+ SNES hardware ROM suites, coprocessor, and host unit tests    |
| [bench/SuperRombadil.Bench](bench/SuperRombadil.Bench)             | Deterministic synthetic and local commercial ROM benchmark suite             |

## Controls

All settings, controls, battery saves, and save states live under `Documents/My Games/SuperRombadil/` (`Window.toml`, `Controls.toml`, `Settings.toml`, `Saves/`, and `States/`). Every binding can be edited in-app under **Controls**.

| Action                | Keyboard (P1 / P2)            | Controller (Hold `LT` for shortcuts)     |
| :-------------------- | :---------------------------- | :--------------------------------------- |
| D-Pad                 | Arrows / `I, K, J, L`         | D-Pad / Left Stick                       |
| `B` / `A` / `Y` / `X` | `Z, X, A, S` / `U, O, H, N`   | `A` / `B` / `X` / `Y`                    |
| `L` / `R` Shoulder    | `Q, W` / `Y, ,`               | `LB` / `RB`                              |
| Start / Select        | `Enter, RShift` / `\`, `Bksp` | `Start` / `Back`                         |
| Control Bridge (Hold) | _(Direct hotkeys below)_      | `LT` (pauses & shows shortcut overlay)   |
| Pause / Menu          | `Esc`                         | `Start` _(while holding `LT`)_           |
| Quick Save / Load     | `F5` / `F9`                   | `RB` / `LB` _(while holding `LT`)_       |
| Fast-Forward          | `P`                           | `RT` _(while holding `LT`)_              |
| Speed / Volume        | `[` `]` / `-` `=`             | `LS` Left/Right / `LS` Down/Up           |
| Mute / Perf / Full    | `M` / `F3` / `F11`            | `RS` / `LS` / `Y` _(while holding `LT`)_ |
| Reset / VSync         | `Ctrl+R` / `F12`              | Pause menu / Settings -> Display         |

## Build and run

SuperRombadil builds from a sibling checkout next to [AlvorKit](https://github.com/samuelmasse/AlvorKit) (`.NET 11` SDK required):

```bash
git clone https://github.com/samuelmasse/AlvorKit.git
git clone https://github.com/samuelmasse/SuperRombadil.git

cd AlvorKit
dotnet run --project scripts/AlvorKit.Script.MathsGen -- --setup-local
dotnet run --project scripts/AlvorKit.Script.Bindgen -- all --strict --setup-local
dotnet run --project scripts/AlvorKit.Script.Solution -- --repo-root ../SuperRombadil

cd ../SuperRombadil
dotnet build SuperRombadil.slnx -c Release
dotnet test SuperRombadil.slnx -c Release
```

Launch the desktop app (opens the Home library, or pass a ROM path directly):

```bash
dotnet run --project src/SuperRombadil -c Release
dotnet run --project src/SuperRombadil -c Release -- "path/to/game.sfc"
```

Run benchmarks (`Synthetic` runs everywhere, and local ROMs in `Documents/Roms/SNES` or `SUPERROMBADIL_BENCH_ROMS` enable `Commercial`):

```bash
dotnet run --project bench/SuperRombadil.Bench -c Release -- run
```

## License and legal

SuperRombadil source code is licensed under the [MIT License](LICENSE).

Super Nintendo Entertainment System (SNES) is a trademark of Nintendo Co., Ltd. SuperRombadil is an independent emulator built on AlvorKit and includes no copyrighted game ROMs or proprietary firmware.
