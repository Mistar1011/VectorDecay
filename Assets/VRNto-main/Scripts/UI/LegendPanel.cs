using UnityEngine;

namespace NTO.Radiation
{
    public class LegendPanel : MonoBehaviour
    {
        [SerializeField] bool show = true;
        [SerializeField] GameObject legendCard;
        [SerializeField] UnityEngine.UI.Button toggleButton;

        void Awake()
        {
            if (toggleButton != null)
                toggleButton.onClick.AddListener(Toggle);
            Apply();
        }

        void OnEnable() => Apply();
        void OnDisable() { if (legendCard != null) legendCard.SetActive(false); }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.L))
                Toggle();
        }

        void Toggle()
        {
            show = !show;
            Apply();
        }

        void Apply()
        {
            if (legendCard != null) legendCard.SetActive(show);
        }
    }
}
