using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public abstract class RadiationObject : MonoBehaviour, IRadiationTarget, IEditable, IDeletable
    {
        [SerializeField] protected RadiationManager manager;
        [SerializeField] bool selectable = true;
        [SerializeField] bool canDelete = true;
        [SerializeField] bool runtimeSpawned;

        readonly List<Collider> ownColliders = new List<Collider>();
        bool registered;

        public bool Selectable { get => selectable; set => selectable = value; }
        public bool CanDelete { get => canDelete; set => canDelete = value; }
        public bool RuntimeSpawned { get => runtimeSpawned; set => runtimeSpawned = value; }
        public virtual string DisplayName => name;

        protected virtual void Awake() => TryRegister();
        protected virtual void Start() => TryRegister();
        protected virtual void OnEnable() { if (!registered) TryRegister(); }
        protected virtual void OnDestroy() => UnregisterAll();

        public virtual void Delete()
        {
            if (canDelete) Destroy(gameObject);
        }

        void TryRegister()
        {
            if (registered) return;
            if (manager == null) manager = RadiationManager.FindAlive();
            if (manager == null) return;

            RefreshColliders();
            foreach (var c in ownColliders) if (ShouldRegisterCollider(c)) manager.Register(c, this);
            OnRegistered(manager);
            registered = true;
        }

        public void RefreshColliders()
        {
            if (registered && manager != null)
                foreach (var c in ownColliders) manager.Unregister(c);

            ownColliders.Clear();
            foreach (var c in GetComponentsInChildren<Collider>(true))
                if (c.GetComponentInParent<RadiationObject>() == this) ownColliders.Add(c);

            if (registered && manager != null)
                foreach (var c in ownColliders) if (ShouldRegisterCollider(c)) manager.Register(c, this);
        }

        void UnregisterAll()
        {
            if (manager != null)
            {
                foreach (var c in ownColliders) manager.Unregister(c);
                OnUnregistered(manager);
            }
            registered = false;
            manager = null;
        }

        protected virtual bool ShouldRegisterCollider(Collider c) => !c.isTrigger;
        protected virtual void OnRegistered(RadiationManager m) { }
        protected virtual void OnUnregistered(RadiationManager m) { }

        public abstract bool OnParticleHit(ParticleCore core, int index, RaycastHit hit);

        public virtual void CollectProperties(List<EditableProperty> props)
        {
            props.Add(EditableProperty.Slider("Масштаб", 0.2f, 4f,
                () => transform.localScale.x,
                v => transform.localScale = Vector3.one * Mathf.Clamp(v, 0.2f, 4f)));
            props.Add(EditableProperty.Slider("Поворот Y (°)", -180f, 180f,
                () => Mathf.DeltaAngle(0f, transform.eulerAngles.y),
                v => { var e = transform.eulerAngles; e.y = v; transform.eulerAngles = e; }));
        }
    }
}
