using UnityEngine;

namespace OddfolkUI
{
    public enum OddfolkUISoundCue { Hover, Click, Confirm, Back, ToggleOn, ToggleOff, Adjust, Success, Warning, Error }

    /// <summary>Optional clip slots. A missing clip is silent; no runtime synthesis or fallback.</summary>
    [CreateAssetMenu(menuName = "Oddfolk UI/Sound Palette", fileName = "Oddfolk UI Sounds")]
    public sealed class OddfolkUISoundPalette : ScriptableObject
    {
        public AudioClip hover, click, confirm, back, toggleOn, toggleOff, adjust, success, warning, error;
        public AudioClip GetClip(OddfolkUISoundCue cue)
        {
            switch (cue)
            {
                case OddfolkUISoundCue.Hover: return hover;
                case OddfolkUISoundCue.Click: return click;
                case OddfolkUISoundCue.Confirm: return confirm;
                case OddfolkUISoundCue.Back: return back;
                case OddfolkUISoundCue.ToggleOn: return toggleOn;
                case OddfolkUISoundCue.ToggleOff: return toggleOff;
                case OddfolkUISoundCue.Adjust: return adjust;
                case OddfolkUISoundCue.Success: return success;
                case OddfolkUISoundCue.Warning: return warning;
                case OddfolkUISoundCue.Error: return error;
                default: return null;
            }
        }
    }

    /// <summary>Unscaled, per-player rate limit. Buttons and low-priority motion have separate budgets.</summary>
    public sealed class OddfolkUISoundGate
    {
        private double _lastHover = double.NegativeInfinity;
        private double _lastAdjust = double.NegativeInfinity;
        private double _lastAction = double.NegativeInfinity;
        public bool TryAccept(OddfolkUISoundCue cue, double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now)) return false;
            if (cue == OddfolkUISoundCue.Hover)
            {
                if (now - _lastHover < 0.09 || now - _lastAction < 0.12) return false;
                _lastHover = now;
            }
            else if (cue == OddfolkUISoundCue.Adjust)
            {
                if (now - _lastAdjust < 0.09) return false;
                _lastAdjust = now;
            }
            else
            {
                if (now - _lastAction < 0.035) return false;
                _lastAction = now;
            }
            return true;
        }
        public void Reset() => _lastHover = _lastAdjust = _lastAction = double.NegativeInfinity;
    }
}
