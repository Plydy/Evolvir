[![Evolvir — a turquoise organism emerging from an industrial drain](https://img.itch.zone/aW1nLzM1Mjk1MTY0LnBuZw==/original/PbJuD5.png)](https://plydy.itch.io/evolvir)

# Evolvir

**[Download the free prototype on itch.io](https://plydy.itch.io/evolvir)** · Windows x64 & Android ARM64 · v0.1.0 · English & Polish

You wake up in the Waste Basin as a small mass of living tissue. The creatures hunting you carry the genetic material you need to escape. Defeat them, collect genome fragments and grow a body that can cross the ruins.

Evolvir is a single-player 3D action RPG with PS1-inspired low-poly graphics. It was built in Unity for a computer science engineering thesis on game programming. The central question was how to make evolution change both **what the player looks like** and **what the player can do**.

## Play the prototype

- **Windows** — Extract the entire ZIP and run `Evolvir.exe` from the extracted folder. Keep `Evolvir_Data` and the accompanying files together.
- **Android** — Install the APK on an ARM64 device. The game starts with touch controls. Use the left joystick to move and swipe on the right to turn the camera. Action buttons appear as abilities unlock.
- **Language** — Polish is the default. Open **Ustawienia → Język** to switch to English.

## How evolution works

The first major transformation happens in two steps. Defeating the Basin Warden gives Biomasa a two-legged form. Absorbing the Reactive Pool then unlocks sprinting and dashing. The escape route immediately puts both abilities to use.

Azyl connects six surrounding zones. Between expeditions, use the laboratory to craft genomes, equip mutations, trade with residents and take contracts. Track a contract in the journal to display its objective under the zone name.

<details>
<summary>First expedition walkthrough · spoilers</summary>

1. In **Strefa Odpadów**, collect three genome fragments from weak mutants. Pick up connective tissue for crafting and follow the yellow beacons to the Warden.
2. Defeat **Strażnik Strefy** and step into the glowing pool. When The Maw gives chase, follow the green beacons and dash from the marked edges to cross both gaps. Sprint and dash share stamina.
3. Interact with the exit to enter **Azyl**. Check the power requirement for **Zbadaj Twierdzę Recyklingu**.
4. Craft **Genom Pełzacza** in the laboratory. Select its thumbnail in the inventory and choose **Załóż**. Once you reach two power points, accept the contract.
5. Travel to **Twierdza Recyklingu**, complete the objective and return for your reward. Zone transitions save progress and current health.

</details>

## Desktop controls

| Action | Input |
| --- | --- |
| Move | WASD |
| Rotate camera / zoom | Hold right mouse button and drag / scroll wheel |
| Attack / interact | F or left click / E |
| Sprint / dash | Hold left Shift / Space |
| Use an ability | Q |
| Spit / Surge / Scan | 1 / 2 / 3 |
| Use a healing patch | H |
| Inventory / map / journal | I / M / J |
| Pause | Esc |

## Run from source

Use **Unity 6000.5.2f1** and the `experiment/evolvir-playable` branch.

```sh
git clone --branch experiment/evolvir-playable https://github.com/Plydy/Evolvir.git
```

1. In Unity Hub, open the cloned folder containing `Assets`, `Packages` and `ProjectSettings`. Wait for package import and compilation.
2. Open [WasteBasin.unity](Assets/Scenes/ExpeditionZones/WasteBasin.unity) or choose **Evolvir → Open or Generate Expedition**.
3. Press **Play**, then select **Rozpocznij wyprawę** or **Begin expedition**.

For a standalone build, open **File → Build Profiles**. Select Windows x64 or Android and keep WasteBasin first in the seven-scene list. Android requires Android Build Support with the SDK, NDK and OpenJDK from Unity Hub.

## Code guide

| Area | Start here |
| --- | --- |
| Expedition state, combat and travel | [ExpeditionSession](Assets/Runtime/Core/ExpeditionSession.cs) · [Travel](Assets/Runtime/Core/ExpeditionSession.Travel.cs) |
| Mutations and visible body changes | [ExpeditionProgress](Assets/Runtime/Systems/ExpeditionProgress.cs) · [OrganismVisual](Assets/Runtime/Core/OrganismVisual.cs) |
| Enemy behaviour | [ExpeditionEnemy](Assets/Runtime/Enemy/ExpeditionEnemy.cs) |
| Input and interface | [PlayerInputHandler](Assets/Runtime/Input/PlayerInputHandler.cs) · [ExpeditionHud](Assets/Runtime/UI/ExpeditionHud.cs) |
| Checkpoints | [ExpeditionSave](Assets/Runtime/Systems/Save/ExpeditionSave.cs) |
| Scene generation and validation | [ExpeditionBuilder](Assets/Editor/ExpeditionBuilder.cs) · [ExpeditionPlayCheck](Assets/Editor/ExpeditionPlayCheck.cs) |

## Verification

**Evolvir → Verify Expedition in Play Mode** regenerates expedition scenes before testing. Preserve any manual scene edits first. The check uses a temporary save slot and covers the chase, health transfer, crafting, equipment, quest tracking, reloading and shared stamina. Look for `Evolvir check passed` in the Unity Console.

The Android prototype was tested in BlueStacks 5 Pie 64-bit and on a physical OnePlus phone. The in-game counter recorded the following averages on the phone.

| Zone | Gameplay time | Mean FPS |
| --- | ---: | ---: |
| Azyl | 61 s | 29.9 |
| Strefa Odpadów | 60 s | 30.0 |
| Twierdza Recyklingu | 65 s | 29.9 |

These short samples describe one device. They do not measure brief frame drops or predict performance on other devices.

[Play Evolvir and leave feedback](https://plydy.itch.io/evolvir) · Developed by [Plydy](https://github.com/Plydy)
