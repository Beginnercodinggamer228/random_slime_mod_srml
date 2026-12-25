using MonomiPark.SlimeRancher.Regions;
using UnityEngine;

namespace RndSlimeMod.Boots
{
    internal static class BootsState
    {
        public const string ActiveText = "Random Boots are now active";
        public const string InactiveText = "Random Boots are now inactive";

        public static bool Armed;

        public static void Set(bool armed)
        {
            Armed = armed;
            RandomBootsBehaviour.Announce(armed ? ActiveText : InactiveText, armed);
        }
    }
    internal class RandomBootsBehaviour : MonoBehaviour
    {
        private const float CooldownSeconds = 0.5f;
        private const KeyCode ToggleKey = KeyCode.K;
        private const float MessageSeconds = 3f;
        private const float FadeSeconds = 0.6f;

        private static RandomBootsBehaviour instance;

        private float readyAt;
        private string message;
        private bool messageGood;
        private float hideAt;
        private GUIStyle style;

        public static void Announce(string text, bool good)
        {
            if (instance == null)
                return;
            instance.message = text;
            instance.messageGood = good;
            instance.hideAt = Time.unscaledTime + MessageSeconds;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(message))
                return;

            float remaining = hideAt - Time.unscaledTime;
            if (remaining <= 0f)
            {
                message = null;
                return;
            }

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.alignment = TextAnchor.UpperRight;
                style.fontStyle = FontStyle.Bold;
                style.wordWrap = false;
            }

            float scale = Screen.height / 1080f;
            style.fontSize = Mathf.Max(14, Mathf.RoundToInt(30f * scale));

            float width = 900f * scale;
            Rect rect = new Rect(Screen.width - width - 36f * scale, 28f * scale, width, 60f * scale);
            float alpha = Mathf.Clamp01(remaining / FadeSeconds);

            // Тень, чтобы текст читался на любом фоне.
            Color shadow = new Color(0f, 0f, 0f, 0.9f * alpha);
            float offset = Mathf.Max(1f, 2f * scale);
            GUI.color = shadow;
            GUI.Label(new Rect(rect.x + offset, rect.y + offset, rect.width, rect.height), message, style);
            GUI.Label(new Rect(rect.x - offset, rect.y + offset, rect.width, rect.height), message, style);

            GUI.color = messageGood
                ? new Color(0.55f, 1f, 0.55f, alpha)
                : new Color(1f, 0.85f, 0.55f, alpha);
            GUI.Label(rect, message, style);
            GUI.color = Color.white;
        }


        private void Awake()
        {
            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        private void Update()
        {
            PlayerState player = CurrentPlayer();
            if (player == null || !player.HasUpgrade(UpgradeIds.RANDOM_BOOTS))
                return;

            bool inGameplay = SRInput.Instance != null && SRInput.Instance.GetInputMode() == SRInput.InputMode.DEFAULT;
            if (inGameplay && Input.GetKeyDown(ToggleKey))
                BootsState.Set(!BootsState.Armed);
        }

        private void OnCollisionEnter(Collision collision)
        {
            HandleContact(collision.gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            HandleContact(other.gameObject);
        }

        private void HandleContact(GameObject other)
        {
            if (Identifiable.GetId(other) != Ids.RNG_SLIME)
                return;

            PlayerState player = CurrentPlayer();
            if (player == null)
                return;

            if (!player.HasUpgrade(UpgradeIds.RANDOM_BOOTS))
            {
                BootsProgress.NoteContact(player);
                return;
            }

            if (!BootsState.Armed || Time.time < readyAt)
                return;

            RegionMember member = other.GetComponent<RegionMember>();
            if (member == null)
                return;

            readyAt = Time.time + CooldownSeconds;

            BootsOutcome outcome = BootsOutcomes.Roll(player);
            Announce(outcome.Name, !outcome.Harmful);
            outcome.Apply(new BootsContext
            {
                Slime = other,
                Player = player,
                PlayerObject = gameObject,
                Region = member.setId
            });
        }

        private static PlayerState CurrentPlayer()
        {
            SceneContext scene = SRSingleton<SceneContext>.Instance;
            return scene != null ? scene.PlayerState : null;
        }
    }
}
