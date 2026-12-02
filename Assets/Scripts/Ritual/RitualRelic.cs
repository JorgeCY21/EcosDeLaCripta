using UnityEngine;

namespace EcosDeLaCripta.Ritual
{
    /// <summary>Escudo de tres fragmentos, usado tanto en AR como en el altar.</summary>
    public class RitualRelic : MonoBehaviour
    {
        private readonly Transform[] fragments = new Transform[3];
        private readonly Renderer[] gems = new Renderer[3];
        private int restored;
        private Material gold, dark, glow;

        public static RitualRelic Create(Transform parent, float scale)
        {
            var go = new GameObject("EgidaDeLasAlmas");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            var relic = go.AddComponent<RitualRelic>();
            relic.Build();
            return relic;
        }

        public void SetFragments(int count) => restored = Mathf.Clamp(count, 0, 3);

        private Material Material(Color color)
        {
            return new Material(Shader.Find("Sprites/Default")) { color = color };
        }

        private void Build()
        {
            gold = Material(RitualUI.Gold);
            dark = Material(new Color(0.035f, 0.12f, 0.16f));
            glow = Material(RitualUI.Teal);
            Vector3[] outline = { new Vector3(-0.56f,0.5f,0), new Vector3(0,0.7f,0), new Vector3(0.56f,0.5f,0),
                new Vector3(0.46f,-0.25f,0), new Vector3(0,-0.78f,0), new Vector3(-0.46f,-0.25f,0) };
            var line = new GameObject("Marco").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.useWorldSpace = false;
            line.sharedMaterial = gold;
            line.startWidth = line.endWidth = 0.045f;
            line.loop = true;
            line.positionCount = outline.Length;
            line.SetPositions(outline);
            for (int i = 0; i < 3; i++)
            {
                fragments[i] = new GameObject("Fragmento_" + i).transform;
                fragments[i].SetParent(transform, false);
                int a = i * 2;
                Vector3[] points = { Vector3.zero, outline[a], outline[(a + 1) % 6], outline[(a + 2) % 6] };
                var mesh = new Mesh { name = "FragmentoEgida" };
                mesh.vertices = points;
                mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                mesh.RecalculateNormals();
                fragments[i].gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                fragments[i].gameObject.AddComponent<MeshRenderer>().sharedMaterial = dark;
                GameObject gem = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(gem.GetComponent<Collider>());
                gem.transform.SetParent(fragments[i], false);
                gem.transform.localPosition = (points[1] + points[2] + points[3]) / 4f + Vector3.forward * 0.04f;
                gem.transform.localScale = Vector3.one * 0.13f;
                gems[i] = gem.GetComponent<Renderer>();
                gems[i].sharedMaterial = gold;
            }
        }

        private void Update()
        {
            for (int i = 0; i < fragments.Length; i++)
            {
                if (fragments[i] == null) continue;
                float angle = (i * 120f + 30f) * Mathf.Deg2Rad;
                Vector3 offset = i < restored ? Vector3.zero : new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 0.18f;
                fragments[i].localPosition = Vector3.Lerp(fragments[i].localPosition, offset, Time.unscaledDeltaTime * 5f);
                gems[i].sharedMaterial = i < restored ? glow : gold;
            }
        }

        private void OnDestroy()
        {
            if (gold != null) Destroy(gold);
            if (dark != null) Destroy(dark);
            if (glow != null) Destroy(glow);
            foreach (Transform fragment in fragments)
                if (fragment != null) Destroy(fragment.GetComponent<MeshFilter>().sharedMesh);
        }
    }
}
