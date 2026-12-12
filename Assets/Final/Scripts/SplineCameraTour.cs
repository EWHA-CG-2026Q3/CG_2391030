using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
public class SplineCameraTour : MonoBehaviour
{
    [Header("카메라 이동 제어점 (순서대로 4개 이상 배치)")]
    public List<Transform> cameraWaypoints = new List<Transform>();

    [Header("카메라 시선 목표점 (이동 제어점과 같은 개수로 배치 권장)")]
    public List<Transform> lookAtWaypoints = new List<Transform>();

    [Header("투어 설정")]
    public float tourDuration = 45f;
    public bool startImmediately = false;
    public bool loop = false;
    public KeyCode toggleKey = KeyCode.C;
    public KeyCode resetKey = KeyCode.R;

    private float elapsed = 0f;
    private bool isPlaying = false;

    void Start()
    {
        isPlaying = startImmediately;
        if (cameraWaypoints.Count >= 2)
            ApplyPoseAt(0f);
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            isPlaying = !isPlaying;

        if (Input.GetKeyDown(resetKey))
        {
            elapsed = 0f;
            isPlaying = false;
            if (cameraWaypoints.Count >= 2)
                ApplyPoseAt(0f);
        }

        if (!isPlaying || cameraWaypoints.Count < 2) return;

        elapsed += Time.deltaTime;
        float u = elapsed / Mathf.Max(1f, tourDuration);

        if (u >= 1f)
        {
            if (loop)
            {
                elapsed = 0f;
                u = 0f;
            }
            else
            {
                u = 1f;
                isPlaying = false;
            }
        }

        ApplyPoseAt(u);
    }

    void ApplyPoseAt(float u)
    {
        float smoothU = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u));
        Vector3 pos = EvaluateSpline(cameraWaypoints, smoothU);
        transform.position = pos;

        Vector3 targetPos;
        if (lookAtWaypoints != null && lookAtWaypoints.Count >= 2)
        {
            targetPos = EvaluateSpline(lookAtWaypoints, smoothU);
        }
        else
        {
            float nextU = Mathf.Min(1f, smoothU + 0.02f);
            targetPos = EvaluateSpline(cameraWaypoints, nextU);
        }

        Vector3 dir = targetPos - pos;
        if (dir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 6f + 0.2f);
        }
    }

    Vector3 EvaluateSpline(List<Transform> pts, float u)
    {
        int count = pts.Count;
        int spanCount = count - 1;
        float scaled = Mathf.Clamp01(u) * spanCount;
        int i = Mathf.Min(Mathf.FloorToInt(scaled), spanCount - 1);
        float t = scaled - i;

        Vector3 p1 = pts[i].position;
        Vector3 p2 = pts[i + 1].position;
        Vector3 p0 = (i == 0) ? p1 + (p1 - p2) : pts[i - 1].position;
        Vector3 p3 = (i == spanCount - 1) ? p2 + (p2 - p1) : pts[i + 2].position;

        return CatmullRom(p0, p1, p2, p3, t);
    }

    Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * ((2f * p1) + (-p0 + p2) * t
             + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
             + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    void OnDrawGizmos()
    {
        DrawSplineGizmo(cameraWaypoints, Color.yellow);
        DrawSplineGizmo(lookAtWaypoints, Color.magenta);

        if (cameraWaypoints != null && lookAtWaypoints != null)
        {
            Gizmos.color = new Color(1f, 1f, 1f, 0.35f);
            int pairs = Mathf.Min(cameraWaypoints.Count, lookAtWaypoints.Count);
            for (int i = 0; i < pairs; i++)
            {
                if (cameraWaypoints[i] != null && lookAtWaypoints[i] != null)
                    Gizmos.DrawLine(cameraWaypoints[i].position, lookAtWaypoints[i].position);
            }
        }
    }

    void DrawSplineGizmo(List<Transform> pts, Color col)
    {
        if (pts == null || pts.Count < 2) return;
        Gizmos.color = col;
        int steps = pts.Count * 15;
        Vector3 prev = EvaluateSpline(pts, 0f);
        for (int s = 1; s <= steps; s++)
        {
            Vector3 next = EvaluateSpline(pts, (float)s / steps);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}