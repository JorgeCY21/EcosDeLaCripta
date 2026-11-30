using EcosDeLaCripta.Core;
using UnityEngine;

namespace EcosDeLaCripta.Enemy
{
    public enum SoulFlockState { Patrol, Chase, Regroup }

    /// <summary>
    /// Boids sobre XZ: separación, alineación y cohesión por vecindad local.
    /// El grupo comparte un objetivo, nunca posiciones ni velocidades impuestas.
    /// Las instantáneas evitan que el orden de Update favorezca a ciertos agentes.
    /// </summary>
    public class SoulFlock : MonoBehaviour
    {
        [Header("Vecindad y movimiento")]
        [SerializeField, Min(0.1f)] private float neighborRadius = 3.2f;
        [SerializeField, Min(0.1f)] private float separationRadius = 1.05f;
        [SerializeField, Min(0.1f)] private float patrolSpeed = 1.65f;
        [SerializeField, Min(0.1f)] private float chaseSpeed = 2.65f;
        [SerializeField, Min(0.1f)] private float maxForce = 7f;
        [Header("Pesos de steering")]
        [SerializeField, Min(0f)] private float separationWeight = 2.1f;
        [SerializeField, Min(0f)] private float alignmentWeight = 0.85f;
        [SerializeField, Min(0f)] private float cohesionWeight = 0.65f;
        [SerializeField, Min(0f)] private float goalWeight = 1f;
        [SerializeField, Min(0f)] private float obstacleWeight = 3.2f;
        [Header("Encuentro")]
        [SerializeField] private Vector2 arenaMin;
        [SerializeField] private Vector2 arenaMax;
        [SerializeField] private float detectionRadius = 5.5f;
        [SerializeField] private float loseRadius = 8f;
        [SerializeField] private float contactRange = 1.05f;
        [SerializeField] private float attackCooldown = 1.15f;
        [SerializeField] private AudioClip attackClip;
        [Header("Ayudas de escena (seleccionar el enjambre)")]
        [SerializeField] private bool showGizmos = true;
        public SoulFlockState State { get; private set; }
        public int AliveCount { get; private set; }
        public Vector3 Center { get; private set; }

        private SoulAgent[] agents;
        private Vector3[] positions, velocities, forces;
        private bool[] alive;
        private readonly RaycastHit[] obstacleHits = new RaycastHit[24];
        private Transform player;
        private Health playerHealth;
        private Vector3 home;
        private float attackTimer;
        private bool alerted;

        public void Configure(Vector2 min, Vector2 max, AudioClip clip)
        {
            arenaMin = min;
            arenaMax = max;
            attackClip = clip;
        }

        private void Start()
        {
            agents = GetComponentsInChildren<SoulAgent>();
            positions = new Vector3[agents.Length];
            velocities = new Vector3[agents.Length];
            forces = new Vector3[agents.Length];
            alive = new bool[agents.Length];
            home = new Vector3((arenaMin.x + arenaMax.x) * 0.5f, 0f, (arenaMin.y + arenaMax.y) * 0.5f);
            GameObject target = GameObject.FindGameObjectWithTag("Player");
            if (target != null)
            {
                player = target.transform;
                playerHealth = target.GetComponent<Health>();
            }
        }

        public void Alert() => alerted = true;

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            {
                foreach (SoulAgent agent in agents) if (agent != null) agent.Stop();
                return;
            }
            float dt = Time.deltaTime;
            attackTimer -= dt;
            Center = Vector3.zero;
            AliveCount = 0;
            float closest = float.PositiveInfinity;
            for (int i = 0; i < agents.Length; i++)
            {
                alive[i] = agents[i] != null && agents[i].IsAlive;
                if (!alive[i]) continue;
                positions[i] = agents[i].transform.position;
                velocities[i] = agents[i].Velocity;
                Center += positions[i];
                AliveCount++;
                if (player != null) closest = Mathf.Min(closest, Planar(player.position - positions[i]).magnitude);
            }
            if (AliveCount == 0) return;
            Center /= AliveCount;
            bool playerInRoom = player != null && Contains(player.position);
            if (State != SoulFlockState.Chase && playerInRoom && (alerted || closest < detectionRadius))
                State = SoulFlockState.Chase;
            else if (State == SoulFlockState.Chase && (!playerInRoom || closest > loseRadius))
                State = SoulFlockState.Regroup;
            else if (State == SoulFlockState.Regroup && Planar(Center - home).magnitude < 1.8f)
                State = SoulFlockState.Patrol;
            alerted = false;

            float speed = State == SoulFlockState.Chase ? chaseSpeed : patrolSpeed;
            for (int i = 0; i < agents.Length; i++)
            {
                if (!alive[i]) continue;
                Vector3 separation = Vector3.zero, averageVelocity = Vector3.zero, localCenter = Vector3.zero;
                int neighbors = 0;
                for (int j = 0; j < agents.Length; j++)
                {
                    if (i == j || !alive[j]) continue;
                    Vector3 offset = Planar(positions[i] - positions[j]);
                    float distanceSq = offset.sqrMagnitude;
                    if (distanceSq > neighborRadius * neighborRadius) continue;
                    // Los muros interrumpen el vecindario, igual que interrumpen el movimiento.
                    if (Blocked(positions[i], -offset, Mathf.Sqrt(distanceSq), false)) continue;
                    neighbors++;
                    averageVelocity += velocities[j];
                    localCenter += positions[j];
                    if (distanceSq < separationRadius * separationRadius)
                        separation += distanceSq > 0.0001f ? offset / distanceSq : (i < j ? Vector3.right : Vector3.left);
                }
                Vector3 alignment = Vector3.zero, cohesion = Vector3.zero;
                if (neighbors > 0)
                {
                    alignment = Vector3.ClampMagnitude(averageVelocity / neighbors - velocities[i], maxForce);
                    cohesion = Seek(i, localCenter / neighbors, speed);
                }
                if (separation.sqrMagnitude > 0.001f)
                    separation = Vector3.ClampMagnitude(separation.normalized * speed - velocities[i], maxForce);

                // Meta de patrulla móvil; cada agente conserva libertad y vecindad local.
                float angle = Time.time * 0.55f;
                Vector3 goal = State == SoulFlockState.Chase ? player.position :
                    State == SoulFlockState.Regroup ? home : home + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 2.3f;
                Vector3 goalForce = Seek(i, goal, speed);
                Vector3 avoidance = AvoidObstacles(i, goalForce, speed);
                Vector3 boundary = Contain(i, speed);
                forces[i] = Vector3.ClampMagnitude(separation * separationWeight + alignment * alignmentWeight +
                    cohesion * cohesionWeight + goalForce * goalWeight + avoidance * obstacleWeight + boundary * 3f, maxForce);
            }
            for (int i = 0; i < agents.Length; i++)
                if (alive[i]) agents[i].Step(forces[i], speed, dt);

            // Un único intervalo de daño para el enjambre evita diez impactos simultáneos.
            if (State == SoulFlockState.Chase && playerHealth != null && !playerHealth.IsDead && attackTimer <= 0f)
            {
                foreach (SoulAgent agent in agents)
                {
                    if (agent == null || !agent.IsAlive) continue;
                    Vector3 offset = player.position - agent.transform.position;
                    if (Planar(offset).magnitude > contactRange || Mathf.Abs(offset.y) > 1.4f) continue;
                    if (Blocked(agent.transform.position, Planar(offset), Planar(offset).magnitude, false)) continue;
                    attackTimer = attackCooldown;
                    playerHealth.TakeDamage(1);
                    if (attackClip != null) AudioSource.PlayClipAtPoint(attackClip, agent.transform.position, 0.25f);
                    break;
                }
            }
        }

        private Vector3 Seek(int index, Vector3 target, float speed)
        {
            Vector3 offset = Planar(target - positions[index]);
            Vector3 desired = offset.normalized * speed * Mathf.Min(1f, offset.magnitude / 1.2f);
            return Vector3.ClampMagnitude(desired - velocities[index], maxForce);
        }

        private Vector3 AvoidObstacles(int index, Vector3 goal, float speed)
        {
            Vector3 forward = velocities[index].sqrMagnitude > 0.05f ? velocities[index].normalized : goal.normalized;
            float lookAhead = 0.8f + velocities[index].magnitude * 0.4f;
            if (!Blocked(positions[index], forward, lookAhead, true)) return Vector3.zero;
            // Buscar una salida lateral; separación y avoidance resuelven problemas distintos.
            foreach (float angle in TurnAngles)
            {
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * forward;
                if (!Blocked(positions[index], direction, lookAhead, true))
                    return Vector3.ClampMagnitude(direction * speed - velocities[index], maxForce);
            }
            return -forward * maxForce;
        }

        private static readonly float[] TurnAngles = { 45f, -45f, 90f, -90f, 135f, -135f, 180f };

        private bool Blocked(Vector3 origin, Vector3 direction, float distance, bool wide)
        {
            if (direction.sqrMagnitude < 0.0001f || distance < 0.001f) return false;
            int count = Physics.SphereCastNonAlloc(origin + Vector3.up * 0.65f, wide ? 0.28f : 0.025f,
                direction.normalized, obstacleHits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = obstacleHits[i].collider;
                if (hit.GetComponent<Health>() != null || hit.GetComponentInParent<SoulAgent>() != null) continue;
                return true;
            }
            return false;
        }

        private Vector3 Contain(int index, float speed)
        {
            Vector3 position = positions[index];
            Vector3 ahead = position + velocities[index] * 0.6f;
            Vector3 wanted = Vector3.zero;
            if (ahead.x < arenaMin.x + 0.6f) wanted.x = speed;
            else if (ahead.x > arenaMax.x - 0.6f) wanted.x = -speed;
            if (ahead.z < arenaMin.y + 0.6f) wanted.z = speed;
            else if (ahead.z > arenaMax.y - 0.6f) wanted.z = -speed;
            return wanted == Vector3.zero ? Vector3.zero : Vector3.ClampMagnitude(wanted - velocities[index], maxForce);
        }

        public bool Contains(Vector3 point) => point.x >= arenaMin.x && point.x <= arenaMax.x &&
            point.z >= arenaMin.y && point.z <= arenaMax.y;
        public Vector3 ClampPosition(Vector3 point) => new Vector3(Mathf.Clamp(point.x, arenaMin.x, arenaMax.x),
            point.y, Mathf.Clamp(point.z, arenaMin.y, arenaMax.y));
        private static Vector3 Planar(Vector3 value) => new Vector3(value.x, 0f, value.z);

        private void OnDrawGizmosSelected()
        {
            if (!showGizmos) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(new Vector3((arenaMin.x + arenaMax.x) * 0.5f, 0.7f, (arenaMin.y + arenaMax.y) * 0.5f),
                new Vector3(arenaMax.x - arenaMin.x, 1.4f, arenaMax.y - arenaMin.y));
            SoulAgent[] visibleAgents = GetComponentsInChildren<SoulAgent>();
            if (visibleAgents.Length == 0) return;
            Vector3 origin = visibleAgents[0].transform.position + Vector3.up * 0.65f;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(origin, neighborRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(origin, separationRadius);
            if (!Application.isPlaying) return;
            foreach (SoulAgent agent in visibleAgents)
            {
                if (!agent.IsAlive) continue;
                Gizmos.color = Color.cyan;
                Gizmos.DrawRay(agent.transform.position + Vector3.up * 0.65f, agent.Velocity);
            }
        }
    }
}
