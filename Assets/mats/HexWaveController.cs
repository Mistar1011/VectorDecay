using System.Collections.Generic;
using UnityEngine;

public class HexWaveController : MonoBehaviour
{
    public Camera targetCamera;
    public float radius = 2.0f;
    public float maxHeight = 0.5f;

    [Range(0.5f, 4f)]
    public float falloffPower = 2f;
    public float smoothSpeed = 12f;
    public Vector3 localUpDirection = Vector3.forward;

    class ColumnData
    {
        public Transform transform;
        public Vector3 baseLocalPos;
        public Vector3 worldBasePos;
        public float currentWorldOffset;
    }

    readonly List<ColumnData> columns = new List<ColumnData>();
    MeshRenderer firstMr;
    Vector3 lastMousePos;

    void Start()
    {
        if (targetCamera == null) targetCamera = Camera.main;

        foreach (Transform child in transform)
        {
            if (child.GetComponent<MeshFilter>() == null) continue;
            var cd = new ColumnData
            {
                transform = child,
                baseLocalPos = child.localPosition,
                worldBasePos = transform.TransformPoint(child.localPosition),
                currentWorldOffset = 0f
            };
            columns.Add(cd);
            if (firstMr == null) firstMr = child.GetComponent<MeshRenderer>();
        }
        transform.hasChanged = false;
    }

    void Update()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null || columns.Count == 0) return;

        if (transform.hasChanged)
        {
            for (int i = 0; i < columns.Count; i++)
                columns[i].worldBasePos = transform.TransformPoint(columns[i].baseLocalPos);
            transform.hasChanged = false;
        }

        Vector3 worldUp = transform.TransformDirection(localUpDirection).normalized;
        Vector3 planePoint = firstMr != null
            ? firstMr.bounds.center + worldUp * Vector3.Dot(firstMr.bounds.extents, new Vector3(Mathf.Abs(worldUp.x), Mathf.Abs(worldUp.y), Mathf.Abs(worldUp.z)))
            : transform.position;

        Plane interactionPlane = new Plane(worldUp, planePoint);
        Ray ray = targetCamera.ScreenPointToRay(Input.mousePosition);
        bool hitPlane = interactionPlane.Raycast(ray, out float enter);
        Vector3 worldHitPoint = hitPlane ? ray.GetPoint(enter) : Vector3.zero;

        float scaleFactor = transform.lossyScale.z;
        if (Mathf.Approximately(scaleFactor, 0f)) scaleFactor = 1f;
        float invScale = 1f / scaleFactor;
        float radiusSq = radius * radius;
        float invRadius = 1f / Mathf.Max(1e-4f, radius);
        float lerpT = Mathf.Clamp01(Time.deltaTime * smoothSpeed);
        Vector3 localUpNormalized = localUpDirection.normalized;

        for (int i = 0; i < columns.Count; i++)
        {
            var col = columns[i];
            float targetWorldOffset = 0f;

            if (hitPlane)
            {
                Vector3 diff = col.worldBasePos - worldHitPoint;
                float proj = Vector3.Dot(diff, worldUp);
                diff -= worldUp * proj;
                float distSq = diff.sqrMagnitude;

                if (distSq < radiusSq)
                {
                    float t = 1f - Mathf.Sqrt(distSq) * invRadius;
                    targetWorldOffset = Mathf.Pow(t, falloffPower) * maxHeight;
                }
            }

            if (targetWorldOffset == 0f && col.currentWorldOffset < 1e-4f)
            {
                if (col.currentWorldOffset != 0f)
                {
                    col.currentWorldOffset = 0f;
                    col.transform.localPosition = col.baseLocalPos;
                }
                continue;
            }

            col.currentWorldOffset = Mathf.Lerp(col.currentWorldOffset, targetWorldOffset, lerpT);
            col.transform.localPosition = col.baseLocalPos + localUpNormalized * (col.currentWorldOffset * invScale);
        }
    }
}
