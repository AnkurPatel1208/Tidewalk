using DG.Tweening;
using Tidewalk.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace Tidewalk.Runtime
{
    /// <summary>
    /// Calm layered audio system with optional AudioMixer groups (Music/SFX),
    /// dual-deck world track crossfades, a water-level-responsive low-pass filter
    /// (cutoff rises as water rises), volume sliders, mute toggle, and pooled SFX voices.
    /// Automatically uses built-in ProceduralAudioSynth clips unless external CC0 clips are assigned.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Scene Binding")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private PlayerController playerController;

        [Header("Optional AudioMixer Groups")]
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;

        [Header("Optional CC0 Clip Overrides")]
        [SerializeField] private AudioClip[] worldMusicOverrides = new AudioClip[10];
        [SerializeField] private AudioClip waterSloshOverride;
        [SerializeField] private AudioClip raftCreakOverride;
        [SerializeField] private AudioClip footstepOverride;
        [SerializeField] private AudioClip stonePlopOverride;
        [SerializeField] private AudioClip chimeOverride;
        [SerializeField] private AudioClip doorShimmerOverride;
        [SerializeField] private AudioClip floodBloopOverride;

        [Header("Settings")]
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.65f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.80f;
        [SerializeField] private bool isMuted = false;

        private AudioSource _musicA;
        private AudioSource _musicB;
        private AudioLowPassFilter _lowPassA;
        private AudioLowPassFilter _lowPassB;
        private bool _usingDeckA = true;
        private int _currentWorldIndex = -1;

        private AudioSource[] _sfxPool;
        private int _sfxCursor;
        private int _chimeStep;

        private AudioClip _waterSlosh;
        private AudioClip _raftCreak;
        private AudioClip _footstep;
        private AudioClip _stonePlop;
        private AudioClip _chime;
        private AudioClip _doorShimmer;
        private AudioClip _floodBloop;
        private AudioClip[] _cachedWorldTracks = new AudioClip[10];

        private Tween _fadeTween;
        private Tween _filterTween;
        private float _currentCutoff = 2200f;

        private static readonly float[] CutoffByWater = { 1800f, 2600f, 4400f, 8200f };

        public float MusicVolume => musicVolume;
        public float SfxVolume => sfxVolume;
        public bool IsMuted => isMuted;

        public void ConfigureReferences(GameManager gm, PlayerController pc)
        {
            gameManager = gm;
            playerController = pc;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            BuildAudioSources();
            BuildDefaultClips();
        }

        private void OnEnable()
        {
            if (gameManager != null)
            {
                gameManager.OnLevelLoaded += HandleLevelLoaded;
                gameManager.OnWaterChanged += HandleWaterChanged;
                gameManager.OnWaterChangeDenied += HandleWaterDenied;
                gameManager.OnLevelWon += HandleLevelWon;
                gameManager.OnHintRequested += HandleHintRequested;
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
                gameManager.OnWaterChangeDenied -= HandleWaterDenied;
                gameManager.OnLevelWon -= HandleLevelWon;
                gameManager.OnHintRequested -= HandleHintRequested;
            }

            if (playerController != null)
                playerController.OnStepCompleted -= HandlePlayerStep;
        }

        private void OnDestroy()
        {
            _fadeTween?.Kill();
            _filterTween?.Kill();
        }

        private void BuildAudioSources()
        {
            var deckA = new GameObject("MusicDeckA");
            deckA.transform.SetParent(transform, false);
            _musicA = deckA.AddComponent<AudioSource>();
            _musicA.loop = true;
            _musicA.playOnAwake = false;
            _musicA.outputAudioMixerGroup = musicGroup;
            _lowPassA = deckA.AddComponent<AudioLowPassFilter>();
            _lowPassA.cutoffFrequency = _currentCutoff;

            var deckB = new GameObject("MusicDeckB");
            deckB.transform.SetParent(transform, false);
            _musicB = deckB.AddComponent<AudioSource>();
            _musicB.loop = true;
            _musicB.playOnAwake = false;
            _musicB.outputAudioMixerGroup = musicGroup;
            _lowPassB = deckB.AddComponent<AudioLowPassFilter>();
            _lowPassB.cutoffFrequency = _currentCutoff;

            _sfxPool = new AudioSource[6];
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                var voice = new GameObject($"SFXVoice_{i}");
                voice.transform.SetParent(transform, false);
                var src = voice.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.outputAudioMixerGroup = sfxGroup;
                _sfxPool[i] = src;
            }
        }

        private void BuildDefaultClips()
        {
            _waterSlosh = waterSloshOverride != null ? waterSloshOverride : ProceduralAudioSynth.CreateWaterSlosh();
            _raftCreak = raftCreakOverride != null ? raftCreakOverride : ProceduralAudioSynth.CreateRaftCreak();
            _footstep = footstepOverride != null ? footstepOverride : ProceduralAudioSynth.CreateWoodFootstep();
            _stonePlop = stonePlopOverride != null ? stonePlopOverride : ProceduralAudioSynth.CreateStonePlop();
            _chime = chimeOverride != null ? chimeOverride : ProceduralAudioSynth.CreateChime();
            _doorShimmer = doorShimmerOverride != null ? doorShimmerOverride : ProceduralAudioSynth.CreateDoorShimmer();
            _floodBloop = floodBloopOverride != null ? floodBloopOverride : ProceduralAudioSynth.CreateFloodBloop();
        }

        public void SetMusicVolume(float vol)
        {
            musicVolume = Mathf.Clamp01(vol);
            ApplyActiveMusicVolume();
        }

        public void SetSfxVolume(float vol)
        {
            sfxVolume = Mathf.Clamp01(vol);
        }

        public void SetMuted(bool muted)
        {
            isMuted = muted;
            ApplyActiveMusicVolume();
        }

        public void PlayUiChime()
        {
            float pitch = Mathf.Pow(1.12246f, (_chimeStep++ % 5) * 1.2f);
            PlaySfx(_chime, 0.34f, pitch);
        }

        public void PlayWaterSlosh(int waterLevel)
        {
            float pitch = Mathf.Lerp(0.82f, 1.28f, Mathf.Clamp01(waterLevel / 3f));
            PlaySfx(_waterSlosh, 0.55f, pitch);
        }

        public void PlayStonePlop()
        {
            PlaySfx(_stonePlop, 0.38f, Random.Range(0.92f, 1.12f));
        }

        public void PlayRaftCreak()
        {
            PlaySfx(_raftCreak, 0.30f, Random.Range(0.94f, 1.06f));
        }

        public void PlayFootstep()
        {
            PlaySfx(_footstep, 0.35f, Random.Range(0.92f, 1.10f));
        }

        public void PlayDoorShimmer()
        {
            PlaySfx(_doorShimmer, 0.60f, 1.0f);
        }

        public void PlayFloodWarningBloop()
        {
            PlaySfx(_floodBloop, 0.45f, Random.Range(0.95f, 1.03f));
        }

        public void CrossfadeToWorld(int worldIndex, float fadeDuration = 1.4f)
        {
            if (worldIndex == _currentWorldIndex && (_musicA.isPlaying || _musicB.isPlaying))
                return;

            _currentWorldIndex = worldIndex;
            AudioClip clip = GetWorldClip(worldIndex);
            if (clip == null) return;

            AudioSource from = _usingDeckA ? _musicA : _musicB;
            AudioSource to = _usingDeckA ? _musicB : _musicA;
            _usingDeckA = !_usingDeckA;

            to.clip = clip;
            to.volume = 0f;
            to.Play();

            float targetVol = isMuted ? 0f : musicVolume;
            float fromStart = from.volume;

            _fadeTween?.Kill();
            _fadeTween = DOVirtual.Float(0f, 1f, fadeDuration, t =>
            {
                to.volume = Mathf.Lerp(0f, targetVol, t);
                from.volume = Mathf.Lerp(fromStart, 0f, t);
            }).SetEase(Ease.InOutSine).OnComplete(() =>
            {
                from.Stop();
                from.volume = 0f;
            });
        }

        public void UpdateLowPassForWater(int waterLevel, float duration = 0.55f)
        {
            float target = CutoffByWater[Mathf.Clamp(waterLevel, 0, CutoffByWater.Length - 1)];
            _filterTween?.Kill();
            _filterTween = DOVirtual.Float(_currentCutoff, target, duration, f =>
            {
                _currentCutoff = f;
                if (_lowPassA != null) _lowPassA.cutoffFrequency = f;
                if (_lowPassB != null) _lowPassB.cutoffFrequency = f;
            }).SetEase(Ease.InOutSine);
        }

        private void ApplyActiveMusicVolume()
        {
            AudioSource active = _usingDeckA ? _musicA : _musicB;
            if (active != null)
                active.volume = isMuted ? 0f : musicVolume;
        }

        private AudioClip GetWorldClip(int worldIndex)
        {
            int idx = Mathf.Clamp(worldIndex, 0, _cachedWorldTracks.Length - 1);
            if (worldMusicOverrides != null && idx < worldMusicOverrides.Length && worldMusicOverrides[idx] != null)
                return worldMusicOverrides[idx];

            if (_cachedWorldTracks[idx] == null)
                _cachedWorldTracks[idx] = ProceduralAudioSynth.CreateAmbientLoop(idx);

            return _cachedWorldTracks[idx];
        }

        private void PlaySfx(AudioClip clip, float volume, float pitch)
        {
            if (isMuted || clip == null || _sfxPool == null || _sfxPool.Length == 0)
                return;

            AudioSource voice = _sfxPool[_sfxCursor];
            _sfxCursor = (_sfxCursor + 1) % _sfxPool.Length;
            voice.pitch = pitch;
            voice.volume = volume * sfxVolume;
            voice.clip = clip;
            voice.Play();
        }

        private void HandleLevelLoaded(LevelData data, WorldPaletteSO palette, int globalIndex)
        {
            CrossfadeToWorld(data.worldIndex, fadeDuration: 1.2f);
            UpdateLowPassForWater(data.startWater, duration: 0.4f);
        }

        private void HandleWaterChanged(int prev, int next)
        {
            PlayWaterSlosh(next);
            PlayRaftCreak();
            UpdateLowPassForWater(next, duration: 0.55f);

            // Subtle delayed stone plop when raising water floods a stone!
            if (next > prev)
                DOVirtual.DelayedCall(0.18f, PlayStonePlop);
        }

        private void HandleWaterDenied(WaterChangeFailureReason reason)
        {
            PlayFloodWarningBloop();
        }

        private void HandlePlayerStep(GridCoord coord)
        {
            PlayFootstep();
        }

        private void HandleHintRequested()
        {
            PlayUiChime();
        }

        private void HandleLevelWon(int globalIndex, int actions, int par)
        {
            PlayDoorShimmer();
        }
    }
}
