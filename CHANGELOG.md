# Changelog

## [Unreleased]

### Added
- Leaf-shaped foliage: the default foliage material now uses a
  procedurally generated leaf-cluster texture (individual alpha-clipped
  leaf shapes with midribs and per-leaf shading, drawn in code — no binary
  asset), tinted by the leaf color. Leader trees such as pine get a needle
  variant. Leaf cards no longer read as plain green squares. A custom
  foliage material, if assigned, is used untouched.

### Fixed
- Shiny, pale foliage: the default bark and foliage materials are now
  fully matte (smoothness/glossiness 0, metallic 0, specular highlights
  and environment reflections off). URP Lit's default smoothness made
  leaves look grey-blue and glossy where the light hit them. The leaf
  texture is also brighter and more saturated green, so foliage reads
  clearly green (birch lighter, pine darker) instead of washed out.
- Missing `.meta` files for README, LICENSE, package.json, CHANGELOG and
  the docs folder, which made Unity log "has no meta file, but it's in an
  immutable folder" errors on install.
- Bake Prefab now also saves the generated leaf texture as an asset, so
  baked prefabs keep their leaves after reloading the project.

## [0.2.0] - 2026-12-31

Early-access release — looking for testers and feedback.

### Added
- Leader-branch model (`leaderDominance` parameter): the trunk continues as a
  near-vertical leader with whorls of side branches, so pines grow conical.
  Pine preset now measures 5,992 triangles at seed 12345 (was ~61k) and
  `height` means the tree's actual height for leader trees.
- One-click species demo: **GameObject > Realistic Tree Generator > Create
  Species Demo Row** builds oak, pine, birch and dead tree side by side and
  logs each tree's triangle count and size to the Console.
- Product README with install/quick-start and measured triangle counts.
- Issue templates for bug reports and feature/species requests.

### Fixed
- Branch triangle winding (bark could be invisible from outside due to
  backface culling).
- Branch ring orientation twisting/pinching at joints.
- Safety cap of 24,000 branch segments so extreme settings cannot freeze Unity.
- Regenerate leaking generated meshes/materials.
- Bake Prefab losing default in-memory materials; material copies are now
  saved as assets.

### Changed
- Birch preset: fuller foliage.

### Known limitations
- Leaf color variation is stored in vertex colors; default URP Lit/Standard
  materials do not apply it yet (custom shader planned).
- No LODs or wind shader yet — both are on the roadmap.

## [0.1.0] - 2026-12-28

### Added
- Core procedural tree generator (Weber-Penn style parametric branching)
- Species presets: Oak, Pine, Birch, Dead Tree
- Deterministic seed support
- Foliage as crossed leaf cards with color variation
- Custom editor inspector: species picker, Regenerate, Random Seed, Bake Prefab
- Bake Prefab saves the mesh, a prefab, and a trunk capsule collider
