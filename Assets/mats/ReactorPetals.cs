using System.Collections.Generic;
using UnityEngine;

public class ReactorPetals : MonoBehaviour
{
    public Transform targetPoint;
    public Vector3 customWorldDirection;
    public bool useCustomDirection;
    public float maxOpenAngle = 100f;
    public bool openAll = false;
    public float directionThreshold = 0.2f;
    public float smoothSpeed = 8f;

    private class PetalData
    {
        public Transform transform;
        public Vector3 initialLocalPos;
        public Quaternion initialLocalRot;
        public Vector3 localHingePoint;
        public Vector3 localHingeAxis;
        public Vector3 localNormal;
        public float currentAngle;
    }

    private readonly List<PetalData> petals = new List<PetalData>();

    void Start()
    {
        var children = new List<Transform>();
        var allCorners = new List<List<Vector3>>();
        foreach (Transform child in transform)
        {
            MeshFilter mf = child.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            Vector3[] rawVerts = mf.sharedMesh.vertices;
            var uniqueVerts = new List<Vector3>();

            foreach (var v in rawVerts)
            {
                Vector3 p = transform.InverseTransformPoint(child.TransformPoint(v));
                bool found = false;
                for (int i = 0; i < uniqueVerts.Count; i++)
                {
                    if ((uniqueVerts[i] - p).sqrMagnitude < 1e-8f)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found) uniqueVerts.Add(p);
            }
            if (uniqueVerts.Count < 3 || uniqueVerts.Count > 12) continue;

            List<Vector3> corners = GetThreeMainCorners(uniqueVerts);
            if (corners.Count == 3)
            {
                children.Add(child);
                allCorners.Add(corners);
            }
        }

        for (int i = 0; i < children.Count; i++)
        {
            List<Vector3> corners = allCorners[i];
            int tipIndex = 0;
            float minPairDist = float.MaxValue;

            for (int c = 0; c < 3; c++)
            {
                Vector3 corner = corners[c];
                float d1 = float.MaxValue;
                float d2 = float.MaxValue;

                for (int j = 0; j < children.Count; j++)
                {
                    if (i == j) continue;
                    for (int oc = 0; oc < 3; oc++)
                    {
                        float d = (corner - allCorners[j][oc]).sqrMagnitude;
                        if (d < d1)
                        {
                            d2 = d1;
                            d1 = d;
                        }
                        else if (d < d2)
                        {
                            d2 = d;
                        }
                    }
                }
                float sumTwoClosest = d1 + d2;
                if (sumTwoClosest < minPairDist)
                {
                    minPairDist = sumTwoClosest;
                    tipIndex = c;
                }
            }

            Vector3 tipV = corners[tipIndex];
            Vector3 baseV1 = corners[(tipIndex + 1) % 3];
            Vector3 baseV2 = corners[(tipIndex + 2) % 3];

            Vector3 hingeCenter = (baseV1 + baseV2) * 0.5f;
            Vector3 hingeAxis = (baseV2 - baseV1).normalized;
            Vector3 centerOfTriangle = (tipV + baseV1 + baseV2) / 3f;

            Vector3 normal = Vector3.Cross(baseV1 - tipV, baseV2 - tipV).normalized;
            if (Vector3.Dot(normal, centerOfTriangle) < 0)
                normal = -normal;

            Vector3 toTip = (tipV - hingeCenter).normalized;
            if (Vector3.Dot(Vector3.Cross(hingeAxis, toTip), normal) < 0)
                hingeAxis = -hingeAxis;

            petals.Add(new PetalData
            {
                transform = children[i],
                initialLocalPos = children[i].localPosition,
                initialLocalRot = children[i].localRotation,
                localHingePoint = hingeCenter,
                localHingeAxis = hingeAxis,
                localNormal = normal,
                currentAngle = 0f
            });
        }
    }

    private List<Vector3> GetThreeMainCorners(List<Vector3> verts)
    {
        if (verts.Count == 3) return verts;

        var current = new List<Vector3>(verts);
        while (current.Count > 3)
        {
            int bestA = 0, bestB = 1;
            float minDist = float.MaxValue;

            for (int i = 0; i < current.Count; i++)
            {
                for (int j = i + 1; j < current.Count; j++)
                {
                    float d = (current[i] - current[j]).sqrMagnitude;
                    if (d < minDist)
                    {
                        minDist = d;
                        bestA = i;
                        bestB = j;
                    }
                }
            }

            Vector3 merged = (current[bestA] + current[bestB]) * 0.5f;
            current.RemoveAt(bestB);
            current.RemoveAt(bestA);
            current.Add(merged);
        }
        return current;
    }

    void Update()
    {
        bool hasTarget = targetPoint != null || (useCustomDirection && customWorldDirection.sqrMagnitude > 1e-6f);
        Vector3 dirToTarget = targetPoint != null
            ? (targetPoint.position - transform.position).normalized
            : (useCustomDirection && customWorldDirection.sqrMagnitude > 1e-6f ? customWorldDirection.normalized : Vector3.zero);

        foreach (var petal in petals)
        {
            float openFactor = 0f;

            if (openAll || directionThreshold <= -5f)
            {
                openFactor = 1f;
            }
            else if (hasTarget)
            {
                Vector3 worldNormal = transform.TransformDirection(petal.localNormal);
                float alignment = Vector3.Dot(worldNormal, dirToTarget);
                openFactor = Mathf.InverseLerp(directionThreshold, 1f, alignment);
            }

            float targetAngle = openFactor * maxOpenAngle;
            petal.currentAngle = Mathf.Lerp(petal.currentAngle, targetAngle, Time.deltaTime * smoothSpeed);

            petal.transform.localPosition = petal.initialLocalPos;
            petal.transform.localRotation = petal.initialLocalRot;

            Vector3 worldHingePoint = transform.TransformPoint(petal.localHingePoint);
            Vector3 worldHingeAxis = transform.TransformDirection(petal.localHingeAxis);
            petal.transform.RotateAround(worldHingePoint, worldHingeAxis, petal.currentAngle);
        }
    }

    public float GetAverageOpenFactor()
    {
        if (petals == null || petals.Count == 0)
            return (openAll || directionThreshold <= -5f) ? 1f : 0f;
        float sum = 0f;
        float maxAngle = Mathf.Max(1f, maxOpenAngle);
        foreach (var p in petals)
            sum += Mathf.Clamp01(p.currentAngle / maxAngle);
        return sum / petals.Count;
    }
}