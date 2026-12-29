using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using TMPro;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace enemymarkers_re
{
    internal sealed class PlayerInfo
    {
        public readonly GameObject Marker;
        public readonly TextMeshPro Text;
        public readonly Light Light;
        public readonly IPlayer Player;
        public readonly Color OriginalColor;
        public DateTime LastObserved;
        public Vector3 LastKnownPosition;
        public bool IsGhostMode;
        public bool HadLineOfSight;
        public float LastDisplayedDistance = -1f;
        public bool LastDisplayedDistanceEnabled;
        public bool LastDisplayedGhostMode;
        public bool MarkerActive;

        public PlayerInfo(DateTime lastObserved, GameObject marker, TextMeshPro text, Light light,
            Color originalColor, IPlayer player)
        {
            LastObserved = lastObserved;
            Marker = marker;
            Text = text;
            Light = light;
            OriginalColor = originalColor;
            Player = player;
            LastKnownPosition = Vector3.zero;
        }
    }

    public sealed class EmComponent : MonoBehaviour
    {
        internal static BepInEx.Logging.ManualLogSource Logger;

        private static readonly BodyPartType[] BodyParts =
            (BodyPartType[])Enum.GetValues(typeof(BodyPartType));

        private readonly Dictionary<IPlayer, PlayerInfo> _markers = new();
        private readonly DateTime _longAgo = new(1999, 1, 1);
        private readonly TimeSpan _allowedTimeSpan = TimeSpan.FromSeconds(5);
        private GameWorld _gameWorld;
        private Camera _mainCamera;

        public EmComponent(IntPtr pointer) : base(pointer)
        {
        }

        public void Update()
        {
            if (!Plugin.EnabledPlugin.Value)
            {
                HideAllMarkers();
                return;
            }

            GameWorld world = Singleton<GameWorld>.Instantiated ? Singleton<GameWorld>.Instance : null;
            if (world != _gameWorld)
            {
                SetGameWorld(world);
            }

            if (_gameWorld == null || !GameUtils.IsInRaid())
            {
                HideAllMarkers();
                return;
            }

            HandleToggleKeys();
            if (_markers.Count == 0)
            {
                InitializeMarkers();
            }

            UpdateMarkers();
        }

        public void OnDestroy()
        {
            SetGameWorld(null);
        }

        private void SetGameWorld(GameWorld world)
        {
            if (_gameWorld != null)
            {
                _gameWorld.OnPersonAdd -= OnPersonAdd;
                foreach (PlayerInfo info in _markers.Values)
                {
                    if (info.Player is Player player)
                    {
                        player.OnIPlayerDeadOrUnspawn -= PlayerDeadOrUnspawn;
                    }

                    if (info.Marker != null)
                    {
                        UObject.Destroy(info.Marker);
                    }
                }

                _markers.Clear();
            }

            _gameWorld = world;
            _mainCamera = null;
            if (_gameWorld != null)
            {
                _gameWorld.OnPersonAdd += OnPersonAdd;
                InitializeMarkers();
            }
        }

        private void HandleToggleKeys()
        {
            if (IsKeyPressed(Plugin.ToggleMarkersKey.Value))
            {
                Plugin.MarkersVisible.Value = !Plugin.MarkersVisible.Value;
                if (!Plugin.MarkersVisible.Value)
                {
                    HideAllMarkers();
                }
            }

            if (IsKeyPressed(Plugin.ToggleDistanceKey.Value))
            {
                Plugin.DisplayDistance.Value = !Plugin.DisplayDistance.Value;
            }
        }

        private static bool IsKeyPressed(KeyCode key) => key != KeyCode.None && Input.GetKeyDown(key);

        private void InitializeMarkers()
        {
            if (_gameWorld == null || !GameUtils.IsInRaid())
            {
                return;
            }

            var players = _gameWorld.AllAlivePlayersList;
            if (players == null)
            {
                return;
            }

            for (int i = 0; i < players.Count; i++)
            {
                Player player = players[i];
                if (player != null && !player.IsYourPlayer)
                {
                    AddPlayer(player);
                }
            }
        }

        private void OnPersonAdd(IPlayer iPlayer)
        {
            if (iPlayer is Player player && !player.IsYourPlayer)
            {
                AddPlayer(player);
            }
        }

        private void AddPlayer(Player player)
        {
            if (player == null || player.IsHeadlessClient() || _markers.ContainsKey(player))
            {
                return;
            }

            player.OnIPlayerDeadOrUnspawn += PlayerDeadOrUnspawn;
            GameObject marker = CreateMarker(player, out TextMeshPro text, out Light light, out Color color);
            if (marker == null || text == null)
            {
                player.OnIPlayerDeadOrUnspawn -= PlayerDeadOrUnspawn;
                return;
            }

            _markers.Add(player, new PlayerInfo(_longAgo, marker, text, light, color, player));
        }

        private void PlayerDeadOrUnspawn(IPlayer iPlayer)
        {
            if (!(iPlayer is Player player) || !_markers.TryGetValue(player, out PlayerInfo info))
            {
                return;
            }

            player.OnIPlayerDeadOrUnspawn -= PlayerDeadOrUnspawn;
            if (info.Marker != null)
            {
                info.Marker.SetActive(false);
                UObject.Destroy(info.Marker);
            }

            _markers.Remove(player);
        }

        private static GameObject CreateMarker(Player target, out TextMeshPro text, out Light light,
            out Color color)
        {
            GameObject marker = new($"EnemyMarkers_RE:{target.name}");
            text = marker.AddComponent<TextMeshPro>();
            light = null;
            color = Utils.MarkerColor(target);

            if (text == null)
            {
                Logger.LogError("Could not create a TextMeshPro marker; no marker was added for " + target.name);
                UObject.Destroy(marker);
                return null;
            }

            TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
            if (defaultFont != null)
            {
                text.font = defaultFont;
            }

            text.text = Plugin.MarkerCharacter.Value;
            text.fontSize = Plugin.FontSize.Value;
            text.alignment = TextAlignmentOptions.Bottom;
            text.color = color;

            marker.transform.localScale = Vector3.one * 0.01f;
            marker.SetActive(false);

            if (Plugin.EnableLights.Value)
            {
                light = marker.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = color;
                light.intensity = Plugin.LightIntensity.Value;
                light.range = Plugin.LightRange.Value;
                light.renderMode = LightRenderMode.ForcePixel;
                light.shadows = LightShadows.None;
            }

            return marker;
        }

        private void UpdateMarkers()
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_mainCamera == null || _gameWorld.MainPlayer == null)
            {
                HideAllMarkers();
                return;
            }

            Player mainPlayer = _gameWorld.MainPlayer;
            Vector3 playerHeadPosition = mainPlayer.MainParts[BodyPartType.head].Position;
            int layerMask = LayersMaskController.HighPolyWithTerrainMask;
            if (Plugin.FoliageMasking.Value)
            {
                layerMask |= LayersMaskController.Foliage;
            }

            DateTime now = DateTime.Now;
            List<IPlayer> invalidPlayers = new();
            foreach (KeyValuePair<IPlayer, PlayerInfo> entry in _markers)
            {
                if (!(entry.Key is Player player) || player == null || player.Transform == null ||
                    player.PlayerBones == null)
                {
                    invalidPlayers.Add(entry.Key);
                    continue;
                }

                UpdateMarker(player, entry.Value, playerHeadPosition, layerMask, now);
            }

            foreach (IPlayer player in invalidPlayers)
            {
                if (_markers.TryGetValue(player, out PlayerInfo info) && info.Marker != null)
                {
                    UObject.Destroy(info.Marker);
                }

                _markers.Remove(player);
            }
        }

        private void UpdateMarker(Player player, PlayerInfo info, Vector3 playerHeadPosition, int layerMask,
            DateTime now)
        {
            bool visible = false;
            foreach (BodyPartType part in BodyParts)
            {
                if (!Utils.IsLineOfSight(playerHeadPosition, player.MainParts[part].Position, layerMask))
                {
                    continue;
                }

                visible = true;
                break;
            }

            Vector3 topPosition;
            bool expired = false;
            if (Plugin.UseGhostMarkers.Value)
            {
                if (!visible)
                {
                    if (info.HadLineOfSight && !info.IsGhostMode)
                    {
                        info.IsGhostMode = true;
                        info.LastKnownPosition = player.MainParts[BodyPartType.head].Position + Vector3.up * 0.3f;
                        SetGhostMode(info, true);
                    }

                    if (now - info.LastObserved > _allowedTimeSpan)
                    {
                        expired = true;
                        info.IsGhostMode = false;
                        info.HadLineOfSight = false;
                    }

                    topPosition = info.LastKnownPosition;
                }
                else
                {
                    if (info.IsGhostMode)
                    {
                        info.IsGhostMode = false;
                        SetGhostMode(info, false);
                    }

                    info.HadLineOfSight = true;
                    info.LastObserved = now;
                    topPosition = player.MainParts[BodyPartType.head].Position + Vector3.up * 0.3f;
                }
            }
            else
            {
                if (!visible)
                {
                    expired = now - info.LastObserved > _allowedTimeSpan;
                }
                else
                {
                    info.LastObserved = now;
                }

                topPosition = player.MainParts[BodyPartType.head].Position + Vector3.up * 0.3f;
            }

            Vector3 viewport = _mainCamera.WorldToViewportPoint(topPosition);
            float distance = Vector3.Distance(_mainCamera.transform.position, topPosition);
            Vector2 centerOffset = new(viewport.x - 0.5f, viewport.y - 0.5f);
            float screenDimension = Mathf.Min(Screen.width, Screen.height);
            bool showMarker = !expired && Plugin.MarkersVisible.Value &&
                              Utils.IsInViewport(viewport) &&
                              centerOffset.magnitude < Plugin.ScreenVisibilityRadius.Value / screenDimension &&
                              distance < Plugin.VisibilityDistance.Value &&
                              !(Plugin.ScavRunHidePMCs.Value && GameUtils.IsMainPlayerScav() && player.IsPMC());

            if (showMarker != info.MarkerActive)
            {
                info.Marker.SetActive(showMarker);
                info.MarkerActive = showMarker;
            }

            if (!showMarker)
            {
                return;
            }

            info.Marker.transform.position = topPosition;
            info.Marker.transform.rotation = _mainCamera.transform.rotation;
            if (Plugin.ScaleMarkerWithDistance.Value)
            {
                float scale = Plugin.MarkerBaseScale.Value * (distance / Plugin.MarkerScaleDistance.Value);
                info.Marker.transform.localScale = Vector3.one * Mathf.Min(scale, Plugin.MarkerMaxScale.Value);
            }
            else
            {
                info.Marker.transform.localScale = Vector3.one * Plugin.MarkerBaseScale.Value;
            }

            float roundedDistance = Mathf.Round(distance * 10f) / 10f;
            bool distanceChanged = Mathf.Abs(roundedDistance - info.LastDisplayedDistance) >= 0.1f;
            bool displayChanged = Plugin.DisplayDistance.Value != info.LastDisplayedDistanceEnabled;
            bool ghostChanged = info.IsGhostMode != info.LastDisplayedGhostMode;
            if (distanceChanged || displayChanged || ghostChanged)
            {
                string character = info.IsGhostMode
                    ? Plugin.GhostMarkerCharacter.Value
                    : Plugin.MarkerCharacter.Value;
                info.Text.text = Plugin.DisplayDistance.Value
                    ? $"{roundedDistance:F1}m\n{character}"
                    : character;
                info.LastDisplayedDistance = roundedDistance;
                info.LastDisplayedDistanceEnabled = Plugin.DisplayDistance.Value;
                info.LastDisplayedGhostMode = info.IsGhostMode;
            }
        }

        private static void SetGhostMode(PlayerInfo info, bool isGhost)
        {
            Color color = isGhost
                ? new Color(0.6f, 0.6f, 0.6f, 0.7f)
                : new Color(info.OriginalColor.r, info.OriginalColor.g, info.OriginalColor.b, 1f);
            info.Text.color = color;
            if (info.Light != null)
            {
                info.Light.color = color;
            }
        }

        private void HideAllMarkers()
        {
            foreach (PlayerInfo info in _markers.Values)
            {
                if (info.Marker != null && info.MarkerActive)
                {
                    info.Marker.SetActive(false);
                    info.MarkerActive = false;
                }
            }
        }
    }
}
