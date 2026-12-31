using UnityEditor;
using UnityEngine;

namespace RealisticTreeGenerator.Editor
{
    /// <summary>
    /// One-click smoke test: spawns every built-in species in a row so the
    /// presets can be compared side by side without manual setup.
    /// Menu: GameObject > Realistic Tree Generator > Create Species Demo Row
    /// </summary>
    public static class TreeSpeciesDemoMenu
    {
        private static readonly TreeSpecies[] DemoSpecies =
        {
            TreeSpecies.Oak,
            TreeSpecies.Pine,
            TreeSpecies.Birch,
            TreeSpecies.DeadTree
        };

        private const float Spacing = 9f;
        private const int DemoSeed = 12345;

        [MenuItem("GameObject/Realistic Tree Generator/Create Species Demo Row", false, 10)]
        public static void CreateSpeciesDemoRow()
        {
            var root = new GameObject("Tree Species Demo");
            Undo.RegisterCreatedObjectUndo(root, "Create Tree Species Demo Row");

            for (int i = 0; i < DemoSpecies.Length; i++)
            {
                TreeSpecies species = DemoSpecies[i];
                var treeObject = new GameObject(species.ToString());
                treeObject.transform.SetParent(root.transform, false);
                treeObject.transform.localPosition =
                    new Vector3((i - (DemoSpecies.Length - 1) * 0.5f) * Spacing, 0f, 0f);

                // AddComponent pulls in MeshFilter + MeshRenderer through
                // TreeGenerator's RequireComponent attributes.
                var generator = treeObject.AddComponent<TreeGenerator>();
                generator.generateOnAwake = false;
                generator.ApplySpecies(species);
                generator.parameters.seed = DemoSeed;
                generator.Generate();

                Mesh mesh = treeObject.GetComponent<MeshFilter>().sharedMesh;
                int triangles = mesh != null ? mesh.triangles.Length / 3 : 0;
                Vector3 size = mesh != null ? mesh.bounds.size : Vector3.zero;
                Debug.Log(
                    $"[Realistic Tree Generator] {species}: {triangles:N0} triangles, " +
                    $"bounds {size.x:F1} x {size.y:F1} x {size.z:F1} m");
            }

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
            Debug.Log("[Realistic Tree Generator] Species demo row created: " +
                      "Oak, Pine, Birch, DeadTree (seed 12345).");
        }
    }
}
