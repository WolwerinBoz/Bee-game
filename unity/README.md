# Bee Game – Unity project (Phase 1)

Phase 1 goal: **does it feel good and real to be a bee?** One small garden, one bee, real flight values.
See `GAME_DESIGN.md` → section 39 (Build order) and section 8 (Physics).

## What is here (Phase 1, steps 1–3)

```
unity/Assets/BeeGame/
├── Core/        Pure C# simulation (no Unity code). Same rules will run on the server.
│   ├── Math/    Vec3, BeeMath, deterministic Noise
│   ├── Bee/     BeeConstants (real values), FlightModel, FlightEnergetics,
│   │            ThoraxThermal (muscle warm-up, chill coma), HoneyStomach, BeeSimulation
│   └── World/   GameClock (2 h days, 1-week seasons), SunCalculator (real sun),
│                ClimateModel (air temperature), WindModel (wind + gusts)
├── Runtime/     Unity components
│   ├── WorldEnvironment   clock, sun, temperature, wind for the scene
│   ├── SunLight           points the directional light from the real sun position
│   ├── WindShelter        trigger volume with less wind (behind trees, plants)
│   ├── BeeController      runs one bee: input → simulation → collisions, landing, take-off
│   ├── BeeInput           phone touch controls + keyboard/mouse in the editor
│   ├── BeeCamera          chase camera at bee scale
│   ├── BeeWings           wing animation
│   ├── BeeDebugHud        tuning panel (energy, crop, muscle temp, speed, wind, sun, clock)
│   └── Landable           surface type (flower, bark, ground…)
└── Editor/
    └── PrototypeSceneBuilder   menu "BeeGame → Build Phase 1 Prototype Scene"
```

Scale: **1 Unity unit = 10 cm** (`WorldScale.UnitsPerMeter`). A bee is ~0.15 units long.
Axes: X = east, Y = up, Z = north.

## No PC? Build in the cloud

See **[CLOUD_BUILD.md](CLOUD_BUILD.md)**: Unity Build Automation builds an Android app from this repository, set up from a phone browser.

## Set up on a PC (one time)

1. Install **Unity Hub** and **Unity 6 (6000.0 LTS)** with **Android Build Support** (and **iOS Build Support** on a Mac).
2. In Unity Hub: **Add → Add project from disk** → choose this `unity` folder. Open it with Unity 6.
   Unity creates the missing project files (`ProjectSettings`, `Packages`, `Library`) on first open.
3. **Window → Package Manager → Unity Registry** and install:
   - **Universal RP** (URP)
   - **Input System** (when Unity asks to enable the new input backend, click **Yes**; it restarts)
4. Turn on URP: **Assets → Create → Rendering → URP Asset (with Universal Renderer)**, then
   **Edit → Project Settings → Graphics → Default Render Pipeline** → choose the new URP asset
   (also set it in **Quality** for each level).
   *Optional: you can skip URP for the first test; the scene builder also works with the built-in pipeline.*
5. Menu **BeeGame → Build Phase 1 Prototype Scene**. It creates `Assets/BeeGame/Scenes/Phase1Prototype.unity`.
6. Press **Play**.
7. Commit the `.meta` files and `ProjectSettings/` and `Packages/` folders Unity created (they are needed by everyone).

## Controls

| Action | Phone | Keyboard (editor) |
|---|---|---|
| Take off / land | Button bottom-right | **F** |
| Turn | Left thumb stick left/right | **A / D** |
| Speed (forward / hover / back) | Left thumb stick up/down | **W / S** |
| Climb / descend | Right thumb drag up/down | **Space / Left Shift** (or C) |

The mouse works like one finger in the editor.

## What to try

- **Take off from the ground.** The bee starts warm (35 °C, as if she just left the hive) and lifts off at once.
- **Cold start:** select **World Environment** and set *Temperature Offset C* to −8, then on the **Bee** set *Start Thorax C* to 15.
  Press F: the bee shivers first (watch "Flight muscles" on the panel) and only takes off at 30 °C.
  Make it colder and she can't warm up at all (chill coma below 10 °C).
- **Wind:** raise *Wind Base Speed* to 5–6 m/s. Hover (no stick) and the bee drifts; fly into the wind and ground speed drops.
  Fly behind the tree: there is less wind there (wind shelter).
- **Energy:** set *Start Fuel Sugar Mg* on the Bee to 0. She has only blood sugar (~6 minutes of flight), then she falls.
- **Day and night:** set *Time Scale* on World Environment to 200 to watch the sun move. Try different seasons and latitudes.
- **Landing:** press F while flying: the bee descends gently and lands on whatever is below (blossom, rock, ground, tree).

## Real values used (tune in `Core/Bee/BeeConstants.cs`)

| Value | Used |
|---|---|
| Body mass | 100 mg |
| Crop (honey stomach) | 60 mg |
| Pollen baskets | 20 mg |
| Top speed | 7.5 m/s (27 km/h), lower when loaded |
| Flight power | 450 W/kg → ~10 mg sugar per hour |
| Take-off muscle temperature | ≥ 30 °C |
| Chill coma | < 10 °C |
| Day length | 2 real hours per game day |

## Core tests

The simulation core is tested outside Unity with .NET 8:

```
cd tests/BeeGame.Core.Tests
dotnet test
```

## Next steps (Phase 1)

4. Flowers with real nectar/pollen values, flower clock, UV view, foraging.
5. Hive interior: comb cells, unloading, honey drying, bee bread, brood.
6. Replace shapes with realistic art (bee model, flowers, terrain), macro camera look.
7. Tune on a real mid-range phone (60 fps target).
