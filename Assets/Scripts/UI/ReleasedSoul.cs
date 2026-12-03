using UnityEngine;

namespace EcosDeLaCripta.UI
{
    /// <summary>Un eco liberado asciende; su material pertenece al efecto y se destruye con él.</summary>
    public sealed class ReleasedSoul : MonoBehaviour
    {
        private Material material;

        public static void Spawn(Vector3 position, float lifetime = 2.2f)
        {
            var go = new GameObject("AlmaLiberada");
            go.transform.position = position;
            var owner = go.AddComponent<ReleasedSoul>();
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false; main.duration = .4f; main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(.65f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(.045f, .13f);
            main.startColor = new Color(.45f, 1f, .83f, .9f);
            main.useUnscaledTime = true; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = particles.emission; emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0, 18) });
            var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .22f;
            var velocity = particles.velocityOverLifetime; velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World; velocity.y = .9f;
            var fade = particles.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(new Color(.4f, 1, .8f), 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            owner.material = new Material(Shader.Find("Sprites/Default"));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = owner.material;
            particles.Play();
        }

        private void OnDestroy() { if (material != null) Destroy(material); }
    }
}
