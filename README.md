# VIctory RX 5600 XT (Old Wolf)

**Old GPUs still hunt.** A fork of [VIctory](https://github.com/Marvisak/VIctory)
that runs the Xbox Series build of Grand Theft Auto VI on GPUs **without mesh
shaders**. This fork now targets the AMD **RX 5600 XT 6 GB** (RDNA 1). Its
runtime lineage and published measurements are from an RX 580, so the RDNA
profile still needs validation on the target card.

> **Status, 2026-11-28: experimental, not playable yet.** The game boots, loads
> the world and draws the full city on an RX 580, at about **2 fps** in busy
> streets. Crashes and visual bugs are still common. Bring your own legally
> obtained game files; nothing from the game is in this repository or its
> releases.

![Old Wolf launcher](docs/img/oldwolf.png)

## Quick start (release package)

1. Download the portable release ZIP and unpack it anywhere. It includes the launcher runtime, so a separate .NET installation is not required.
2. Run `OldWolf.exe`, press **Change** and pick the folder that holds
   `game_scarlett_master.exe`.
4. First time only: press **Prepare**. It translates the game's shaders for
   your GPU. It takes a long time (tens of minutes) and is needed only once.
5. Press **Play**.

Do not run the launcher as administrator. It watches your RAM and closes the
game before the PC runs out of memory.

### Requirements

- Windows 10 or 11, x64, Direct3D 12 GPU (mesh shaders **not** needed)
- CPU with AVX2
- 6 GB VRAM target (RX 5600 XT profile reduces streamed texture detail); about
  20-24 GB of free RAM (page file on) for the city
- Measured baseline: RX 580 8 GB, 6-core Intel CPU. RX 5600 XT is the new
  target but has not yet been measured in this checkout.

## Existing baseline measurements (RX 580 8 GB)

Diagnostic build, Series S profile, 720p window, FSR ultra performance, no
frame generation.

| Scene | Draws per frame | Frame time | FPS |
|-------|----------------:|-----------:|----:|
| Looking at the ground, city | ~1,650 | ~250 ms | ~4 |
| Lucia / Jason street | ~6,000 | ~470-560 ms | ~2 |

The CPU side (preparing and submitting each frame) is now the main limit, not
the GPU.

## What this fork adds

- **Mesh shaders without mesh shader hardware.** Each mesh program runs as a
  compute shader that writes its vertices, indices and per-primitive data to a
  scratch buffer; a pass of ours clamps the title's indirect arguments on the
  GPU and turns them into `ExecuteIndirect` dispatches and draws. Based on the
  VIctory mesh fallback (issue #3, PR #961).
- **Fewer GPU commands.** On GCN about 93 % of the mesh fallback time was a
  fixed cost per indirect record, not shader work. `ei_merge` and `ei_flat`
  join records into one dispatch and one draw per pipeline run (city GPU time
  ~340 ms -> ~200 ms).
- **GCN fixes:** wave32 operations split into two halves on wave64 hardware,
  no `SV_Barycentrics` path, a skip list for pipelines the AMD compiler crashes
  on, compiler-crash tolerance.
- **Lighting stand-in** for the ray-traced GI the RX 580 cannot run.
- **Texture fixes:** re-bound textures are stamped as fresh, on-screen textures
  are not evicted near the VRAM limit (wrong-colour flicker).
- **CPU work:** sharded page guards, multi-flight submit, list and allocator
  pools.
- **RX 5600 XT profile:** uses native wave32, batches fallback mesh work,
  enables persistent CPU work pools and fast guard/copy paths, and caps large
  streamed textures with additional adaptive pressure relief for a 6 GB card.
  Optional local-memory shadows keep a 1 GiB reserve; mesh scratch pools start
  at 256 KiB and grow for larger draws to reduce per-list allocation waste.
- **In-game switch box** (top right): fps, frame time, draws, RAM/VRAM.
  `Ctrl+Alt+1..9` toggles switches, `Ctrl+Alt+0` hides the box. All switches
  live in `rx5600xt\live.txt` and apply about one second after you save the file.
- **Old Wolf launcher** (`launcher/`): game folder picker, shader preparation,
  Play, RAM watchdog.

## Known issues

- Pink or purple vegetation in some scenes; Lucia scenes are sometimes
  desaturated.
- Occasional title crash (`0xC0000005`) while walking or loading.
- Entering a new area can stall for several seconds while it streams in.
- AMD keeps about 4 GB of compiled shaders per app. If that cache fills up,
  the next start recompiles for a long time (black screen).
- Ray tracing, RT shadows and RT GI are not drawn.

## Building from source

Rust (see `rust-toolchain.toml`), MSVC build tools, a Windows SDK and the
.NET 8 SDK.

```powershell
# runtime, the profile all numbers above come from
cargo build --profile diag -p victory --features diagnostics

# launcher + release folder (paths are parameters of package.ps1)
cd launcher
.\package.ps1 -VictoryExe ..\target\diag\victory.exe -Zip
```

`package.ps1` also needs the Agility SDK (`D3D12Core.dll`) and the FidelityFX
FSR DLLs; see its parameters.

## RX 5600 XT 30 FPS-oriented profile

The current RX 5600 XT / Ryzen 5 3500X target has a Series S profile, guarded retail 1.0.2.1 FSR support, conditional 1080p output when the host FSR provider is available, and tighter 6 GB VRAM safeguards. This is a tuning target, not a claim of a measured 30 FPS minimum; see [RX 5600 XT performance notes](docs/rx5600xt-performance.md) for the render-size mapping, cache procedure, and benchmark limits.

## Portable release and dependency tools

The `.github/workflows/release.yml` workflow builds a Windows x64 portable ZIP and publishes it to GitHub Releases when a `v*` tag is pushed (or when run manually from Actions). The package includes the self-contained Old Wolf launcher, the VIctory runtime, Microsoft DirectX 12 Agility SDK and optional AMD FidelityFX files when available.

After extraction:
- Run `OldWolf.exe` and select your own game folder.
- Run `Dependencies.cmd` to check the runtime, DirectX, AMD driver, optional FSR and external game plugins. VIctory itself does not require ASI/ScriptHook plugins.
- Run `tools\\Scan-Caches.ps1` to locate caches from this and other launchers. Foreign caches are detected, not copied, because cache formats and keys are not guaranteed to match.

No game files, saves, local configuration or shader caches are included. Details: [portable release, dependencies and cache policy](docs/portable-release.md).

## Branches

- RX 5600 XT (RDNA 1): target profile on this branch.
- `rx580-main-fps`: original baseline lineage.
- `rx580-main`: older baseline.

## Credits

VIctory by Marvisak and its contributors. Ideas and code from community
forks: avatarmanz, Belobug, fxceless, RAZDA4A-XEN, VIctory-LITE, the write
watch PR #3615, and the RX 580 testers on the Old Wolf Discord. Developed with
help from Claude and Gemini.

The upstream README is in [docs/upstream-README.md](docs/upstream-README.md).

## License

GPL-3.0-or-later, like VIctory. See [LICENSE](LICENSE).
