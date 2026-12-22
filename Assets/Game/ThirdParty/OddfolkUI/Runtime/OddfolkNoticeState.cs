using System;

namespace OddfolkUI
{
    public enum OddfolkNoticeKind { Success = 0, Warning = 1, Error = 2, Info = 3 }

    /// <summary>Caller-localized content. An action always requires a visible label.</summary>
    public sealed class OddfolkNotice
    {
        public string Id { get; }
        public OddfolkNoticeKind Kind { get; }
        public string Message { get; }
        public string ActionLabel { get; }
        public string MessageKey { get; }
        public string ActionKey { get; }
        public string ResolveMessage(OddfolkLocale locale) => MessageKey == null ? Message : OddfolkLocalization.Get(MessageKey, locale);
        public string ResolveActionLabel(OddfolkLocale locale) => ActionKey == null ? ActionLabel : OddfolkLocalization.Get(ActionKey, locale);
        public bool IsSample { get; }
        public bool HasAction => Action != null;
        public bool IsPersistent => Kind == OddfolkNoticeKind.Warning || Kind == OddfolkNoticeKind.Error || HasAction;
        public int Priority => IsSample ? 0 : Kind == OddfolkNoticeKind.Error ? 3 : Kind == OddfolkNoticeKind.Warning ? 2 : 1;
        public double Duration { get; }
        internal Action Action { get; }

        public OddfolkNotice(string id, OddfolkNoticeKind kind, string message,
            string actionLabel = null, Action action = null, float seconds = 3f, bool isSample = false)
            : this(id, kind, message, actionLabel, action, seconds, isSample, null, null) { }

        /// <summary>Catalog-backed notice that re-renders with preview/rollback without resetting its lifetime.</summary>
        public static OddfolkNotice Localized(string id, OddfolkNoticeKind kind, string messageKey, OddfolkLocale locale,
            string actionKey = null, Action action = null, float seconds = 3f, bool isSample = false) =>
            new OddfolkNotice(id, kind, OddfolkLocalization.Get(messageKey, locale),
                actionKey == null ? null : OddfolkLocalization.Get(actionKey, locale), action, seconds, isSample, messageKey, actionKey);

        private OddfolkNotice(string id, OddfolkNoticeKind kind, string message, string actionLabel, Action action,
            float seconds, bool isSample, string messageKey, string actionKey)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A stable notice ID is required.", nameof(id));
            if (!Enum.IsDefined(typeof(OddfolkNoticeKind), kind)) throw new ArgumentOutOfRangeException(nameof(kind));
            if (string.IsNullOrWhiteSpace(message)) throw new ArgumentException("Visible notice text is required.", nameof(message));
            if ((action != null) != !string.IsNullOrWhiteSpace(actionLabel))
                throw new ArgumentException("Supply both an action and its explicit localized label, or neither.");
            Id = id; Kind = kind; Message = message; ActionLabel = actionLabel; Action = action; IsSample = isSample;
            MessageKey = messageKey; ActionKey = actionKey;
            Duration = float.IsNaN(seconds) || float.IsInfinity(seconds) ? 3 : Math.Max(0.5, seconds);
        }
    }

    /// <summary>One active notice, no queue, no engine or clock dependency. Times must be finite unscaled seconds.</summary>
    public sealed class OddfolkNoticeState
    {
        public OddfolkNotice Current { get; private set; }
        public long Version { get; private set; }
        public bool IsDeferred { get; private set; }
        public bool IsExpiryPaused => IsDeferred || _focusPaused;
        private bool _focusPaused;
        private double _expiresAt, _pausedAt;
        private long _invokingVersion = -1;

        public bool Show(OddfolkNotice notice, double now)
        {
            if (notice == null) throw new ArgumentNullException(nameof(notice));
            ValidateTime(now);
            if (Current != null && ((notice.IsSample && !Current.IsSample)
                || notice.Priority < Current.Priority
                || (!Current.IsSample && Current.IsPersistent && !notice.IsPersistent))) return false;
            Current = notice;
            Version++;
            _expiresAt = now + notice.Duration;
            if (IsExpiryPaused) _pausedAt = now;
            return true;
        }

        public bool Dismiss(string id = null)
        {
            if (Current == null || (id != null && Current.Id != id)) return false;
            Current = null;
            _expiresAt = 0;
            _focusPaused = false;
            Version++;
            return true;
        }

        public bool DismissVersion(long version) => version == Version && Dismiss();

        public bool TryInvokeAction(long version)
        {
            if (Current == null || IsDeferred || version != Version || _invokingVersion == version || !Current.HasAction) return false;
            var action = Current.Action;
            _invokingVersion = version;
            try { action(); }
            finally { _invokingVersion = -1; }
            return true;
        }

        public bool Tick(double now)
        {
            ValidateTime(now);
            return Current != null && !Current.IsPersistent && !IsExpiryPaused && now >= _expiresAt && Dismiss();
        }

        public void SetDeferred(bool deferred, double now) => SetPauseState(deferred, _focusPaused, now);

        /// <summary>Keep a focused Dismiss reachable. Unlike modal deferral, focus does not disable actions.</summary>
        public void SetExpiryPaused(bool focused, double now) => SetPauseState(IsDeferred, focused, now);

        private void SetPauseState(bool deferred, bool focused, double now)
        {
            ValidateTime(now);
            var wasPaused = IsExpiryPaused;
            IsDeferred = deferred;
            _focusPaused = focused;
            if (!wasPaused && IsExpiryPaused) _pausedAt = now;
            else if (wasPaused && !IsExpiryPaused && Current != null) _expiresAt += Math.Max(0, now - _pausedAt);
        }

        public void Reset()
        {
            Current = null;
            IsDeferred = false;
            _focusPaused = false;
            _expiresAt = _pausedAt = 0;
            _invokingVersion = -1;
            Version++;
        }

        private static void ValidateTime(double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now)) throw new ArgumentOutOfRangeException(nameof(now));
        }
    }
}
