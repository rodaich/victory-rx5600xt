using System.Globalization;
using System.IO;
using System.Security.Principal;
using System.Text;
using ViRuntimeLauncher.Models;

namespace ViRuntimeLauncher.Services;

public readonly record struct WatchdogThresholds(
    double MaxPrivateGb,
    double MinFreeRamGb,
    double MinCommitHeadroomGb);

public sealed record LaunchPlan(
    string ModeLabel,
    string ExecutablePath,
    string WorkingDirectory,
    IReadOnlyList<string> Arguments,
    IReadOnlyDictionary<string, string> EnvironmentVariables,
    WatchdogThresholds Watchdog,
    bool LowPriority,
    string LogDirectory,
    string LogFilePath);

public static class LaunchPlanBuilder
{
    public const string GameExecutableName = "game_scarlett_master.exe";
    public const string DefaultPatchSpec = "0x28d0d60=31c0c3:ffc9f7c1f7ffffff0f94c0c3";

    public static bool IsRunningAsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    public static bool IsValidGameFolder(string? folder) =>
        !string.IsNullOrWhiteSpace(folder) &&
        File.Exists(Path.Combine(folder, GameExecutableName));

    public static LaunchPlan BuildPlayPlan(LauncherSettings settings, RuntimeBuildInfo build, bool basicMode = false)
    {
        string rpfRoot = RuntimeBuilds.RpfViewerRoot;
        string bootDir = Path.Combine(rpfRoot, "boot");
        string logsRoot = RuntimeBuilds.LogsRoot;
        string victoryToml = Path.Combine(rpfRoot, "devtools", "ext", "victory", "victory.toml");
        string? skipFile = RuntimeBuilds.SupportFile("amd_skip.txt", "victory_amd_skip.txt");
        string skipPipelines = skipFile is not null ? File.ReadAllText(skipFile).Trim() : string.Empty;
        string gameExe = Path.Combine(settings.GameFolder, GameExecutableName);
        bool useSeriesS = basicMode || settings.SeriesSProfile;
        string consoleArg = useSeriesS ? "series-s" : "series-x";
        string? ffxDir = RuntimeBuilds.FidelityFxDir();

        var env = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (File.Exists(victoryToml) && !RuntimeBuilds.IsPortable)
        {
            env["VICTORY_CONFIG"] = victoryToml;
        }
        else
        {
            env["VICTORY_CACHE_DIR"] = build.CacheDirectory;
        }

        if (build.Id == BuildProfileId.Rx580Av)
        {
            // Mirrors boot\av1_start.ps1 (avatarmanz / CGBJ "pareto-residency" + RX 580 parts)
            env["VICTORY_AMBIENT_AIR"] = "1.5";
            env["VICTORY_TEXTURE_NO_WAIT"] = "1";
            env["VICTORY_RELAY"] = "2";
            env["VICTORY_WIDE_BACK"] = "1";
            env["VICTORY_CARD_REHASH_RUNS"] = "1";
            env["VICTORY_JOIN_COPIES"] = "1";
            env["VICTORY_INDIRECT_WINDOW"] = "1";
            env["VICTORY_RELAY_COPY"] = "1";
            env["VICTORY_CARD_STEPS"] = "2";
            env["VICTORY_INDIRECT_BATCH"] = "2";
            env["VICTORY_MAP_THREADS"] = "1";
            env["VICTORY_CARD_AWAKE"] = "1";
            env["VICTORY_SHOW_AFTER"] = "1";
            env["VICTORY_AMBIENT"] = "0.8";
            env["VICTORY_THIN"] = "1";
            env["VICTORY_JOIN_PARTS"] = "8";
            env["VICTORY_UPLOAD_AHEAD"] = "1";
            env["VICTORY_LEVELS_ON_DEMAND"] = "1";
            env["VICTORY_CARD_BUFFERS_MIN_KB"] = "64";
            env["VICTORY_D3D12_DRED"] = "light";
            env["VICTORY_PIPELINE_BOOK"] = "1";
            env["VICTORY_LIVE_FILE"] = Path.Combine(bootDir, "av_live.txt");

            env["VICTORY_MESH_FALLBACK"] = "1";
            env["VICTORY_WAVE32_HALVES"] = "1";
            env["VICTORY_MESH_POOL_MB"] = "8";
            env["VICTORY_MESH_INDIRECT_MB"] = "8";
            env["VICTORY_SHADER_LOOP_LIMIT"] = "256";
            env["VICTORY_PATCH"] = DefaultPatchSpec;
            env["VICTORY_CACHE_DIR"] = build.CacheDirectory;
            env["VICTORY_CONFIG"] = victoryToml;

            // Extra volumetric local-light gather CS skips from boot\av1_start.ps1
            const string avExtraSkips = "9c15f00bc28065f6,dafaedf3b3cf3c09";
            if (string.IsNullOrEmpty(skipPipelines))
            {
                skipPipelines = avExtraSkips;
            }
            else if (!skipPipelines.Contains("9c15f00bc28065f6", StringComparison.OrdinalIgnoreCase))
            {
                skipPipelines = $"{skipPipelines},{avExtraSkips}";
            }
        }
        else
        {
            // RX 5600 XT (RDNA 1) profile. Wave32 is native on RDNA; the
            // old RX 580 split-wave compatibility path must stay disabled.
            env["VICTORY_SHADER_LOOP_LIMIT"] = "256";
            env["VICTORY_WAVE32_HALVES"] = "0";
            env["VICTORY_MESH_POOL_MB"] = "8";
            env["VICTORY_MESH_INDIRECT_MB"] = "8";
            // The shared mesh fallback spare is capped below the upstream
            // 512 MiB default to leave more of a 6 GB adapter budget to textures.
            env["VICTORY_MESH_SPARE_MB"] = "256";
            // Thousands of command-list pools were reserving 1 MiB even for
            // small draws; use 256 KiB starts and grow only as needed.
            env["VICTORY_MESH_CHUNK_FIRST_KB"] = "256";
            env["VICTORY_TEXTURE_MIP_DROP"] = "3";
            // Tighter streamed BC texture limits for 6 GB cards; pressure
            // mode halves these caps again when the WDDM budget reaches 90%.
            env["VICTORY_TEX_CAP"] = "512";
            env["VICTORY_TEX_CAP_AUX"] = "256";
            env["VICTORY_TEX_CAP_PRESSURE"] = "1";
            // Keep optional local-memory shadows away from the card's last GiB.
            env["VICTORY_VRAM_GATE"] = "1024";
            // Reduce per-record submissions and amortize host-side sync work.
            env["VICTORY_MESH_BATCH"] = "8";
            env["VICTORY_EI_MERGE"] = "1";
            env["VICTORY_WORK_POOL"] = "1";
            env["VICTORY_SYNC_POOL"] = "1";
            env["VICTORY_SYNC_NEEDED"] = "1";
            env["VICTORY_LIST_VIEWS"] = "1";
            env["VICTORY_FAST_GUARDS"] = "1";
            env["VICTORY_COPY_FAST"] = "1";
            env["VICTORY_GI_STANDIN"] = "1";
            env["VICTORY_GI_STANDIN_SKIP"] = "1";
            env["VICTORY_SKIP_MOVIES"] = "1";
            env["VICTORY_ROOT_VIEW_LENIENT"] = "1";
            env["VICTORY_INDIRECT_REST"] = "0";
            env["VICTORY_SHOW_AFTER"] = "1";
            env["VICTORY_SPARE_LISTS"] = "256";
            env["VICTORY_ALLOCATOR_RENEW_EVERY"] = "64";
            env["VICTORY_THIN"] = "0";
            env["VICTORY_FRAME_GEN"] = "0";
            env["VICTORY_OVERLAY"] = "hidden"; // Ctrl+Alt+0 shows the switch box
            env["VICTORY_PATCH"] = DefaultPatchSpec;
            string? live = RuntimeBuilds.SupportFile("live.txt", "live_mainfps.txt");
            if (live is not null)
            {
                env["VICTORY_LIVE_FILE"] = live;
            }

            // Without the FidelityFX DLLs some RX 580 users got a black 3D screen.
            if (ffxDir is not null)
            {
                env["VICTORY_FSR"] = "ultra-performance";
                env["VICTORY_FIDELITYFX_DIR"] = ffxDir;
            }
        }

        if (!string.IsNullOrEmpty(skipPipelines))
        {
            env["VICTORY_SKIP_PIPELINES"] = skipPipelines;
        }

        if (basicMode)
        {
            // Basic mode uses the RX 5600 XT 6 GB profile. With FSR enabled
            // the game can keep its Series S 1080p output while rendering at
            // 960x540 (Performance) or 640x360 (Ultra Performance).
            if (ffxDir is not null)
            {
                env["VICTORY_FIDELITYFX_DIR"] = ffxDir;
                env["VICTORY_FSR"] = settings.BasicQuality == QualityPreset.Performance ? "ultra-performance" : "performance";
            }
        }
        else
        {
            // Advanced mode per-switch toggles
            if (settings.AudioOff)
            {
                env["VICTORY_AUDIO"] = "off";
            }

            if (settings.Fsr == FsrMode.Off)
            {
                env.Remove("VICTORY_FSR");
            }
            else
            {
                env["VICTORY_FSR"] = settings.Fsr == FsrMode.Performance ? "performance" : "ultra-performance";
            }

            env["VICTORY_FRAME_GEN"] = settings.FrameGeneration ? "1" : "0";

            if (ffxDir is not null && (settings.Fsr != FsrMode.Off || settings.FrameGeneration))
            {
                env["VICTORY_FIDELITYFX_DIR"] = ffxDir;
            }

            if (settings.CardCopiesAllBuffers)
            {
                env["VICTORY_CARD_ALL"] = "1";
            }
        }

        bool pcUpscalerEnabled =
            ffxDir is not null &&
            env.TryGetValue("VICTORY_FSR", out string? fsrMode) &&
            !string.IsNullOrWhiteSpace(fsrMode) &&
            !string.Equals(fsrMode, "off", StringComparison.OrdinalIgnoreCase);

        // ReVIctory's guarded 1.0.2.1 FSR profile uses the Series S output
        // ceiling of 1920x1080. The built-in profile scales the scene before
        // this output is presented; without a host upscaler keep the safer
        // 1280x720 cap for this 6 GB RDNA 1 card.
        string outputLimit = pcUpscalerEnabled ? "1920x1080" : "1280x720";
        env["VICTORY_WINDOW_MAX"] = outputLimit;
        env["VICTORY_SWAPCHAIN_MAX"] = outputLimit;

        string stamp = DateTime.Now.ToString("HHmmss");
        string tag = build.Id == BuildProfileId.Rx580Av ? "av" : "main";
        string sessionDir = Path.Combine(logsRoot, $"victory_{tag}_{stamp}");
        string logFile = Path.Combine(sessionDir, "run.log");

        var args = new List<string>
        {
            "run",
            gameExe,
            "--execute",
            "--console",
            consoleArg,
        };

        return new LaunchPlan(
            ModeLabel: $"Play ({build.DisplayName})",
            ExecutablePath: build.ExePath,
            WorkingDirectory: build.WorkingDirectory,
            Arguments: args,
            EnvironmentVariables: env,
            Watchdog: new WatchdogThresholds(MaxPrivateGb: 28.0, MinFreeRamGb: 1.5, MinCommitHeadroomGb: 2.0),
            LowPriority: false,
            LogDirectory: sessionDir,
            LogFilePath: logFile);
    }

    public static LaunchPlan BuildWarmPlan(LauncherSettings settings, RuntimeBuildInfo build, int jobs = 4)
    {
        string rpfRoot = RuntimeBuilds.RpfViewerRoot;
        string bootDir = Path.Combine(rpfRoot, "boot");
        string victoryToml = Path.Combine(rpfRoot, "devtools", "ext", "victory", "victory.toml");
        string stamp = DateTime.Now.ToString("HHmmss");
        string tag = build.Id == BuildProfileId.Rx580Av ? "av" : "main";
        string logFile = Path.Combine(RuntimeBuilds.LogsRoot, $"warm_{tag}_{stamp}.log");

        // Mirrors boot\av_warm.ps1
        var env = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["VICTORY_CACHE_DIR"] = build.CacheDirectory,
            ["VICTORY_SHADER_LOOP_LIMIT"] = "256",
            ["VICTORY_WAVE32_HALVES"] = "1",
            ["VICTORY_MESH_FALLBACK"] = "1",
        };

        if (File.Exists(victoryToml) && !RuntimeBuilds.IsPortable)
        {
            env["VICTORY_CONFIG"] = victoryToml;
        }

        List<string> args;
        if (build.Id == BuildProfileId.Rx580Av)
        {
            args =
            [
                "shaders",
                settings.GameFolder,
                "--jobs",
                jobs.ToString(),
                "--list",
                $"{logFile}.refused.txt",
            ];
        }
        else
        {
            // Mirrors boot\victory_warm_main.ps1: main-fps has no `shaders`/`warm` commands;
            // `translate --cache` fills the shader cache `run` reads (same cache keys as Play).
            env.Remove("VICTORY_MESH_FALLBACK");
            args = ["translate", "--cache", "--jobs", jobs.ToString(), settings.GameFolder];
        }

        return new LaunchPlan(
            ModeLabel: $"Step 1/2: Prepare Shaders ({build.DisplayName})",
            ExecutablePath: build.ExePath,
            WorkingDirectory: build.WorkingDirectory,
            Arguments: args,
            EnvironmentVariables: env,
            Watchdog: new WatchdogThresholds(MaxPrivateGb: 20.0, MinFreeRamGb: 3.0, MinCommitHeadroomGb: 2.0),
            LowPriority: true,
            LogDirectory: RuntimeBuilds.LogsRoot,
            LogFilePath: logFile);
    }

    public static LaunchPlan BuildPipelineWarmPlan(LauncherSettings settings, RuntimeBuildInfo build, int jobs = 3)
    {
        string rpfRoot = RuntimeBuilds.RpfViewerRoot;
        string bootDir = Path.Combine(rpfRoot, "boot");
        string victoryToml = Path.Combine(rpfRoot, "devtools", "ext", "victory", "victory.toml");
        string stamp = DateTime.Now.ToString("HHmmss");
        string tag = build.Id == BuildProfileId.Rx580Av ? "av" : "main";
        string logFile = Path.Combine(RuntimeBuilds.LogsRoot, $"pipewarm_{tag}_{stamp}.log");

        // Mirrors boot\av_pipe_warm.ps1
        var env = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["VICTORY_CACHE_DIR"] = build.CacheDirectory,
            ["VICTORY_SHADER_LOOP_LIMIT"] = "256",
            ["VICTORY_WAVE32_HALVES"] = "1",
            ["VICTORY_MESH_FALLBACK"] = "1",
        };

        if (File.Exists(victoryToml) && !RuntimeBuilds.IsPortable)
        {
            env["VICTORY_CONFIG"] = victoryToml;
        }

        var args = new List<string>
        {
            "warm",
            "--used",
            "--jobs",
            jobs.ToString(CultureInfo.InvariantCulture),
        };

        return new LaunchPlan(
            ModeLabel: $"Step 2/2: Prepare Pipelines ({build.DisplayName})",
            ExecutablePath: build.ExePath,
            WorkingDirectory: build.WorkingDirectory,
            Arguments: args,
            EnvironmentVariables: env,
            Watchdog: new WatchdogThresholds(MaxPrivateGb: 20.0, MinFreeRamGb: 3.0, MinCommitHeadroomGb: 2.0),
            LowPriority: true,
            LogDirectory: RuntimeBuilds.LogsRoot,
            LogFilePath: logFile);
    }

    public static string FormatPrepareDryRun(
        LauncherSettings settings,
        RuntimeBuildInfo build,
        PipelineCacheInfo pipeCache,
        string? maskGameFolder = null,
        string? maskedReplacement = null)
    {
        var sb = new StringBuilder();
        var step1 = BuildWarmPlan(settings, build, jobs: 4);
        sb.Append(FormatDryRun(step1, maskGameFolder, maskedReplacement));
        sb.AppendLine();
        sb.AppendLine("# ----------------------------------------------------------------------");

        if (!pipeCache.HasKnownPipelines)
        {
            sb.AppendLine("# Step 2/2 — Pipeline warm: Play once to record effects, then prepare again");
            sb.AppendLine($"#   Missing: {Path.Combine(build.CacheDirectory, "pipelines", "known-pipelines.bin")}");
            sb.AppendLine("#   Once recorded, Step 2 runs (Idle priority, < 3 GB free RAM guard):");
            var preview = BuildPipelineWarmPlan(settings, build, jobs: 3);
            sb.AppendLine($"#   \"{preview.ExecutablePath}\" {string.Join(' ', preview.Arguments)}");
        }
        else
        {
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"# Step 2/2 — Pipeline warm (known-pipelines.bin present; skipped: {pipeCache.WarmBadCount:N0} unstable effects)"));
            var step2 = BuildPipelineWarmPlan(settings, build, jobs: 3);
            sb.Append(FormatDryRun(step2, maskGameFolder, maskedReplacement));
        }

        return sb.ToString();
    }

    public static string FormatDryRun(LaunchPlan plan, string? maskGameFolder = null, string? maskedReplacement = null)
    {
        bool masking = !string.IsNullOrEmpty(maskGameFolder) && !string.IsNullOrEmpty(maskedReplacement);
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        string Mask(string input)
        {
            if (!masking)
            {
                return input;
            }

            string result = input.Replace(maskGameFolder!, maskedReplacement!, StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(localAppData))
            {
                result = result.Replace(localAppData, "%LOCALAPPDATA%", StringComparison.OrdinalIgnoreCase);
            }

            return result;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"# DRY RUN — {plan.ModeLabel} (not executed)");
        sb.AppendLine($"# Working dir : {Mask(plan.WorkingDirectory)}");
        sb.AppendLine($"# Log file    : {Mask(plan.LogFilePath)}");
        sb.AppendLine(
            string.Create(
                CultureInfo.InvariantCulture,
                $"# RAM watchdog: kill if private > {plan.Watchdog.MaxPrivateGb:0.#} GB, free RAM < {plan.Watchdog.MinFreeRamGb:0.#} GB, or commit headroom < {plan.Watchdog.MinCommitHeadroomGb:0.#} GB")
            + (plan.LowPriority ? " (Idle priority)" : string.Empty));
        sb.AppendLine();
        sb.AppendLine("# Environment (all existing VICTORY_* cleared first):");
        foreach (var (key, value) in plan.EnvironmentVariables)
        {
            string maskedVal = Mask(value);
            string displayValue = maskedVal.Length > 96
                ? $"{maskedVal[..44]}...{maskedVal[^20..]} ({maskedVal.Length} chars)"
                : maskedVal;
            sb.AppendLine($"  {key}={displayValue}");
        }

        sb.AppendLine();
        sb.AppendLine("# Command line:");
        sb.Append("  \"");
        sb.Append(Mask(plan.ExecutablePath));
        sb.Append('"');
        foreach (string rawArg in plan.Arguments)
        {
            string arg = Mask(rawArg);
            sb.Append(' ');
            sb.Append(arg.Contains(' ') ? $"\"{arg}\"" : arg);
        }

        sb.AppendLine();
        return sb.ToString();
    }
}
