# RAATIYA BATTLEGROUNDS — 3:14 AM (v0.1 Prototype)
## Season 1: "Ghanti Wali Haveli"

> *"Ward No. 9 dus saal se band hai. Wahan se ghanti baje to jawab mat dena."*

**Engine:** Unity 6 LTS (C#)  
**Target Platform:** Android (**Landscape only**, 60 FPS target)  
**Assets:** 100% built-in Unity primitives + procedural audio/textures (zero external or copyrighted assets).

---

## Kya Bana Hai (v0.1)

1. **Player Character (TPP):** Capsule-based survivor character (warm khaki/olive colours, raat me saaf dikhta hai) with smooth third-person follow camera & SphereCast wall-collision avoidance.
2. **Controls (Mobile Landscape + Unity Editor):** Multi-touch safe left joystick, right-side drag camera look pad, Jump / Run / Crouch / Torch buttons, aur PC Editor testing ke liye keyboard/mouse support.
3. **Map — Ghanti Wali Haveli:**
   - Central badi haveli: outer walls, entrance gate (`GHANTI WALI HAVELI`), open courtyard, 6 rooms, aur iron-barred locked **`WARD NO. 9`** room (3D `TextMesh` sign ke saath).
   - **Bell Tower (Ghanti Tower):** Procedural cone bell + sphere clapper jo ghanti bajne par hilti hai.
   - **8 village houses**, roads, village well, low compound walls, 15 dead trees, aur map boundary walls.
   - **Lit Diyas (Safe Points):** Gate, courtyard, altar, well, aur bell tower ke paas warm flickering point lights.
4. **Night Atmosphere:** Dark blue exponential fog, trilight ambient lighting, cool dim moonlight, procedural moon orb & stars.
5. **Torch System:** Handheld Spot Light, battery dheere khatm hoti hai, low battery par flicker karti hai, aur kisi bhi lit diya ke paas khade hone par automatic recharge hoti hai.
6. **60-Second Ghanti Event:** Har 60 second me procedural bell sound bajta hai, bell swing karti hai, saare diyas 5 second ke liye flicker karte hain, screen par bada alert aata hai: **`GHANTI BAJI... JAWAB MAT DENA`**, aur bhoot active ho jata hai.
7. **Ghost AI:** Ward No. 9 me band semi-transparent black shadow figure (glowing red eyes). Ghanti bajne par random dark corner me spawn hokar player ki taraf aati hai. Torch light seedha uspe pade to **freeze** ho jati hai! Touch kare to damage + screen shake + red flash + hit sound. Diya ke paas HP dheere wapas badhti hai.
8. **HUD (Landscape 1920x1080):** Health bar, Torch battery bar, Ghanti countdown timer, 4-second start intro (`Season 1 — Ghanti Wali Haveli` + rule text), damage flash, aur retry overlay.

### Abhi NAHI Banaya Gaya (Next Phases)
Guns, shooting, bots, shrinking zone, multiplayer, main menu, login — ye sab agle prompts me add honge.

---

## Folder Structure

```
Assets/
├── Scripts/
│   ├── Player/   (MobileInput.cs, PlayerMovement.cs, PlayerHealth.cs, TorchController.cs)
│   ├── Camera/   (CameraController.cs)
│   ├── Horror/   (DiyaSafePoint.cs, GhantiEventManager.cs, GhostAI.cs, ProceduralAudio.cs)
│   ├── UI/       (VirtualJoystick.cs, TouchLookPad.cs, GameHUD.cs)
│   └── Editor/   (RaatiyaSceneBuilder.cs)
├── Materials/    (Auto-generated materials, BellConeMesh, UI sprites)
└── Scenes/       (Season1_GhantiWaliHaveli.unity)
```

---

## Controls

### Android (Landscape)
| Control | Kaam |
|---|---|
| Left Virtual Joystick | Chalna / ghoomna |
| Right Side Drag | Camera ghumana (TPP look) |
| **JUMP** | Koodna |
| **RUN** | Daudna toggle |
| **CROUCH** | Jhukna toggle |
| **TORCH** | Torch ON / OFF |

### Unity Editor (PC Testing)
| Key / Action | Kaam |
|---|---|
| `W A S D` / Arrow Keys | Chalna |
| Right Side Mouse Drag (ya `L` dabakar mouse move) | Camera ghumana |
| `Space` | Jump |
| `Shift` (hold) | Run |
| `C` | Crouch toggle |
| `F` | Torch ON / OFF |
| `G` | Quick test shortcut: Ghanti turant bajane ke liye |
| `R` | Death ke baad Respawn |

---

## Scene Kaise Banayein aur Test Karein

1. Apne **Unity 6 LTS** project me is folder ke `Assets/` files copy karein (ya is repo root ko Unity Hub se open karein).
2. Top menu bar me click karein: **`Raatiya > Build Season 1 Prototype Scene`**.
3. Automatically `Assets/Scenes/Season1_GhantiWaliHaveli.unity` ban kar open ho jayega (Landscape settings + sab materials + references wired!).
4. Game view ko **Landscape (16:9 / 1920x1080)** par rakhein aur **Play** dabayein.

### Quick Test Checklist
- [ ] Start me 4 second tak `"Season 1 — Ghanti Wali Haveli"` aur rule text dikhta hai.
- [ ] Character aage/peeche/left/right chalta hai aur character clearly visible hai.
- [ ] Camera smooth follow karta hai aur deewar ke andar nahi ghusta.
- [ ] Jump, Run, Crouch sab kaam karte hain.
- [ ] Torch ON/OFF hoti hai, battery kam hoti hai, diya ke paas recharge hoti hai.
- [ ] Locked **WARD NO. 9** ke iron bars ke peeche ghost aur red eyes dikhte hain.
- [ ] 60 second par (ya `G` press karne par) ghanti bajti hai, bell hilti hai, diyas flicker karte hain, aur `"GHANTI BAJI... JAWAB MAT DENA"` aata hai.
- [ ] Ghost bahar aakar player ki taraf badhta hai, torch marne par **freeze** hota hai, aur touch karne par damage + red flash + shake hota hai.
