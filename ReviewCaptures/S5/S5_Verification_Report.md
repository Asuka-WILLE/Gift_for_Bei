# S5 Automated Verification Report (M5_TuanziAI)
- Timestamp: 2026-12-10 21:10:56
- Engine: 2022.3.61t15 | Graphics: NVIDIA GeForce RTX 5070 Ti Laptop GPU (Direct3D11)

- [PASS] **M5_TuanziAI Strict Decoupling**: References ONLY Core + TuanziVisual (0 forbidden cross-module/TMP refs)
- [PASS] **S5 URP Shaders Compilation (0 Errors)**: TuanTuanTown/SpeechBubble=OK, TuanTuanTown/MoodIcon=OK, TuanTuanTown/DynamicText=OK, TuanTuanTown/DropRing=OK, TuanTuanTown/FaceDecal=OK, TuanTuanTown/SoftToonLit=OK
- [PASS] **Shared GPU-Instanced Bubble Materials & Clamped Icon Atlas**: BubbleMat=True, IconMat=True, TextMat=True, Atlas=512x256 Mips=1
- [PASS] **EditorBuildSettings Preserves S1/S2/S4/S5 Scenes**: Count=14, S1=True, S2=True, S4=True, S5=True
- [PASS] **S5 Scene, Starter Town, 5 BuildingDropZones & Pre-Baked NavMesh**: Camera=True, GridCtrl=True, Grabber=True, Coord=True, Buildings=5, DropZones=5, Tuanzis=6
- [PASS] **10 Professions & 23 Accessories Dynamic Wardrobe + Sprout Toggle**: UniqueAccessories=23/23, ProfSwaps=True, SproutToggle=True, MaxAngleErr=2.50deg
- [PASS] **3D Mood/Quip Bubbles (Chinese Text + 8 Icons + Zero Colliders + SortingGroup + Hat Clearance)**: Visible=True, Colliders=0, SortingGroup=True, LayerOrder=True, ClearsChefHat=True, AutoHidden=True
- [PASS] **Needs Thresholds, Efficiency Multipliers, Slacking & Pout Strike FSM**: Energetic1.2x=True, Hungry0.5xCry=True, AteRecovered=True, SlackSleep=True, PoutCheekPuff15s=True
- [PASS] **Road Area 3 Preference, Speed Boost & Multi-Worker Spaced Slots**: RoadArea=3, OnRoad=True, OffRoad=True, PathOK=True, RoadSpeed=3.55m/s, GrassSpeed=2.63m/s, SlotMinDist=1.40m
- [PASS] **M3 Grab Interrupts Slack_Sleep, DropZone Assigns Chef & Roof Throw Safe Ejection**: SlackStart=True, GrabInterrupted=True, ZoneAimed=True, AssignedChefWorking=True, RoofEjectedWalkable=True
- [PASS] **M4 Dynamic Town Awareness (UnderConstruction -> Complete -> Relocate -> Demolish)**: BuilderWhileUnderConst=True, UpgradedFarmer=True, RelocateZoneMoved=True, DemolishCleaned=True
- [PASS] **100-Tuanzi AI + URP Stress Benchmark (>= 60 FPS)**: 100 costumed AI Tuanzis rendered 60 URP frames at 267.5 FPS

## Overall Result: ALL CHECKS PASSED
