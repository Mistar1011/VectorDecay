using UnityEngine;

namespace NTO.Radiation
{
    public class ActivationPulse : MonoBehaviour
    {
        public float maxRadius = 2.5f;
        public float duration = 0.8f;
        float t;
        Material mat;

        void Start()
        {
            var mr = GetComponent<MeshRenderer>();
            if (mr != null) mat = mr.sharedMaterial;
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = t / duration;
            if (k >= 1f) { Destroy(gameObject); return; }

            float r = Mathf.Lerp(0.2f, maxRadius, Mathf.Sqrt(k));
            transform.localScale = Vector3.one * r;
            if (mat != null) mat.SetFloat("_Intensity", Mathf.Lerp(6f, 0f, k));
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }
    }
}
