# Abyssal Station 14

Abyssal Station 14 is an underwater total conversion of [Frontier Station 14](https://github.com/new-frontiers-14/frontier-station-14), itself a fork of [Space Station 14](https://github.com/space-wizards/space-station-14), running on the [Robust Toolbox](https://github.com/space-wizards/RobustToolbox) engine written in C#.

Instead of a space station, the crew runs a corporate habitat at the bottom of an alien ocean: hull breaches flood, divers replace spacewalkers, and independent submarine crews dive into the dark for salvage, relics and profit.

- Design document: [docs/abyss/DESIGN.md](docs/abyss/DESIGN.md)
- Roadmap: [docs/abyss/ROADMAP.md](docs/abyss/ROADMAP.md)

## Contributing

New content goes in `_Abyss` folders (for example `Content.Server/_Abyss/`, `Resources/Prototypes/_Abyss/`). Changes to files from upstream (Frontier or Space Station 14) must be marked with comments, following the same convention as Frontier's [CONTRIBUTING.md](CONTRIBUTING.md), using `Abyss` as the marker:

- C#: `// Abyss` for single lines, `// Abyss: description` … `// End Abyss` for blocks
- YAML / FTL: `# Abyss` on its own line
- Changed values: `# Abyss: OLD<NEW`

## Building

1. Clone this repo:
```shell
git clone https://github.com/silentpickle2/abyss-station.git
```
2. Go to the project folder and run `RUN_THIS.py` to initialize the submodules and load the engine:
```shell
cd abyss-station
python RUN_THIS.py
```
3. Compile the solution:

Build the server using `dotnet build` (requires the .NET 10 SDK).

[More detailed instructions on building the project.](https://docs.spacestation14.com/en/general-development/setup.html)

## License

Abyssal Station 14 is licensed under AGPLv3, inherited from Frontier Station. Code in `_Abyss` folders is AGPLv3. Read [LEGAL.md](LEGAL.md) for legal information regarding code licensing, including a table of attributions for each namespace within the codebase.

Code taken from Emberfall was specifically relicensed under MIT terms with [permission from MilonPL](https://github.com/new-frontiers-14/frontier-station-14/pull/3607)

[2fca06eaba205ae6fe3aceb8ae2a0594f0effee0](https://github.com/new-frontiers-14/frontier-station-14/commit/2fca06eaba205ae6fe3aceb8ae2a0594f0effee0) was pushed on July 1, 2024 at 16:04 UTC

Most assets are licensed under [CC-BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) unless stated otherwise. Assets have their license and copyright specified in the metadata file. For example, see the [metadata for a crowbar](Resources/Textures/Objects/Tools/crowbar.rsi/meta.json).

Note that some assets are licensed under the non-commercial [CC-BY-NC-SA 3.0](https://creativecommons.org/licenses/by-nc-sa/3.0/) or similar non-commercial licenses and will need to be removed if you wish to use this project commercially.
