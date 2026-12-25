using DG.Tweening;
using Tidewalk.Core;
using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Calm atmospheric VFX manager wired cleanly to GameManager events:
    /// - Water ripples on footsteps & raft movement
    /// - Splash droplets when stones submerge
    /// - Drifting ambient dust motes
    /// - Dusk fireflies (active on dusk worlds)
    /// - Goal open bloom burst & drifting petals
    /// - Soft diagonal sky light rays
    /// All ParticleSystems use tight mobile budgets and zero per-frame allocations.
    /// </summary>
    public class VfxManager : MonoBehaviour
    {
        [Header("Scene Binding")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private LevelVisualBuilder visualBuilder;

        [Header("Particle Systems")]
        [SerializeField] private ParticleSystem dustMotes;
        [SerializeField] private ParticleSystem duskFireflies;
        [SerializeField] private ParticleSystem waterRipples;
        [SerializeField] private ParticleSystem submergeSplashes;
        [SerializeField] private ParticleSystem winBloomBurst;
        [SerializeField] private ParticleSystem winPetals;
        [SerializeField] private Renderer[] lightRayRenderers;

        private ParticleSystem.EmitParams _emitParams;
        private MaterialPropertyBlock _rayMpb;

        public void ConfigureReferences(
            GameManager gm,
            PlayerController pc,
            LevelVisualBuilder vb,
            ParticleSystem dust,
            ParticleSystem fireflies,
            ParticleSystem ripples,
            ParticleSystem splashes,
            ParticleSystem burst,
            ParticleSystem petals,
            Renderer[] rays)
        {
            gameManager = gm;
            playerController = pc;
            visualBuilder = vb;
            dustMotes = dust;
            duskFireflies = fireflies;
            waterRipples = ripples;
            submergeSplashes = splashes;
            winBloomBurst = burst;
            winPetals = petals;
            lightRayRenderers = rays;
        }

        private void OnEnable()
        {
            if (gameManager != null)
            {
                gameManager.OnLevelLoaded += HandleLevelLoaded;
                gameManager.OnWaterChanged += HandleWaterChanged;
                gameManager.OnLevelWon += HandleLevelWon;
            }

            if (playerController != null)
                playerController.OnStepCompleted += HandlePlayerStep;
        }

        private void OnDisable()
        {
            if (gameManager != null)
            {
                gameManager.OnLevelLoaded -= HandleLevelLoaded;
                gameManager.OnWaterChanged -= HandleWaterChanged;
                gameManager.OnLevelWon -= HandleLevelWon;
            }

            if (playerController != null)
                playerController.OnStepCompleted -= HandlePlayerStep;
        }

        private void HandleLevelLoaded(LevelData data, WorldPaletteSO palette, int globalIndex)
        {
            if (palette == null) return;

            if (duskFireflies != null)
            {
                if (palette.isDuskFireflyWorld)
                {
                    if (!duskFireflies.isPlaying) duskFireflies.Play();
                }
                else
                {
                    duskFireflies.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (dustMotes != null)
            {
                var main = dustMotes.main;
                main.startColor = Color.Lerp(palette.sunGlowColor, Color.white, 0.55f);
            }

            if (winPetals != null)
            {
                var main = winPetals.main;
                main.startColor = Color.Lerp(palette.accentColor, Color.white, 0.45f);
            }

            if (lightRayRenderers != null)
            {
                if (_rayMpb == null) _rayMpb = new MaterialPropertyBlock();
                Color rayCol = palette.sunGlowColor;
                rayCol.a = palette.isDuskFireflyWorld ? 0.08f : 0.11f;
                for (int i = 0; i < lightRayRenderers.Length; i++)
                {
                    if (lightRayRenderers[i] == null || lightRayRenderers[i].sharedMaterial == null) continue;
                    _rayMpb.SetColor("_BaseColor", rayCol);
                    _rayMpb.SetColor("_Color", rayCol);
                    lightRayRenderers[i].SetPropertyBlock(_rayMpb);
                }
            }
        }

        private void HandlePlayerStep(GridCoord coord)
        {
            if (gameManager?.Model == null) return;
            GridModel model = gameManager.Model;
            Vector3 xz = LevelMetrics.GridToWorldXZ(coord, model.Width, model.Height);
            float waterY = LevelMetrics.GetWaterSurfaceY(model.WaterLevel);

            // Emit calm concentric water ripple under rafts (and subtle ripple when near waterline).
            CellData cell = model.GetCell(coord);
            if (cell.type == CellType.Raft || model.GetTopHeight(coord) == model.WaterLevel + 1)
            {
                EmitRipple(new Vector3(xz.x, waterY + 0.015f, xz.z), 1.25f);
            }
        }

        private void HandleWaterChanged(int prevWater, int newWater)
        {
            if (gameManager?.Model == null) return;
            GridModel model = gameManager.Model;
            float newWaterY = LevelMetrics.GetWaterSurfaceY(newWater);

            // Emit water ripples around every active raft as water rises/falls.
            if (visualBuilder != null)
            {
                var rafts = visualBuilder.ActiveRafts;
                for (int i = 0; i < rafts.Count; i++)
                {
                    Vector3 p = rafts[i].transform.position;
                    EmitRipple(new Vector3(p.x, newWaterY + 0.02f, p.z), 1.65f);
                }
            }

            // Emit gentle splash droplets on any stone that just submerged!
            if (newWater > prevWater)
            {
                for (int y = 0; y < model.Height; y++)
                {
                    for (int x = 0; x < model.Width; x++)
                    {
                        GridCoord c = new GridCoord(x, y);
                        CellData cell = model.GetCell(c);
                        if (cell.type != CellType.Stone && cell.type != CellType.Start && cell.type != CellType.Goal)
                            continue;

                        bool wasDry = cell.height > prevWater;
                        bool nowFlooded = cell.height <= newWater;
                        if (wasDry && nowFlooded)
                        {
                            Vector3 xz = LevelMetrics.GridToWorldXZ(c, model.Width, model.Height);
                            float stoneY = LevelMetrics.GetSurfaceY(cell.height);
                            DOVirtual.DelayedCall(0.16f, () => EmitSplash(new Vector3(xz.x, stoneY + 0.05f, xz.z)));
                        }
                    }
                }
            }
        }

        private void HandleLevelWon(int globalIndex, int actions, int par)
        {
            if (visualBuilder?.GoalInstance == null) return;
            Vector3 goalPos = visualBuilder.GoalInstance.transform.position + Vector3.up * 0.7f;

            if (winBloomBurst != null)
            {
                winBloomBurst.transform.position = goalPos;
                winBloomBurst.Play();
            }

            if (winPetals != null)
            {
                winPetals.transform.position = goalPos + Vector3.up * 0.6f;
                winPetals.Play();
            }
        }

        public void EmitRipple(Vector3 worldPos, float startSize)
        {
            if (waterRipples == null) return;
            _emitParams = default;
            _emitParams.position = worldPos;
            _emitParams.startSize = startSize;
            waterRipples.Emit(_emitParams, 1);
        }

        public void EmitSplash(Vector3 worldPos)
        {
            if (submergeSplashes == null) return;
            _emitParams = default;
            _emitParams.position = worldPos;
            submergeSplashes.Emit(_emitParams, 8);
        }
    }
}
