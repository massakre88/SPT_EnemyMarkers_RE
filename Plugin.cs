using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace enemymarkers_re
{
    [BepInPlugin("com.zombieghost.enemymarkersre", "EnemyMarkers_RE", Version)]
    public sealed class Plugin : BasePlugin
    {
        public const string Version = "1.1.0";

        private const string MainSettings = "1. Main Settings";
        internal static ConfigEntry<bool> EnabledPlugin;

        private const string General = "2. General";
        internal static ConfigEntry<int> ScreenVisibilityRadius;
        internal static ConfigEntry<int> VisibilityDistance;
        internal static ConfigEntry<string> MarkerCharacter;
        internal static ConfigEntry<string> GhostMarkerCharacter;
        internal static ConfigEntry<bool> MarkersVisible;
        internal static ConfigEntry<bool> DisplayDistance;
        internal static ConfigEntry<bool> FoliageMasking;
        internal static ConfigEntry<bool> UseGhostMarkers;
        internal static ConfigEntry<bool> ScavRunHidePMCs;
        internal static ConfigEntry<KeyCode> ToggleMarkersKey;
        internal static ConfigEntry<KeyCode> ToggleDistanceKey;

        private const string MarkerScaling = "3. Marker Scaling";
        internal static ConfigEntry<bool> ScaleMarkerWithDistance;
        internal static ConfigEntry<int> FontSize;
        internal static ConfigEntry<float> MarkerBaseScale;
        internal static ConfigEntry<float> MarkerMaxScale;
        internal static ConfigEntry<float> MarkerScaleDistance;

        private const string LightSettings = "5. Light Sources";
        internal static ConfigEntry<bool> EnableLights;
        internal static ConfigEntry<float> LightIntensity;
        internal static ConfigEntry<float> LightRange;

        private const string MarkerColors = "4. Marker Colors";
        public static ConfigEntry<Color> PlayerGroupColor;
        public static ConfigEntry<Color> PmcBearColor;
        public static ConfigEntry<Color> PmcUsecColor;
        public static ConfigEntry<Color> ScavColor;
        public static ConfigEntry<Color> GuardColor;
        public static ConfigEntry<Color> BossColor;
        public static ConfigEntry<Color> BlackDivisionColor;

        private EmComponent _component;

        public override void Load()
        {
            BindConfiguration();
            ClassInjector.RegisterTypeInIl2Cpp<EmComponent>();
            _component = AddComponent<EmComponent>();
            EmComponent.Logger = Log;
            Log.LogInfo($"EnemyMarkers_RE {Version} loaded for SPT 5.0.1.");
        }

        public override bool Unload()
        {
            if (_component != null)
            {
                UObject.Destroy(_component);
                _component = null;
            }

            return true;
        }

        private void BindConfiguration()
        {
            EnabledPlugin = Config.Bind(MainSettings, "Enable Mod", true,
                new ConfigDescription("Enable the plugin", null,
                    new ConfigurationManagerAttributes { Order = 1 }));

            ScreenVisibilityRadius = Config.Bind(General, "Screen Visibility Radius (px)", 1024,
                new ConfigDescription("Range (pixels) from the centre of the screen within which markers are visible",
                    new AcceptableValueRange<int>(128, 4096)));
            VisibilityDistance = Config.Bind(General, "Visibility distance (m)", 150,
                new ConfigDescription("Range (meters) within which enemies are marked",
                    new AcceptableValueRange<int>(0, 300)));
            MarkerCharacter = Config.Bind(General, "Marker character", "v");
            GhostMarkerCharacter = Config.Bind(General, "Ghost marker character", "x",
                new ConfigDescription("Character displayed for ghost markers (last known positions)"));
            MarkersVisible = Config.Bind(General, "Markers visible", true,
                new ConfigDescription("Show/hide markers (toggled by Y key by default)"));
            DisplayDistance = Config.Bind(General, "Display distance", false,
                new ConfigDescription("Show distance on markers (toggled by U key by default)"));
            FoliageMasking = Config.Bind(General, "Foliage masking", false,
                new ConfigDescription("Hide markers when enemies are behind foliage"));
            UseGhostMarkers = Config.Bind(General, "Ghost markers (last known position)", true,
                new ConfigDescription("Show faded markers at last known positions for up to five seconds"));
            ScavRunHidePMCs = Config.Bind(General, "Scav run: Hide PMCs", false,
                new ConfigDescription("When playing as Scav, hide PMC markers"));
            ToggleMarkersKey = Config.Bind(General, "Toggle Markers Key", KeyCode.Y,
                new ConfigDescription("Key to toggle marker visibility on/off"));
            ToggleDistanceKey = Config.Bind(General, "Toggle Distance Display Key", KeyCode.U,
                new ConfigDescription("Key to toggle distance display on markers"));

            ScaleMarkerWithDistance = Config.Bind(MarkerScaling, "Scale with distance", true,
                new ConfigDescription("Scale world-space markers with distance to keep them readable"));
            FontSize = Config.Bind(MarkerScaling, "Marker size", 64,
                new ConfigDescription("Font size for markers"));
            MarkerBaseScale = Config.Bind(MarkerScaling, "Base scale", 0.04f,
                new ConfigDescription("Base marker scale at the reference distance",
                    new AcceptableValueRange<float>(0.01f, 0.2f)));
            MarkerMaxScale = Config.Bind(MarkerScaling, "Max scale", 0.3f,
                new ConfigDescription("Maximum marker scale",
                    new AcceptableValueRange<float>(0.1f, 1.0f)));
            MarkerScaleDistance = Config.Bind(MarkerScaling, "Scale reference distance (m)", 10f,
                new ConfigDescription("Distance at which base scale applies",
                    new AcceptableValueRange<float>(5f, 50f)));

            EnableLights = Config.Bind(LightSettings, "Enable lights", false,
                new ConfigDescription("Enable light sources above detected characters"));
            LightIntensity = Config.Bind(LightSettings, "Light intensity", 2.0f,
                new ConfigDescription("Light brightness", new AcceptableValueRange<float>(0.1f, 10.0f)));
            LightRange = Config.Bind(LightSettings, "Light range (m)", 5.0f,
                new ConfigDescription("Light range", new AcceptableValueRange<float>(1.0f, 20.0f)));

            PlayerGroupColor = Config.Bind(MarkerColors, "1 Player group color", new Color(0, 1, 0),
                new ConfigDescription("Color of grouped player markers"));
            PmcBearColor = Config.Bind(MarkerColors, "2 Bear marker color", Color.white,
                new ConfigDescription("Color of BEAR markers"));
            PmcUsecColor = Config.Bind(MarkerColors, "3 Usec marker color", Color.yellow,
                new ConfigDescription("Color of USEC markers"));
            ScavColor = Config.Bind(MarkerColors, "4 Scav marker color", new Color(1, 0.45f, 0.007f),
                new ConfigDescription("Color of Scav markers"));
            GuardColor = Config.Bind(MarkerColors, "5 Guard marker color", new Color(0.93f, 0.51f, 0.93f),
                new ConfigDescription("Color of guard markers"));
            BossColor = Config.Bind(MarkerColors, "6 Boss marker color", Color.red,
                new ConfigDescription("Color of boss markers"));
            BlackDivisionColor = Config.Bind(MarkerColors, "7 Black Division marker color", new Color(0.15f, 0.15f, 0.15f),
                new ConfigDescription("Color of Black Division markers"));
        }
    }
}
