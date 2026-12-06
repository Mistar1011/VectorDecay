using System.Collections.Generic;
using UnityEngine;

public class ahh : MonoBehaviour
{
    [Header("Настройки цели")]
    public Transform targetPoint;

    [Header("Настройки раскрытия")]
    [Tooltip("Угол открытия наружу. Если открывается внутрь — поменяйте знак (+/-)")]
    public float maxOpenAngle = 75f;

    [Range(-1f, 1f)]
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

    private List<PetalData> petals = new List<PetalData>();

    void Start()
    {
        List<Transform> children = new List<Transform>();
        List<List<Vector3>> allCorners = new List<List<Vector3>>();

        // Шаг 1: Собираем ТОЛЬКО лепестки (игнорируем каркас по количеству вершин > 12)
        foreach (Transform child in transform)
        {
            MeshFilter mf = child.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            Vector3[] rawVerts = mf.sharedMesh.vertices;
            List<Vector3> uniqueVerts = new List<Vector3>();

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

            // Пропускаем каркас сферы (у него много вершин) и пустые объекты
            if (uniqueVerts.Count < 3 || uniqueVerts.Count > 12) continue;

            List<Vector3> corners = GetThreeMainCorners(uniqueVerts);
            if (corners.Count == 3)
            {
                children.Add(child);
                allCorners.Add(corners);
            }
        }

        // Шаг 2: Ищем кончик лепестка (вершина, где сходятся 3 лепестка внутри одной ячейки)
        for (int i = 0; i < children.Count; i++)
        {
            List<Vector3> corners = allCorners[i];
            int tipIndex = 0;
            float minPairDist = float.MaxValue;

            for (int c = 0; c < 3; c++)
            {
                Vector3 corner = corners[c];

                // Находим 2 ближайшие вершины от ДРУГИХ лепестков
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

                // В центре ячейки сходятся ровно 3 лепестка, поэтому сумма расстояний до 2 соседей минимальна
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
            {
                hingeAxis = -hingeAxis;
            }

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

        List<Vector3> current = new List<Vector3>(verts);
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
        if (targetPoint == null) return;

        Vector3 dirToTarget = (targetPoint.position - transform.position).normalized;

        foreach (var petal in petals)
        {
            Vector3 worldNormal = transform.TransformDirection(petal.localNormal);
            float alignment = Vector3.Dot(worldNormal, dirToTarget);
            float openFactor = Mathf.InverseLerp(directionThreshold, 1f, alignment);

            float targetAngle = openFactor * maxOpenAngle;
            petal.currentAngle = Mathf.Lerp(petal.currentAngle, targetAngle, Time.deltaTime * smoothSpeed);

            petal.transform.localPosition = petal.initialLocalPos;
            petal.transform.localRotation = petal.initialLocalRot;

            Vector3 worldHingePoint = transform.TransformPoint(petal.localHingePoint);
            Vector3 worldHingeAxis = transform.TransformDirection(petal.localHingeAxis);
            petal.transform.RotateAround(worldHingePoint, worldHingeAxis, petal.currentAngle);
        }
    }
}
