using UnityEngine;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Visual controller for the glowing Goal temple arch:
    /// pulsing arch glow light + rising ambient sparkle particles + win bloom burst hook.
    /// </summary>
    public class GoalView : MonoBehaviour
    {
        [SerializeField] private Light glowLight;
        [SerializeField] private Transform sacredHalo;
        [SerializeField] private Transform[] brazierFlames;
        [SerializeField] private ParticleSystem ambientParticles;
        [SerializeField] private ParticleSystem winBurstParticles;
        [SerializeField] private float baseLightIntensity = 2.0f;
        [SerializeField] private float pulseAmplitude = 0.55f;
        [SerializeField] private float pulseSpeed = 1.4f;

        private void Update()
        {
            float t = Time.time;

            if (glowLight != null)
                glowLight.intensity = baseLightIntensity + Mathf.Sin(t * pulseSpeed) * pulseAmplitude;

            if (sacredHalo != null)
            {
                sacredHalo.localRotation = Quaternion.Euler(0f, 0f, t * 14f);
                float hs = 1f + Mathf.Sin(t * 1.1f) * 0.035f;
                sacredHalo.localScale = new Vector3(hs, hs, 1f);
            }

            if (brazierFlames != null)
            {
                for (int i = 0; i < brazierFlames.Length; i++)
                {
                    Transform fl = brazierFlames[i];
                    if (fl == null) continue;
                    float f = 1f + Mathf.Sin(t * 4.2f + i * 2.1f) * 0.14f;
                    fl.localScale = new Vector3(0.055f, 0.075f * f, 0.055f);
                }
            }
        }

        public void ApplyPaletteColor(Color glowColor)
        {
            Color lightCol = new Color(
                Mathf.Clamp01(glowColor.r),
                Mathf.Clamp01(glowColor.g),
                Mathf.Clamp01(glowColor.b));

            if (glowLight != null)
                glowLight.color = lightCol;

            if (ambientParticles != null)
            {
                var main = ambientParticles.main;
                main.startColor = Color.Lerp(lightCol, Color.white, 0.4f);
            }
        }

        public void TriggerWinBurst()
        {
            if (winBurstParticles != null)
                winBurstParticles.Play();
        }
    }
}
