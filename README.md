# Realistic Tree Generator for Unity

Grow realistic trees procedurally inside Unity — pick a species, set a seed, tune a few sliders, and bake a reusable prefab. No external tools, no modeling, no import/export round-trips.

![Oak, pine, birch and dead tree generated at seed 12345](docs/hero-species.png)

*The four species in Unity 6.3, seed 12345 — leaf-shaped foliage, matte materials. Screenshots from your projects very welcome.*

> **🧪 Early access — testers wanted.** This is a young package (v0.2.0) and
> feedback from real projects is exactly what it needs next. Install it below,
> run **GameObject > Realistic Tree Generator > Create Species Demo Row**, and
> open an issue with a screenshot plus the triangle counts from your Console.
> Bug reports, species requests and "it worked on Unity X" reports are all
> equally welcome.

## Species presets

| Species | Triangles (seed 12345) |
| --- | ---: |
| Oak | 5,466 |
| Pine | 5,992 |
| Birch | 5,466 |
| Dead tree | 2,646 |

Counts measured by running the generator headlessly; your seed and parameters will change them. The pine uses a leader-branch model — a near-vertical trunk with rings of side branches, longer at the bottom and shorter at the top — so it grows conical instead of round, at roughly 6k triangles.

## Install

Requires Unity 2022.3 or newer.

**Via OpenUPM** (recommended — you get updates in Package Manager):

```
openupm add com.tahafeyzi.realistic-tree-generator
```

Or add the OpenUPM registry manually: **Edit > Project Settings > Package Manager**, add registry `https://package.openupm.com` with scope `com.tahafeyzi`, then install **Realistic Tree Generator** from **Window > Package Manager > My Registries**.

**Via git URL:**

1. In Unity, open **Window > Package Manager**.
2. Click **+** and choose **Add package from git URL**.
3. Paste:

```
https://github.com/taha-feyzi/Realistic-Tree-Generator.git
```

## Quick start

**See all four species at once:** choose **GameObject > Realistic Tree Generator > Create Species Demo Row**. Oak, pine, birch and dead tree are built side by side, and each tree's triangle count and size are printed to the Console.

**Grow your own:**

1. Create an empty GameObject.
2. Add the **Tree Generator** component.
3. Pick a species (or **Custom**), change the seed, and hit **Regenerate** — the same seed always grows the same tree.
4. Tune height, trunk radius and curve, branch levels, angle, length/radius ratios, foliage density, leaf size and colors until it looks right.
5. Click **Bake Prefab** to save the tree as a prefab under `Assets/GeneratedTrees`.

## How it works

The generator is a Weber–Penn-style parametric brancher (the model behind Blender's Sapling add-on): per-level branch counts, angles, length and radius ratios, curvature and an "attraction up" term that makes branches droop or reach for the sky. Species presets are just parameter sets, so an oak becomes a pine by changing numbers, not code. Foliage is leaf cards clustered at branch tips, with density, size and color variation as sliders.

## Status and roadmap

Early but usable: species presets, deterministic seeds, custom inspector, one-click demo row and prefab baking are in. Planned next:

- LOD generation and billboard impostors
- Wind shader (trunk sway, branch motion, leaf flutter)
- More species presets
- Forest painter: scatter many varied trees in one stroke

Feedback, issues and new species presets are very welcome — if you grow a tree you like, share its seed and parameters.

## License

MIT. Built by [Taha Feyzi](https://github.com/taha-feyzi).

---

Research background: [docs/research-article.md](docs/research-article.md)
*The four species in Unity 6.3, seed 12345 — leaf-shaped foliage, matte materials. 
