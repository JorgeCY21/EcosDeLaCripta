using System.Collections;
using EcosDeLaCripta.Core;
using EcosDeLaCripta.Enemy;
using EcosDeLaCripta.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EcosDeLaCripta.Ritual
{
    /// <summary>Interludio AR en el pasillo final; pausa la partida y verifica la recompensa offline.</summary>
    public class RitualAltar : MonoBehaviour
    {
        public const int RequiredKills = 19;
        public bool IsOpen => modal != null && modal.gameObject.activeSelf;
        private PlayerController player;
        private CameraFollow cameraRig;
        private WardShield shield;
        private RectTransform canvas, modal;
        private InputField response;
        private Text message, prompt, shieldLabel;
        private GameObject seal;
        private float previousTimeScale = 1f;
        private bool previousFirstPerson;
        private RitualRelic relic;
        private Material worldMaterial;

        private IEnumerator Start()
        {
            yield return null; // El GameManager restaura primero el estado del nivel.
            player = FindFirstObjectByType<PlayerController>();
            cameraRig = Camera.main.GetComponent<CameraFollow>();
            shield = player.GetComponent<WardShield>();
            if (shield == null) shield = player.gameObject.AddComponent<WardShield>();
            BuildWorld();
            BuildUI();
            if (RitualProgress.WasRestored)
            {
                foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
                    if (enemy.transform.position.x < 82f) enemy.gameObject.SetActive(false);
                foreach (SoulFlock flock in FindObjectsByType<SoulFlock>(FindObjectsSortMode.None)) flock.gameObject.SetActive(false);
                CharacterController controller = player.GetComponent<CharacterController>();
                controller.enabled = false;
                player.transform.position = new Vector3(80f, 0f, 5f);
                controller.enabled = true;
                shield.Equip();
            }
            if (RitualProgress.Claimed) FinishWorld();
        }

        private void BuildWorld()
        {
            worldMaterial = new Material(Shader.Find("Sprites/Default")) { color = RitualUI.Gold };
            GameObject altar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(altar.GetComponent<Collider>());
            altar.name = "AltarDelPacto";
            altar.transform.SetParent(transform, false);
            altar.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            altar.transform.localScale = new Vector3(0.65f, 0.24f, 0.65f);
            altar.GetComponent<Renderer>().sharedMaterial = worldMaterial;
            relic = RitualRelic.Create(transform, 0.65f);
            relic.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            relic.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            seal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seal.name = "SelloDelPacto";
            seal.tag = "Wall";
            seal.transform.SetParent(transform, false);
            seal.transform.localPosition = new Vector3(2f, 1.8f, 0f);
            seal.transform.localScale = new Vector3(0.16f, 3.6f, 1.4f);
            seal.GetComponent<Renderer>().sharedMaterial = worldMaterial;
        }

        private void BuildUI()
        {
            canvas = RitualUI.Canvas("PactoAR_UI", new Vector2(1920, 1080));
            prompt = RitualUI.Label(canvas, "Interactuar", "", 26, new Vector2(1100, 90), new Vector2(0, -380), RitualUI.Gold);
            shieldLabel = RitualUI.Label(canvas, "CargasEgida", "", 23, new Vector2(450, 70), new Vector2(650, 420), RitualUI.Teal);
            modal = RitualUI.Panel(canvas, "RitualAR", new Vector2(1920, 1080), Vector2.zero, RitualUI.Ink);
            RitualUI.Label(modal, "Eyebrow", "EL PACTO DEL GUARDIÁN  /  REALIDAD AUMENTADA", 23,
                new Vector2(1500, 60), new Vector2(0, 450), RitualUI.Teal);
            RitualUI.Label(modal, "Title", "LA ÉGIDA DE LAS ALMAS", 55, new Vector2(1500, 90), new Vector2(0, 365), RitualUI.Gold);
            var marker = RitualUI.Rect(modal, "SelloParaEscanear", new Vector2(610, 610), new Vector2(-440, -10)).gameObject.AddComponent<RawImage>();
            marker.texture = Resources.Load<Texture2D>("RitualSeal");
            marker.raycastTarget = false;
            RitualUI.Label(modal, "ScanCaption", "ENFOCA ESTE SELLO CON EL CELULAR", 23, new Vector2(680, 55), new Vector2(-440, -355), RitualUI.Muted);
            RitualUI.Label(modal, "Steps", "1   Abre Ritual AR e introduce este desafío.\n2   Enfoca el sello y restaura las tres runas.\n3   Introduce aquí el código de recompensa.", 27,
                new Vector2(680, 180), new Vector2(420, 210), Color.white, TextAnchor.MiddleLeft);
            RitualUI.Label(modal, "Challenge", RitualProgress.GetChallenge(), 74, new Vector2(650, 105), new Vector2(420, 65), RitualUI.Teal);
            RitualUI.Label(modal, "RewardCaption", "CÓDIGO DE RECOMPENSA DEL CELULAR", 21, new Vector2(680, 55), new Vector2(420, -50), RitualUI.Muted);
            response = RitualUI.Input(modal, "Respuesta", "8 dígitos", 8, new Vector2(620, 80), new Vector2(420, -120));
            response.onEndEdit.AddListener(_ => { if (Keyboard.current != null && Keyboard.current.enterKey.isPressed) Redeem(); });
            RitualUI.Button(modal, "Vincular", "VINCULAR ESCUDO", new Vector2(620, 70), new Vector2(420, -225), Redeem);
            message = RitualUI.Label(modal, "Feedback", "Las almas que liberaste recuerdan el pacto.\nRestaura su Égida para que te acompañen ante el guardián.", 24,
                new Vector2(700, 95), new Vector2(420, -330), RitualUI.Muted);
            RitualUI.Button(modal, "Volver", "VOLVER A LA CRIPTA", new Vector2(420, 58), new Vector2(0, -460), Close);
            modal.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (player == null || modal == null) return;
            bool playing = GameManager.Instance != null && GameManager.Instance.State == GameState.Playing;
            bool nearby = Vector3.Distance(player.transform.position, transform.position) < 3f;
            prompt.gameObject.SetActive(playing && nearby && !IsOpen && !RitualProgress.Claimed);
            prompt.text = GameManager.Instance.EnemiesDefeated >= RequiredKills
                ? "[ E ]  RESTAURAR LA ÉGIDA  ·  Ritual AR en tu celular"
                : "Derrota al Guardián de Trayectoria para despertar el altar";
            shieldLabel.text = RitualProgress.Claimed ? "ÉGIDA   " + shield.Charges + " / 3" : "";
            shieldLabel.gameObject.SetActive(playing && !IsOpen);
            if (Keyboard.current == null) return;
            if (IsOpen && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
            else if (playing && nearby && !IsOpen && Keyboard.current.eKey.wasPressedThisFrame) Open();
        }

        public void Open()
        {
            if (IsOpen || RitualProgress.Claimed || GameManager.Instance.State != GameState.Playing ||
                GameManager.Instance.EnemiesDefeated < RequiredKills) return;
            previousTimeScale = Time.timeScale;
            previousFirstPerson = cameraRig.IsFirstPerson;
            cameraRig.SetFirstPersonMode(false);
            cameraRig.enabled = false;
            player.enabled = false;
            modal.gameObject.SetActive(true);
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public bool TryRedeem(string code)
        {
            if (!IsOpen || GameManager.Instance.EnemiesDefeated < RequiredKills ||
                !RitualProgress.Claim(code, GameManager.Instance.Score, GameManager.Instance.EnemiesDefeated)) return false;
            shield.Equip();
            FinishWorld();
            Close();
            return true;
        }

        private void Redeem()
        {
            if (TryRedeem(response.text)) return;
            message.color = new Color(1f, 0.55f, 0.4f);
            message.text = "Ese código no corresponde al desafío. Revisa los 8 dígitos.";
        }

        private void FinishWorld()
        {
            seal.SetActive(false);
            relic.SetFragments(3);
        }

        public void Close()
        {
            if (!IsOpen) return;
            modal.gameObject.SetActive(false);
            Time.timeScale = previousTimeScale;
            player.enabled = true;
            cameraRig.enabled = true;
            cameraRig.SetFirstPersonMode(previousFirstPerson);
        }

        private void OnDestroy()
        {
            if (IsOpen) Time.timeScale = previousTimeScale;
            if (canvas != null) Destroy(canvas.gameObject);
            if (worldMaterial != null) Destroy(worldMaterial);
        }
    }
}
