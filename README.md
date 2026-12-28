# Growing Realistic Trees in Unity: Why I'm Building a Procedural Tree Generator

Every 3D game needs trees. And almost every indie developer has felt the same pain: hand-modeling trees is slow, asset-store tree packs look identical in every game, and the industry-standard tool, SpeedTree, is powerful but expensive and complex for a small team.

I previously built [Topdown-Movment-Map-Generator](https://github.com/taha-feyzi/Topdown-Movment-Map-Generator), a Unity package that generates maps for top-down games. This project applies the same idea to 3D: **a Unity package that grows realistic trees procedurally** — pick a species, set a seed, tune a few sliders, and bake a game-ready prefab with LODs and wind.

This article is the research behind the tool: the algorithms, the existing solutions, and the design decisions.

## The three classic algorithms

### 1. L-Systems (Lindenmayer Systems)

Introduced by biologist Aristid Lindenmayer in 1968, L-systems model growth as string rewriting. You start with an axiom (a starting string) and production rules that replace symbols each iteration. A "turtle" then interprets the final string: `F` draws a branch segment, `+`/`-` rotate, `[` and `]` push/pop the current position to create branches.

L-systems are the fastest way to generate large numbers of trees, and stochastic/parametric variants make each tree unique. Their weakness is control: making a tree fill a specific silhouette is awkward, because the shape emerges from grammar rules rather than from an explicit target form.

### 2. Space Colonization

Space colonization grows a tree toward attraction points scattered inside a crown volume. Each iteration, branches extend toward nearby points, and points that get reached are removed. Because branches compete for space, the result looks organic, and the crown shape is directly controllable through the envelope you scatter points in.

It is the best fit for broadleaf crowns that must fill a defined shape. The trade-off is speed and parameter sensitivity: thousands of attraction points mean more computation per tree, and strongly drooping "weeping" trees are hard to produce.

### 3. Weber–Penn Parametric Model

The Weber–Penn model (1995), best known as the basis of Blender's Sapling add-on, describes a tree with per-level parameters: number of child branches, down angle, spiral rotation angle, length ratio, taper, curvature, and an "attraction up" term that makes branches droop or reach upward. Crown shape is controlled by shape-ratio curves (conical, spherical, flame, and so on).

It sits between the other two: fast like L-systems, but with intuitive, species-like parameters that artists can reason about. Changing a handful of numbers turns an oak into a pine.

## What already exists

| Tool | Platform | Notes |
| --- | --- | --- |
| SpeedTree | Standalone + engine plugins | Industry standard; deep wind/LOD pipeline, but paid and complex |
| [ez-tree](https://github.com/dgreenheck/ez-tree) | Web (Three.js) | Popular open-source generator with a live editor; not a Unity package |
| [SeedThree](https://github.com/SkyeShark/SeedThree) | Web (WebGPU) | Species presets, LODs, glTF export; early alpha |
| [TreeGen Studio](https://github.com/SamG-Coder/ProcThreeTree) | Web + engine plugins | Huge preset library and export pipeline; very large scope |
| [AdaptableTrees](https://github.com/paternostrox/AdaptableTrees) | Unity | Space-colonization trees that avoid obstacles, but no foliage |
| Blender Sapling | Blender | Weber–Penn trees, but requires a Blender round-trip per tree |

The gap is clear: **there is no lightweight, Unity-native package focused on realistic trees with foliage, LODs, wind, and one-click prefab baking** that an indie developer can install from a Git URL and use in minutes.

## Design of this tool

**Core generator.** A Weber–Penn-style parametric brancher as the default engine, because its parameters map naturally to species presets. Space colonization is planned as an alternative mode for shaped crowns.

**Species presets.** Oak, pine, birch, palm, dead tree, and more — each preset is just a parameter set, so users can save and share their own.

**Realistic foliage.** Leaf cards clustered at branch tips with alpha-tested materials, per-species leaf textures, and color variation. Foliage density is a slider, not a modeling task.

**Game-ready output.**
- Automatic LOD chain (full mesh → reduced mesh → billboard impostor)
- Wind animation via vertex shader weights (trunk sway, branch motion, leaf flutter)
- Collision capsule generated from trunk radius and height
- One-click "Bake Prefab" that saves the tree as a reusable asset
- Deterministic seeds: the same seed always grows the same tree

**Editor experience.** A custom inspector with live preview: change the seed or any slider and the tree regrows immediately in the scene. No external tools, no export/import round-trips.

## Roadmap

1. Parametric branch generator with seed support
2. Foliage system (leaf cards, density, color variation)
3. Species presets and preset saving
4. LOD generation and billboard impostors
5. Wind shader
6. Space colonization mode
7. Forest painter: scatter many trees with variation in one stroke

## References

- Prusinkiewicz & Lindenmayer, *The Algorithmic Beauty of Plants* (1990)
- Weber & Penn, "Creation and Rendering of Realistic Trees" (SIGGRAPH 1995)
- Runions, Lane & Prusinkiewicz, "Modeling Trees with a Space Colonization Algorithm" (2007)
- Nuić et al., "Algorithms for Procedural Generation and Display of Trees" (MIPRO 2019)

---

*Built by [Taha Feyzi](https://github.com/taha-feyzi). Contributions and species presets are welcome.*
