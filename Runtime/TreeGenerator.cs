using System.Collections.Generic;
using UnityEngine;

namespace RealisticTreeGenerator
{
    /// <summary>
    /// Procedurally grows a realistic tree mesh from a seed and a parameter set.
    ///
    /// The branching model is a Weber-Penn style parametric brancher: each level
    /// spawns child branches with a configurable count, angle, length ratio,
    /// taper and upward attraction. Foliage is generated as crossed leaf cards
    /// clustered at branch tips, which keeps the triangle count game-friendly.
    ///
    /// Usage: add this component to a GameObject, pick a species or tune the
    /// parameters, and call <see cref="Generate"/>. In the editor, use the
    /// custom inspector to regenerate, randomize the seed, or bake a prefab.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    [AddComponentMenu("Realistic Tree Generator/Tree Generator")]
    public class TreeGenerator : MonoBehaviour
    {
        public TreeSpecies species = TreeSpecies.Oak;
        public TreeParameters parameters = TreeParameters.ForSpecies(TreeSpecies.Oak, 12345);

        [Tooltip("Optional custom bark material. A default colored material is created when empty.")]
        public Material barkMaterial;
        [Tooltip("Optional custom foliage material. When empty, a default material with a procedurally generated leaf-cluster texture (alpha-clipped leaf shapes, tinted by the leaf color) is created.")]
        public Material foliageMaterial;
        [Tooltip("Generate the tree automatically when the scene starts.")]
        public bool generateOnAwake = true;

        private struct BranchSegment
        {
            public Vector3 start;
            public Vector3 end;
            public float radiusStart;
            public float radiusEnd;
            public int depth;
        }

        // Safety cap: extreme inspector values (levels 7, 6 branches) would
        // otherwise grow hundreds of thousands of branches and freeze Unity.
        private const int MaxSegments = 24000;

        private readonly List<BranchSegment> _segments = new List<BranchSegment>();
        private readonly List<Vector3> _foliagePoints = new List<Vector3>();
        private readonly List<Material> _generatedMaterials = new List<Material>();
        private readonly List<Texture2D> _generatedTextures = new List<Texture2D>();
        private Mesh _generatedMesh;
        private System.Random _random;

        private void Awake()
        {
            if (generateOnAwake)
                Generate();
        }

        /// <summary>Applies a species preset, keeping the current seed.</summary>
        public void ApplySpecies(TreeSpecies newSpecies)
        {
            species = newSpecies;
            if (newSpecies != TreeSpecies.Custom)
                parameters = TreeParameters.ForSpecies(newSpecies, parameters.seed);
        }

        /// <summary>Grows the tree and assigns the resulting mesh.</summary>
        public void Generate()
        {
            _segments.Clear();
            _foliagePoints.Clear();
            _random = new System.Random(parameters.seed);

            float trunkLength = parameters.height * 0.38f;
            if (parameters.leaderDominance > 0f)
            {
                // A leader tree grows mostly upward, so scale the first
                // segment by the leader chain's total length: height then
                // means the tree's actual height, not a fraction of it.
                float ratio = LeaderLengthRatio();
                float chain = 0f;
                for (int i = 0; i <= parameters.levels; i++)
                    chain += Mathf.Pow(ratio, i);
                trunkLength = parameters.height / chain;
            }
            GrowBranch(Vector3.zero, Vector3.up, trunkLength, parameters.trunkRadius, 0, true);

            Mesh mesh = BuildMesh();
            mesh.name = $"Tree_{species}_{parameters.seed}";

            // Free the previous generated mesh/materials so repeated
            // Regenerate clicks in the editor do not leak assets.
            DestroyGenerated(_generatedMesh);
            foreach (Material generated in _generatedMaterials)
                DestroyGenerated(generated);
            _generatedMaterials.Clear();
            foreach (Texture2D generated in _generatedTextures)
                DestroyGenerated(generated);
            _generatedTextures.Clear();
            _generatedMesh = mesh;

            GetComponent<MeshFilter>().sharedMesh = mesh;
            GetComponent<MeshRenderer>().sharedMaterials = new[]
            {
                barkMaterial != null ? barkMaterial : TrackGenerated(CreateDefaultMaterial(parameters.barkColor, false)),
                foliageMaterial != null ? foliageMaterial : TrackGenerated(CreateDefaultMaterial(parameters.leafColor, true))
            };
        }

        private void GrowBranch(Vector3 origin, Vector3 direction, float length, float radius, int depth, bool isLeader)
        {
            if (_segments.Count >= MaxSegments)
            {
                _foliagePoints.Add(origin);
                return;
            }

            int steps = Mathf.Max(1, parameters.segmentsPerBranch);
            Vector3 position = origin;
            Vector3 dir = direction.normalized;
            float stepLength = length / steps;
            float curve = depth == 0 ? parameters.trunkCurve : parameters.branchCurve;
            bool leader = isLeader && parameters.leaderDominance > 0f;
            if (leader)
                curve *= 1f - parameters.leaderDominance * 0.7f; // leader stays straight

            for (int i = 0; i < steps; i++)
            {
                // Gentle organic bending plus upward/downward attraction.
                Vector3 bend = RandomPerpendicular(dir) * curve * RandomRange(0f, 1f);
                float attraction = parameters.attractionUp * (leader ? 0.3f : 1f);
                dir = (dir + bend + Vector3.up * attraction * 0.15f).normalized;

                Vector3 next = position + dir * stepLength;
                float t0 = (float)i / steps;
                float t1 = (float)(i + 1) / steps;
                _segments.Add(new BranchSegment
                {
                    start = position,
                    end = next,
                    radiusStart = Mathf.Lerp(radius, radius * parameters.branchRadiusRatio, t0),
                    radiusEnd = Mathf.Lerp(radius, radius * parameters.branchRadiusRatio, t1),
                    depth = depth
                });
                position = next;
            }

            bool isTip = depth >= parameters.levels;
            if (isTip)
            {
                _foliagePoints.Add(position);
                return;
            }

            // Foliage also clusters on outer branches, not only at the very tips.
            // Leader trees need it deeper in, or the whorls look bare.
            int foliageDepth = parameters.levels - (parameters.leaderDominance > 0f ? 3 : 1);
            if (depth >= foliageDepth)
                _foliagePoints.Add(position);

            if (leader)
            {
                GrowLeaderWhorl(position, dir, length, radius, depth);
                return;
            }

            // Side branches of a leader tree branch one less per level, so
            // their subtrees stay small next to the leader.
            int children = parameters.leaderDominance > 0f
                ? Mathf.Max(1, parameters.branchesPerLevel - 1)
                : parameters.branchesPerLevel;
            // The trunk splits into main limbs; deeper levels keep the same count
            // but get shorter and thinner through the ratios.
            for (int c = 0; c < children; c++)
            {
                float angle = parameters.branchAngle + RandomRange(-parameters.angleVariation, parameters.angleVariation);
                Vector3 axis = RandomPerpendicular(dir);
                Vector3 childDir = Quaternion.AngleAxis(angle, axis) * dir;
                // Spread children around the parent using the golden angle so
                // branches do not line up in one plane.
                childDir = Quaternion.AngleAxis(c * 137.5f + RandomRange(-20f, 20f), dir) * childDir;

                float childLength = length * parameters.branchLengthRatio * RandomRange(0.85f, 1.1f);
                float childRadius = radius * parameters.branchRadiusRatio;
                if (childRadius < 0.012f || childLength < 0.08f)
                {
                    _foliagePoints.Add(position);
                    continue;
                }
                GrowBranch(position, childDir, childLength, childRadius, depth + 1, false);
            }
        }

        private float LeaderLengthRatio()
        {
            return Mathf.Lerp(parameters.branchLengthRatio, 0.82f, parameters.leaderDominance);
        }

        /// <summary>
        /// One node of a leader tree: the trunk continues near-vertically as
        /// the leader, and a whorl of side branches leaves at the full branch
        /// angle. Side branches start four levels deeper, so each whorl is a
        /// small subtree and lower whorls (grown from longer leader segments)
        /// end up longest — that taper is what makes the crown conical.
        /// </summary>
        private void GrowLeaderWhorl(Vector3 position, Vector3 dir, float length, float radius, int depth)
        {
            float dominance = parameters.leaderDominance;

            float leaderAngle = parameters.branchAngle * (1f - dominance) + RandomRange(-3f, 3f);
            Vector3 leaderDir = Quaternion.AngleAxis(leaderAngle, RandomPerpendicular(dir)) * dir;
            float leaderLength = length * LeaderLengthRatio() * RandomRange(0.92f, 1.05f);
            float leaderRadius = radius * Mathf.Lerp(parameters.branchRadiusRatio, 0.8f, dominance);
            GrowBranch(position, leaderDir, leaderLength, leaderRadius, depth + 1, true);

            for (int c = 0; c < parameters.branchesPerLevel; c++)
            {
                float angle = parameters.branchAngle + RandomRange(-parameters.angleVariation, parameters.angleVariation);
                Vector3 childDir = Quaternion.AngleAxis(angle, RandomPerpendicular(dir)) * dir;
                childDir = Quaternion.AngleAxis(c * 137.5f + RandomRange(-20f, 20f), dir) * childDir;

                float childLength = length * parameters.branchLengthRatio * RandomRange(0.85f, 1.1f);
                float childRadius = radius * parameters.branchRadiusRatio * 0.8f;
                if (childRadius < 0.012f || childLength < 0.08f)
                {
                    _foliagePoints.Add(position);
                    continue;
                }
                GrowBranch(position, childDir, childLength, childRadius, depth + 4, false);
            }
        }

        private Mesh BuildMesh()
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var barkTriangles = new List<int>();
            var foliageTriangles = new List<int>();

            int radial = Mathf.Max(3, parameters.radialSegments);
            foreach (BranchSegment segment in _segments)
                AddBranchSegment(segment, radial, vertices, normals, uvs, colors, barkTriangles);

            if (parameters.foliageDensity > 0f)
            {
                foreach (Vector3 point in _foliagePoints)
                {
                    if (_random.NextDouble() > parameters.foliageDensity)
                        continue;
                    AddLeafCluster(point, vertices, normals, uvs, colors, foliageTriangles);
                }
            }

            var mesh = new Mesh
            {
                indexFormat = vertices.Count > 65000
                    ? UnityEngine.Rendering.IndexFormat.UInt32
                    : UnityEngine.Rendering.IndexFormat.UInt16
            };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(barkTriangles, 0);
            mesh.SetTriangles(foliageTriangles, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        private void AddBranchSegment(BranchSegment segment, int radial,
            List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs,
            List<Color> colors, List<int> triangles)
        {
            Vector3 axis = (segment.end - segment.start).normalized;
            // Deterministic tangent (not random): consecutive segments share
            // nearly the same axis, so their rings line up instead of twisting
            // and pinching at every joint.
            Vector3 reference = Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 tangent = Vector3.Cross(axis, reference).normalized;
            Vector3 bitangent = Vector3.Cross(axis, tangent).normalized;
            int baseIndex = vertices.Count;

            for (int ring = 0; ring < 2; ring++)
            {
                Vector3 center = ring == 0 ? segment.start : segment.end;
                float radius = ring == 0 ? segment.radiusStart : segment.radiusEnd;
                for (int i = 0; i <= radial; i++)
                {
                    float angle = (float)i / radial * Mathf.PI * 2f;
                    Vector3 normal = (tangent * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle)).normalized;
                    vertices.Add(center + normal * radius);
                    normals.Add(normal);
                    uvs.Add(new Vector2((float)i / radial, ring));
                    colors.Add(Color.white);
                }
            }

            int ringSize = radial + 1;
            for (int i = 0; i < radial; i++)
            {
                int a = baseIndex + i;
                int b = baseIndex + i + 1;
                int c = baseIndex + ringSize + i;
                int d = baseIndex + ringSize + i + 1;
                // Winding must face outward: with bitangent = axis x tangent,
                // (a, c, b) points inward and backface culling hides the bark.
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(b); triangles.Add(d); triangles.Add(c);
            }
        }

        private void AddLeafCluster(Vector3 center,
            List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs,
            List<Color> colors, List<int> triangles)
        {
            float size = parameters.leafSize * RandomRange(0.75f, 1.3f);
            Color color = Color.Lerp(parameters.leafColor,
                parameters.leafColor * RandomRange(0.7f, 1.35f),
                parameters.leafColorVariation);
            color.a = 1f;

            // Two crossed quads read as a volume of leaves from most angles
            // while costing only four triangles.
            for (int quad = 0; quad < 2; quad++)
            {
                Quaternion rotation = Quaternion.Euler(
                    RandomRange(-25f, 25f),
                    quad * 90f + RandomRange(-30f, 30f),
                    RandomRange(-25f, 25f));
                Vector3 right = rotation * Vector3.right * size * 0.5f;
                Vector3 up = rotation * Vector3.up * size * 0.5f;
                Vector3 normal = rotation * Vector3.forward;
                int baseIndex = vertices.Count;

                vertices.Add(center - right - up);
                vertices.Add(center + right - up);
                vertices.Add(center + right + up);
                vertices.Add(center - right + up);
                for (int i = 0; i < 4; i++)
                {
                    normals.Add(normal);
                    colors.Add(color);
                }
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(0f, 1f));

                triangles.Add(baseIndex); triangles.Add(baseIndex + 2); triangles.Add(baseIndex + 1);
                triangles.Add(baseIndex); triangles.Add(baseIndex + 3); triangles.Add(baseIndex + 2);
            }
        }

        private Material CreateDefaultMaterial(Color color, bool isFoliage)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            var material = new Material(shader);

            if (isFoliage)
            {
                // Leaf cards get a procedurally drawn leaf-cluster texture
                // with alpha-clipped leaf shapes, so the cards read as actual
                // leaves instead of green squares. Leader trees (pine) get
                // the needle variant. The texture is mostly luminance, so
                // the leaf color tints it; brighten the tint a little to
                // compensate for the texture's average shade below 1.
                Texture2D leafTexture = CreateLeafClusterTexture(parameters.leaderDominance > 0.5f);
                _generatedTextures.Add(leafTexture);
                if (material.HasProperty("_BaseMap"))
                    material.SetTexture("_BaseMap", leafTexture);
                if (material.HasProperty("_MainTex"))
                    material.SetTexture("_MainTex", leafTexture);
                color = new Color(
                    Mathf.Min(1f, color.r * 1.3f),
                    Mathf.Min(1f, color.g * 1.3f),
                    Mathf.Min(1f, color.b * 1.3f),
                    color.a);

                // Alpha clipping (cutout) on both URP Lit and Standard.
                if (material.HasProperty("_AlphaClip"))
                    material.SetFloat("_AlphaClip", 1f);
                if (material.HasProperty("_Surface"))
                    material.SetFloat("_Surface", 0f); // Opaque surface type.
                if (material.HasProperty("_Mode"))
                    material.SetFloat("_Mode", 1f); // Standard: Cutout.
                if (material.HasProperty("_Cutoff"))
                    material.SetFloat("_Cutoff", 0.5f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = 2450; // AlphaTest queue.
            }

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);
            if (isFoliage && material.HasProperty("_Cull"))
                material.SetFloat("_Cull", 0f); // Cull Off, so leaf cards show from both sides.

            // Bark and leaves are matte. URP Lit defaults to smoothness 0.5
            // with specular highlights and environment reflections, which
            // made the foliage look pale grey-blue and glossy where the
            // light hit it (sky specular washing out the green). Turn all
            // of that off on both default materials.
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0f); // URP Lit.
            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", 0f); // Standard.
            if (material.HasProperty("_GlossMapScale"))
                material.SetFloat("_GlossMapScale", 0f);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", 0f);
            if (material.HasProperty("_SpecularHighlights"))
                material.SetFloat("_SpecularHighlights", 0f);
            if (material.HasProperty("_EnvironmentReflections"))
                material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            return material;
        }

        // Pixel data for the two leaf-cluster variants, drawn once and
        // cached; each generated material still gets its own Texture2D
        // instance so it can be destroyed (or baked) with that material.
        private static Color[] _broadleafPixels;
        private static Color[] _needlePixels;
        private const int LeafTextureSize = 256;

        private struct LeafShape
        {
            public float centerX, centerY, length, width, angle, shade;
            public float hueR, hueG, hueB;
        }

        /// <summary>
        /// Draws a cluster of individual leaf shapes (pointed ellipses with
        /// a darker midrib, base-to-tip shading and per-leaf tint variation)
        /// into a texture with transparent gaps, ez-tree style. Leaves are
        /// biased toward the card center so the card's square silhouette
        /// disappears under alpha clipping. No binary asset needed.
        /// </summary>
        private static Texture2D CreateLeafClusterTexture(bool needle)
        {
            Color[] pixels = needle ? _needlePixels : _broadleafPixels;
            if (pixels == null)
            {
                pixels = DrawLeafClusterPixels(needle);
                if (needle)
                    _needlePixels = pixels;
                else
                    _broadleafPixels = pixels;
            }

            var texture = new Texture2D(LeafTextureSize, LeafTextureSize, TextureFormat.RGBA32, true)
            {
                name = needle ? "NeedleCluster (generated)" : "LeafCluster (generated)",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        private static Color[] DrawLeafClusterPixels(bool needle)
        {
            int size = LeafTextureSize;
            var pixels = new Color[size * size];
            // Transparent, but with a leaf-like RGB so mip blending at the
            // alpha-clipped edges does not darken toward black.
            var background = new Color(0.45f, 0.75f, 0.32f, 0f);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = background;

            // Fixed seed: the cluster looks the same for every tree, only
            // the tint changes with the species/parameters.
            var random = new System.Random(12345);
            int leafCount = needle ? 380 : 240;
            var leaves = new List<LeafShape>(leafCount);
            for (int i = 0; i < leafCount; i++)
            {
                float length = needle
                    ? Range(random, 42f, 84f)
                    : Range(random, 30f, 62f);
                leaves.Add(new LeafShape
                {
                    // Triangular distribution: dense center, sparse edges.
                    centerX = size * 0.5f + ((float)random.NextDouble() + (float)random.NextDouble() - 1f) * 0.37f * size,
                    centerY = size * 0.5f + ((float)random.NextDouble() + (float)random.NextDouble() - 1f) * 0.37f * size,
                    length = length,
                    width = length * (needle ? Range(random, 0.10f, 0.17f) : Range(random, 0.34f, 0.46f)),
                    angle = Range(random, 0f, Mathf.PI * 2f),
                    shade = Range(random, 0.7f, 1.1f),
                    hueR = Range(random, 0.5f, 0.78f),
                    hueG = 1f,
                    hueB = Range(random, 0.32f, 0.55f)
                });
            }
            // Dark leaves first, bright ones on top: cheap depth.
            leaves.Sort((a, b) => a.shade.CompareTo(b.shade));
            foreach (LeafShape leaf in leaves)
                DrawLeaf(pixels, size, leaf);
            return pixels;
        }

        private static void DrawLeaf(Color[] pixels, int size, LeafShape leaf)
        {
            float cos = Mathf.Cos(leaf.angle);
            float sin = Mathf.Sin(leaf.angle);
            float radius = leaf.length * 0.62f;
            int xMin = Mathf.Max(0, Mathf.FloorToInt(leaf.centerX - radius));
            int xMax = Mathf.Min(size - 1, Mathf.CeilToInt(leaf.centerX + radius));
            int yMin = Mathf.Max(0, Mathf.FloorToInt(leaf.centerY - radius));
            int yMax = Mathf.Min(size - 1, Mathf.CeilToInt(leaf.centerY + radius));

            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    float dx = x - leaf.centerX;
                    float dy = y - leaf.centerY;
                    float u = dx * cos + dy * sin;   // along the leaf
                    float v = -dx * sin + dy * cos;  // across the leaf
                    float t = u / leaf.length + 0.5f; // 0 at base, 1 at tip
                    if (t < 0f || t > 1f)
                        continue;
                    // Pointed-ellipse width profile: narrow base and tip.
                    float halfWidth = 0.5f * leaf.width *
                        Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f)), 0.75f);
                    if (halfWidth < 0.4f)
                        continue;
                    float across = Mathf.Abs(v);
                    if (across > halfWidth + 1f)
                        continue;
                    float alpha = Mathf.Clamp01((halfWidth - across) / 1.6f + 0.5f);

                    float luminance = leaf.shade * (0.72f + 0.38f * t) *
                        (1f - 0.18f * (across / halfWidth));
                    if (across < 0.9f)
                        luminance *= 0.82f; // midrib
                    var leafColor = new Color(
                        Mathf.Min(1f, luminance * leaf.hueR),
                        Mathf.Min(1f, luminance * leaf.hueG),
                        Mathf.Min(1f, luminance * leaf.hueB),
                        alpha);

                    int index = y * size + x;
                    Color existing = pixels[index];
                    float outAlpha = alpha + existing.a * (1f - alpha);
                    if (outAlpha <= 0f)
                        continue;
                    pixels[index] = new Color(
                        (leafColor.r * alpha + existing.r * existing.a * (1f - alpha)) / outAlpha,
                        (leafColor.g * alpha + existing.g * existing.a * (1f - alpha)) / outAlpha,
                        (leafColor.b * alpha + existing.b * existing.a * (1f - alpha)) / outAlpha,
                        outAlpha);
                }
            }
        }

        private static float Range(System.Random random, float min, float max)
        {
            return min + (float)random.NextDouble() * (max - min);
        }

        private Material TrackGenerated(Material material)
        {
            _generatedMaterials.Add(material);
            return material;
        }

        private static void DestroyGenerated(Object generated)
        {
            if (generated == null)
                return;
            if (Application.isPlaying)
                Destroy(generated);
            else
                DestroyImmediate(generated);
        }

        private Vector3 RandomPerpendicular(Vector3 direction)
        {
            Vector3 random = new Vector3(
                RandomRange(-1f, 1f), RandomRange(-1f, 1f), RandomRange(-1f, 1f));
            Vector3 perpendicular = Vector3.Cross(direction, random);
            return perpendicular.sqrMagnitude < 0.001f
                ? Vector3.Cross(direction, Vector3.right).normalized
                : perpendicular.normalized;
        }

        private float RandomRange(float min, float max)
        {
            return min + (float)_random.NextDouble() * (max - min);
        }
    }
}

