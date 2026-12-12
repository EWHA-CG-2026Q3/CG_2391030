using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SwimmingFishSurface : MonoBehaviour
{
    [Header("곡면 해상도 및 크기")]
    public int lengthSegments = 24;   // 머리~꼬리 분할 수
    public int radialSegments = 16;   // 몸통 둘레 분할 수
    public float bodyLength = 1.0f;
    public float maxWidth = 0.16f;
    public float maxHeight = 0.24f;

    [Header("몸통 휘기 (제어점 애니메이션)")]
    public float wiggleSpeed = 6.0f;
    public float wiggleAmount = 0.18f;

    [Header("연못 유영 경로")]
    public Vector3 pondCenter = Vector3.zero;
    public float swimRadiusX = 2.0f;
    public float swimRadiusZ = 1.4f;
    public float swimSpeed = 0.6f;

    private Mesh mesh;
    private Vector3[] vertices;
    private Vector2[] uvs;
    private int[] triangles;

    void Start()
    {
        mesh = new Mesh();
        mesh.name = "ProceduralFishSurface";
        GetComponent<MeshFilter>().mesh = mesh;

        int vertCount = (lengthSegments + 1) * (radialSegments + 1);
        vertices = new Vector3[vertCount];
        uvs = new Vector2[vertCount];
        triangles = new int[lengthSegments * radialSegments * 6];

        int t = 0;
        for (int i = 0; i < lengthSegments; i++)
        {
            for (int j = 0; j < radialSegments; j++)
            {
                int i00 = i * (radialSegments + 1) + j;
                int i01 = i00 + 1;
                int i10 = (i + 1) * (radialSegments + 1) + j;
                int i11 = i10 + 1;

                triangles[t++] = i00;
                triangles[t++] = i01;
                triangles[t++] = i10;

                triangles[t++] = i10;
                triangles[t++] = i01;
                triangles[t++] = i11;
            }
        }

        UpdateFishMesh(0f);
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
    }

    void Update()
    {
        UpdateFishMesh(Time.time);
        mesh.vertices = vertices;
        mesh.RecalculateNormals();

        float angle = Time.time * swimSpeed;
        float nextAngle = angle + 0.02f;

        Vector3 currentPos = GetOrbitPosition(angle);
        Vector3 nextPos = GetOrbitPosition(nextAngle);

        transform.position = currentPos;
        Vector3 dir = (nextPos - currentPos).normalized;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir);
    }

    Vector3 GetOrbitPosition(float angle)
    {
        float x = pondCenter.x + Mathf.Cos(angle) * swimRadiusX;
        float z = pondCenter.z + Mathf.Sin(angle) * swimRadiusZ;
        float y = pondCenter.y + Mathf.Sin(angle * 2f) * 0.03f;
        return new Vector3(x, y, z);
    }

    void UpdateFishMesh(float time)
    {
        float halfL = bodyLength * 0.5f;
        Vector3 p0 = new Vector3(0f, 0f, halfL);
        Vector3 p1 = new Vector3(Mathf.Sin(time * wiggleSpeed) * wiggleAmount * 0.25f, 0f, halfL * 0.33f);
        Vector3 p2 = new Vector3(Mathf.Sin(time * wiggleSpeed - 1.2f) * wiggleAmount * 0.7f, 0f, -halfL * 0.33f);
        Vector3 p3 = new Vector3(Mathf.Sin(time * wiggleSpeed - 2.4f) * wiggleAmount, 0f, -halfL);

        int vIndex = 0;
        for (int i = 0; i <= lengthSegments; i++)
        {
            float u = (float)i / lengthSegments;
            Vector3 center = EvaluateBezier(p0, p1, p2, p3, u);
            Vector3 tangent = EvaluateBezierTangent(p0, p1, p2, p3, u).normalized;

            Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
            Vector3 up = Vector3.Cross(tangent, right).normalized;

            float w, h;
            if (u < 0.8f)
            {
                float bodyT = u / 0.8f;
                float profile = Mathf.Sin(Mathf.Pow(bodyT, 0.75f) * Mathf.PI);
                w = maxWidth * profile;
                h = maxHeight * profile;
            }
            else
            {
                float finT = (u - 0.8f) / 0.2f;
                w = Mathf.Lerp(maxWidth * 0.15f, 0.01f, finT);
                h = Mathf.Lerp(maxHeight * 0.22f, maxHeight * 0.85f, finT);
            }

            for (int j = 0; j <= radialSegments; j++)
            {
                float v = (float)j / radialSegments;
                float theta = v * Mathf.PI * 2f;

                Vector3 offset = right * (Mathf.Cos(theta) * w) + up * (Mathf.Sin(theta) * h);
                vertices[vIndex] = center + offset;
                uvs[vIndex] = new Vector2(v, u);
                vIndex++;
            }
        }
    }

    Vector3 EvaluateBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1f - t;
        return (u * u * u) * p0
             + (3f * u * u * t) * p1
             + (3f * u * t * t) * p2
             + (t * t * t) * p3;
    }

    Vector3 EvaluateBezierTangent(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1f - t;
        return 3f * u * u * (p1 - p0)
             + 6f * u * t * (p2 - p1)
             + 3f * t * t * (p3 - p2);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        int steps = 40;
        Vector3 prev = GetOrbitPosition(0f);
        for (int i = 1; i <= steps; i++)
        {
            Vector3 next = GetOrbitPosition((float)i / steps * Mathf.PI * 2f);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}