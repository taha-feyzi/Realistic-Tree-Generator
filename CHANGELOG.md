# Changelog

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
