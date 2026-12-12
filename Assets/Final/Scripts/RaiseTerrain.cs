using UnityEngine;

public class RaiseTerrainOnce : MonoBehaviour
{
    public float raiseMeters = 5f;

    [ContextMenu("기존 언덕 유지하며 높이 올리기")]
    void RaiseAll()
    {
        Terrain terrain = GetComponent<Terrain>();
        TerrainData data = terrain.terrainData;
        int res = data.heightmapResolution;

        float[,] heights = data.GetHeights(0, 0, res, res);
        float offset = raiseMeters / data.size.y;

        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
                heights[y, x] = Mathf.Clamp01(heights[y, x] + offset);

        data.SetHeights(0, 0, heights);
    }
}