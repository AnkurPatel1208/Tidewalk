using System.Collections.Generic;
using DG.Tweening;
using Tidewalk.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Builds and pools the 3D scene representation of a GridModel using stylized prefabs.
    /// Guarantees single PlayerCharacter & GoalArch instances (purging any EditMode orphans on Awake),
    /// recycles tiles/pillars/rafts with zero allocations on reload, and renders crisp visual signifiers
    /// for all Worlds 2-10 mechanics (one-way arrows, rail rafts, switches, gates, fragile stones,
    /// inverted rafts, rotating stairs).
    /// </summary>
    public class LevelVisualBuilder : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private TileView stonePrefab;
        [SerializeField] private TileView pillarPrefab;
        [SerializeField] private RaftView raftPrefab;
        [SerializeField] private GoalView goalArchPrefab;
        [SerializeField] private PlayerView playerPrefab;

        [Header("Scene References")]
        [SerializeField] private Transform levelRoot;
        [SerializeField] private WaterController waterController;
        [SerializeField] private IsometricCameraController cameraController;
        [SerializeField] private Light sunLight;
        [SerializeField] private Volume globalVolume;

        [Header("Shared Materials")]
        [SerializeField] private Material skyboxMat;
        [SerializeField] private Material stoneMat;
        [SerializeField] private Material pillarMat;
        [SerializeField] private Material waterMat;
        [SerializeField] private Material raftMat;
        [SerializeField] private Material ropeMat;
        [SerializeField] private Material goalGlowMat;

        private readonly List<TileView> _activeStones = new List<TileView>(64);
        private readonly Stack<TileView> _stonePool = new Stack<TileView>(64);

        private readonly List<TileView> _activePillars = new List<TileView>(16);
        private readonly Stack<TileView> _pillarPool = new Stack<TileView>(16);

        private readonly List<RaftView> _activeRafts = new List<RaftView>(16);
        private readonly Stack<RaftView> _raftPool = new Stack<RaftView>(16);

        private readonly List<RaftView> _activeRailRafts = new List<RaftView>(8);
        private readonly List<GameObject> _mechanicMarkers = new List<GameObject>(32);
        private readonly List<Transform> _waterSyncedMarkers = new List<Transform>(16);

        private readonly Dictionary<GridCoord, RaftView> _raftLookup = new Dictionary<GridCoord, RaftView>(16);
        private readonly Dictionary<GridCoord, TileView> _tileLookup = new Dictionary<GridCoord, TileView>(64);
        private readonly Dictionary<GridCoord, Transform> _gateBars = new Dictionary<GridCoord, Transform>(8);
        private readonly Dictionary<GridCoord, Transform> _stairBars = new Dictionary<GridCoord, Transform>(8);
        private readonly Dictionary<GridCoord, GameObject> _fragileTiles = new Dictionary<GridCoord, GameObject>(16);
        private readonly Dictionary<GridCoord, Renderer> _switchPads = new Dictionary<GridCoord, Renderer>(8);

        private GoalView _goalInstance;
        private PlayerView _playerInstance;
        private GridModel _model;
        private Material _accentMat;
        private Material _switchOnMat;
        private Material _switchOffMat;
        private Material _invertedRaftMat;
        private Material _fragileMat;
        private Material _railTrackMat;

        public PlayerView PlayerInstance => _playerInstance;
        public GoalView GoalInstance => _goalInstance;
        public WaterController WaterController => waterController;
        public IsometricCameraController CameraController => cameraController;
        public IReadOnlyList<RaftView> ActiveRafts => _activeRafts;

        private void Awake()
        {
            if (levelRoot == null)
                levelRoot = transform;

            // Purge any orphaned EditMode preview children so PlayMode never spawns duplicate
            // characters, goal arches, or invisible blocking colliders from another level.
            PurgeOrphanChildren();
        }

        private void OnDestroy()
        {
            if (_accentMat != null) Destroy(_accentMat);
            if (_switchOnMat != null) Destroy(_switchOnMat);
            if (_switchOffMat != null) Destroy(_switchOffMat);
            if (_invertedRaftMat != null) Destroy(_invertedRaftMat);
            if (_fragileMat != null) Destroy(_fragileMat);
            if (_railTrackMat != null) Destroy(_railTrackMat);
        }

        public void PurgeOrphanChildren()
        {
            if (levelRoot == null) return;
            for (int i = levelRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = levelRoot.GetChild(i);
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }

            _activeStones.Clear();
            _stonePool.Clear();
            _activePillars.Clear();
            _pillarPool.Clear();
            _activeRafts.Clear();
            _raftPool.Clear();
            _activeRailRafts.Clear();
            _waterSyncedMarkers.Clear();
            _mechanicMarkers.Clear();
            _raftLookup.Clear();
            _tileLookup.Clear();
            _gateBars.Clear();
            _stairBars.Clear();
            _fragileTiles.Clear();
            _switchPads.Clear();
            _goalInstance = null;
            _playerInstance = null;
        }

        public void ConfigureReferences(
            TileView stone,
            TileView pillar,
            RaftView raft,
            GoalView goalArch,
            PlayerView player,
            Transform root,
            WaterController water,
            IsometricCameraController cam,
            Light sun,
            Volume volume,
            Material skyMat,
            Material stoneMaterial,
            Material pillarMaterial,
            Material waterMaterial,
            Material raftMaterial,
            Material ropeMaterial,
            Material goalMaterial)
        {
            stonePrefab = stone;
            pillarPrefab = pillar;
            raftPrefab = raft;
            goalArchPrefab = goalArch;
            playerPrefab = player;
            levelRoot = root;
            waterController = water;
            cameraController = cam;
            sunLight = sun;
            globalVolume = volume;
            skyboxMat = skyMat;
            stoneMat = stoneMaterial;
            pillarMat = pillarMaterial;
            waterMat = waterMaterial;
            raftMat = raftMaterial;
            ropeMat = ropeMaterial;
            goalGlowMat = goalMaterial;
        }

        public void ApplyPalette(WorldPaletteSO palette)
        {
            if (palette == null) return;

            VolumeProfile profile = globalVolume != null ? globalVolume.sharedProfile : null;
            palette.ApplyToScene(
                skyboxMat,
                stoneMat,
                pillarMat,
                waterMat,
                raftMat,
                ropeMat,
                goalGlowMat,
                sunLight,
                profile);

            if (_goalInstance != null)
                _goalInstance.ApplyPaletteColor(palette.goalGlowColor);
        }

        public void BuildLevel(GridModel model, WorldPaletteSO palette = null, bool animateCamera = true)
        {
            _model = model;
            ClearActive();

            if (levelRoot == null)
                levelRoot = transform;

            if (palette != null)
                ApplyPalette(palette);

            EnsureMechanicMaterials();

            int w = model.Width;
            int h = model.Height;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    GridCoord coord = new GridCoord(x, y);
                    CellData cell = model.GetCell(coord);
                    if (cell.type == CellType.Empty)
                        continue;

                    Vector3 xz = LevelMetrics.GridToWorldXZ(coord, w, h);

                    if (cell.type == CellType.Pillar)
                    {
                        TileView pillar = RentTile(_pillarPool, pillarPrefab, "Pillar");
                        pillar.transform.position = new Vector3(xz.x, LevelMetrics.GetSurfaceY(cell.height), xz.z);
                        pillar.Bind(coord, CellType.Pillar, cell.height);
                        _activePillars.Add(pillar);
                        _tileLookup[coord] = pillar;
                    }
                    else if (cell.type == CellType.Raft)
                    {
                        bool invertVisual = cell.isInvertedRaft && model.HasMechanic(MechanicFlags.LinkedRaftPairs);
                        RaftView raft = RentRaft();
                        raft.Initialize(coord, invertVisual, xz, model.WaterLevel);
                        ApplyRaftTint(raft, invertVisual ? _invertedRaftMat : raftMat);
                        TileView tv = raft.GetComponent<TileView>();
                        if (tv != null)
                            tv.Bind(coord, CellType.Raft, model.GetTopHeight(coord));
                        _activeRafts.Add(raft);
                        _raftLookup[coord] = raft;
                        if (tv != null)
                            _tileLookup[coord] = tv;

                        if (invertVisual)
                            SpawnInvertedRaftMarker(raft);
                    }
                    else
                    {
                        // Stone, Start, or Goal base block
                        TileView stone = RentTile(_stonePool, stonePrefab, cell.type.ToString());
                        float topY = LevelMetrics.GetSurfaceY(cell.height);
                        stone.transform.position = new Vector3(xz.x, topY, xz.z);
                        stone.Bind(coord, cell.type, cell.height);
                        var mr = stone.GetComponent<MeshRenderer>();
                        if (mr != null)
                            mr.sharedMaterial = (cell.isFragile && model.HasMechanic(MechanicFlags.FragileTiles))
                                ? _fragileMat
                                : stoneMat;

                        _activeStones.Add(stone);
                        _tileLookup[coord] = stone;

                        if (cell.isFragile && model.HasMechanic(MechanicFlags.FragileTiles))
                        {
                            _fragileTiles[coord] = stone.gameObject;
                            SpawnFragileOutline(new Vector3(xz.x, topY, xz.z));
                        }

                        if (cell.oneWayDir != Direction.None && model.HasMechanic(MechanicFlags.OneWayTiles))
                            SpawnOneWayArrow(new Vector3(xz.x, topY, xz.z), cell.oneWayDir);

                        if (cell.isSwitch && model.HasMechanic(MechanicFlags.SwitchGates))
                            SpawnSwitchPad(coord, new Vector3(xz.x, topY, xz.z));

                        if (cell.isGate && model.HasMechanic(MechanicFlags.SwitchGates))
                            SpawnGateBarrier(coord, new Vector3(xz.x, topY, xz.z));

                        if (cell.isRotatingStair && model.HasMechanic(MechanicFlags.RotatingStairs))
                            SpawnRotatingStairBar(coord, new Vector3(xz.x, topY, xz.z), cell.stairStartsEastWest);

                        if (cell.type == CellType.Goal)
                        {
                            if (_goalInstance == null && goalArchPrefab != null)
                                _goalInstance = Instantiate(goalArchPrefab, levelRoot);
                            if (_goalInstance != null)
                            {
                                _goalInstance.gameObject.SetActive(true);
                                _goalInstance.transform.position = new Vector3(xz.x, topY, xz.z);
                                // Face straight toward the orthographic isometric camera (yaw 45°).
                                _goalInstance.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
                                if (palette != null)
                                    _goalInstance.ApplyPaletteColor(palette.goalGlowColor);
                            }
                        }
                    }
                }
            }

            // Build moving rail rafts and track guides (World 4+).
            if (model.HasMechanic(MechanicFlags.MovingRaftRails) && model.Level.rails != null)
            {
                for (int r = 0; r < model.Level.rails.Length; r++)
                {
                    RailDef rail = model.Level.rails[r];
                    if (rail.stops == null || rail.stops.Length < 2) continue;

                    // Draw subtle rail guide dots and connecting beams synced to the waterline.
                    float railY = LevelMetrics.GetWaterSurfaceY(model.WaterLevel) - 0.04f;
                    for (int s = 0; s < rail.stops.Length; s++)
                    {
                        Vector3 sxz = LevelMetrics.GridToWorldXZ(rail.stops[s], w, h);
                        var marker = CreateMarkerPrimitive(
                            $"RailStop_{r}_{s}",
                            PrimitiveType.Cylinder,
                            new Vector3(sxz.x, railY, sxz.z),
                            new Vector3(0.28f, 0.035f, 0.28f),
                            _railTrackMat);
                        _mechanicMarkers.Add(marker);
                        _waterSyncedMarkers.Add(marker.transform);

                        if (s + 1 < rail.stops.Length)
                        {
                            Vector3 nxz = LevelMetrics.GridToWorldXZ(rail.stops[s + 1], w, h);
                            Vector3 mid = (sxz + nxz) * 0.5f;
                            Vector3 delta = nxz - sxz;
                            float len = delta.magnitude;
                            var beam = CreateMarkerPrimitive(
                                $"RailBeam_{r}_{s}",
                                PrimitiveType.Cube,
                                new Vector3(mid.x, railY, mid.z),
                                new Vector3(0.09f, 0.03f, len),
                                _railTrackMat);
                            if (delta.sqrMagnitude > 0.001f)
                                beam.transform.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
                            _mechanicMarkers.Add(beam);
                            _waterSyncedMarkers.Add(beam.transform);
                        }
                    }

                    int stopIdx = (int)((model.RailPositionsPacked >> (r * 4)) & 0xFu);
                    GridCoord stopCoord = rail.stops[stopIdx];
                    Vector3 rxz = LevelMetrics.GridToWorldXZ(stopCoord, w, h);

                    RaftView railRaft = RentRaft();
                    railRaft.name = $"RailRaft_{r}";
                    railRaft.Initialize(stopCoord, false, rxz, model.WaterLevel);
                    ApplyRaftTint(railRaft, raftMat);
                    TileView rtv = railRaft.GetComponent<TileView>();
                    if (rtv != null)
                        rtv.Bind(stopCoord, CellType.Raft, model.GetTopHeight(stopCoord));

                    _activeRafts.Add(railRaft);
                    _activeRailRafts.Add(railRaft);
                    _raftLookup[stopCoord] = railRaft;
                    if (rtv != null)
                        _tileLookup[stopCoord] = rtv;
                }
            }

            if (waterController != null)
                waterController.SetWaterLevelImmediate(model.WaterLevel);

            SyncMechanicStates(model, immediate: true);

            // Spawn / reposition single player at Start
            if (_playerInstance == null && playerPrefab != null)
                _playerInstance = Instantiate(playerPrefab, levelRoot);

            if (_playerInstance != null)
            {
                _playerInstance.gameObject.SetActive(true);
                int startTop = model.GetTopHeight(model.StartPos);
                _playerInstance.PlaceImmediate(LevelMetrics.GetCellTopWorldPos(model.StartPos, startTop, w, h));
            }

            if (cameraController != null)
                cameraController.FrameGrid(w, h, animateCamera);
        }

        public bool TryGetRaftView(GridCoord coord, out RaftView raftView)
        {
            return _raftLookup.TryGetValue(coord, out raftView);
        }

        public bool TryGetTileView(GridCoord coord, out TileView tileView)
        {
            return _tileLookup.TryGetValue(coord, out tileView);
        }

        public void SyncWaterAndRafts(int waterLevel, float duration)
        {
            if (waterController != null)
                waterController.AnimateToWaterLevel(waterLevel, duration);

            for (int i = 0; i < _activeRafts.Count; i++)
                _activeRafts[i].AnimateToWaterLevel(waterLevel, duration);

            float railTargetY = LevelMetrics.GetWaterSurfaceY(waterLevel) - 0.04f;
            for (int i = 0; i < _waterSyncedMarkers.Count; i++)
            {
                Transform tr = _waterSyncedMarkers[i];
                if (tr == null) continue;
                if (duration <= 0.001f)
                {
                    Vector3 p = tr.position;
                    p.y = railTargetY;
                    tr.position = p;
                }
                else
                {
                    tr.DOMoveY(railTargetY, duration).SetEase(Ease.InOutSine);
                }
            }
        }

        public void SyncMechanicStates(GridModel model, bool immediate = false)
        {
            if (model == null) return;
            float dur = immediate ? 0f : 0.28f;

            // Gates open/close smoothly.
            foreach (var kv in _gateBars)
            {
                CellData cell = model.GetCell(kv.Key);
                bool open = (model.GateOpenMask & (1u << cell.groupId)) != 0u;
                Transform bar = kv.Value;
                if (bar == null) continue;

                float targetY = open ? -0.18f : 0.36f;
                float targetScaleY = open ? 0.06f : 0.72f;
                if (immediate)
                {
                    bar.localPosition = new Vector3(0f, targetY, 0f);
                    bar.localScale = new Vector3(0.86f, targetScaleY, 0.86f);
                }
                else
                {
                    bar.DOLocalMoveY(targetY, dur).SetEase(Ease.OutCubic);
                    bar.DOScaleY(targetScaleY, dur).SetEase(Ease.OutCubic);
                }
            }

            // Switch pads reflect linked gate state.
            foreach (var kv in _switchPads)
            {
                CellData cell = model.GetCell(kv.Key);
                bool on = (model.GateOpenMask & (1u << cell.groupId)) != 0u;
                if (kv.Value != null)
                    kv.Value.sharedMaterial = on ? _switchOnMat : _switchOffMat;
            }

            // Fragile tiles sink/hide once broken.
            foreach (var kv in _fragileTiles)
            {
                int idx = model.ToIndex(kv.Key);
                bool broken = (model.BrokenFragileMask & (1UL << idx)) != 0UL;
                GameObject tileGo = kv.Value;
                if (tileGo == null) continue;
                var col = tileGo.GetComponent<Collider>();
                if (col != null) col.enabled = !broken;
                if (broken && tileGo.activeSelf)
                {
                    if (immediate)
                    {
                        tileGo.SetActive(false);
                    }
                    else
                    {
                        float startY = tileGo.transform.position.y;
                        DOVirtual.Float(startY, startY - 0.85f, 0.35f, y =>
                        {
                            if (tileGo == null) return;
                            Vector3 p = tileGo.transform.position;
                            p.y = y;
                            tileGo.transform.position = p;
                        }).OnComplete(() => { if (tileGo != null) tileGo.SetActive(false); });
                    }
                }
            }

            // Rotating stairs orient along passable axis (0° = N/S, 90° = E/W).
            foreach (var kv in _stairBars)
            {
                int idx = model.ToIndex(kv.Key);
                bool isEW = (model.StairEastWestMask & (1UL << idx)) != 0UL;
                float targetYaw = isEW ? 90f : 0f;
                if (kv.Value == null) continue;
                if (immediate)
                    kv.Value.localRotation = Quaternion.Euler(0f, targetYaw, 0f);
                else
                    kv.Value.DOLocalRotate(new Vector3(0f, targetYaw, 0f), 0.30f).SetEase(Ease.OutBack);
            }
        }

        public void SyncRailRaft(int railIndex, GridCoord oldCoord, GridCoord newCoord, float duration = 0.32f)
        {
            if (_model == null || railIndex < 0 || railIndex >= _activeRailRafts.Count)
                return;

            RaftView raft = _activeRailRafts[railIndex];
            Vector3 targetXZ = LevelMetrics.GridToWorldXZ(newCoord, _model.Width, _model.Height);
            raft.Initialize(newCoord, false, new Vector3(raft.transform.position.x, 0f, raft.transform.position.z), _model.WaterLevel);
            raft.AnimateToWorldXZ(targetXZ, duration);

            if (_raftLookup.ContainsKey(oldCoord) && _raftLookup[oldCoord] == raft)
                _raftLookup.Remove(oldCoord);
            _raftLookup[newCoord] = raft;

            TileView tv = raft.GetComponent<TileView>();
            if (tv != null)
            {
                if (_tileLookup.ContainsKey(oldCoord) && _tileLookup[oldCoord] == tv)
                    _tileLookup.Remove(oldCoord);
                tv.Bind(newCoord, CellType.Raft, _model.GetTopHeight(newCoord));
                _tileLookup[newCoord] = tv;
            }
        }

        public bool TryFindRailAtCoord(GridCoord coord, out int railIndex)
        {
            railIndex = -1;
            if (_model == null || !_model.HasMechanic(MechanicFlags.MovingRaftRails) || _model.Level.rails == null)
                return false;

            for (int r = 0; r < _model.Level.rails.Length; r++)
            {
                int stopIdx = (int)((_model.RailPositionsPacked >> (r * 4)) & 0xFu);
                if (_model.Level.rails[r].stops[stopIdx] == coord)
                {
                    railIndex = r;
                    return true;
                }
            }
            return false;
        }

        private void ClearActive()
        {
            _raftLookup.Clear();
            _tileLookup.Clear();
            _gateBars.Clear();
            _stairBars.Clear();
            _fragileTiles.Clear();
            _switchPads.Clear();
            _activeRailRafts.Clear();
            _waterSyncedMarkers.Clear();

            for (int i = 0; i < _mechanicMarkers.Count; i++)
            {
                if (_mechanicMarkers[i] == null) continue;
                if (Application.isPlaying) Destroy(_mechanicMarkers[i]);
                else DestroyImmediate(_mechanicMarkers[i]);
            }
            _mechanicMarkers.Clear();

            for (int i = 0; i < _activeStones.Count; i++)
            {
                var st = _activeStones[i];
                if (st == null) continue;
                var col = st.GetComponent<Collider>();
                if (col != null) col.enabled = true;
                st.gameObject.SetActive(false);
                _stonePool.Push(st);
            }
            _activeStones.Clear();

            for (int i = 0; i < _activePillars.Count; i++)
            {
                if (_activePillars[i] == null) continue;
                _activePillars[i].gameObject.SetActive(false);
                _pillarPool.Push(_activePillars[i]);
            }
            _activePillars.Clear();

            for (int i = 0; i < _activeRafts.Count; i++)
            {
                if (_activeRafts[i] == null) continue;
                _activeRafts[i].gameObject.SetActive(false);
                _raftPool.Push(_activeRafts[i]);
            }
            _activeRafts.Clear();

            if (_goalInstance != null)
                _goalInstance.gameObject.SetActive(false);
        }

        private TileView RentTile(Stack<TileView> pool, TileView prefab, string fallbackName)
        {
            TileView instance = null;
            while (pool.Count > 0 && instance == null)
                instance = pool.Pop();

            if (instance == null)
                instance = Instantiate(prefab, levelRoot);

            instance.name = fallbackName;
            instance.gameObject.SetActive(true);
            return instance;
        }

        private RaftView RentRaft()
        {
            RaftView instance = null;
            while (_raftPool.Count > 0 && instance == null)
                instance = _raftPool.Pop();

            if (instance == null)
                instance = Instantiate(raftPrefab, levelRoot);

            instance.name = "Raft";
            instance.gameObject.SetActive(true);
            return instance;
        }

        private void ApplyRaftTint(RaftView raft, Material mat)
        {
            if (raft == null || mat == null) return;
            Transform bob = raft.transform.childCount > 0 ? raft.transform.GetChild(0) : raft.transform;
            if (bob.childCount > 0)
            {
                var deckMr = bob.GetChild(0).GetComponent<MeshRenderer>();
                if (deckMr != null) deckMr.sharedMaterial = mat;
            }
        }

        private void EnsureMechanicMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Tidewalk/Stone");
            Shader stoneSh = Shader.Find("Tidewalk/Stone") ?? lit;

            if (_accentMat == null)
                _accentMat = MakeFlatMat(lit, new Color(1.0f, 0.85f, 0.45f, 1f));
            if (_switchOffMat == null)
                _switchOffMat = MakeFlatMat(lit, new Color(0.92f, 0.48f, 0.42f, 1f));
            if (_switchOnMat == null)
                _switchOnMat = MakeFlatMat(lit, new Color(0.42f, 0.86f, 0.68f, 1f));
            if (_railTrackMat == null)
                _railTrackMat = MakeFlatMat(lit, new Color(0.92f, 0.86f, 0.72f, 0.75f));

            if (_invertedRaftMat == null && raftMat != null)
            {
                _invertedRaftMat = new Material(raftMat);
                _invertedRaftMat.SetColor("_TopColor", new Color(0.72f, 0.50f, 0.78f, 1f));
                _invertedRaftMat.SetColor("_SideColor", new Color(0.50f, 0.34f, 0.58f, 1f));
                _invertedRaftMat.SetColor("_BottomColor", new Color(0.36f, 0.24f, 0.42f, 1f));
            }

            if (_fragileMat == null && stoneMat != null)
            {
                _fragileMat = new Material(stoneSh);
                _fragileMat.CopyPropertiesFromMaterial(stoneMat);
                _fragileMat.SetColor("_TopColor", new Color(0.96f, 0.82f, 0.78f, 1f));
                _fragileMat.SetColor("_SideColor", new Color(0.84f, 0.64f, 0.62f, 1f));
            }
        }

        private static Material MakeFlatMat(Shader shader, Color col)
        {
            var m = new Material(shader);
            m.SetColor("_BaseColor", col);
            m.SetColor("_Color", col);
            return m;
        }

        private GameObject CreateMarkerPrimitive(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            go.transform.SetParent(levelRoot, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private void SpawnOneWayArrow(Vector3 topPos, Direction dir)
        {
            var root = new GameObject("OneWayArrow");
            root.transform.SetParent(levelRoot, false);
            root.transform.position = topPos + Vector3.up * 0.02f;
            float yaw = dir == Direction.North ? 0f : dir == Direction.East ? 90f : dir == Direction.South ? 180f : 270f;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var shaft = CreateMarkerPrimitive("Shaft", PrimitiveType.Cube, Vector3.zero, new Vector3(0.14f, 0.03f, 0.42f), _accentMat);
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 0.015f, -0.06f);

            var headL = CreateMarkerPrimitive("HeadL", PrimitiveType.Cube, Vector3.zero, new Vector3(0.12f, 0.03f, 0.28f), _accentMat);
            headL.transform.SetParent(root.transform, false);
            headL.transform.localPosition = new Vector3(-0.10f, 0.015f, 0.16f);
            headL.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

            var headR = CreateMarkerPrimitive("HeadR", PrimitiveType.Cube, Vector3.zero, new Vector3(0.12f, 0.03f, 0.28f), _accentMat);
            headR.transform.SetParent(root.transform, false);
            headR.transform.localPosition = new Vector3(0.10f, 0.015f, 0.16f);
            headR.transform.localRotation = Quaternion.Euler(0f, -45f, 0f);

            _mechanicMarkers.Add(root);
        }

        private void SpawnSwitchPad(GridCoord coord, Vector3 topPos)
        {
            var pad = CreateMarkerPrimitive("SwitchPad", PrimitiveType.Cylinder,
                topPos + Vector3.up * 0.03f, new Vector3(0.56f, 0.035f, 0.56f), _switchOffMat);
            _switchPads[coord] = pad.GetComponent<Renderer>();
            _mechanicMarkers.Add(pad);
        }

        private void SpawnGateBarrier(GridCoord coord, Vector3 topPos)
        {
            var root = new GameObject("GateBarrier");
            root.transform.SetParent(levelRoot, false);
            root.transform.position = topPos;

            var bar = CreateMarkerPrimitive("Bar", PrimitiveType.Cube, Vector3.zero, new Vector3(0.86f, 0.72f, 0.86f), _switchOffMat);
            bar.transform.SetParent(root.transform, false);
            bar.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            _gateBars[coord] = bar.transform;
            _mechanicMarkers.Add(root);
        }

        private void SpawnFragileOutline(Vector3 topPos)
        {
            var root = new GameObject("FragileCrack");
            root.transform.SetParent(levelRoot, false);
            root.transform.position = topPos + Vector3.up * 0.016f;

            var c1 = CreateMarkerPrimitive("CrackA", PrimitiveType.Cube, Vector3.zero, new Vector3(0.68f, 0.022f, 0.055f), _switchOffMat);
            c1.transform.SetParent(root.transform, false);
            c1.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);

            var c2 = CreateMarkerPrimitive("CrackB", PrimitiveType.Cube, Vector3.zero, new Vector3(0.68f, 0.022f, 0.055f), _switchOffMat);
            c2.transform.SetParent(root.transform, false);
            c2.transform.localRotation = Quaternion.Euler(0f, -45f, 0f);

            _mechanicMarkers.Add(root);
        }

        private void SpawnRotatingStairBar(GridCoord coord, Vector3 topPos, bool startsEW)
        {
            var root = new GameObject("RotatingStair");
            root.transform.SetParent(levelRoot, false);
            root.transform.position = topPos + Vector3.up * 0.035f;
            root.transform.localRotation = Quaternion.Euler(0f, startsEW ? 90f : 0f, 0f);

            var plank = CreateMarkerPrimitive("AxisDeck", PrimitiveType.Cube, Vector3.zero, new Vector3(0.46f, 0.06f, 0.96f), _accentMat);
            plank.transform.SetParent(root.transform, false);
            plank.transform.localPosition = Vector3.zero;

            // Side curb rails clarify N/S vs E/W passable axis at a glance.
            var railL = CreateMarkerPrimitive("CurbL", PrimitiveType.Cube, Vector3.zero, new Vector3(0.07f, 0.14f, 0.94f), _railTrackMat);
            railL.transform.SetParent(root.transform, false);
            railL.transform.localPosition = new Vector3(-0.22f, 0.06f, 0f);

            var railR = CreateMarkerPrimitive("CurbR", PrimitiveType.Cube, Vector3.zero, new Vector3(0.07f, 0.14f, 0.94f), _railTrackMat);
            railR.transform.SetParent(root.transform, false);
            railR.transform.localPosition = new Vector3(0.22f, 0.06f, 0f);

            _stairBars[coord] = root.transform;
            _mechanicMarkers.Add(root);
        }

        private void SpawnInvertedRaftMarker(RaftView raft)
        {
            Transform bob = raft.transform.childCount > 0 ? raft.transform.GetChild(0) : raft.transform;
            var badge = CreateMarkerPrimitive("InvertedBadge", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.20f, 0.028f, 0.20f), _invertedRaftMat);
            badge.transform.SetParent(bob, false);
            badge.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            _mechanicMarkers.Add(badge);
        }
    }
}
