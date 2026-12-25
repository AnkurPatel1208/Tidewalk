# Tidewalk — Release, Mobile Build & Store Screenshots Checklist

## 1. Completed 10-World Campaign & Mechanics

| World | Name | Palette | Mechanic | Polish Added |
| - | --- | --- | --- | --- |
| 1 | Still Pool | `dusk_lilac` | Core flush rafts + sinking stones (10 handcrafted tutorials + 10 generated) | Smooth water caustics, foam collars, dusk fireflies |
| 2 | Dusk Cistern | `sunrise_coral` | `LockedWaterRange` | Dimmed locked snap marks + range intro toast |
| 3 | Sunrise Steps | `mint_lagoon` | `OneWayTiles` | Golden directional arrow plates + intro toast |
| 4 | Driftwood Canal | `golden_hour` | `MovingRaftRails` | Waterline-synced rail stop dots + connecting beams + tap-to-ride/summon |
| 5 | Lantern Locks | `amber_lantern` | `SwitchGates` | Color-reactive switch pads + rising/lowering gate barriers |
| 6 | Twin Tides | `rose_quartz` | `LinkedRaftPairs` | Plum-tinted wood + elevated center badge for colorblind readability |
| 7 | Saltglass Walk | `seafoam_mist` | `FragileTiles` | Warm cracked-stone tint + X-hairline crack mark + sink animation |
| 8 | Moonpull Basin | `midnight_indigo` | `TideSteps` | Auto-sync water/gauge + "Tide shifts next move" warning toast |
| 9 | Clockwork Spire | `terracotta_dusk` | `RotatingStairs` | Double side curb rails clarifying N/S vs E/W axis + smooth 90° rotate |
| 10 | Sanctuary | `aurora_pearl` | Combined Mastery (`6x6–8x8`) | All mechanics harmonized with flush-only raft architecture |

## 2. Mobile Build Checklist (iOS & Android)

- [x] Portrait-only orientation (`allowedAutorotateToPortrait = true`, landscapes disabled)
- [x] Linear color space (URP 17.4.0)
- [x] `IL2CPP` + `ARM64` configured for both iOS (`15.0+`) and Android (`API 24+`)
- [x] `Mobile_RPAsset.asset`: `renderScale = 0.85`, `shadowCascadeCount = 1`, `shadowmapResolution = 1024`, `SRP Batcher = ON`, `RequireDepthTexture = ON`, `HDR = ON`
- [x] `Application.targetFrameRate = 60`
- [x] `Tidewalk_AppIcon_1024.png` generated (no alpha channel — App Store compliant) and assigned to Default/iOS/Android slots
- [x] Safe-area handling (`SafeAreaFitter`) for iPhone Dynamic Island / notch and Android gesture bars
- [x] `Game.unity` set as Build Scene `0` (clean hierarchy, zero baked preview clones)
- [ ] Replace placeholder bundle ID `com.tidewalk.game` with your final Apple Developer / Google Play package name
- [ ] Configure signing certificates (Xcode Signing Team / Android Keystore)
- [ ] Optional: swap `LiberationSans SDF` with **Quicksand** or **Nunito** (Google Fonts, SIL OFL) in `Assets/_Project/Art/Fonts/`
- [ ] Optional: replace procedural synth clips with CC0 Freesound/Pixabay/Kenney `.ogg`/`.wav` clips and assign an `AudioMixer` (`Music`/`SFX`)
- [ ] Run on physical mid-range devices (e.g., iPhone 12/13, Pixel 6a / Galaxy A54) and verify locked **60 fps** in Unity Profiler

## 3. Store Screenshots Checklist (Portrait First)

### Required Sizes
- **Apple App Store (iOS)**
  - `6.9"` / `6.7"` iPhone: `1320 × 2868` or `1290 × 2796` (min 3, ideal 5–6)
  - `6.5"` iPhone (if requested): `1284 × 2778`
  - `13"` iPad Pro: `2064 × 2752`
- **Google Play (Android)**
  - Phone: `1080 × 1920` (9:16 portrait, 2–8 screenshots)
  - Feature Graphic: `1024 × 500` (landscape banner showcasing temple arch + logo)
  - App Icon: `512 × 512` (exported from `Tidewalk_AppIcon_1024.png`, PNG, no transparency)

### Recommended 6-Shot Composition Sequence
1. **Hero / Title** (`dusk_lilac`): Main Menu over floating temple with fireflies & soft light rays. Caption: *"Raise the Sea. Find the Arch."*
2. **Core Mechanic** (`dusk_lilac`, Level 3 `w01_l03`): Two flush honey-cedar rafts mid-lift with caustics shimmering below. Caption: *"Float Across Every Terrace."*
3. **Submerged Discovery** (`mint_lagoon`, World 3): High tide revealing glowing golden one-way arrows & submerged stones. Caption: *"Calm Isometric Puzzles."*
4. **Rail Rafts & Mechanics** (`golden_hour`, World 4): Moving rail raft crossing a wide glowing canal with stop track visible. Caption: *"200 Hand-Verified Temples."*
5. **Dusk Atmosphere** (`midnight_indigo`, World 8): Moonpull Basin with glowing arch, fireflies, and crisp shoreline foam. Caption: *"10 Serene Pastel Worlds."*
6. **Mastery & Rewards** (`aurora_pearl`, World 10): Win card showing 3 animated gold stars over blooming petals. Caption: *"Play at Your Own Pace."*

## 4. Attribution Check
- Verify [CREDITS.md](CREDITS.md) lists every external font, model, HDRI, or audio clip added before submitting to stores.
- Out of the box, 100% of meshes, shaders, textures, particle sprites, UI sprites, app icon, and synthesized audio are original procedural assets (zero third-party licensing risk).
