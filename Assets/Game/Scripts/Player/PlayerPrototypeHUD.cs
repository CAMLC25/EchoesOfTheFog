using EchoesOfTheFog.Core;
using EchoesOfTheFog.Combat;
using UnityEngine;

namespace EchoesOfTheFog.Player
{
    [RequireComponent(typeof(Health), typeof(PlayerStamina), typeof(PlayerInputReader))]
    public sealed class PlayerPrototypeHUD : MonoBehaviour
    {
        private Health health;
        private PlayerStamina stamina;
        private PlayerInputReader input;
        private GUIStyle text;
        private HitscanRifle rifle;

        private void Awake()
        {
            health = GetComponent<Health>(); stamina = GetComponent<PlayerStamina>(); input = GetComponent<PlayerInputReader>();
            rifle = GetComponent<HitscanRifle>();
        }

        private void OnGUI()
        {
            if (text == null) text = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = Color.white } };
            bool armed = rifle != null && rifle.IsEquipped;
            GUI.Box(new Rect(16, 16, 380, armed ? 176 : 128), GUIContent.none);
            GUI.Label(new Rect(28, 24, 330, 24), $"HEALTH  {health.CurrentHealth:0} / {health.MaxHealth:0}", text);
            GUI.Label(new Rect(28, 48, 330, 24), $"STAMINA  {stamina.Current:0} / {stamina.Maximum:0}", text);
            GUI.Label(new Rect(28, 76, 330, 24), "WASD move  |  Shift run  |  Space jump", text);
            string escapeHint = input.HasPauseMenu ? "Esc pause" : "Esc releases mouse";
            string weaponHint = armed ? "1 holster  |  RMB aim  |  " : rifle != null && rifle.OwnsWeapon ? "1 draw weapon  |  " : "F pick up items  |  ";
            GUI.Label(new Rect(28, 100, 350, 24), weaponHint + escapeHint, text);
            if (armed)
            {
                GUI.Label(new Rect(28, 124, 350, 24), $"AMMO  {rifle.Loaded} / {rifle.Reserve}" + (rifle.IsReloading ? "  RELOADING..." : ""), text);
                GUI.Label(new Rect(28, 148, 350, 24), "LMB fire  |  R reload", text);
                if (input.CanControl && !health.IsDead)
                {
                    Color old = GUI.color;
                    GUI.color = Time.time - rifle.LastDamageHitTime < 0.15f ? Color.red : Color.white;
                    GUI.Label(new Rect(Screen.width * 0.5f - 5, Screen.height * 0.5f - 12, 20, 24), "+", text);
                    GUI.color = old;
                }
            }
            if (!input.CursorCaptured || health.IsDead)
            {
                string message = health.IsDead ? "Player down — stop Play Mode to restart" : "Click Game View to control  |  Esc releases mouse";
                GUI.Box(new Rect(Screen.width / 2f - 225, Screen.height - 66, 450, 40), message);
            }
        }
    }
}
