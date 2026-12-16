# RX 5600 XT / Ryzen 5 3500X performance profile

Target system: Ryzen 5 3500X (6 cores / 6 threads), 32 GB RAM, Radeon RX 5600 XT 6 GB, 64-bit Windows.

This is a **30 FPS-oriented profile**, not a measured 30 FPS guarantee. No benchmark from this exact PC has been collected yet. The previous run log reported a 33.333 ms frame interval (the title's 30 FPS pacing target), but a 30 FPS cap does not guarantee the renderer can sustain every frame within 33.3 ms.

## Runtime and display profile

The Agility SDK bundled with Old Wolf must be the **x64** `D3D12Core.dll` from `Microsoft.Direct3D.D3D12` 1.620.2 (`build/native/bin/x64`). Do not copy an ARM64 DLL from the same NuGet package. If the log says `D3D12 SDK version configuration of the host exe is invalid (0x887E0003)`, run `Dependencies.cmd`; it now checks the PE architecture.

- Console model: Series S.
- If the bundled host FSR upscaler is available, output/window and presentation limits are 1920x1080. The built-in profile is restricted to the exact retail 1.0.2.1 BLAKE3 image hash and validates the original machine-code bytes before patching the prepared image in memory.
- The default Basic / Balanced launcher choice selects FSR Performance: 1920x1080 output with a 960x540 scene render. Basic / Performance selects Ultra Performance: 1920x1080 output with a 640x360 scene render.
- Advanced mode offers Performance (960x540) and Ultra Performance (640x360). Keep frame generation off while establishing native rendered FPS; interpolated frames are not the same as 30 rendered FPS.
- If the host FSR provider cannot initialize, the runtime leaves the title's image unmodified and the launcher retains the conservative 1280x720 cap.

FSR scene-size ratios are taken from the FSR preset implementation: Quality 2/3, Balanced 1/1.7, Performance 1/2, Ultra Performance 1/3. Sizes above are computed for a 1920x1080 output.

## 6 GB VRAM safeguards

The RX 5600 XT target keeps these memory-oriented settings:

| Setting | Value | Purpose |
|---|---:|---|
| Streamed BC texture cap | 512 | Limits high-resolution world texture dimensions |
| Auxiliary BC texture cap | 256 | Tighter cap for auxiliary maps |
| Texture cap pressure mode | on | Halves caps when the WDDM VRAM budget reaches 90% |
| VRAM gate | 1024 MB | Leaves a reserve for the driver and other allocations |
| Mip drop | 3 | Reduces top mips on eligible streamed textures; image quality is lower |
| Mesh fallback spare | 256 MB | Reduces the shared spare pool from its 512 MB default |
| Mesh pool / indirect pool | 8 MB each | Keeps per-list fallback pools bounded |
| Frame generation | off | Prioritizes real rendered frames and lower latency |

The mip and texture limits trade some texture detail for reduced VRAM pressure. If texture quality is too low, reduce mip drop only after checking VRAM use and frametime.

## CPU and build profile

The release workflow uses Rust thin LTO, one codegen unit, and the x86-64-v3 CPU baseline. This is appropriate for this AVX2-capable Zen 2 CPU and follows optimization approaches used in VODKA and ReVIctory. The RX 5600 XT runtime keeps its RDNA 1 profile: native Wave32 handling, bounded texture/memory pools, mesh fallback batching, and the existing persistent work pools.

Profile-guided optimization (PGO) is intentionally not enabled yet. VODKA's published gains include a PGO-trained build measured on different hardware; using someone else's profile would not represent this Ryzen 5 3500X / RX 5600 XT workload. PGO should be generated from repeatable runs on the target PC.

## First-run procedure

1. Start Old Wolf as a normal Windows user, not as Administrator, so AMD's per-user shader cache is used consistently.
2. Select the Series S / Basic / Balanced profile for the first test.
3. Run the launcher's Prepare action to translate shaders. After one successful game run records used pipelines, run Prepare again to warm those pipelines.
4. Keep the shader and pipeline caches across launches. Rebuild them after runtime/driver changes.
5. Close other GPU-heavy applications and overlays during the benchmark. Use the same save/location, camera position, display mode, and 2-minute test route for each comparison.

Do not copy arbitrary shader or pipeline caches from VODKA, ReVIctory, LARP, or another fork. Cache compatibility depends on the translator build, GPU, driver, and compile options; sharing is safe only when the cache keys are identical.

## Interpreting the 30 FPS target

The target is 33.3 ms per rendered frame. To claim a stable 30 FPS, measure a repeatable open-world route and check both the average and 1% low / frametime graph. The published VODKA 30.4 FPS city median was measured with an RTX 3070 8 GB and Ryzen 5 7600; the same test reported a 23.4 FPS 1% low. That result is not transferable to a 6 GB RDNA 1 RX 5600 XT.

If Performance still misses 30 FPS, compare Ultra Performance next. If neither mode sustains 30, the remaining limit is likely the compatibility layer's CPU/GPU work or the RDNA 1 mesh fallback, not a missing launcher toggle. The next optimization should be driven by a fresh log and a frametime capture from this exact PC.

## Source projects reviewed

- [VODKA](https://github.com/skuza-oss/vodka): AMD support is described as experimental for RDNA 2 and newer; its benchmark is RTX 3070 + Ryzen 5 7600. Useful ideas adopted here: Series S on low-VRAM GPUs, shader/pipeline prewarming, pagefile checks, LTO/PGO research, and VRAM-aware settings.
- [Archived ReVIctory source](https://github.com/Guernica4u/GTA6-PC-Port-Archive/tree/main/revictory): supplied the exact-build FSR 3.1 patch model and Series S 1920x1080 output behaviour. The patch in this repository validates both the game's original hash and expected code bytes.
- [Launcher do Rafa](https://github.com/RParagon/Launcher-do-rafa): useful cache discovery and compatibility-aware cache-seeding ideas. Its cache seeding example is specific to known-compatible fork pairs, not a license to import any launcher's cache.
- [LarpX](https://github.com/sunsetcomp/LarpX): useful adaptive VRAM-tier and monitoring concepts; no unverified tuning code was copied from it.
