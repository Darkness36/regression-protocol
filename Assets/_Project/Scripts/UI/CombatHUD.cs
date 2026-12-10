using UnityEngine;
using RegressionProtocol.Player;
using RegressionProtocol.Skills;

namespace RegressionProtocol.UI
{
    /// <summary>
    /// Prototype HUD drawn with IMGUI: player bars, skill slots, lock-on target bars.
    /// Replaced with a UI Toolkit HUD in the Milestone 11 polish pass.
    /// </summary>
    public class CombatHUD : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private SkillCaster skills;

        private GUIStyle label;
        private GUIStyle centered;
        private GUIStyle big;

        public void Setup(PlayerController controller, SkillCaster caster)
        {
            player = controller;
            skills = caster;
        }

        private void Awake()
        {
            if (player == null) player = GetComponent<PlayerController>();
            if (skills == null) skills = GetComponent<SkillCaster>();
        }

        private void OnGUI()
        {
            if (player == null) return;
            EnsureStyles();

            var x = 20f;
            var y = Screen.height - 120f;
            var w = 300f;

            Bar(new Rect(x, y, w, 18), player.Health.Current / player.Health.Max, new Color(0.85f, 0.2f, 0.2f),
                $"HP {player.Health.Current:0} / {player.Health.Max:0}");
            Bar(new Rect(x, y + 24, w, 12), player.Stamina / player.MaxStamina, new Color(0.3f, 0.85f, 0.35f), null);
            Bar(new Rect(x, y + 42, w, 12), player.Mana / player.MaxMana, new Color(0.3f, 0.5f, 1f), null);

            var state = player.CurrentState.ToString();
            if (player.ComboStep > 0) state += $"  combo {player.ComboStep}";
            if (player.GodMode) state += "  [GOD]";
            GUI.Label(new Rect(x, y + 60, w, 20), state, label);

            if (player.HeavyCharge01 > 0f)
                Bar(new Rect(Screen.width / 2f - 100, Screen.height / 2f + 60, 200, 8), player.HeavyCharge01,
                    new Color(1f, 0.6f, 0.1f), null);

            DrawSkills(x + w + 20, y + 4);
            DrawTarget();
            DrawCallouts();
        }

        private void DrawSkills(float x, float y)
        {
            if (skills == null) return;

            for (var i = 0; i < SkillCaster.SlotCount; i++)
            {
                var s = skills.GetSlot(i);
                var r = new Rect(x + i * 74, y, 68, 50);
                Fill(r, new Color(0f, 0f, 0f, 0.6f));

                if (s != null)
                {
                    Fill(new Rect(r.x, r.y, r.width, 4), s.color);
                    var cd = skills.CooldownFraction(i);
                    if (cd > 0f) Fill(new Rect(r.x, r.y + 4, r.width, (r.height - 4) * cd), new Color(0f, 0f, 0f, 0.6f));
                    GUI.Label(new Rect(r.x, r.y + 6, r.width, 20), $"{i + 1}", centered);
                    GUI.Label(new Rect(r.x, r.y + 26, r.width, 20), Short(s.displayName), centered);
                }
                else
                {
                    GUI.Label(new Rect(r.x, r.y + 16, r.width, 20), $"{i + 1}  -", centered);
                }
            }

            if (Time.time - skills.LastFailTime < 1f)
                GUI.Label(new Rect(x, y - 22, 220, 20), skills.LastFailReason, label);
        }

        private void DrawTarget()
        {
            var t = player.LockOn.Current;
            if (t == null || !t.IsValid) return;

            var w = 360f;
            var x = Screen.width / 2f - w / 2f;
            var y = 30f;
            var h = t.Health;

            GUI.Label(new Rect(x, y - 2, w, 20), t.DisplayName, centered);
            Bar(new Rect(x, y + 20, w, 14), h.Current / h.Max, new Color(0.85f, 0.2f, 0.2f), null);
            var staggerColor = h.IsStaggered ? new Color(0.6f, 0.3f, 1f) : new Color(1f, 0.85f, 0.2f);
            Bar(new Rect(x, y + 38, w, 6), h.IsStaggered ? 1f : h.Stagger / h.MaxStagger, staggerColor, null);
            if (h.IsStaggered) GUI.Label(new Rect(x, y + 46, w, 20), "STAGGERED", centered);

            // Small marker over the target.
            var cam = Camera.main;
            if (cam != null)
            {
                var sp = cam.WorldToScreenPoint(t.LockPoint + Vector3.up * 1.2f);
                if (sp.z > 0f) Fill(new Rect(sp.x - 5, Screen.height - sp.y - 5, 10, 10), Color.white);
            }
        }

        private void DrawCallouts()
        {
            if (Time.unscaledTime - player.LastPerfectDodgeTime < 0.8f && player.LastPerfectDodgeTime > 0f)
                GUI.Label(new Rect(0, Screen.height / 2f - 120, Screen.width, 40), "PERFECT DODGE", big);
            else if (Time.time - player.LastParryTime < 0.6f && player.LastParryTime > 0f)
                GUI.Label(new Rect(0, Screen.height / 2f - 120, Screen.width, 40), "PARRY", big);
        }

        private void Bar(Rect r, float fill, Color color, string text)
        {
            Fill(r, new Color(0f, 0f, 0f, 0.6f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), color);
            if (!string.IsNullOrEmpty(text)) GUI.Label(r, text, centered);
        }

        private static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static string Short(string s) => s.Length <= 10 ? s : s.Substring(0, 10);

        private void EnsureStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            label.normal.textColor = Color.white;
            centered = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            big = new GUIStyle(centered) { fontSize = 28, fontStyle = FontStyle.Bold };
            big.normal.textColor = new Color(0.5f, 0.9f, 1f);
        }
    }
}
