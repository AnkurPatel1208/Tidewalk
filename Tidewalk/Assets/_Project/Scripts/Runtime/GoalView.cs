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
        [SerializeField] private ParticleSystem ambientParticles;
        [SerializeField] private ParticleSystem winBurstParticles;
        [SerializeField] private float baseLightIntensity = 2.0f;
        [SerializeField] private float pulseAmplitude = 0.55f;
        [SerializeField] private float pulseSpeed = 1.4f;

        private void Update()
        {
            if (glowLight != null)
            {
                glowLight.intensity = baseLightIntensity + Mathf.Sin(Time.time * pulseSpeed) * pulseAmplitude;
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
