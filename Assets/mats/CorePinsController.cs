using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class CorePinsController : MonoBehaviour
{
    [Header("Управление выдвижением")]
    [Range(0f, 1f)]
    public float extendAmount = 0f;

    [Tooltip("Дистанция в реальных метрах сцены (0.2 = 20 см, независимо от Scale 100)")]
    public float maxExtendMeters = 0.25f;

    public float smoothSpeed = 10f;

    private class PinData
    {
        public Transform transform;
        public Vector3 retractedLocalPos;
        public Vector3 localMoveAxis; // Направление движения в локальных координатах самого штыря
    }

    private List<PinData> pins = new List<PinData>();
    private float currentExtend;

    void OnEnable()
    {
        CachePins();
        currentExtend = extendAmount;
    }

    [ContextMenu("Перезаписать закрытую позицию")]
    public void CachePins()
    {
        pins.Clear();

        // Берем центр меша самой сферы (она висит на этом же объекте RadiationAbsorber)
        MeshRenderer selfRenderer = GetComponent<MeshRenderer>();
        Vector3 worldSphereCenter = selfRenderer != null ? selfRenderer.bounds.center : transform.position;

        // Двигаем ВСЕ дочерние объекты (Circle.646 и остальные)
        foreach (Transform child in transform)
        {
            MeshRenderer mr = child.GetComponent<MeshRenderer>();
            if (mr == null) continue;

            Vector3 worldPinCenter = mr.bounds.center;
            Vector3 worldOutwardDir = (worldPinCenter - worldSphereCenter).normalized;

            if (worldOutwardDir.sqrMagnitude < 0.001f) continue;

            Vector3 localDirInParent = transform.InverseTransformDirection(worldOutwardDir).normalized;

            pins.Add(new PinData
            {
                transform = child,
                retractedLocalPos = child.localPosition,
                localMoveAxis = localDirInParent
            });
        }
    }


    void Update()
    {
        if (pins.Count == 0 && transform.childCount > 0)
            CachePins();

        if (!Application.isPlaying || smoothSpeed <= 0f)
            currentExtend = extendAmount;
        else
            currentExtend = Mathf.Lerp(currentExtend, extendAmount, Time.deltaTime * smoothSpeed);

        // Компенсируем Scale родителя (например, 100), чтобы maxExtendMeters всегда был в метрах
        float parentScale = transform.lossyScale.x;
        if (Mathf.Approximately(parentScale, 0f)) parentScale = 1f;

        float localDistance = (currentExtend * maxExtendMeters) / parentScale;

        foreach (var pin in pins)
        {
            if (pin.transform == null) continue;
            pin.transform.localPosition = pin.retractedLocalPos + pin.localMoveAxis * localDistance;
        }
    }

    // Рисует желтые линии в окне Scene, чтобы сразу видеть, куда поедет каждый штырь
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        float parentScale = transform.lossyScale.x;
        if (Mathf.Approximately(parentScale, 0f)) parentScale = 1f;

        foreach (var pin in pins)
        {
            if (pin.transform == null) continue;
            Vector3 startWorld = transform.TransformPoint(pin.retractedLocalPos);
            Vector3 endWorld = transform.TransformPoint(pin.retractedLocalPos + pin.localMoveAxis * (maxExtendMeters / parentScale));
            Gizmos.DrawLine(startWorld, endWorld);
            Gizmos.DrawSphere(endWorld, 0.03f);
        }
    }
}
