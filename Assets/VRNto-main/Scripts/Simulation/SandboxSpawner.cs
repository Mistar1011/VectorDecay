using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public class SandboxSpawner : MonoBehaviour, ISandboxCatalog
    {
        static readonly string[] Names =
        {
            "Бетонная преграда",
            "Глухой экран",
            "Зеркало",
            "Магнит",
            "Газовый замедлитель",
            "Сфера-дозиметр",
            "Графитовый стержень"
        };

        int spawnCounter;

        public IReadOnlyList<string> ItemNames => Names;

        void OnEnable() => SimulationEvents.SandboxCatalog = this;

        void OnDisable()
        {
            if (ReferenceEquals(SimulationEvents.SandboxCatalog, this))
                SimulationEvents.SandboxCatalog = null;
        }

        public void SpawnItem(int index)
        {
            spawnCounter++;
            Vector3 pos = FindFreeSpot(index == 3 || index == 6 ? 0f : 1.2f);
            RadiationObject spawned = index switch
            {
                0 => EquipmentFactory.CreateAbsorber($"Бетон_{spawnCounter}", pos, 1.6f, 2.0f, 0.5f),
                1 => EquipmentFactory.CreateBlocker($"Экран_{spawnCounter}", pos, 1.5f, 2.0f, 0.35f),
                2 => EquipmentFactory.CreateMirror($"Зеркало_{spawnCounter}", pos, Quaternion.Euler(0f, -45f, 0f)),
                3 => EquipmentFactory.CreateMagnet($"Магнит_{spawnCounter}", pos, 2.5f, Vector3.down),
                4 => EquipmentFactory.CreateModerator($"Замедлитель_{spawnCounter}", pos, new Vector3(2.2f, 2.0f, 1.4f), 3.0f),
                5 => EquipmentFactory.CreateDosimeter($"Дозиметр_{spawnCounter}", pos, 0.34f, 20f, true, true),
                6 => EquipmentFactory.CreateSecondarySource($"Стержень_{spawnCounter}", pos),
                _ => null
            };

            if (spawned != null)
            {
                spawned.RuntimeSpawned = true;
                spawned.CanDelete = true;
                Physics.SyncTransforms();
                FindAnyObjectByType<SelectionController>()?.Select(spawned);
            }
        }

        Vector3 FindFreeSpot(float y)
        {
            for (int k = 0; k < 20; k++)
            {
                float angle = k * 0.9f;
                float r = 1.2f + k * 0.45f;
                Vector3 candidate = new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r);
                Vector3 checkCenter = new Vector3(candidate.x, 1.1f, candidate.z);
                if (!Physics.CheckSphere(checkCenter, 0.75f, ~(1 << 2), QueryTriggerInteraction.Collide))
                    return candidate;
            }
            return new Vector3((spawnCounter % 5 - 2) * 1.4f, y, 2.5f);
        }
    }
}
