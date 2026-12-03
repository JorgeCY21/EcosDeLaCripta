using EcosDeLaCripta.Core;
using EcosDeLaCripta.Enemy;
using EcosDeLaCripta.Player;
using EcosDeLaCripta.Ritual;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EcosDeLaCripta.Audio
{
    /// <summary>
    /// Reproductor musical persistente. AMBIENTE comienza en el menú y no se reinicia al cargar
    /// el nivel; alterna ambiente, pacto, combate final y celebración con transiciones sin cortes.
    /// </summary>
    public class DungeonAudioDirector : MonoBehaviour
    {
        public static DungeonAudioDirector Instance { get; private set; }

        [SerializeField] private AudioClip ambientClip;
        [SerializeField] private AudioClip bossClip;
        [SerializeField] private AudioClip ritualClip;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private Transform player;
        [SerializeField] private EnemyAI boss;
        [SerializeField] private float bossRoomStartX = 83.5f;
        [SerializeField] private float crossfadeDuration = 1.25f;
        [SerializeField, Range(0f, 1f)] private float ambientVolume = 0.32f;
        [SerializeField, Range(0f, 1f)] private float bossVolume = 0.42f;
        [SerializeField, Range(0f, 1f)] private float ritualVolume = 0.28f;
        [SerializeField, Range(0f, 1f)] private float victoryVolume = 0.32f;

        private AudioSource ambientSource;
        private AudioSource bossSource;
        private AudioSource ritualSource;
        private AudioSource victorySource;
        private RitualAltar altar;

        public void Configure(Transform playerTransform, EnemyAI bossEnemy, float roomStartX, AudioClip ambient, AudioClip bossMusic)
        {
            player = playerTransform;
            boss = bossEnemy;
            bossRoomStartX = roomStartX;
            ambientClip = ambient;
            bossClip = bossMusic;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // El director que venía del menú conserva su reproducción, pero toma
                // el límite de la arena de la escena recién cargada.
                if (player != null) Instance.bossRoomStartX = bossRoomStartX;
                Destroy(gameObject);
                return;
            }

            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            ambientSource = CreateSource("Musica_Ambiente", ambientClip, ambientVolume);
            bossSource = CreateSource("Musica_Boss_Final", bossClip, 0f);
            if (ritualClip == null) ritualClip = Resources.Load<AudioClip>("PactoAlmas");
            ritualSource = CreateSource("Musica_Pacto_Almas", ritualClip, 0f);
            if (victoryClip == null) victoryClip = Resources.Load<AudioClip>("AlmasLibres");
            victorySource = CreateSource("Musica_Almas_Libres", victoryClip, 0f);
            if (ambientSource.clip != null) ambientSource.Play();
            SceneManager.sceneLoaded += HandleSceneLoaded;
            ResolveLevelReferences();
        }

        private AudioSource CreateSource(string sourceName, AudioClip clip, float volume)
        {
            GameObject child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            AudioSource source = child.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = volume;
            source.priority = 16;
            source.ignoreListenerPause = true;
            return source;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ResolveLevelReferences();
        }

        private void ResolveLevelReferences()
        {
            PlayerController playerController = FindFirstObjectByType<PlayerController>();
            player = playerController != null ? playerController.transform : null;
            altar = FindFirstObjectByType<RitualAltar>();
            boss = null;
            foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
            {
                if (enemy.isBoss)
                {
                    boss = enemy;
                    break;
                }
            }
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            bool won = gm != null && gm.State == GameState.Won;
            bool ritualOpen = altar != null && altar.IsOpen;
            bool atPact = player != null && gm != null && gm.EnemiesDefeated >= RitualAltar.RequiredKills &&
                player.position.x >= 77f && player.position.x < bossRoomStartX;
            bool calm = !won && (ritualOpen || atPact);
            bool inBossFight = !calm && player != null && boss != null && gm != null &&
                gm.State == GameState.Playing && player.position.x >= bossRoomStartX;
            bool useRitual = calm && ritualSource.clip != null;
            bool celebrate = won && victorySource.clip != null;
            float fadeSpeed = 1f / Mathf.Max(0.05f, crossfadeDuration);
            ambientSource.volume = Mathf.MoveTowards(ambientSource.volume, inBossFight || useRitual || celebrate ? 0f : ambientVolume, fadeSpeed * ambientVolume * Time.unscaledDeltaTime);
            bossSource.volume = Mathf.MoveTowards(bossSource.volume, inBossFight ? bossVolume : 0f, fadeSpeed * bossVolume * Time.unscaledDeltaTime);
            ritualSource.volume = Mathf.MoveTowards(ritualSource.volume, useRitual ? ritualVolume : 0f, fadeSpeed * ritualVolume * Time.unscaledDeltaTime);
            victorySource.volume = Mathf.MoveTowards(victorySource.volume, celebrate ? victoryVolume : 0f, fadeSpeed * victoryVolume * Time.unscaledDeltaTime);

            if (inBossFight && bossSource.clip != null && !bossSource.isPlaying) bossSource.Play();
            if (!inBossFight && !useRitual && !celebrate && ambientSource.clip != null && !ambientSource.isPlaying) ambientSource.Play();
            if (useRitual && !ritualSource.isPlaying) ritualSource.Play();
            if (celebrate && !victorySource.isPlaying) victorySource.Play();
            if (!inBossFight && bossSource.isPlaying && bossSource.volume <= 0.001f) bossSource.Stop();
            if (!useRitual && ritualSource.isPlaying && ritualSource.volume <= 0.001f) ritualSource.Stop();
            if (!celebrate && victorySource.isPlaying && victorySource.volume <= 0.001f) victorySource.Stop();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
        }
    }
}
