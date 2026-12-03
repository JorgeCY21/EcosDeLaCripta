using EcosDeLaCripta.Core;
using UnityEngine;

namespace EcosDeLaCripta.Enemy
{
    /// <summary>Un boid de la cripta. El movimiento se integra después de calcular todas las fuerzas.</summary>
    [RequireComponent(typeof(Health), typeof(CharacterController))]
    public class SoulAgent : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private int scoreReward = 45;
        private Health health;
        private CharacterController controller;
        [SerializeField] private SoulFlock flock;
        private TrailRenderer trail;
        private Vector3 visualOrigin;
        private float phase;

        public Vector3 Velocity { get; private set; }
        public bool IsAlive => isActiveAndEnabled && health != null && !health.IsDead;

        public void Configure(SoulFlock owner, Transform model)
        {
            flock = owner;
            visual = model;
        }

        private void Awake()
        {
            health = GetComponent<Health>();
            controller = GetComponent<CharacterController>();
            trail = GetComponentInChildren<TrailRenderer>();
            if (visual != null) visualOrigin = visual.localPosition;
            phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void OnEnable()
        {
            health.OnDied += HandleDeath;
            health.OnDamaged += HandleDamaged;
        }

        private void OnDisable()
        {
            health.OnDied -= HandleDeath;
            health.OnDamaged -= HandleDamaged;
        }

        public void Step(Vector3 acceleration, float speed, float dt)
        {
            if (!IsAlive) return;
            Velocity = Vector3.ClampMagnitude(Velocity + acceleration * dt, speed);
            Vector3 delta = Velocity * dt;
            if (flock != null) delta = flock.ClampPosition(transform.position + delta) - transform.position;
            delta.y = -0.05f;
            controller.Move(delta);
            // Medir el movimiento real evita transmitir velocidades contra una pared al grupo.
            Velocity = Vector3.ProjectOnPlane(controller.velocity, Vector3.up);
            if (Velocity.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(Velocity.normalized), dt * 8f);
            if (visual != null)
                visual.localPosition = visualOrigin + Vector3.up * (Mathf.Sin(Time.time * 3f + phase) * 0.08f);
        }

        public void Stop()
        {
            Velocity = Vector3.zero;
            if (trail != null) trail.emitting = false;
        }

        private void HandleDamaged(int amount)
        {
            if (IsAlive && flock != null) flock.Alert();
        }

        private void HandleDeath()
        {
            UI.ReleasedSoul.Spawn(transform.position + Vector3.up * .7f);
            Stop();
            controller.enabled = false;
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            if (GameManager.Instance != null) GameManager.Instance.OnEnemyDefeated(scoreReward, false);
        }
    }
}
