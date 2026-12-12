using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class WindingRiverSurface : MonoBehaviour
{
    [Header("강 경로 제어점 (순서대로 배치)")]
    public List<Transform> controlPoints = new List<Transform>();

    [Header("강 형태 및 분할 설정")]
    public float riverWidth = 2.2f;
    public int lengthSegmentsPerSpan = 16; // 구간당 길이 분할 수
    public int widthSegments = 4;           // 강 폭 가로 분할 수
    public float uvLengthScale = 2.0f;      // 물결 텍스처 반복 길이

    void Start()
    {
        GenerateRiverMesh();
    }

    [ContextMenu("강 메시 지금 생성 (에디터 미리보기)")]
    public void GenerateRiverMesh()
    {
        if (controlPoints == null || controlPoints.Count < 2) return;

        List<Vector3> sampleCenters = new List<Vector3>();
        List<Vector3> sampleRights = new List<Vector3>();
        List<float> sampleDistances = new List<float>();

        float totalDist = 0f;
        int spanCount = controlPoints.Count - 1;

        for (int i = 0; i < spanCount; i++)
        {
            if (controlPoints[i] == null || controlPoints[i + 1] == null) continue;

            Vector3 p1 = controlPoints[i].position;
            Vector3 p2 = controlPoints[i + 1].position;
            Vector3 p0 = (i == 0) ? p1 + (p1 - p2) : controlPoints[i - 1].position;
            Vector3 p3 = (i == spanCount - 1) ? p2 + (p2 - p1) : controlPoints[i + 2].position;

            int steps = (i == spanCount - 1) ? lengthSegmentsPerSpan : lengthSegmentsPerSpan - 1;
            for (int s = 0; s <= steps; s++)
            {
                float t = (float)s / lengthSegmentsPerSpan;
                Vector3 pos = CatmullRom(p0, p1, p2, p3, t);
                Vector3 tan = CatmullRomTangent(p0, p1, p2, p3, t);

                Vector3 flatTan = new Vector3(tan.x, 0f, tan.z);
                if (flatTan.sqrMagnitude < 0.0001f) flatTan = Vector3.forward;
                flatTan.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, flatTan).normalized;

                if (sampleCenters.Count > 0)
                    totalDist += Vector3.Distance(sampleCenters[sampleCenters.Count - 1], pos);

                sampleCenters.Add(pos);
                sampleRights.Add(right);
                sampleDistances.Add(totalDist);
            }
        }

        int rows = sampleCenters.Count;
        int cols = widthSegments + 1;
        Vector3[] vertices = new Vector3[rows * cols];
        Vector2[] uvs = new Vector2[rows * cols];
        int[] triangles = new int[(rows - 1) * widthSegments * 6];

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                float u = (float)c / widthSegments; 
                float offset = (u - 0.5f) * riverWidth;
                Vector3 worldPos = sampleCenters[r] + sampleRights[r] * offset;

                int idx = r * cols + c;
                vertices[idx] = transform.InverseTransformPoint(worldPos);
                uvs[idx] = new Vector2(u, sampleDistances[r] / Mathf.Max(0.1f, uvLengthScale));
            }
        }

        int tri = 0;
        for (int r = 0; r < rows - 1; r++)
        {
            for (int c = 0; c < widthSegments; c++)
            {
                int i00 = r * cols + c;
                int i01 = i00 + 1;
                int i10 = (r + 1) * cols + c;
                int i11 = i10 + 1;

                triangles[tri++] = i00;
                triangles[tri++] = i10;
                triangles[tri++] = i01;

                triangles[tri++] = i01;
                triangles[tri++] = i10;
                triangles[tri++] = i11;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "WindingRiverMesh";
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();

        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * ((2f * p1) + (-p0 + p2) * t
             + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
             + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    Vector3 CatmullRomTangent(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        return 0.5f * ((-p0 + p2)
             + 2f * (2f * p0 - 5f * p1 + 4f * p2 - p3) * t
             + 3f * (-p0 + 3f * p1 - 3f * p2 + p3) * t2);
    }

    void OnDrawGizmos()
    {
        if (controlPoints == null || controlPoints.Count < 2) return;
        Gizmos.color = Color.cyan;
        int spanCount = controlPoints.Count - 1;
        for (int i = 0; i < spanCount; i++)
        {
            if (controlPoints[i] == null || controlPoints[i + 1] == null) continue;
            Vector3 p1 = controlPoints[i].position;
            Vector3 p2 = controlPoints[i + 1].position;
            Vector3 p0 = (i == 0) ? p1 + (p1 - p2) : controlPoints[i - 1].position;
            Vector3 p3 = (i == spanCount - 1) ? p2 + (p2 - p1) : controlPoints[i + 2].position;

            Vector3 prev = p1;
            for (int s = 1; s <= 12; s++)
            {
                Vector3 next = CatmullRom(p0, p1, p2, p3, s / 12f);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}