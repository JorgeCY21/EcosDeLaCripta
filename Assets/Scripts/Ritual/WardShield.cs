using UnityEngine;

namespace EcosDeLaCripta.Ritual
{
    public class WardShield : MonoBehaviour
    {
        public int Charges { get; private set; }
        private float graceUntil;
        private Transform ring;
        private Material material;
        private readonly Renderer[] runes = new Renderer[3];

        public void Equip()
        {
            Charges = 3;
            graceUntil = 0f;
            if (ring == null) BuildVisual();
            UpdateVisual();
        }

        public bool TryAbsorb()
        {
            if (Time.time < graceUntil) return true;
            if (Charges <= 0) return false;
            Charges--;
            graceUntil = Time.time + 0.55f;
            UpdateVisual();
            return true;
        }

        private void BuildVisual()
        {
            ring = new GameObject("RunasDeLaEgida").transform;
            ring.SetParent(transform, false);
            material = new Material(Shader.Find("Sprites/Default")) { color = RitualUI.Teal };
            for (int i = 0; i < 3; i++)
            {
                GameObject rune = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(rune.GetComponent<Collider>());
                rune.transform.SetParent(ring, false);
                rune.transform.localScale = new Vector3(0.12f, 0.22f, 0.12f);
                runes[i] = rune.GetComponent<Renderer>();
                runes[i].sharedMaterial = material;
            }
        }

        private void UpdateVisual()
        {
            for (int i = 0; i < 3; i++) if (runes[i] != null) runes[i].gameObject.SetActive(i < Charges);
        }

        private void Update()
        {
            if (ring == null) return;
            var rig = Camera.main != null ? Camera.main.GetComponent<Player.CameraFollow>() : null;
            ring.gameObject.SetActive(rig == null || !rig.IsFirstPerson);
            for (int i = 0; i < 3; i++)
            {
                float angle = Time.time * 1.5f + i * Mathf.PI * 2f / 3f;
                runes[i].transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.65f, 0.65f, Mathf.Sin(angle) * 0.65f);
            }
        }

        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
