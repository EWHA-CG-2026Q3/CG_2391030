#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public class SootTextureGenerator
{
    [MenuItem("Tools/Create Campfire Soot PNG")]
    public static void GenerateSootTexture()
    {
        int size = 512;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float seed = Random.Range(0f, 100f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)size) * 2f - 1f;
                float ny = (y / (float)size) * 2f - 1f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);

                float n1 = Mathf.PerlinNoise(x * 0.018f + seed, y * 0.018f + seed);
                float n2 = Mathf.PerlinNoise(x * 0.06f + seed * 2f, y * 0.06f + seed * 2f) * 0.45f;
                float noise = (n1 + n2) / 1.45f;

                float mask = Mathf.Clamp01(1f - (dist - 0.25f) / 0.68f);
                float alpha = Mathf.Clamp01(mask * (noise * 2.1f) - 0.05f);
                alpha = Mathf.Pow(alpha, 0.7f);

                float ashFactor = Mathf.Clamp01((1f - dist * 1.1f) * (noise * 1.5f));
                Color sootColor = new Color(0.08f, 0.08f, 0.09f, alpha);
                Color ashColor = new Color(0.68f, 0.66f, 0.62f, alpha);

                tex.SetPixel(x, y, Color.Lerp(sootColor, ashColor, ashFactor));
            }
        }
        tex.Apply();

        string path = "Assets/Final/CampfireSootDecal.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.Refresh();

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        Debug.Log("고대비 재/그을음 텍스처 갱신 완료: " + path);
    }
}
#endif