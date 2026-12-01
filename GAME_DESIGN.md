# Bee Game – Core Design

## 1. Core rules

| # | Rule |
|---|------|
| R1 | **One player = one hive.** A player can never own or control a second hive. |
| R2 | **Goal = growth.** Grow your colony (bees, honey, territory, queen quality). |
| R3 | **Resources are limited.** Flower patches hold finite nectar and refill slowly. Attacks exist only to fight over these limited resources. |
| R4 | **Queen succession.** When a new queen is born in your hive, she takes over your hive. The old queen leaves with a swarm and founds a new hive that is **always friendly** to you (an AI ally, not a second hive for you). |

---

## 2. Entities

```
Player
 └── Hive (exactly 1)
      ├── Queen (exactly 1)
      ├── Bees: workers, guards, drones
      ├── Brood: eggs, larvae, pupae
      ├── Storage: honey, pollen, wax
      ├── Territory: claimed flower patches
      └── Relations: score with every other hive (-100..+100)

World (generated from a seed)
 ├── Zones (garden, field, forest, farm, town, pond, meadow)
 ├── FlowerPatches (limited nectar, refill rate, bloom season)
 ├── Hives (player hives + AI hives + ally hives from swarms)
 ├── Predators / events
 └── Clock (day/night, season, weather)
```

### Hive
```js
hive = {
  id, ownerId,                 // ownerId = playerId, or "AI"
  type: "player" | "ai" | "ally",   // ally = founded by your old queen
  parentHiveId,                // for ally hives: the hive it swarmed from
  position,
  level,                       // 1..10, unlocks capacity
  capacity,                    // max bees before it must swarm
  queen: { id, age, traits: { layRate, gentleness, diseaseResist } },
  bees:  { workers, guards, drones },
  brood: { eggs, larvae, pupae, queenCells },
  storage: { honey, pollen, wax },
  territory: [patchId, ...],
  relations: { [hiveId]: score },
  protectedUntil               // new-player shield
}
```

### Flower patch (the limited resource)
```js
patch = {
  id, zone, position,
  nectar, maxNectar,           // finite
  refillPerDay,                // slow regrowth
  bloomSeasons: ["spring", "summer"],
  ownerHiveId | null,          // who controls it
  control: { [hiveId]: foragerCount }  // contest strength
}
```

---

## 3. Growth (R2)

**Growth score** = bees + honey + territory size + hive level + number of ally hives.

| Hive level | Capacity | Unlock |
|-----------|----------|--------|
| 1 | 2,000 | Basic foraging |
| 2 | 5,000 | Guards, defense |
| 3 | 10,000 | Raids |
| 5 | 25,000 | Queen cells, swarming |
| 10 | 60,000 | Max |

Level up by spending **wax + honey** to build more comb.

Growth loop:
```
Forage nectar → make honey → feed brood → more workers
     → claim more patches → build comb (level up) → more capacity
```

---

## 4. Limited resources and attacks (R3)

Attacks have only **two targets**. You cannot attack a hive "just because".

### 4.1 Patch fight: take control of a flower patch
- Allowed when a patch you want is **owned by another non-friendly hive**.
- Strength = foragers + guards sent × energy.
- The winner owns the patch. The loser's bees on it retreat or die.

### 4.2 Robbing raid: steal honey
- Allowed only when **resources are scarce**: your honey < 30% of what you need for winter, **or** it is a dearth period (summer gap or autumn).
- Only the target's **surplus honey** can be stolen. Each hive has a **protected winter reserve** that can never be stolen, so no player gets wiped out.
- Attack power = attackers × energy. Defense = guards × entrance bonus + help from allies.

### 4.3 Protection rules
- New players get a **3-day shield**.
- A hive can't be raided again for **12 hours** after a raid.
- **Friendly and ally hives can never be attacked.**

### 4.4 Relations
```
-100 ─── -30 ─── +30 ─── +100
 RIVAL   NEUTRAL  FRIENDLY  (ALLY = locked at +100)
```
| Action | Change |
|-------|--------|
| Gift honey | +10 |
| Help defend | +20 |
| Share a flower location | +5 |
| Forage in their patch | -2 |
| Patch fight | -20 |
| Robbing raid | -40 |

---

## 5. Queen succession (R4)

```
Hive full (bees ≥ capacity) and level ≥ 5
        │
        ▼
Workers build queen cells (player can also order this)
        │  16 days
        ▼
New queen emerges → she is now YOUR queen (hive stays yours)
        │
        ▼
Old queen leaves with a swarm (~40% of workers + some honey)
        │
        ▼
Scouts pick a new site: empty land or a friendly area only
        │
        ▼
Ally hive founded (type "ally", AI-controlled, relation locked at +100)
```

### Swarm rules
- The old queen can settle **only on an empty site or in friendly territory**. Never in rival territory.
- If no valid site exists, the swarm waits on a branch. Each day there costs bees and honey.
- The ally hive is **not controlled by the player** (R1 holds), but it always:
  - defends you when you are raided,
  - shares its flower patches with you,
  - sends you a honey gift sometimes,
  - can never be attacked by you or attack you.
- **Ally hives count toward your growth score.** Good swarming is a way to grow.

### Trade-off
- **Cost:** you lose ~40% of workers right away.
- **Gain:** a new queen with new traits from her mating flight, plus a permanent ally.

### New queen traits
On her mating flight she mates with drones from nearby hives, and her traits are mixed from them:
- Mating near **friendly** hives gives a better chance of gentle, disease-resistant bees.
- Mating near **rival** hives gives a better chance of aggressive, strong-guard bees.

---

## 6. Game loop (server tick)

```
every tick:
  clock.advance()                 // time, season, weather
  for patch in patches: patch.refill()
  for hive in hives:
     brood.develop()              // egg → larva → pupa → bee
     bees.age()                   // job by age: nurse → builder → guard → forager
     foragers.collect()           // pull from patches; contest if shared
     honey.consume()              // eat, heat/cool
     checkSwarm()                 // R4
     if hive.type != "player": ai.decide()   // trade, defend, patch fight, raid
  resolveFights()
  updateRelations()
  save()
```

---

## 7. Code structure (planned)

```
bee-game/
├── client/                 # browser game
│   ├── index.html
│   ├── src/
│   │   ├── main.js         # boot, game loop
│   │   ├── render/         # map, bees, hive view, UI
│   │   ├── input/          # flying controls
│   │   └── net/            # talks to server
├── server/
│   ├── src/
│   │   ├── index.js        # server entry, websockets
│   │   ├── world/          # seed generation, zones, patches, clock
│   │   ├── hive/           # hive model, brood, bees, storage
│   │   ├── systems/        # foraging, combat, relations, swarming
│   │   ├── ai/             # AI and ally hive behaviour
│   │   └── auth/           # login
│   └── db/                 # saved worlds, players, hives
├── shared/                 # rules and constants used by both sides
│   ├── rules.js            # R1–R4 checks
│   └── constants.js        # capacity, rates, scores
└── GAME_DESIGN.md
```

## 8. Build order
1. Single-player: world from a seed, one hive, foraging, energy, growth.
2. AI hives, relations, patch fights, raids.
3. Queen succession → ally hives.
4. Login and multiplayer.
5. Seasons, events, balancing.
