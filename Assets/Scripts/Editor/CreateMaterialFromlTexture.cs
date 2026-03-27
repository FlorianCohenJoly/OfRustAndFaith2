using UnityEditor;
using UnityEngine;


public class CreateMaterialFromTexture
{
    [MenuItem("Assets/Create/Material From Texture", false, 2000)]
    static void CreateMaterial()
    {
        foreach (Object obj in Selection.objects)
        {
            if (obj is Texture2D texture)
            {
                string path = AssetDatabase.GetAssetPath(texture);
                string materialPath = path.Replace(".png", ".mat").Replace(".jpg", ".mat");

                Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.mainTexture = texture;

                AssetDatabase.CreateAsset(mat, materialPath);
            }
        }

        AssetDatabase.SaveAssets();
    }
}

