using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI.Samples
{
    internal static class OddfolkSampleElements
    {
        public static VisualElement Box(VisualElement parent, string className)
        { var result = new VisualElement(); result.AddToClassList(className); parent.Add(result); return result; }
        public static ScrollView Scroll(VisualElement parent, string name)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = name };
            scroll.AddToClassList("settings-scroll"); scroll.AddToClassList("sample-scroll");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            parent.Add(scroll); return scroll;
        }
    }

    /// <summary>Standalone notice presenter using the kit's existing state, classes and top-right placement.</summary>
    internal sealed class OddfolkSampleNotices : IDisposable
    {
        private readonly OddfolkNoticeState _state;
        private readonly Func<string, string> _text;
        private readonly Func<OddfolkLocale> _locale;
        private readonly OddfolkSampleReader _reader;
        private readonly VisualElement _host, _card;
        private readonly Label _title, _message;
        private readonly Button _dismiss;
        private readonly VisualElement _focusReturn;
        public OddfolkSampleNotices(OddfolkComponentScope scope, OddfolkNoticeState state, Func<string, string> text, Func<OddfolkLocale> locale, VisualElement focusReturn)
        {
            _state = state; _text = text; _locale = locale; _focusReturn = focusReturn;
            _host = OddfolkSampleElements.Box(scope.Root, "notice-default-host"); _host.name = "sample-notice-host"; _host.pickingMode = PickingMode.Ignore;
            _card = OddfolkSampleElements.Box(_host, "notice-card");
            var icon = OddfolkSampleElements.Box(_card, "ui-icon"); icon.AddToClassList("notice-icon"); icon.pickingMode = PickingMode.Ignore;
            var content = OddfolkSampleElements.Box(_card, "notice-content");
            _title = scope.AddText(content, ""); _title.RemoveFromClassList("component-copy"); _title.AddToClassList("notice-title");
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("notice-message-scroll");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden; content.Add(scroll);
            var wrap = OddfolkSampleElements.Box(scroll.contentContainer, "notice-message-wrap");
            _message = scope.AddText(wrap, ""); _message.RemoveFromClassList("component-copy"); _message.AddToClassList("notice-message");
            _dismiss = scope.AddButton(_card, "", Dismiss); _dismiss.name = "sample-notice-dismiss";
            _dismiss.AddToClassList("compact"); _dismiss.AddToClassList("quiet-action");
            _reader = new OddfolkSampleReader(scroll, _message, _dismiss);
            _card.RegisterCallback<FocusInEvent>(OnFocusIn); _card.RegisterCallback<FocusOutEvent>(OnFocusOut);
            Render();
        }
        private void OnFocusIn(FocusInEvent evt) => _state.SetExpiryPaused(true, Time.unscaledTimeAsDouble);
        private void OnFocusOut(FocusOutEvent evt)
        { var next = evt.relatedTarget as VisualElement; if (next == null || !_card.Contains(next)) _state.SetExpiryPaused(false, Time.unscaledTimeAsDouble); }
        private void Dismiss() { _state.Dismiss(); Render(); if (_focusReturn != null && _focusReturn.panel != null && _focusReturn.enabledInHierarchy && _focusReturn.canGrabFocus
                && _focusReturn.resolvedStyle.display != DisplayStyle.None && _focusReturn.resolvedStyle.visibility == Visibility.Visible) _focusReturn.Focus(); }
        public void Render()
        {
            var notice = _state.Current;
            _host.style.display = notice == null || _state.IsDeferred ? DisplayStyle.None : DisplayStyle.Flex;
            if (notice == null) return;
            _card.EnableInClassList("notice-success", notice.Kind == OddfolkNoticeKind.Success);
            _card.EnableInClassList("notice-error", notice.Kind == OddfolkNoticeKind.Error);
            _card.EnableInClassList("notice-warning", notice.Kind == OddfolkNoticeKind.Warning);
            _card.EnableInClassList("notice-info", notice.Kind == OddfolkNoticeKind.Info);
            _title.text = _text(notice.Kind == OddfolkNoticeKind.Error ? "sample.notice.error" : "sample.notice.success");
            _message.text = notice.ResolveMessage(_locale()); _dismiss.text = _text("sample.dismiss"); _reader.Refresh();
        }
        public void Dispose()
        { _reader.Dispose(); _card.UnregisterCallback<FocusInEvent>(OnFocusIn); _card.UnregisterCallback<FocusOutEvent>(OnFocusOut); _state.SetExpiryPaused(false, Time.unscaledTimeAsDouble); _host.RemoveFromHierarchy(); }
    }
}
