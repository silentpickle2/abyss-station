# Abyssal Station 14 — Roadmap

Each milestone should be playable when it's finished. See [DESIGN.md](DESIGN.md) for the details of each system.

## M0 — Setup
- [x] Fork Frontier (`silentpickle2/abyss-station`), clone it, and add the `upstream` remote
- [ ] Build and run a local client and server
- [x] Create the `_Abyss` folder structure
- [x] Branding: game name, window title, server preset, README/LEGAL (logo and lobby art still Frontier's)
- [x] Commit the design docs

## M1 — MVP: habitat, flood, dive
- [x] Ocean tile: tiles outside a grid act as endless water at the map's depth pressure
- [x] Flood system v1: per-tile water level inside atmos, air displacement, spreading through non-airtight tiles, breaches, drowning
- [x] Waterline overlay for flooded tiles, plus a basic tint and darkness outside
- [x] Scuba gear and swimming movement with drag
- [ ] Seafloor map with one small habitat (main sector is now an ocean map; Frontier outpost is the stand-in habitat; a real habitat map needs hand-mapping)
- [x] Classic jobs added or renamed according to the mapping in DESIGN.md (sprites still upstream)
- [ ] Frontier ships kept as stand-ins for subs

## M2 — Depth and subs
- [x] Depth zones and crush ratings for subs, suits and divers (sector depth gradient 80 m to 1400 m)
- [x] Hull stress and leaks below crush depth
- [x] Sonar console (passive mode and active ping)
- [x] Noise system and the helm noise meter
- [x] Compartment pumps and watertight bulkheads (pumps delete water for now; discharge routing later)
- [x] Heavy diving suits that walk the seafloor, and underwater scooters
- [ ] Procedural seafloor terrain

## M3 — Departments
- [ ] Geothermal vent power plant, tidal turbines, fission reactor
- [x] Electrolysis and desalination life support (placeholder art, boards not yet researchable)
- [ ] Sub reactor and power distribution
- [x] Nitrogen load, the bends, hyperbaric chamber (placeholder chamber art)
- [ ] Split between Corporate Security and Maritime Patrol
- [ ] Descent pod for arrivals and the ascent sub for evac
- [ ] Cargo and logistics reskin

## M4 — Content
- [ ] Expedition themes and mission types
- [ ] Relic reskin of xenoarchaeology, with water-specific triggers and effects
- [ ] Handheld scanner feeding the tech tree
- [ ] Specimen containment tanks
- [ ] Ore and vent mining
- [ ] Dive mech
- [ ] Deployable outpost modules
- [x] Fauna: ambient wildlife, predators, leviathans (33 mobs, aquatic breathing, depth-zone spawning; ambient fish do not flee yet)

## M5 — Polish and antagonists
- [ ] Full visual pass: caustics, particulates, light falloff by depth
- [ ] Antagonist reskins (saboteurs, rival-corp strike team)
- [ ] Eldritch and precursor content for the deep zone
- [ ] Crewed sub weapons
- [ ] Blind-piloting events
- [ ] Sound and music pass
