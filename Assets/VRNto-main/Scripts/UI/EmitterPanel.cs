using UnityEngine;

namespace NTO.Radiation
{
    public class EmitterPanel : MonoBehaviour
    {
        [SerializeField] GameObject emitterCard;
        [SerializeField] Transform propsContainer;
        [SerializeField] UITemplateSet templates;

        UGUIPropertyBinder binder;

        void Awake()
        {
            binder = new UGUIPropertyBinder(propsContainer, templates);
        }

        void OnDisable()
        {
            if (emitterCard != null) emitterCard.SetActive(false);
        }

        void Update()
        {
            if (emitterCard == null) return;
            var emitter = SimulationEvents.PrimaryEmitter;
            bool hasEmitter = emitter != null && !(emitter is Object uo && uo == null);
            if (emitterCard.activeSelf != hasEmitter)
                emitterCard.SetActive(hasEmitter);

            if (hasEmitter)
                binder?.BindOrSync(emitter);
            else
                binder?.Clear();
        }
    }
}
