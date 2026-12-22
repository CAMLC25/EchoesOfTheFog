using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI.Samples
{
    /// <summary>A real modal controller: blocks its background, contains focus, supports cancel, and returns focus.</summary>
    public sealed class OddfolkAbandonExampleView : IDisposable
    {
        private readonly OddfolkAgentSamplePresenter _presenter;
        private readonly OddfolkComponentScope _scope;
        private readonly VisualElement _frame, _list, _overlay, _dialog;
        private readonly Func<string, string> _text;
        private readonly Func<string, object[], string> _format;
        private readonly Action<bool> _modalChanged;
        private readonly Label _selectedTitle, _selectedBody, _empty, _dialogTitle, _dialogBody, _status, _backgroundStatus;
        private readonly Button _open, _cancel, _confirm;
        private readonly ScrollView _reader;
        private readonly OddfolkSampleReader _readerBehavior;
        private readonly List<Button> _rows = new List<Button>();
        private readonly List<Action> _unbind = new List<Action>();
        private IVisualElementScheduledItem _focusJob, _focusRepair;
        private VisualElement _modalFocus;
        private SampleSnapshot _rendered;
        private bool _redirecting, _disposed;
        public VisualElement Root { get; }
        public bool IsOpen { get; private set; }
        public string ConfirmedQuestId { get; private set; }
        public bool UseLongCopy { get; set; }
        public OddfolkAbandonExampleView(VisualElement parent, VisualElement frame, OddfolkComponentScope scope,
            OddfolkAgentSamplePresenter presenter, Func<string, string> text, Func<string, object[], string> format, Action<bool> modalChanged)
        {
            _frame = frame; _scope = scope; _presenter = presenter; _text = text; _format = format; _modalChanged = modalChanged;
            Root = OddfolkSampleElements.Box(parent, "sample-view");
            var scroll = OddfolkSampleElements.Scroll(Root, "abandon-body");
            var columns = OddfolkSampleElements.Box(scroll.contentContainer, "sample-columns");
            _list = OddfolkSampleElements.Box(columns, "sample-list"); var detail = OddfolkSampleElements.Box(columns, "sample-details");
            var illustration = new Image { name = "abandon-story-illustration", image = Resources.Load<Texture2D>("OddfolkUI/ExpeditionGarden"), scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
            illustration.AddToClassList("sample-illustration"); detail.Add(illustration);
            _selectedTitle = scope.AddText(detail, ""); _selectedTitle.AddToClassList("heading");
            _selectedBody = scope.AddText(detail, ""); _empty = scope.AddText(scroll.contentContainer, "");
            _backgroundStatus = scope.AddText(Root, ""); _backgroundStatus.name = "abandon-background-status";
            _open = scope.AddButton(Root, "", () => OpenConfirmation(presenter.ActiveQuestId), true); _open.name = "abandon-open";
            // Overlay and notice host are siblings of the stable window, never children of its scrolling form.
            _overlay = OddfolkSampleElements.Box(scope.Root, "layer"); _overlay.AddToClassList("modal-layer"); _overlay.AddToClassList("sample-modal-layer");
            _overlay.name = "abandon-modal-overlay";
            _dialog = OddfolkSampleElements.Box(_overlay, "paper-panel"); _dialog.AddToClassList("modal-panel"); _dialog.AddToClassList("sample-modal"); _dialog.name = "abandon-dialog";
            _dialogTitle = scope.AddText(_dialog, ""); _dialogTitle.AddToClassList("heading");
            _reader = OddfolkSampleElements.Scroll(_dialog, "abandon-long-reader"); _reader.focusable = true;
            _dialogBody = scope.AddText(_reader.contentContainer, "");
            _status = scope.AddText(_dialog, ""); _status.name = "abandon-status"; _status.focusable = true;
            var actions = OddfolkSampleElements.Box(_dialog, "sample-actions");
            _cancel = scope.AddButton(actions, "", Cancel); _cancel.name = "abandon-cancel";
            _confirm = scope.AddButton(actions, "", Confirm, true); _confirm.name = "abandon-confirm";
            _readerBehavior = new OddfolkSampleReader(_reader, _dialogBody, _cancel);
            _overlay.style.display = DisplayStyle.None;
            scope.Root.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            scope.Root.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
            scope.Root.RegisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
            scope.Root.RegisterCallback<FocusOutEvent>(OnFocusOut, TrickleDown.TrickleDown);
            scope.Root.RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
            Render();
        }
        public void OpenConfirmation(string questId)
        {
            if (IsOpen || !_presenter.CanAbandon || questId != _presenter.ActiveQuestId) return;
            ConfirmedQuestId = questId; IsOpen = true;
            _frame.SetEnabled(false); _overlay.style.display = DisplayStyle.Flex; _modalChanged(true);
            Render(); _scope.RefreshStructure(); FocusAfterLayout(_cancel);
        }
        /// <summary>Reopen the exact previous target after a visual disable. Never substitute the next quest.</summary>
        public void RestoreConfirmation(string questId)
        {
            var quest = _presenter.Snapshot.Quest(questId);
            if (quest == null || quest.Completed || questId != _presenter.ActiveQuestId) return;
            ConfirmedQuestId = questId; IsOpen = true; _frame.SetEnabled(false); _overlay.style.display = DisplayStyle.Flex;
            _modalChanged(true); Render(); _scope.RefreshStructure(); FocusAfterLayout(_cancel);
        }
        public void Cancel()
        {
            if (!IsOpen) return;
            // Closing the dialog does not assert cancellation or rollback of a request already sent to the adapter.
            CloseDialog(true);
        }
        private void CloseDialog(bool restoreFocus)
        {
            _focusRepair?.Pause(); _focusJob?.Pause(); _modalFocus = null;
            IsOpen = false; ConfirmedQuestId = null; _overlay.style.display = DisplayStyle.None; _frame.SetEnabled(true); _modalChanged(false);
            if (restoreFocus)
            {
                VisualElement target = null;
                foreach (var candidate in new VisualElement[] { _open, _scope.Root.Q<Button>("sample-close"), _rows.Count > 0 ? _rows[0] : null })
                    if (candidate != null && candidate.panel != null && candidate.canGrabFocus && candidate.enabledInHierarchy
                        && candidate.resolvedStyle.display != DisplayStyle.None && candidate.resolvedStyle.visibility == Visibility.Visible) { target = candidate; break; }
                FocusAfterLayout(target);
            }
        }
        private void Confirm()
        {
            if (!IsOpen || !_presenter.CanAbandon || ConfirmedQuestId != _presenter.ActiveQuestId) return;
            _ = _presenter.AbandonAsync(ConfirmedQuestId); _status.Focus();
        }
        public void Render()
        {
            var p = _presenter;
            if (_rendered != p.Snapshot) RebuildRows();
            var selected = p.ActiveQuest;
            foreach (var row in _rows) { var quest = p.Snapshot.Quest((string)row.userData); row.text = _text(quest.TitleKey); row.EnableInClassList("is-selected", quest.Id == p.ActiveQuestId); }
            _list.SetEnabled(p.Pending == null);
            Root.Q<Image>("abandon-story-illustration").style.display = selected?.Id == "garden" ? DisplayStyle.Flex : DisplayStyle.None;
            _selectedTitle.text = selected == null ? "" : _text(selected.TitleKey); _selectedBody.text = selected == null ? "" : _text(selected.DescriptionKey);
            _empty.text = _text("sample.journal.empty.active"); _empty.style.display = selected == null ? DisplayStyle.Flex : DisplayStyle.None;
            _backgroundStatus.text = p.Pending != null ? _text("sample.pending") : p.FeedbackFor(SampleOperation.Abandon) == null ? "" : _text(p.FeedbackFor(SampleOperation.Abandon));
            _backgroundStatus.style.display = string.IsNullOrEmpty(_backgroundStatus.text) ? DisplayStyle.None : DisplayStyle.Flex;
            _open.text = _text("sample.abandon.open"); _open.SetEnabled(p.CanAbandon);
            if (!IsOpen) return;
            var confirmed = p.Snapshot.Quest(ConfirmedQuestId);
            if (confirmed == null || confirmed.Completed) { CloseDialog(true); return; }
            _dialogTitle.text = _text("sample.abandon.title");
            _dialog.EnableInClassList("sample-modal-stress", UseLongCopy);
            _dialogBody.text = _format(UseLongCopy ? "sample.abandon.long.body" : "sample.abandon.body", new object[] { _text(confirmed.TitleKey) }); _readerBehavior.Refresh();
            _cancel.text = _text(p.Pending != null ? "sample.abandon.close.pending" : "sample.cancel");
            _confirm.text = _text(p.FailedFor(SampleOperation.Abandon) ? "sample.retry" : "sample.abandon.confirm"); _confirm.SetEnabled(p.CanAbandon);
            _status.text = p.FeedbackFor(SampleOperation.Abandon) == null ? _text("sample.abandon.before.confirm") : _text(p.FeedbackFor(SampleOperation.Abandon));
            _status.EnableInClassList("sample-error", p.FailedFor(SampleOperation.Abandon));
        }
        private void RebuildRows()
        {
            var focus = _list.panel?.focusController.focusedElement as VisualElement;
            var name = focus != null && _list.Contains(focus) ? focus.name : null;
            foreach (var unbind in _unbind) unbind(); _unbind.Clear(); _rows.Clear(); _list.Clear();
            foreach (var quest in _presenter.Snapshot.Quests)
            {
                if (quest.Completed) continue;
                var row = new Button { name = "abandon-quest-" + quest.Id, userData = quest.Id, enableRichText = false };
                row.AddToClassList("button"); row.AddToClassList("sample-row"); var id = quest.Id; Action click = () => _presenter.SelectActiveQuest(id);
                row.clicked += click; _unbind.Add(() => row.clicked -= click); _rows.Add(row); _list.Add(row);
            }
            _rendered = _presenter.Snapshot; _scope.RefreshStructure();
            if (name != null && !IsOpen) (_list.Q<Button>(name) ?? _open).Focus();
        }
        private bool IsModalTarget(VisualElement target) => target != null && (target == _dialog || _dialog.Contains(target));
        private void OnFocusIn(FocusInEvent evt)
        {
            if (!IsOpen || _redirecting || _disposed) return;
            var target = evt.target as VisualElement;
            if (IsModalTarget(target)) { _modalFocus = target; return; }
            RestoreModalFocus();
        }
        private void OnFocusOut(FocusOutEvent evt)
        {
            if (!IsOpen || _disposed || !IsModalTarget(evt.target as VisualElement) || IsModalTarget(evt.relatedTarget as VisualElement)) return;
            // Unity Focus() on an ineligible/disabled element clears focus, producing no FocusIn.
            // Repair after that transition has committed. A transient null is allowed in this
            // programmatic edge case; ordinary Tab/navigation is contained synchronously below.
            _focusRepair?.Pause();
            _focusRepair = _scope.Root.schedule.Execute(() =>
            {
                if (!IsOpen || _disposed || _scope.Root.panel == null) return;
                if (!IsModalTarget(_scope.Root.panel.focusController.focusedElement as VisualElement)) RestoreModalFocus();
            });
        }
        private void RestoreModalFocus()
        {
            var target = IsModalTarget(_modalFocus) && _modalFocus.canGrabFocus ? _modalFocus : _cancel;
            if (!target.canGrabFocus || target.panel == null) return;
            _redirecting = true; try { target.Focus(); } finally { _redirecting = false; }
        }
        private void ConsumeModalInput(EventBase evt)
        {
            evt.StopImmediatePropagation();
            // Equivalent focus suppression to the obsolete PreventDefault API, without a double step.
            _scope.Root.panel?.focusController?.IgnoreEvent(evt);
        }
        private void OnKeyDown(KeyDownEvent evt)
        {
            if (!IsOpen) return;
            if (evt.keyCode == KeyCode.Escape) { ConsumeModalInput(evt); Cancel(); return; }
            if (evt.keyCode != KeyCode.Tab) return;
            ConsumeModalInput(evt); MoveFocus(evt.shiftKey);
        }
        private void OnNavigationMove(NavigationMoveEvent evt)
        {
            if (!IsOpen || (evt.direction != NavigationMoveEvent.Direction.Next && evt.direction != NavigationMoveEvent.Direction.Previous)) return;
            ConsumeModalInput(evt); MoveFocus(evt.direction == NavigationMoveEvent.Direction.Previous);
        }
        private void MoveFocus(bool backwards)
        {
            var order = new List<VisualElement>();
            foreach (var candidate in new VisualElement[] { _reader, _cancel, _confirm })
                if (candidate.canGrabFocus && candidate.enabledInHierarchy && candidate.resolvedStyle.display != DisplayStyle.None
                    && candidate.resolvedStyle.visibility == Visibility.Visible) order.Add(candidate);
            if (order.Count == 0) return;
            var focused = _dialog.panel?.focusController.focusedElement as VisualElement;
            var i = order.FindIndex(candidate => candidate == focused || (focused != null && candidate.Contains(focused)));
            if (i < 0) i = backwards ? 0 : -1;
            i = (i + (backwards ? -1 : 1) + order.Count) % order.Count;
            order[i].Focus();
        }
        private void OnNavigationCancel(NavigationCancelEvent evt)
        { if (!IsOpen) return; ConsumeModalInput(evt); Cancel(); }
        private void FocusAfterLayout(VisualElement target)
        { _focusJob?.Pause(); _focusJob = _scope.Root.schedule.Execute(() => { if (target != null && target.panel != null && target.enabledInHierarchy) target.Focus(); }); }
        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            _focusJob?.Pause(); _focusRepair?.Pause(); _readerBehavior.Dispose(); foreach (var unbind in _unbind) unbind(); _unbind.Clear();
            _scope.Root.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _scope.Root.UnregisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
            _scope.Root.UnregisterCallback<FocusInEvent>(OnFocusIn, TrickleDown.TrickleDown);
            _scope.Root.UnregisterCallback<FocusOutEvent>(OnFocusOut, TrickleDown.TrickleDown);
            _scope.Root.UnregisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
            if (IsOpen) CloseDialog(false); _overlay.RemoveFromHierarchy(); Root.RemoveFromHierarchy();
        }
    }
}
