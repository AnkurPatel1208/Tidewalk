# Tidewalk — Level Validation Report

- **Generated**: 2026-12-26 05:27:17 UTC
- **Base Seed**: `20261222`
- **Worlds**: 10
- **Total Levels**: 200
- **Solvable**: 200 / 200 (100% guaranteed by BFS solver)
- **Isometric Visible & Clickable**: 200 / 200 (ray-AABB checked)
- **Walk-Only Levels**: 2 (Tutorials 1–2 only expected)
- **Global Par Range**: 3 .. 20 actions

## Per-World Summary

| # | World | Palette | Mechanic | Levels | Solvable | Min Par | Max Par | Avg Par | Avg Diff | Breathers |
| - | --- | --- | --- | - | - | - | - | - | - | - |
| 1 | Still Pool | `dusk_lilac` | Core | 20 | 20/20 | 3 | 10 | 5.8 | 83 | 4 |
| 2 | Dusk Cistern | `sunrise_coral` | LockedWaterRange | 20 | 20/20 | 4 | 10 | 6.8 | 98 | 4 |
| 3 | Sunrise Steps | `mint_lagoon` | OneWayTiles | 20 | 20/20 | 4 | 10 | 6.8 | 109 | 4 |
| 4 | Driftwood Canal | `golden_hour` | MovingRaftRails | 20 | 20/20 | 5 | 12 | 7.4 | 122 | 4 |
| 5 | Lantern Locks | `amber_lantern` | SwitchGates | 20 | 20/20 | 5 | 12 | 8.1 | 130 | 4 |
| 6 | Twin Tides | `rose_quartz` | LinkedRaftPairs | 20 | 20/20 | 5 | 16 | 9.1 | 156 | 4 |
| 7 | Saltglass Walk | `seafoam_mist` | FragileTiles | 20 | 20/20 | 5 | 14 | 8.8 | 143 | 4 |
| 8 | Moonpull Basin | `midnight_indigo` | TideSteps | 20 | 20/20 | 5 | 17 | 8.9 | 154 | 4 |
| 9 | Clockwork Spire | `terracotta_dusk` | RotatingStairs | 20 | 20/20 | 5 | 16 | 9.8 | 161 | 4 |
| 10 | Sanctuary | `aurora_pearl` | Combined | 20 | 20/20 | 6 | 20 | 11.1 | 189 | 4 |

## Full Level Table

| Level | Name | Grid | Water | Par | Moves | WaterΔ | Diff | WalkOnly | Type | States |
| --- | --- | --- | --- | - | - | - | - | - | --- | - |
| `w01_l01` | First Step | 4x3 | 0 [0..3] | 3 | 3 | 0 | 31 | Yes | Tutorial | 10 |
| `w01_l02` | Around the Pool | 4x3 | 0 [0..3] | 7 | 7 | 0 | 74 | Yes | Tutorial | 26 |
| `w01_l03` | Rise With the Raft | 5x3 | 1 [0..3] | 6 | 4 | 2 | 98 | No | Tutorial | 14 |
| `w01_l04` | Sinking Stones | 4x3 | 1 [0..3] | 7 | 5 | 2 | 109 | No | Tutorial | 18 |
| `w01_l05` | Quiet Crossing | 4x3 | 1 [0..3] | 4 | 3 | 1 | 59 | No | Tutorial | 11 |
| `w01_l06` | Hold Your Ground | 4x3 | 1 [0..3] | 4 | 3 | 1 | 59 | No | Tutorial | 9 |
| `w01_l07` | Lower the Tide | 5x3 | 3 [0..3] | 6 | 4 | 2 | 98 | No | Tutorial | 15 |
| `w01_l08` | Two-Step Climb | 5x3 | 3 [0..3] | 6 | 4 | 2 | 98 | No | Tutorial | 15 |
| `w01_l09` | Point of No Return | 5x4 | 0 [0..3] | 6 | 4 | 2 | 98 | No | Tutorial | 12 |
| `w01_l10` | Temple Threshold | 5x4 | 2 [0..3] | 10 | 7 | 3 | 157 | No | Tutorial | 22 |
| `w01_l11` | Still Pool Well | 5x4 | 0 [0..3] | 4 | 3 | 1 | 59 | No | Standard | 7 |
| `w01_l12` | Still Pool Alcove | 4x4 | 2 [0..3] | 4 | 3 | 1 | 60 | No | Standard | 16 |
| `w01_l13` | Still Pool Spire | 4x4 | 1 [0..3] | 5 | 4 | 1 | 70 | No | Standard | 13 |
| `w01_l14` | Still Pool Passage | 5x5 | 3 [0..3] | 6 | 5 | 1 | 80 | No | Standard | 12 |
| `w01_l15` | Still Pool Cistern | 4x4 | 0 [0..3] | 4 | 3 | 1 | 59 | No | Breather | 7 |
| `w01_l16` | Still Pool Drift | 5x4 | 2 [0..3] | 6 | 5 | 1 | 82 | No | Standard | 25 |
| `w01_l17` | Still Pool Sanctum | 4x5 | 3 [0..3] | 7 | 6 | 1 | 92 | No | Standard | 24 |
| `w01_l18` | Still Pool Landing | 5x4 | 3 [0..3] | 8 | 7 | 1 | 102 | No | Standard | 29 |
| `w01_l19` | Still Pool Chamber | 4x5 | 2 [0..3] | 7 | 5 | 2 | 109 | No | Standard | 18 |
| `w01_l20` | Still Pool Overlook | 4x4 | 2 [0..3] | 5 | 4 | 1 | 71 | No | Breather | 18 |
| `w02_l01` | Dusk Cistern Court | 4x4 | 1 [0..1] | 5 | 4 | 1 | 69 | No | Standard | 9 |
| `w02_l02` | Dusk Cistern Terrace | 5x5 | 0 [0..2] | 5 | 4 | 1 | 70 | No | Standard | 14 |
| `w02_l03` | Dusk Cistern Basin | 4x4 | 2 [0..2] | 6 | 5 | 1 | 80 | No | Standard | 14 |
| `w02_l04` | Dusk Cistern Causeway | 4x4 | 0 [0..1] | 7 | 6 | 1 | 90 | No | Standard | 14 |
| `w02_l05` | Dusk Cistern Gate | 4x4 | 0 [0..2] | 4 | 3 | 1 | 59 | No | Breather | 6 |
| `w02_l06` | Dusk Cistern Walk | 4x4 | 2 [1..3] | 6 | 4 | 2 | 97 | No | Standard | 11 |
| `w02_l07` | Dusk Cistern Steps | 5x4 | 0 [0..1] | 8 | 7 | 1 | 100 | No | Standard | 13 |
| `w02_l08` | Dusk Cistern Bridge | 5x4 | 1 [1..3] | 8 | 7 | 1 | 100 | No | Standard | 13 |
| `w02_l09` | Dusk Cistern Mirror | 4x5 | 0 [0..1] | 7 | 5 | 2 | 107 | No | Standard | 9 |
| `w02_l10` | Dusk Cistern Arch | 4x4 | 2 [1..3] | 4 | 3 | 1 | 60 | No | Breather | 13 |
| `w02_l11` | Dusk Cistern Well | 4x5 | 1 [0..1] | 7 | 5 | 2 | 107 | No | Standard | 9 |
| `w02_l12` | Dusk Cistern Alcove | 4x4 | 1 [0..2] | 7 | 5 | 2 | 108 | No | Standard | 12 |
| `w02_l13` | Dusk Cistern Spire | 4x4 | 2 [1..3] | 7 | 5 | 2 | 108 | No | Standard | 15 |
| `w02_l14` | Dusk Cistern Passage | 4x5 | 0 [0..1] | 7 | 5 | 2 | 108 | No | Standard | 12 |
| `w02_l15` | Dusk Cistern Drift | 4x4 | 2 [0..2] | 5 | 4 | 1 | 69 | No | Breather | 11 |
| `w02_l16` | Dusk Cistern Drift | 5x5 | 0 [0..2] | 10 | 9 | 1 | 120 | No | Standard | 17 |
| `w02_l17` | Dusk Cistern Sanctum | 5x5 | 3 [1..3] | 9 | 7 | 2 | 128 | No | Standard | 14 |
| `w02_l18` | Dusk Cistern Landing | 5x4 | 0 [0..2] | 9 | 6 | 3 | 147 | No | Standard | 19 |
| `w02_l19` | Dusk Cistern Chamber | 5x5 | 2 [1..3] | 10 | 7 | 3 | 157 | No | Standard | 18 |
| `w02_l20` | Dusk Cistern Overlook | 4x4 | 1 [0..2] | 5 | 4 | 1 | 70 | No | Breather | 13 |
| `w03_l01` | Sunrise Steps Court | 4x4 | 1 [0..3] | 5 | 4 | 1 | 77 | No | Standard | 10 |
| `w03_l02` | Sunrise Steps Terrace | 5x6 | 0 [0..3] | 5 | 4 | 1 | 77 | No | Standard | 8 |
| `w03_l03` | Sunrise Steps Basin | 5x5 | 0 [0..3] | 6 | 5 | 1 | 95 | No | Standard | 11 |
| `w03_l04` | Sunrise Steps Causeway | 6x5 | 0 [0..3] | 7 | 6 | 1 | 97 | No | Standard | 11 |
| `w03_l05` | Sunrise Steps Gate | 4x4 | 3 [0..3] | 4 | 3 | 1 | 68 | No | Breather | 17 |
| `w03_l06` | Sunrise Steps Walk | 5x5 | 2 [0..3] | 6 | 4 | 2 | 106 | No | Standard | 14 |
| `w03_l07` | Sunrise Steps Bridge | 5x4 | 2 [0..3] | 6 | 4 | 2 | 106 | No | Standard | 16 |
| `w03_l08` | Sunrise Steps Bridge | 4x4 | 0 [0..3] | 6 | 4 | 2 | 106 | No | Standard | 14 |
| `w03_l09` | Sunrise Steps Mirror | 4x6 | 3 [0..3] | 8 | 7 | 1 | 112 | No | Standard | 36 |
| `w03_l10` | Sunrise Steps Arch | 4x4 | 2 [0..3] | 5 | 4 | 1 | 78 | No | Breather | 17 |
| `w03_l11` | Sunrise Steps Well | 4x6 | 1 [0..3] | 8 | 7 | 1 | 116 | No | Standard | 17 |
| `w03_l12` | Sunrise Steps Alcove | 5x4 | 0 [0..3] | 7 | 5 | 2 | 116 | No | Standard | 15 |
| `w03_l13` | Sunrise Steps Spire | 5x6 | 1 [0..3] | 7 | 5 | 2 | 117 | No | Standard | 21 |
| `w03_l14` | Sunrise Steps Passage | 5x6 | 2 [0..3] | 7 | 5 | 2 | 124 | No | Standard | 16 |
| `w03_l15` | Sunrise Steps Cistern | 4x4 | 2 [0..3] | 6 | 5 | 1 | 88 | No | Breather | 17 |
| `w03_l16` | Sunrise Steps Drift | 6x4 | 2 [0..3] | 7 | 5 | 2 | 125 | No | Standard | 22 |
| `w03_l17` | Sunrise Steps Sanctum | 5x6 | 3 [0..3] | 10 | 9 | 1 | 131 | No | Standard | 31 |
| `w03_l18` | Sunrise Steps Landing | 5x4 | 2 [0..3] | 10 | 7 | 3 | 165 | No | Standard | 23 |
| `w03_l19` | Sunrise Steps Chamber | 6x6 | 2 [0..3] | 10 | 7 | 3 | 173 | No | Standard | 22 |
| `w03_l20` | Sunrise Steps Overlook | 4x4 | 0 [0..3] | 6 | 4 | 2 | 106 | No | Breather | 13 |
| `w04_l01` | Driftwood Canal Court | 5x5 | 3 [0..3] | 5 | 3 | 1 | 87 | No | Standard | 22 |
| `w04_l02` | Driftwood Canal Terrace | 5x5 | 0 [0..3] | 5 | 3 | 1 | 87 | No | Standard | 19 |
| `w04_l03` | Driftwood Canal Basin | 5x5 | 1 [0..3] | 5 | 3 | 1 | 88 | No | Standard | 25 |
| `w04_l04` | Driftwood Canal Causeway | 5x4 | 3 [0..3] | 5 | 3 | 1 | 88 | No | Standard | 25 |
| `w04_l05` | Driftwood Canal Gate | 5x4 | 0 [0..3] | 5 | 4 | 1 | 72 | No | Breather | 24 |
| `w04_l06` | Driftwood Canal Walk | 6x4 | 0 [0..3] | 7 | 5 | 1 | 106 | No | Standard | 17 |
| `w04_l07` | Driftwood Canal Steps | 5x5 | 0 [0..3] | 7 | 5 | 1 | 108 | No | Standard | 26 |
| `w04_l08` | Driftwood Canal Bridge | 6x6 | 0 [0..3] | 8 | 6 | 1 | 119 | No | Standard | 35 |
| `w04_l09` | Driftwood Canal Mirror | 5x4 | 0 [0..3] | 9 | 7 | 1 | 128 | No | Standard | 27 |
| `w04_l10` | Driftwood Canal Arch | 5x4 | 0 [0..3] | 5 | 3 | 1 | 88 | No | Breather | 25 |
| `w04_l11` | Driftwood Canal Well | 5x6 | 1 [0..3] | 7 | 4 | 2 | 129 | No | Standard | 47 |
| `w04_l12` | Driftwood Canal Alcove | 6x4 | 0 [0..3] | 8 | 5 | 1 | 134 | No | Standard | 29 |
| `w04_l13` | Driftwood Canal Spire | 5x4 | 0 [0..3] | 9 | 6 | 1 | 144 | No | Standard | 27 |
| `w04_l14` | Driftwood Canal Passage | 6x5 | 1 [0..3] | 9 | 6 | 1 | 145 | No | Standard | 34 |
| `w04_l15` | Driftwood Canal Cistern | 5x4 | 1 [0..3] | 6 | 3 | 1 | 112 | No | Breather | 17 |
| `w04_l16` | Driftwood Canal Drift | 5x6 | 1 [0..3] | 10 | 7 | 1 | 155 | No | Standard | 34 |
| `w04_l17` | Driftwood Canal Sanctum | 6x6 | 2 [0..3] | 9 | 5 | 2 | 167 | No | Standard | 59 |
| `w04_l18` | Driftwood Canal Landing | 5x4 | 3 [0..3] | 11 | 7 | 2 | 184 | No | Standard | 41 |
| `w04_l19` | Driftwood Canal Chamber | 5x4 | 0 [0..3] | 12 | 8 | 2 | 194 | No | Standard | 40 |
| `w04_l20` | Driftwood Canal Overlook | 5x4 | 3 [0..3] | 6 | 3 | 1 | 114 | No | Breather | 25 |
| `w05_l01` | Lantern Locks Court | 6x6 | 0 [0..3] | 6 | 5 | 1 | 101 | No | Standard | 18 |
| `w05_l02` | Lantern Locks Terrace | 6x5 | 1 [0..3] | 6 | 5 | 1 | 101 | No | Standard | 19 |
| `w05_l03` | Lantern Locks Basin | 6x6 | 3 [0..3] | 7 | 6 | 1 | 112 | No | Standard | 28 |
| `w05_l04` | Lantern Locks Causeway | 6x6 | 2 [0..3] | 7 | 6 | 1 | 113 | No | Standard | 30 |
| `w05_l05` | Lantern Locks Gate | 5x5 | 0 [0..3] | 5 | 4 | 1 | 89 | No | Breather | 10 |
| `w05_l06` | Lantern Locks Walk | 5x5 | 1 [0..3] | 8 | 7 | 1 | 122 | No | Standard | 24 |
| `w05_l07` | Lantern Locks Steps | 5x6 | 2 [0..3] | 8 | 7 | 1 | 124 | No | Standard | 38 |
| `w05_l08` | Lantern Locks Bridge | 6x5 | 1 [0..3] | 8 | 7 | 1 | 124 | No | Standard | 39 |
| `w05_l09` | Lantern Locks Mirror | 6x5 | 2 [0..3] | 7 | 5 | 2 | 130 | No | Standard | 29 |
| `w05_l10` | Lantern Locks Arch | 5x5 | 0 [0..3] | 6 | 5 | 1 | 100 | No | Breather | 12 |
| `w05_l11` | Lantern Locks Well | 6x6 | 0 [0..3] | 9 | 8 | 1 | 132 | No | Standard | 25 |
| `w05_l12` | Lantern Locks Alcove | 6x5 | 3 [0..3] | 8 | 6 | 2 | 142 | No | Standard | 39 |
| `w05_l13` | Lantern Locks Spire | 5x6 | 2 [0..3] | 10 | 9 | 1 | 143 | No | Standard | 34 |
| `w05_l14` | Lantern Locks Passage | 6x5 | 3 [0..3] | 9 | 7 | 2 | 149 | No | Standard | 23 |
| `w05_l15` | Lantern Locks Cistern | 5x5 | 0 [0..3] | 8 | 7 | 1 | 123 | No | Breather | 30 |
| `w05_l16` | Lantern Locks Drift | 5x6 | 0 [0..3] | 9 | 7 | 2 | 151 | No | Standard | 33 |
| `w05_l17` | Lantern Locks Sanctum | 6x5 | 3 [0..3] | 10 | 8 | 2 | 162 | No | Standard | 40 |
| `w05_l18` | Lantern Locks Landing | 6x5 | 2 [0..3] | 11 | 9 | 2 | 171 | No | Standard | 33 |
| `w05_l19` | Lantern Locks Chamber | 6x6 | 2 [0..3] | 12 | 10 | 2 | 181 | No | Standard | 35 |
| `w05_l20` | Lantern Locks Overlook | 5x5 | 2 [0..3] | 8 | 7 | 1 | 126 | No | Breather | 50 |
| `w06_l01` | Twin Tides Court | 5x5 | 3 [0..3] | 7 | 6 | 1 | 104 | No | Standard | 26 |
| `w06_l02` | Twin Tides Terrace | 6x6 | 2 [0..3] | 6 | 5 | 1 | 105 | No | Standard | 21 |
| `w06_l03` | Twin Tides Basin | 7x5 | 2 [0..3] | 7 | 6 | 1 | 115 | No | Standard | 19 |
| `w06_l04` | Twin Tides Causeway | 6x5 | 3 [0..3] | 7 | 6 | 1 | 129 | No | Standard | 31 |
| `w06_l05` | Twin Tides Gate | 5x5 | 2 [0..3] | 5 | 4 | 1 | 71 | No | Breather | 20 |
| `w06_l06` | Twin Tides Walk | 7x5 | 2 [0..3] | 11 | 10 | 1 | 145 | No | Standard | 30 |
| `w06_l07` | Twin Tides Steps | 7x6 | 2 [0..3] | 8 | 5 | 3 | 150 | No | Standard | 27 |
| `w06_l08` | Twin Tides Bridge | 7x5 | 2 [0..3] | 10 | 8 | 2 | 166 | No | Standard | 38 |
| `w06_l09` | Twin Tides Mirror | 6x5 | 3 [0..3] | 12 | 10 | 2 | 174 | No | Standard | 40 |
| `w06_l10` | Twin Tides Arch | 5x5 | 1 [0..3] | 6 | 5 | 1 | 80 | No | Breather | 15 |
| `w06_l11` | Twin Tides Well | 6x6 | 2 [0..3] | 9 | 5 | 4 | 177 | No | Standard | 20 |
| `w06_l12` | Twin Tides Alcove | 6x6 | 2 [0..3] | 9 | 5 | 4 | 178 | No | Standard | 25 |
| `w06_l13` | Twin Tides Spire | 5x6 | 3 [0..3] | 10 | 7 | 3 | 181 | No | Standard | 23 |
| `w06_l14` | Twin Tides Passage | 6x6 | 2 [0..3] | 10 | 7 | 3 | 182 | No | Standard | 26 |
| `w06_l15` | Twin Tides Cistern | 5x5 | 1 [0..3] | 6 | 5 | 1 | 81 | No | Breather | 21 |
| `w06_l16` | Twin Tides Drift | 7x5 | 2 [0..3] | 10 | 6 | 4 | 188 | No | Standard | 28 |
| `w06_l17` | Twin Tides Sanctum | 7x5 | 2 [0..3] | 11 | 8 | 3 | 192 | No | Standard | 27 |
| `w06_l18` | Twin Tides Landing | 7x6 | 3 [0..3] | 15 | 10 | 5 | 258 | No | Standard | 40 |
| `w06_l19` | Twin Tides Chamber | 6x6 | 3 [0..3] | 16 | 12 | 4 | 275 | No | Standard | 44 |
| `w06_l20` | Twin Tides Overlook | 5x5 | 2 [0..3] | 8 | 4 | 4 | 166 | No | Breather | 16 |
| `w07_l01` | Saltglass Walk Court | 6x6 | 1 [0..3] | 6 | 4 | 2 | 111 | No | Standard | 20 |
| `w07_l02` | Saltglass Walk Terrace | 5x5 | 2 [0..3] | 6 | 4 | 2 | 111 | No | Standard | 18 |
| `w07_l03` | Saltglass Walk Basin | 7x5 | 3 [0..3] | 8 | 7 | 1 | 115 | No | Standard | 31 |
| `w07_l04` | Saltglass Walk Causeway | 5x6 | 1 [0..3] | 8 | 7 | 1 | 128 | No | Standard | 40 |
| `w07_l05` | Saltglass Walk Gate | 5x5 | 1 [0..3] | 6 | 5 | 1 | 92 | No | Breather | 16 |
| `w07_l06` | Saltglass Walk Steps | 6x6 | 3 [0..3] | 8 | 6 | 2 | 131 | No | Standard | 19 |
| `w07_l07` | Saltglass Walk Steps | 5x7 | 1 [0..3] | 7 | 5 | 2 | 133 | No | Standard | 19 |
| `w07_l08` | Saltglass Walk Bridge | 7x5 | 2 [0..3] | 8 | 6 | 2 | 144 | No | Standard | 28 |
| `w07_l09` | Saltglass Walk Mirror | 7x6 | 2 [0..3] | 9 | 8 | 1 | 148 | No | Standard | 97 |
| `w07_l10` | Saltglass Walk Arch | 5x5 | 2 [0..3] | 5 | 4 | 1 | 95 | No | Breather | 23 |
| `w07_l11` | Saltglass Walk Well | 5x5 | 3 [0..3] | 9 | 7 | 2 | 154 | No | Standard | 24 |
| `w07_l12` | Saltglass Walk Alcove | 6x7 | 1 [0..3] | 9 | 7 | 2 | 164 | No | Standard | 87 |
| `w07_l13` | Saltglass Walk Spire | 7x7 | 2 [0..3] | 13 | 12 | 1 | 168 | No | Standard | 49 |
| `w07_l14` | Saltglass Walk Passage | 6x6 | 1 [0..3] | 9 | 7 | 2 | 169 | No | Standard | 44 |
| `w07_l15` | Saltglass Walk Cistern | 5x5 | 2 [0..3] | 7 | 6 | 1 | 118 | No | Breather | 36 |
| `w07_l16` | Saltglass Walk Drift | 5x6 | 0 [0..3] | 11 | 9 | 2 | 173 | No | Standard | 21 |
| `w07_l17` | Saltglass Walk Sanctum | 5x7 | 0 [0..3] | 11 | 9 | 2 | 175 | No | Standard | 32 |
| `w07_l18` | Saltglass Walk Landing | 7x6 | 2 [0..3] | 14 | 12 | 2 | 196 | No | Standard | 48 |
| `w07_l19` | Saltglass Walk Chamber | 6x7 | 1 [0..3] | 13 | 10 | 3 | 202 | No | Standard | 41 |
| `w07_l20` | Saltglass Walk Overlook | 5x5 | 0 [0..3] | 8 | 7 | 1 | 124 | No | Breather | 17 |
| `w08_l01` | Moonpull Basin Court | 5x7 | 0 [0..3] | 6 | 6 | 0 | 77 | No | Standard | 12 |
| `w08_l02` | Moonpull Basin Terrace | 5x6 | 1 [0..3] | 6 | 5 | 1 | 110 | No | Standard | 16 |
| `w08_l03` | Moonpull Basin Causeway | 6x6 | 0 [0..3] | 8 | 7 | 1 | 117 | No | Standard | 28 |
| `w08_l04` | Moonpull Basin Causeway | 6x5 | 2 [0..3] | 7 | 6 | 1 | 123 | No | Standard | 34 |
| `w08_l05` | Moonpull Basin Gate | 5x5 | 2 [0..3] | 5 | 4 | 1 | 72 | No | Breather | 26 |
| `w08_l06` | Moonpull Basin Walk | 7x6 | 2 [0..3] | 7 | 5 | 2 | 127 | No | Standard | 36 |
| `w08_l07` | Moonpull Basin Steps | 5x6 | 0 [0..3] | 9 | 8 | 1 | 129 | No | Standard | 41 |
| `w08_l08` | Moonpull Basin Bridge | 6x6 | 1 [0..3] | 9 | 8 | 1 | 145 | No | Standard | 43 |
| `w08_l09` | Moonpull Basin Mirror | 7x7 | 3 [0..3] | 9 | 7 | 2 | 153 | No | Standard | 72 |
| `w08_l10` | Moonpull Basin Arch | 5x5 | 1 [0..3] | 6 | 5 | 1 | 81 | No | Breather | 22 |
| `w08_l11` | Moonpull Basin Well | 7x5 | 2 [0..3] | 8 | 5 | 3 | 169 | No | Standard | 33 |
| `w08_l12` | Moonpull Basin Alcove | 5x5 | 3 [0..3] | 10 | 8 | 2 | 189 | No | Standard | 50 |
| `w08_l13` | Moonpull Basin Spire | 5x7 | 2 [0..3] | 12 | 10 | 2 | 199 | No | Standard | 83 |
| `w08_l14` | Moonpull Basin Passage | 5x5 | 2 [0..3] | 11 | 7 | 4 | 202 | No | Standard | 34 |
| `w08_l15` | Moonpull Basin Cistern | 5x5 | 2 [0..3] | 6 | 5 | 1 | 100 | No | Breather | 45 |
| `w08_l16` | Moonpull Basin Drift | 5x6 | 3 [0..3] | 11 | 8 | 3 | 217 | No | Standard | 52 |
| `w08_l17` | Moonpull Basin Sanctum | 6x6 | 1 [0..3] | 12 | 8 | 4 | 222 | No | Standard | 93 |
| `w08_l18` | Moonpull Basin Landing | 5x5 | 1 [0..3] | 12 | 9 | 3 | 223 | No | Standard | 117 |
| `w08_l19` | Moonpull Basin Chamber | 7x6 | 3 [0..3] | 17 | 13 | 4 | 322 | No | Standard | 214 |
| `w08_l20` | Moonpull Basin Overlook | 5x5 | 0 [0..3] | 7 | 6 | 1 | 108 | No | Breather | 32 |
| `w09_l01` | Clockwork Spire Court | 5x5 | 3 [0..3] | 6 | 4 | 1 | 99 | No | Standard | 34 |
| `w09_l02` | Clockwork Spire Terrace | 6x7 | 0 [0..3] | 7 | 4 | 1 | 124 | No | Standard | 27 |
| `w09_l03` | Clockwork Spire Basin | 5x7 | 2 [0..3] | 8 | 5 | 2 | 137 | No | Standard | 35 |
| `w09_l04` | Clockwork Spire Causeway | 7x6 | 0 [0..3] | 10 | 8 | 1 | 142 | No | Standard | 49 |
| `w09_l05` | Clockwork Spire Gate | 5x5 | 1 [0..3] | 5 | 3 | 1 | 86 | No | Breather | 14 |
| `w09_l06` | Clockwork Spire Walk | 5x5 | 2 [0..3] | 9 | 6 | 2 | 151 | No | Standard | 56 |
| `w09_l07` | Clockwork Spire Steps | 5x6 | 2 [0..3] | 9 | 6 | 2 | 152 | No | Standard | 60 |
| `w09_l08` | Clockwork Spire Bridge | 5x6 | 2 [0..3] | 11 | 9 | 1 | 153 | No | Standard | 59 |
| `w09_l09` | Clockwork Spire Mirror | 5x6 | 3 [0..3] | 10 | 7 | 2 | 159 | No | Standard | 47 |
| `w09_l10` | Clockwork Spire Arch | 5x5 | 0 [0..3] | 6 | 4 | 1 | 97 | No | Breather | 23 |
| `w09_l11` | Clockwork Spire Well | 5x5 | 1 [0..3] | 9 | 5 | 1 | 166 | No | Standard | 63 |
| `w09_l12` | Clockwork Spire Alcove | 5x7 | 1 [0..3] | 10 | 6 | 2 | 183 | No | Standard | 95 |
| `w09_l13` | Clockwork Spire Passage | 6x5 | 1 [0..3] | 13 | 10 | 1 | 193 | No | Standard | 83 |
| `w09_l14` | Clockwork Spire Passage | 7x6 | 0 [0..3] | 13 | 10 | 1 | 199 | No | Standard | 117 |
| `w09_l15` | Clockwork Spire Cistern | 5x5 | 1 [0..3] | 8 | 6 | 1 | 122 | No | Breather | 48 |
| `w09_l16` | Clockwork Spire Drift | 7x6 | 1 [0..3] | 13 | 9 | 2 | 213 | No | Standard | 95 |
| `w09_l17` | Clockwork Spire Sanctum | 5x6 | 1 [0..3] | 13 | 8 | 3 | 231 | No | Standard | 95 |
| `w09_l18` | Clockwork Spire Landing | 6x6 | 0 [0..3] | 16 | 12 | 3 | 239 | No | Standard | 58 |
| `w09_l19` | Clockwork Spire Chamber | 5x7 | 2 [0..3] | 13 | 8 | 3 | 239 | No | Standard | 141 |
| `w09_l20` | Clockwork Spire Overlook | 5x5 | 2 [0..3] | 7 | 4 | 2 | 127 | No | Breather | 30 |
| `w10_l01` | Sanctuary Court | 6x7 | 0 [0..1] | 8 | 7 | 1 | 101 | No | Standard | 19 |
| `w10_l02` | Sanctuary Terrace | 7x7 | 1 [0..3] | 9 | 8 | 1 | 128 | No | Standard | 24 |
| `w10_l03` | Sanctuary Basin | 7x8 | 3 [1..3] | 9 | 7 | 2 | 151 | No | Standard | 33 |
| `w10_l04` | Sanctuary Causeway | 8x8 | 3 [1..3] | 10 | 7 | 3 | 157 | No | Standard | 19 |
| `w10_l05` | Sanctuary Gate | 6x6 | 0 [0..3] | 6 | 5 | 1 | 79 | No | Breather | 11 |
| `w10_l06` | Sanctuary Walk | 8x6 | 2 [0..3] | 10 | 6 | 4 | 200 | No | Standard | 29 |
| `w10_l07` | Sanctuary Steps | 6x6 | 3 [0..3] | 11 | 7 | 3 | 202 | No | Standard | 40 |
| `w10_l08` | Sanctuary Bridge | 8x8 | 3 [0..3] | 13 | 10 | 2 | 202 | No | Standard | 75 |
| `w10_l09` | Sanctuary Mirror | 6x8 | 3 [0..3] | 11 | 8 | 3 | 205 | No | Standard | 54 |
| `w10_l10` | Sanctuary Arch | 6x6 | 2 [0..3] | 6 | 5 | 1 | 105 | No | Breather | 23 |
| `w10_l11` | Sanctuary Well | 7x7 | 3 [0..3] | 13 | 9 | 3 | 208 | No | Standard | 50 |
| `w10_l12` | Sanctuary Alcove | 8x8 | 0 [0..3] | 11 | 7 | 3 | 225 | No | Standard | 55 |
| `w10_l13` | Sanctuary Spire | 8x8 | 3 [0..3] | 13 | 9 | 4 | 233 | No | Standard | 23 |
| `w10_l14` | Sanctuary Passage | 8x8 | 3 [0..3] | 13 | 9 | 3 | 234 | No | Standard | 84 |
| `w10_l15` | Sanctuary Cistern | 6x6 | 1 [0..3] | 7 | 5 | 2 | 114 | No | Breather | 52 |
| `w10_l16` | Sanctuary Drift | 8x6 | 0 [0..3] | 14 | 10 | 4 | 252 | No | Standard | 48 |
| `w10_l17` | Sanctuary Sanctum | 7x7 | 0 [0..2] | 16 | 11 | 2 | 263 | No | Standard | 116 |
| `w10_l18` | Sanctuary Landing | 8x7 | 1 [0..3] | 15 | 11 | 4 | 265 | No | Standard | 43 |
| `w10_l19` | Sanctuary Chamber | 8x8 | 3 [0..3] | 20 | 15 | 5 | 327 | No | Standard | 58 |
| `w10_l20` | Sanctuary Overlook | 6x6 | 1 [0..3] | 8 | 6 | 2 | 131 | No | Breather | 21 |
