using System;
using UnityEngine;

namespace RealisticTreeGenerator
{
    /// <summary>Built-in species presets. Custom values are used when set to Custom.</summary>
    public enum TreeSpecies
    {
        Custom,
        Oak,
        Pine,
        Birch,
        DeadTree
    }

    /// <summary>
    /// All parameters that describe a tree. The same parameters plus the same
    /// seed always grow the same tree, so a good-looking result can be shared
    /// or reproduced exactly.
    /// </summary>
    [Serializable]
    public class TreeParameters
    {
        [Header("Seed")]
        [Tooltip("Deterministic random seed. Same seed + same parameters = same tree.")]
        public int seed = 12345;

        [Header("Trunk")]
        [Range(1f, 30f)] public float height = 7f;
        [Range(0.05f, 1.5f)] public float trunkRadius = 0.35f;
        [Range(0f, 0.6f)] public float trunkCurve = 0.08f;

        [Header("Branching")]
        [Range(1, 7)] public int levels = 4;
        [Range(1, 6)] public int branchesPerLevel = 3;
        [Range(0.4f, 0.95f)] public float branchLengthRatio = 0.72f;
        [Range(0.3f, 0.9f)] public float branchRadiusRatio = 0.62f;
        [Range(5f, 80f)] public float branchAngle = 38f;
        [Range(0f, 30f)] public float angleVariation = 12f;
        [Tooltip("Positive values pull branches upward, negative values make them droop.")]
        [Range(-0.6f, 0.6f)] public float attractionUp = 0.12f;
        [Range(0f, 0.5f)] public float branchCurve = 0.1f;
        [Tooltip("Apical dominance. 0 = every child is equal (oak-like crown). " +
                 "Near 1 = the trunk continues as a near-vertical leader with " +
                 "whorls of shorter side branches (conical, pine-like), and " +
                 "height is the tree's actual height.")]
        [Range(0f, 1f)] public float leaderDominance = 0f;

        [Header("Mesh")]
        [Range(3, 12)] public int radialSegments = 7;
        [Range(1, 6)] public int segmentsPerBranch = 3;

        [Header("Foliage")]
        [Range(0f, 1f)] public float foliageDensity = 0.8f;
        [Range(0.2f, 3f)] public float leafSize = 1.1f;
        public Color leafColor = new Color(0.25f, 0.5f, 0.18f);
        [Range(0f, 0.6f)] public float leafColorVariation = 0.25f;

        [Header("Bark")]
        public Color barkColor = new Color(0.36f, 0.26f, 0.18f);

        public TreeParameters Clone()
        {
            return (TreeParameters)MemberwiseClone();
        }

        /// <summary>Returns a parameter set tuned to resemble the given species.</summary>
        public static TreeParameters ForSpecies(TreeSpecies species, int seed)
        {
            var p = new TreeParameters { seed = seed };
            switch (species)
            {
                case TreeSpecies.Oak:
                    p.height = 8f; p.trunkRadius = 0.45f; p.levels = 4;
                    p.branchesPerLevel = 3; p.branchAngle = 42f;
                    p.branchLengthRatio = 0.74f; p.attractionUp = 0.08f;
                    p.foliageDensity = 0.9f; p.leafSize = 1.3f;
                    p.leafColor = new Color(0.22f, 0.45f, 0.16f);
                    break;
                case TreeSpecies.Pine:
                    // Leader-branch model: simulated at ~6k triangles and
                    // 10.9 m tall for height = 11 (the old preset was ~61k
                    // triangles, 8.2 m tall and not conical).
                    p.height = 11f; p.trunkRadius = 0.3f; p.levels = 7;
                    p.branchesPerLevel = 4; p.branchAngle = 58f;
                    p.branchLengthRatio = 0.62f; p.attractionUp = -0.08f;
                    p.leaderDominance = 0.85f;
                    p.radialSegments = 5; p.segmentsPerBranch = 2;
                    p.foliageDensity = 0.95f; p.leafSize = 1.15f;
                    p.leafColor = new Color(0.13f, 0.35f, 0.2f);
                    p.barkColor = new Color(0.3f, 0.2f, 0.14f);
                    break;
                case TreeSpecies.Birch:
                    p.height = 9f; p.trunkRadius = 0.22f; p.levels = 4;
                    p.branchesPerLevel = 3; p.branchAngle = 34f;
                    p.branchLengthRatio = 0.7f; p.attractionUp = 0.22f;
                    p.foliageDensity = 0.9f; p.leafSize = 1.05f;
                    p.leafColor = new Color(0.4f, 0.62f, 0.24f);
                    p.barkColor = new Color(0.85f, 0.83f, 0.78f);
                    break;
                case TreeSpecies.DeadTree:
                    p.height = 6.5f; p.trunkRadius = 0.4f; p.levels = 5;
                    p.branchesPerLevel = 2; p.branchAngle = 48f;
                    p.branchLengthRatio = 0.78f; p.attractionUp = 0.3f;
                    p.branchCurve = 0.22f; p.foliageDensity = 0f;
                    p.barkColor = new Color(0.45f, 0.42f, 0.4f);
                    break;
            }
            return p;
        }
    }
}
