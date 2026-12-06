using UnityEditor;
using UnityEngine;

namespace FleetDuel.Editor
{
    /// <summary>Creates the materials the game loads from Resources (so their shaders are included in player builds).</summary>
    public static class MaterialGenerator
    {
        private const string Folder = "Assets/_Project/Resources/Materials";

        [MenuItem("Tools/FleetDuel/Generate Materials")]
        public static void Generate()
        {
            Shader shader = Shader.Find("FleetDuel/Sea");
            if (shader == null)
            {
                Debug.LogError("[Materials] Shader FleetDuel/Sea not found (did it compile?).");
                return;
            }

            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Resources", "Materials");
            }

            string path = Folder + "/Sea.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = "Sea" };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_Deep", new Color(0.04f, 0.20f, 0.40f, 1f));
            material.SetColor("_Shallow", new Color(0.12f, 0.52f, 0.70f, 1f));
            material.SetColor("_Foam", new Color(0.62f, 0.86f, 0.94f, 1f));
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            Debug.Log("[Materials] Generated " + path);
        }
    }
}
