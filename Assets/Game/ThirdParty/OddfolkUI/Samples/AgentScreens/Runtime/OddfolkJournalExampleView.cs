using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI.Samples
{
    /// <summary>Completed journal trial: all game state is supplied by Presenter.Snapshot.</summary>
    public sealed class OddfolkJournalExampleView : IDisposable
    {
        private readonly OddfolkAgentSamplePresenter _presenter;
        private readonly OddfolkComponentScope _scope;
        private readonly Func<string, string> _text;
        private readonly List<Button> _rows = new List<Button>();
        private readonly List<Action> _unbind = new List<Action>();
        private readonly VisualElement _list, _details;
        private readonly Label _title, _description, _objective, _empty, _feedback;
        private readonly Button _active, _completed, _track;
        private SampleSnapshot _rendered;
        private bool _renderedTab, _pendingFocus, _pendingFocusMoved;
        public VisualElement Root { get; }
        public OddfolkJournalExampleView(VisualElement parent, OddfolkComponentScope scope, OddfolkAgentSamplePresenter presenter, Func<string, string> text)
        {
            _scope = scope; _presenter = presenter; _text = text;
            Root = OddfolkSampleElements.Box(parent, "sample-view");
            var tabs = OddfolkSampleElements.Box(Root, "sample-actions");
            _active = scope.AddButton(tabs, "", () => presenter.SelectTab(false)); _active.name = "journal-active";
            _completed = scope.AddButton(tabs, "", () => presenter.SelectTab(true)); _completed.name = "journal-completed";
            var body = OddfolkSampleElements.Scroll(Root, "journal-body");
            var columns = OddfolkSampleElements.Box(body.contentContainer, "sample-columns");
            _list = OddfolkSampleElements.Box(columns, "sample-list");
            _details = OddfolkSampleElements.Box(columns, "sample-details");
            var illustration = new Image { image = Resources.Load<Texture2D>("OddfolkUI/ExpeditionGarden"), scaleMode = ScaleMode.ScaleAndCrop };
            illustration.AddToClassList("sample-illustration"); illustration.pickingMode = PickingMode.Ignore; _details.Add(illustration);
            _title = scope.AddText(_details, ""); _title.AddToClassList("heading"); _title.name = "journal-detail-title";
            _description = scope.AddText(_details, "");
            _objective = scope.AddText(_details, ""); _objective.name = "journal-objective"; _objective.AddToClassList("sample-objective");
            _empty = scope.AddText(body.contentContainer, ""); _empty.name = "journal-empty";
            var footer = OddfolkSampleElements.Box(Root, "sample-footer");
            _feedback = scope.AddText(footer, ""); _feedback.name = "journal-feedback"; _feedback.focusable = true;
            _track = scope.AddButton(footer, "", () => { if (!presenter.CanTrack) return; _pendingFocusMoved = false; _pendingFocus = _track.panel?.focusController.focusedElement == _track; _ = presenter.TrackAsync(); }, true);
            _track.name = "journal-track";
            Render();
        }
        public void Render()
        {
            var p = _presenter;
            if (_rendered != p.Snapshot || _renderedTab != p.CompletedTab) RebuildRows();
            int active = 0, completed = 0;
            foreach (var q in p.Snapshot.Quests) { if (q.Completed) completed++; else active++; }
            _active.text = _text("sample.journal.active") + " (" + active + ")";
            _completed.text = _text("sample.journal.completed") + " (" + completed + ")";
            _active.EnableInClassList("selected-tab", !p.CompletedTab); _completed.EnableInClassList("selected-tab", p.CompletedTab);
            _active.SetEnabled(p.Pending == null); _completed.SetEnabled(p.Pending == null); _list.SetEnabled(p.Pending == null);
            foreach (var row in _rows)
            {
                var q = p.Snapshot.Quest((string)row.userData);
                row.text = _text(q.TitleKey) + (q.Id == p.Snapshot.TrackedQuestId ? " · " + _text("sample.journal.tracked") : "");
                row.EnableInClassList("is-selected", q.Id == p.SelectedQuestId);
            }
            var selected = p.SelectedQuest;
            _details.style.display = selected == null ? DisplayStyle.None : DisplayStyle.Flex;
            _empty.style.display = selected == null ? DisplayStyle.Flex : DisplayStyle.None;
            _empty.text = _text(p.CompletedTab ? "sample.journal.empty.completed" : "sample.journal.empty.active");
            if (selected != null) { _title.text = _text(selected.TitleKey); _description.text = _text(selected.DescriptionKey); _objective.text = _text(selected.ObjectiveKey); }
            _track.text = _text(p.FailedFor(SampleOperation.Track) ? "sample.retry" : selected != null && selected.Id == p.Snapshot.TrackedQuestId ? "sample.journal.tracked" : "sample.journal.track");
            _track.SetEnabled(p.CanTrack);
            _track.style.display = selected != null && !selected.Completed ? DisplayStyle.Flex : DisplayStyle.None;
            _feedback.text = p.FeedbackFor(SampleOperation.Track) == null ? "" : _text(p.FeedbackFor(SampleOperation.Track));
            _feedback.EnableInClassList("sample-error", p.FailedFor(SampleOperation.Track));
            if (_pendingFocus && p.Pending != null)
            {
                // Move once on entry, never on a locale/theme refresh after the user moves away.
                if (!_pendingFocusMoved) { _pendingFocusMoved = true; _feedback.Focus(); }
            }
            else if (_pendingFocus)
            {
                if (_feedback.panel?.focusController.focusedElement == _feedback) (_track.enabledInHierarchy ? (VisualElement)_track : _active).Focus();
                _pendingFocus = _pendingFocusMoved = false;
            }
        }
        private void RebuildRows()
        {
            var focus = _list.panel?.focusController.focusedElement as VisualElement;
            var oldName = focus != null && _list.Contains(focus) ? focus.name : null;
            foreach (var unbind in _unbind) unbind(); _unbind.Clear(); _rows.Clear(); _list.Clear();
            foreach (var quest in _presenter.Snapshot.Quests)
            {
                if (quest.Completed != _presenter.CompletedTab) continue;
                var row = new Button { name = "journal-quest-" + quest.Id, userData = quest.Id, enableRichText = false };
                row.AddToClassList("button"); row.AddToClassList("sample-row");
                var id = quest.Id; Action click = () => _presenter.SelectQuest(id); row.clicked += click;
                _unbind.Add(() => row.clicked -= click); _list.Add(row); _rows.Add(row);
            }
            _rendered = _presenter.Snapshot; _renderedTab = _presenter.CompletedTab; _scope.RefreshStructure();
            if (oldName != null) (_list.Q<Button>(oldName) ?? _active).Focus();
        }
        public void Dispose() { foreach (var unbind in _unbind) unbind(); _unbind.Clear(); Root.RemoveFromHierarchy(); }
    }
}
