using Wpf.Ui.Common;

namespace Qstrap.Models
{
    public record FlagPreset(
        string Key,
        string Name,
        string Tagline,
        SymbolRegular Icon,
        string Tint,
        Dictionary<string, string> Flags);

    /// <summary>
    /// Presets composed only from Roblox's current local FastFlag allowlist.
    ///
    /// Deliberately excluded, because they cause in-game stutter rather than fixing it:
    ///  - Network/physics tampering (S2PhysicsSenderRate, MTU, RakNet resend tuning)
    ///    desyncs replicated objects — in Blade Ball that shows up as a laggy,
    ///    teleporting ball.
    ///  - DFFlagDebugPauseVoxelizer freezes the voxel lighting builder, which makes
    ///    the engine hitch whenever lighting needs rebuilding.
    ///  - Zeroed LOD switching distances make geometry thrash between detail levels
    ///    every frame.
    ///  - MSAA sample counts must be a valid power of two (1/2/4/8); 0 is invalid.
    /// </summary>
    public static class FlagPresets
    {
        private static Dictionary<string, string> Graphics(
            int quality,
            int texture,
            int msaa,
            int grassMin,
            int grassMax,
            int lod0,
            int lod12,
            int lod23,
            int lod34,
            bool graySky = false) => new()
        {
            ["DFIntDebugFRMQualityLevelOverride"] = quality.ToString(),
            ["DFFlagTextureQualityOverrideEnabled"] = "True",
            ["DFIntTextureQualityOverride"] = texture.ToString(),
            // never 0 — an invalid sample count makes the renderer fall back oddly
            ["FIntDebugForceMSAASamples"] = Math.Max(1, msaa).ToString(),
            ["FIntFRMMinGrassDistance"] = grassMin.ToString(),
            ["FIntFRMMaxGrassDistance"] = grassMax.ToString(),
            // keep LOD distances comfortably above zero so meshes settle instead of
            // flipping detail levels every frame
            ["DFIntCSGLevelOfDetailSwitchingDistance"] = Math.Max(40, lod0).ToString(),
            ["DFIntCSGLevelOfDetailSwitchingDistanceL12"] = Math.Max(25, lod12).ToString(),
            ["DFIntCSGLevelOfDetailSwitchingDistanceL23"] = Math.Max(15, lod23).ToString(),
            ["DFIntCSGLevelOfDetailSwitchingDistanceL34"] = Math.Max(10, lod34).ToString(),
            ["FFlagDebugSkyGray"] = graySky ? "True" : "False",
            ["FIntGrassMovementReducedMotionFactor"] = "0",
        };

        private static Dictionary<string, string> With(
            Dictionary<string, string> source,
            params (string Key, string Value)[] additions)
        {
            var result = new Dictionary<string, string>(source);
            foreach (var (key, value) in additions)
                result[key] = value;
            return result;
        }

        public static readonly FlagPreset[] All =
        {
            new("blade", "Competitive Blade Ball", "Recommended. Low clutter with enough detail to track the ball and parries cleanly.",
                SymbolRegular.Target24, "#FF4D6D",
                Graphics(2, 2, 1, 0, 0, 60, 35, 20, 10, graySky: true)),

            new("maxfps", "Max FPS", "Lowest sustainable GPU load without destabilising geometry.",
                SymbolRegular.Flash24, "#F0B429",
                Graphics(1, 1, 1, 0, 0, 40, 25, 15, 10, graySky: true)),

            new("lowend", "Low-End / Integrated GPU", "Aggressive quality cuts plus the most compatible renderer.",
                SymbolRegular.Desktop24, "#8A93A8",
                With(Graphics(1, 1, 1, 0, 0, 40, 25, 15, 10, graySky: true),
                    ("FFlagDebugGraphicsPreferD3D11", "True"))),

            new("highrefresh", "High Refresh Competitive", "Lean rendering tuned for a stable 144-240 FPS target.",
                SymbolRegular.Rocket24, "#7C5CFF",
                Graphics(3, 2, 1, 0, 0, 80, 45, 25, 12)),

            new("balanced", "Balanced", "A practical middle ground for smooth play without destroying visuals.",
                SymbolRegular.ScaleFit24, "#2FCF8F",
                Graphics(5, 2, 1, 0, 40, 180, 100, 55, 25)),

            new("visibility", "Ultra Visibility", "Gray sky and no grass so moving targets stand out.",
                SymbolRegular.Eye24, "#64D2FF",
                Graphics(3, 3, 1, 0, 0, 100, 55, 30, 15, graySky: true)),

            new("crisp", "Crisp 1080p", "Sharper textures and light AA for clarity on a capable GPU.",
                SymbolRegular.Video24, "#BF5AF2",
                Graphics(7, 3, 2, 0, 80, 300, 160, 80, 40)),

            new("battery", "Battery Saver", "Minimum sustained GPU load; pair with the 60 FPS target.",
                SymbolRegular.BatteryCharge24, "#FFA62B",
                With(Graphics(1, 1, 1, 0, 0, 40, 25, 15, 10, graySky: true),
                    ("DFFlagDisableDPIScale", "True"))),

            new("d3d11", "D3D11 Stable", "Conservative renderer choice for the most consistent frame pacing.",
                SymbolRegular.ShieldCheckmark24, "#3ED18A",
                With(Graphics(4, 2, 1, 0, 25, 120, 70, 35, 15),
                    ("FFlagDebugGraphicsPreferD3D11", "True"))),

            new("vulkan", "Vulkan (Optional)", "Only if D3D11 underperforms. Revert immediately if you see stutter.",
                SymbolRegular.Wrench24, "#E66BFF",
                With(Graphics(4, 2, 1, 0, 25, 120, 70, 35, 15),
                    ("FFlagDebugGraphicsPreferVulkan", "True"))),
        };

        public static readonly HashSet<string> OfficialAllowlist = new(StringComparer.Ordinal)
        {
            "DFIntCSGLevelOfDetailSwitchingDistance",
            "DFIntCSGLevelOfDetailSwitchingDistanceL12",
            "DFIntCSGLevelOfDetailSwitchingDistanceL23",
            "DFIntCSGLevelOfDetailSwitchingDistanceL34",
            "FFlagHandleAltEnterFullscreenManually",
            "DFFlagTextureQualityOverrideEnabled",
            "DFIntTextureQualityOverride",
            "FIntDebugForceMSAASamples",
            "DFFlagDisableDPIScale",
            "FFlagDebugGraphicsPreferD3D11",
            "FFlagDebugSkyGray",
            "DFIntDebugFRMQualityLevelOverride",
            "FIntFRMMaxGrassDistance",
            "FIntFRMMinGrassDistance",
            "FFlagDebugGraphicsPreferVulkan",
            "FFlagDebugGraphicsPreferOpenGL",
            "FIntGrassMovementReducedMotionFactor",
        };

        /// <summary>
        /// Overrides earlier builds wrote that are removed on every preset apply.
        /// These are the ones that actually caused in-game lag: physics/network
        /// tampering desyncs the ball, and the paused voxelizer stalls lighting.
        /// The frame-rate target is written to Roblox's own settings file instead
        /// of a flag, so the old FPS flags are cleaned up here too.
        /// </summary>
        private static readonly string[] LegacyFlags =
        {
            "DFIntTaskSchedulerTargetFps",
            "FFlagGameBasicSettingsFramerateCap5",
            "FIntRomarkStartWithGraphicQualityLevel",
            "FFlagDisablePostFx",
            "FIntRenderShadowIntensity",
            "FFlagGlobalWindActivated",
            "FFlagGlobalWindRendering",
            "DFFlagDebugRenderForceTechnologyVoxel",
            "FFlagDebugForceFutureIsBrightPhase2",
            "FFlagDebugForceFutureIsBrightPhase3",
            // ---- ball-desync / stutter offenders ----
            "DFFlagDebugPauseVoxelizer",
            "DFIntConnectionMTUSize",
            "DFIntRakNetResendBufferArrayLength",
            "DFIntRakNetResendRttMultiple",
            "DFIntS2PhysicsSenderRate",
            "DFIntDataSenderMaxBandwidthBps",
            "DFFlagPhysicsSkipNonRealTimeHumanoidForceCalc2",
            "DFIntReplicatorAnimationTrackLimitPerAnimator",
            "FIntRuntimeMaxNumOfThreads",
            "FIntTaskSchedulerThreadMin",
            "DFIntNumAssetsMaxToPreload",
            "FFlagDebugGraphicsDisableDirect3D11",
            "FFlagDebugDisableTelemetryEphemeralCounter",
            "FFlagDebugDisableTelemetryEphemeralStat",
            "FFlagDebugDisableTelemetryEventIngest",
            "FFlagDebugDisableTelemetryPoint",
            "FFlagDebugDisableTelemetryV2Counter",
            "FFlagDebugDisableTelemetryV2Event",
            "FFlagDebugDisableTelemetryV2Stat",
        };

        public static IEnumerable<string> ManagedFlags =>
            OfficialAllowlist.Concat(LegacyFlags).Distinct(StringComparer.Ordinal);

        /// <summary>
        /// Flags earlier builds wrote that make gameplay stutter. Cleared on every
        /// startup so an existing install heals itself without the user having to
        /// know which override was to blame.
        /// </summary>
        private static readonly string[] KnownBadFlags =
        {
            "DFIntTaskSchedulerTargetFps",
            "FFlagGameBasicSettingsFramerateCap5",
            "DFFlagDebugPauseVoxelizer",
            "DFFlagDebugRenderForceTechnologyVoxel",
            "FFlagDebugGraphicsDisableDirect3D11",
            "DFIntConnectionMTUSize",
            "DFIntRakNetResendBufferArrayLength",
            "DFIntRakNetResendRttMultiple",
            "DFIntS2PhysicsSenderRate",
            "DFIntDataSenderMaxBandwidthBps",
            "DFFlagPhysicsSkipNonRealTimeHumanoidForceCalc2",
            "DFIntReplicatorAnimationTrackLimitPerAnimator",
            "FIntRuntimeMaxNumOfThreads",
            "FIntTaskSchedulerThreadMin",
        };

        /// <summary>Bump when a new batch of bad flags needs clearing from old installs.</summary>
        private const int CleanupVersion = 1;

        public static void PurgeKnownBadFlags()
        {
            const string LOG_IDENT = "FlagPresets::PurgeKnownBadFlags";

            // One-off migration. Once it has run, the user owns their flag list —
            // anything they add in the flag editor stays put, even if it is a flag
            // this cleanup would otherwise have removed.
            if (App.State.Prop.FlagCleanupVersion >= CleanupVersion)
                return;

            bool changed = false;

            // Older builds forced Vulkan *and* disabled D3D11 together, which stutters
            // badly on most drivers. If that pairing is present, drop the Vulkan
            // preference too and fall back to Roblox's own renderer choice. A
            // deliberate Vulkan pick from the preset page has no D3D11 flag, so it
            // survives untouched.
            if (App.FastFlags.GetValue("FFlagDebugGraphicsDisableDirect3D11") is not null &&
                App.FastFlags.GetValue("FFlagDebugGraphicsPreferVulkan") is not null)
            {
                App.FastFlags.SetValue("FFlagDebugGraphicsPreferVulkan", null);
                changed = true;
                App.Logger.WriteLine(LOG_IDENT, "Removed forced Vulkan paired with disabled D3D11");
            }

            foreach (string flag in KnownBadFlags)
            {
                if (App.FastFlags.GetValue(flag) is null)
                    continue;

                App.FastFlags.SetValue(flag, null);
                changed = true;
                App.Logger.WriteLine(LOG_IDENT, $"Removed stutter-causing flag '{flag}'");
            }

            // An invalid MSAA sample count and zeroed LOD distances also cause hitching.
            foreach (string lod in new[]
                     {
                         "DFIntCSGLevelOfDetailSwitchingDistance",
                         "DFIntCSGLevelOfDetailSwitchingDistanceL12",
                         "DFIntCSGLevelOfDetailSwitchingDistanceL23",
                         "DFIntCSGLevelOfDetailSwitchingDistanceL34",
                         "FIntDebugForceMSAASamples",
                     })
            {
                if (App.FastFlags.GetValue(lod) == "0")
                {
                    App.FastFlags.SetValue(lod, null);
                    changed = true;
                    App.Logger.WriteLine(LOG_IDENT, $"Removed invalid zero value for '{lod}'");
                }
            }

            if (changed)
                App.FastFlags.Save();

            App.State.Prop.FlagCleanupVersion = CleanupVersion;
            App.State.Save();
        }
    }
}
