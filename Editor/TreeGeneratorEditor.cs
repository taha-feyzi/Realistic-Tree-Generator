using UnityEditor;
using UnityEngine;

namespace RealisticTreeGenerator.Editor
{
    [CustomEditor(typeof(TreeGenerator))]
    public class TreeGeneratorEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var generator = (TreeGenerator)target;

            EditorGUI.BeginChangeCheck();
            var species = (TreeSpecies)EditorGUILayout.EnumPopup("Species", generator.species);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(generator, "Change Tree Species");
                generator.ApplySpecies(species);
                generator.Generate();
                EditorUtility.SetDirty(generator);
            }

            DrawDefaultInspector();

            EditorGUILayout.Space();
            if (GUILayout.Button("Regenerate"))
            {
                Undo.RecordObject(generator, "Regenerate Tree");
                generator.Generate();
                EditorUtility.SetDirty(generator);
            }

            if (GUILayout.Button("Random Seed"))
            {
                Undo.RecordObject(generator, "Randomize Tree Seed");
                generator.parameters.seed = Random.Range(int.MinValue, int.MaxValue);
                generator.Generate();
                EditorUtility.SetDirty(generator);
            }

            if (GUILayout.Button("Bake Prefab"))
                BakePrefab(generator);
        }

        private static void BakePrefab(TreeGenerator generator)
        {
            generator.Generate();
            Mesh mesh = generator.GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null)
                return;

            string folder = "Assets/GeneratedTrees";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets", "GeneratedTrees");

            string baseName = $"Tree_{generator.species}_{generator.parameters.seed}";
            string meshPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{baseName}_Mesh.asset");
            AssetDatabase.CreateAsset(Object.Instantiate(mesh), meshPath);

            // Save copies of the materials as assets too: the generated
            // default materials exist only in memory, so a prefab pointing
            // at them would lose its materials (pink/missing) on reload.
            Material[] sourceMaterials = generator.GetComponent<MeshRenderer>().sharedMaterials;
            var bakedMaterials = new Material[sourceMaterials.Length];
            for (int i = 0; i < sourceMaterials.Length; i++)
            {
                if (sourceMaterials[i] == null)
                    continue;
                string materialPath = AssetDatabase.GenerateUniqueAssetPath(
                    $"{folder}/{baseName}_Material{i}.mat");
                AssetDatabase.CreateAsset(Object.Instantiate(sourceMaterials[i]), materialPath);
                bakedMaterials[i] = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

                // The default foliage material's leaf-cluster texture is
                // generated in memory too; save a copy as an asset or the
                // baked material would lose its leaves on reload.
                Texture texture = bakedMaterials[i].mainTexture;
                if (texture != null && !AssetDatabase.Contains(texture))
                {
                    string texturePath = AssetDatabase.GenerateUniqueAssetPath(
                        $"{folder}/{baseName}_LeafTexture.asset");
                    AssetDatabase.CreateAsset(Object.Instantiate(texture), texturePath);
                    bakedMaterials[i].mainTexture =
                        AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                    EditorUtility.SetDirty(bakedMaterials[i]);
                }
            }

            var baked = new GameObject(baseName);
            baked.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            baked.AddComponent<MeshRenderer>().sharedMaterials = bakedMaterials;

            // A simple trunk collider so characters and vehicles collide with the tree.
            var collider = baked.AddComponent<CapsuleCollider>();
            collider.radius = generator.parameters.trunkRadius;
            collider.height = generator.parameters.height * 0.6f;
            collider.center = new Vector3(0f, collider.height * 0.5f, 0f);

            string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{baseName}.prefab");
            PrefabUtility.SaveAsPrefabAsset(baked, prefabPath);
            Object.DestroyImmediate(baked);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Realistic Tree Generator] Baked prefab: {prefabPath}");
        }
    }
}
