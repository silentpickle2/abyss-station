# Abyssal Station 14 — Design Document

Abyssal Station 14 is a total conversion of [Frontier Station 14](https://github.com/new-frontiers-14/frontier-station-14) that moves the game from space to the deep ocean of an alien moon. It keeps the classic Space Station 14 crew experience and adds Frontier-style independent submarine crews, expeditions and persistent money.

See [ROADMAP.md](ROADMAP.md) for milestone ordering.

---

## 1. Project conventions

| Topic | Decision |
|---|---|
| Base | Fork of Frontier Station 14 (`upstream` remote). Frontier updates are merged every 1–2 months. |
| License | AGPLv3, inherited from Frontier. Source must be public to anyone playing on a hosted server. |
| Code namespace | New content goes in `_Abyss` folders: `Content.*/_Abyss/`, `Resources/Prototypes/_Abyss/`, `Resources/Textures/_Abyss/`, `Resources/Locale/en-US/_Abyss/`. |
| Upstream edits | Mark them with `// Abyss` / `// End Abyss` in C#, `# Abyss` in YAML, and `Abyss: OLD<NEW` for changed values. Large C# additions go in partial classes. |
| Assets | Most are CC-BY-SA 3.0. Keep the attribution in every `meta.json`. Derived sprites stay CC-BY-SA. Check each asset's license before reusing it, since some are CC-BY-NC-SA. |
| Art pipeline | 1) Recolor and edit existing sprites first. 2) PixelLab for new 32×32 items, mobs and clothing. 3) Blender renders for large multi-direction objects (subs, leviathans, big machines), reduced to pixel art. |

---

## 2. Setting and tone

- **Where:** a corporate research and mining habitat built into the wall of a vast trench on an ocean moon covered in ice.
- **Why the corp is there:** to mine hydrothermal vent minerals and to study relics left by a precursor civilization.
- **Tone:** corporate deep-sea horror. Pressure dread, darkness, things in the deep, and a company that cares more about its quotas than its staff.

---

## 3. Round structure

- **The habitat:** one corporate habitat staffed with classic SS14 departments.
- **Sub crews:** independent crews (Frontier's contractors and pilots) buy submersibles at the shipyard and run expeditions out of the habitat.
- **Arrival:** latejoiners ride a descent pod down from the surface platform. It replaces the arrivals shuttle.
- **Round end:** an ascent sub has to undock and climb to the surface. It replaces the evac shuttle and can be breached or sabotaged.
- **Economy:** Frontier's persistent bank is kept. Sub crews progress by buying better subs and gear rated for greater depth. Habitat crew are paid into the same account.

### 3.1 Command and jobs (proposed mapping)

| Abyss role | Replaces |
|---|---|
| Habitat Director | Captain |
| Operations Chief | Head of Personnel |
| Chief Engineer | Chief Engineer |
| Chief Medical Officer | Chief Medical Officer |
| Research Director | Research Director |
| Security Chief | Head of Security |
| Logistics Officer | Quartermaster |
| Corporate Liaison | Frontier Station Representative |
| Hull Engineer | Station Engineer |
| Flood Control Technician | Atmospheric Technician |
| Medical Doctor / Chemist / Hyperbaric Technician | Medical Doctor / Chemist / (new) |
| Marine Researcher / Xenobiologist | Scientist |
| Logistics Technician / Vent Miner | Cargo Technician / Salvage Specialist |
| Corporate Security Officer / Warden / Detective | Security Officer / Warden / Detective |
| Maritime Patrol (Sheriff, Deputies, …) | Frontier NFSD (polices the open water and sub crews) |
| Sub Captain / Contractor / Pilot | Frontier Captain / Contractor / Pilot |
| Service roles | Kept, with renames where it fits the setting |

### 3.2 Antagonists

- **Saboteurs:** reskinned traitors, working for a rival corporation.
- **Rival-corp strike team:** the nuclear operatives equivalent.
- **Pirate subs:** Frontier's pirates.
- **Hostile fauna and eldritch events.**

---

## 4. Core systems

### 4.1 Flood system

- **Storage:** each tile has a water level from 0 to 100%. It lives inside the existing per-tile atmos data (`TileAtmosphere` / `GridAtmosphereComponent`), so it reuses atmos processing, airtightness and scheduling.
- **Water and air:** water pushes out breathable volume. A fully flooded tile can't be breathed, and drowning applies.
- **The ocean tile:** tiles outside a grid act as an endless ocean at the local depth's pressure. This replaces the vacuum "space" tile.
- **Breaches scale with depth.** The shallow zones get slow seam leaks. The abyss gets high-pressure jets that knock people down and flood a room in seconds.
- **Pumps and bulkheads:**
  - Compartment pumps can be wired up to drain rooms.
  - Watertight bulkheads have to be sealed by hand and won't close on someone standing in them.
  - Doors under a large pressure difference are hard to open.
- **Subs:** subs are grids too, so they flood exactly like the habitat.

### 4.2 Depth zones

- **Zones:** shelf, twilight, midnight, abyss. Going deeper means more pressure, less light, nastier fauna and better loot.
- **Crush ratings:** subs, diving suits and mechs each have one.
  - A sub below its rating stresses its hull tiles, which start leaking.
  - A diver below their suit's rating takes pressure damage.

### 4.3 Diving (replaces EVA)

- **Light scuba gear:** you swim freely, with drag.
- **Heavy diving suits:** they sink and walk along the seafloor. More armour and a deeper rating. This is the magboots-versus-jetpack split.
- **Underwater scooters:** handheld propulsion for divers.
- **Dive mech:** a walking pressure mech for the seafloor with drill and grapple arms. It can be carried inside larger subs.

### 4.4 Medical: decompression sickness

- Deep dives build up a *nitrogen load* status.
- Coming back up or re-entering the habitat too fast causes the bends: pain, stuns and organ damage.
- Treatment is a hyperbaric chamber in medbay.

### 4.5 Power and life support

- **Main engine:** a geothermal vent plant. It fails with scalding water, floods and pressure blowouts.
- **Tidal turbines:** replace solars.
- **Compact fission reactor:** the high-output, high-risk option.
- **Oxygen:** made by electrolysis of seawater.
- **Drinking water:** made by desalination.
- **On subs:** a small reactor or battery bank. The crew splits power between engines, sonar, weapons and life support.

### 4.6 Sonar and noise

- **The console:** the shuttle radar console becomes sonar.
  - *Passive mode* shows nearby terrain faintly.
  - *Active ping* shows more detail and range, but alerts fauna and pirates.
- **Noise sources:** these give off a noise value that fauna AI listens for within a radius:
  - sub engines (scaled by throttle)
  - sonar pings
  - gunfire and explosions
  - machinery
- **Noise meter:** the sub helm shows the current noise level.
- **Blind-piloting events:** sonar or cameras fail, so the pilot steers on instruments while the crew calls out positions.

### 4.7 Sub weapons

- Crewed weapon stations: coilguns, torpedo tubes, depth charges.
- One crewmember aims from a console. Another loads ammunition by hand at the loader.

### 4.8 The world

- **Main map:** a large procedural seafloor of rock walls, trenches, kelp and caves. Subs have to navigate around the terrain.
- **Outposts:** prefab habitat modules (corridors, airlocks, scanner room, grow bay) that sub crews can deploy as a forward base. They last one round only.

### 4.9 Expeditions

- **Sites:** sunken wrecks, precursor ruins, hydrothermal vent fields, ice caves and abyssal trenches. These reskin Frontier's dungeon themes.
- **Missions:** salvage retrieval, specimen capture, relic recovery and eliminating a threat.
- **Depth gating:** deeper missions need subs rated for that depth.

### 4.10 Science

- **Relics:** upstream's xenoarchaeology system reskinned as precursor relics.
  - *New triggers:* a pressure change, submersion in water.
  - *New effects:* flooding a room, spawning fauna, a localized pressure bubble.
- **Scanner:** a handheld scanner. Scanning fragments, creatures and relics earns research points and occasionally unlocks a hidden tech node.
- **Specimen tanks:** containment tanks replace the slime pens. Creatures escape if containment breaches.

### 4.11 Economy and resources

- Ore and vent mining replace asteroid mining, done with subs, divers and mechs.
- Frontier's market, bounty, trade and mail systems are kept and reskinned.

### 4.12 Fauna

- **Ambient wildlife:** fish, jellies and crabs. Some can be farmed or eaten.
- **Predators:** eels, angler-type hunters and swarming biters.
- **Leviathans:** huge roaming creatures that hunt subs and can ram hulls.
- **Eldritch and precursor entities:** found in the deep zone only. Includes mimics and things heard on the radio.

### 4.13 Visuals

- **Outside:** near-black. Ambient light falls off by depth zone. Light comes from helmet lamps, sub floodlights and bioluminescent creatures.
- **Effects outside:** a blue-green tint, animated caustics and floating particles.
- **Inside:** flooded interior tiles show a translucent waterline overlay scaled to their water level.

---

## 5. Explicitly out of scope (for now)

These were considered and left out. They can be revisited later.

- Ballast and buoyancy
- A terror/sanity meter
- Currents and storms
- Lore logs and beacons
- Fishing and aquaculture
- Persistent outposts
- Personal blueprints
- Full dive-gas simulation
