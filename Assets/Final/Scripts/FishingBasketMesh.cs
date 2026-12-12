using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class FishingBasketMesh : MonoBehaviour
{
    [Header("형태 조절 (Inspector 값 변경 시 실시간 반영)")]
    [Range(5, 24)] public int sides = 8;
    [Range(2, 8)] public int bodyTiers = 3;
    public float totalHeight = 0.65f;
    public float baseRadius = 0.18f;
    public float maxBellyRadius = 0.28f;
    public float neckRadius = 0.14f;
    public float rimRadius = 0.19f;
    public float wallThickness = 0.02f;
    public bool includeInwardFunnel = true;

    private Mesh mesh;

    void Start()
    {
        BuildBasketMesh();
    }

    void OnValidate()
    {
        sides = Mathf.Max(5, sides);
        bodyTiers = Mathf.Max(2, bodyTiers);
        totalHeight = Mathf.Max(0.1f, totalHeight);
        wallThickness = Mathf.Clamp(wallThickness, 0.005f, Mathf.Min(baseRadius, neckRadius) * 0.45f);
        BuildBasketMesh();
    }

    [ContextMenu("어망 바구니 메시 다시 생성")]
    public void BuildBasketMesh()
    {
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = "PolygonalFishingBasket";
        }
        else
        {
            mesh.Clear();
        }

        List<float> outerRadii = new List<float>();
        List<float> outerHeights = new List<float>();
        List<float> outerV = new List<float>();

        float bodyTopH = totalHeight * 0.85f;
        for (int t = 0; t <= bodyTiers; t++)
        {
            float ratio = (float)t / bodyTiers;
            float bulge = Mathf.Sin(ratio * Mathf.PI * 0.85f);
            float r = Mathf.Lerp(baseRadius, neckRadius, ratio) + bulge * (maxBellyRadius - baseRadius);
            outerRadii.Add(r);
            outerHeights.Add(ratio * bodyTopH);
            outerV.Add(ratio * 2.0f);
        }

        outerRadii.Add(rimRadius);
        outerHeights.Add(totalHeight);
        outerV.Add(2.35f);

        int rimRingIndex = outerRadii.Count - 1;

        if (includeInwardFunnel)
        {
            outerRadii.Add(neckRadius * 0.55f);
            outerHeights.Add(totalHeight * 0.72f);
            outerV.Add(2.8f);
        }

        int outerRingCount = outerRadii.Count;
        Vector3[,] outerRings = new Vector3[outerRingCount, sides];
        for (int r = 0; r < outerRingCount; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                float theta = (float)s / sides * Mathf.PI * 2f;
                outerRings[r, s] = new Vector3(
                    Mathf.Cos(theta) * outerRadii[r],
                    outerHeights[r],
                    Mathf.Sin(theta) * outerRadii[r]
                );
            }
        }

        int innerRingCount = rimRingIndex + 1;
        Vector3[,] innerRings = new Vector3[innerRingCount, sides];
        for (int r = 0; r < innerRingCount; r++)
        {
            float inR = Mathf.Max(0.02f, outerRadii[r] - wallThickness);
            float inH = (r == 0) ? wallThickness : outerHeights[r];
            for (int s = 0; s < sides; s++)
            {
                float theta = (float)s / sides * Mathf.PI * 2f;
                innerRings[r, s] = new Vector3(
                    Mathf.Cos(theta) * inR,
                    inH,
                    Mathf.Sin(theta) * inR
                );
            }
        }

        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        // A. 바깥쪽 옆면 & 깔때기
        for (int r = 0; r < outerRingCount - 1; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int nextS = (s + 1) % sides;
                AddQuad(vertices, uvs, triangles,
                    outerRings[r, s], outerRings[r + 1, s],
                    outerRings[r + 1, nextS], outerRings[r, nextS],
                    (float)s / sides * 2f, (float)(s + 1) / sides * 2f,
                    outerV[r], outerV[r + 1]);
            }
        }

        // B. 안쪽 벽면
        for (int r = 0; r < innerRingCount - 1; r++)
        {
            for (int s = 0; s < sides; s++)
            {
                int nextS = (s + 1) % sides;
                AddQuad(vertices, uvs, triangles,
                    innerRings[r, nextS], innerRings[r + 1, nextS],
                    innerRings[r + 1, s], innerRings[r, s],
                    (float)s / sides * 2f, (float)(s + 1) / sides * 2f,
                    outerV[r], outerV[r + 1]);
            }
        }

        // C. 입구 테두리 윗면 연결
        for (int s = 0; s < sides; s++)
        {
            int nextS = (s + 1) % sides;
            AddQuad(vertices, uvs, triangles,
                outerRings[rimRingIndex, s], innerRings[rimRingIndex, s],
                innerRings[rimRingIndex, nextS], outerRings[rimRingIndex, nextS],
                (float)s / sides * 2f, (float)(s + 1) / sides * 2f,
                0f, 0.15f);
        }

        // D. 바깥 바닥면
        Vector3 outerBottomCenter = Vector3.zero;
        for (int s = 0; s < sides; s++)
        {
            int nextS = (s + 1) % sides;
            AddBottomTri(vertices, uvs, triangles, outerBottomCenter, outerRings[0, s], outerRings[0, nextS], s, nextS, sides);
        }

        // E. 안쪽 바닥면
        Vector3 innerBottomCenter = new Vector3(0f, wallThickness, 0f);
        for (int s = 0; s < sides; s++)
        {
            int nextS = (s + 1) % sides;
            AddBottomTri(vertices, uvs, triangles, innerBottomCenter, innerRings[0, nextS], innerRings[0, s], nextS, s, sides);
        }

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);

        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void AddQuad(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
                 Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br,
                 float u0, float u1, float v0, float v1)
    {
        int idx = verts.Count;
        verts.Add(bl);
        verts.Add(tl);
        verts.Add(tr);
        verts.Add(br);

        uvs.Add(new Vector2(u0, v0));
        uvs.Add(new Vector2(u0, v1));
        uvs.Add(new Vector2(u1, v1));
        uvs.Add(new Vector2(u1, v0));

        tris.Add(idx);
        tris.Add(idx + 1);
        tris.Add(idx + 2);
        tris.Add(idx);
        tris.Add(idx + 2);
        tris.Add(idx + 3);
    }

    void AddBottomTri(List<Vector3> verts, List<Vector2> uvs, List<int> tris,
                      Vector3 center, Vector3 p1, Vector3 p2, int s1, int s2, int totalSides)
    {
        int idx = verts.Count;
        verts.Add(center);
        verts.Add(p1);
        verts.Add(p2);

        float a1 = (float)s1 / totalSides * Mathf.PI * 2f;
        float a2 = (float)s2 / totalSides * Mathf.PI * 2f;
        uvs.Add(new Vector2(0.5f, 0.5f));
        uvs.Add(new Vector2(0.5f + Mathf.Cos(a1) * 0.5f, 0.5f + Mathf.Sin(a1) * 0.5f));
        uvs.Add(new Vector2(0.5f + Mathf.Cos(a2) * 0.5f, 0.5f + Mathf.Sin(a2) * 0.5f));

        tris.Add(idx);
        tris.Add(idx + 1);
        tris.Add(idx + 2);
    }
}