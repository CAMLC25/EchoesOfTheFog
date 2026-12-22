using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>Demo host for inventory, map and dialogue. Progress and preview preferences live in this host's memory.</summary>
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class OddfolkExpeditionDemo : MonoBehaviour
    {
        [SerializeField] private OddfolkAppearanceProfile appearanceProfile;
        [SerializeField] private OddfolkLocale locale = OddfolkLocale.English;
        private OddfolkExpeditionView _view;
        private OddfolkExpeditionStore _store;
        private VisualElement _host;
        private Button _reopen;
        private OddfolkComponentScope _reopenScope;
        private OddfolkSettings _appearance;
        private bool _hasAppearance;
        private OddfolkExpeditionPanel _panel = OddfolkExpeditionPanel.Dialogue;
        private OddfolkDialoguePresentation _presentation = OddfolkDialoguePresentation.Portrait;
        private IVisualElementScheduledItem _pendingFocus;
        private void OnEnable()
        {
            _host = GetComponent<UIDocument>().rootVisualElement;
            if (_store == null) _store = new OddfolkExpeditionStore();
            Open();
        }
        private void Open()
        {
            if (_view != null) return;
            CancelPendingFocus();
            DisposeReopen();
            if (!_hasAppearance)
            {
                _appearance = OddfolkSettings.Defaults;
                _appearance.locale = locale;
                _hasAppearance = true;
            }
            _view = OddfolkExpeditionView.Mount(_host, _store, _appearance);
            _view.ApplyDesignProfile(appearanceProfile);
            _view.SetDialoguePresentation(_presentation);
            _view.ShowPanel(_panel);
            _view.CloseRequested += Close;
            GetComponent<OddfolkUISounds>()?.RefreshControls();
            var view = _view;
            FocusLater(() => { if (_view == view && !view.IsDisposed) view.FocusCurrentPanel(); });
        }
        private void Close()
        {
            if (_view == null) return;
            CancelPendingFocus();
            DisposeView();
            // Keep the same owned theme/font root while the preview is closed.
            _reopenScope = new OddfolkComponentScope(_host, _appearance, appearanceProfile);
            _reopenScope.Root.EnableInClassList("locale-russian", _appearance.locale == OddfolkLocale.Russian);
            var panel = _reopenScope.AddPanel(OddfolkLocalization.Get("preview.closed", _appearance.locale));
            _reopenScope.AddText(panel, OddfolkLocalization.Get("preview.continue", _appearance.locale));
            _reopen = _reopenScope.AddButton(panel, OddfolkLocalization.Get("preview.open", _appearance.locale), Open, primary: true);
            _reopen.name = "reopenExpedition";
            GetComponent<OddfolkUISounds>()?.RefreshControls();
            var reopen = _reopen;
            FocusLater(() => { if (_reopen == reopen && reopen.canGrabFocus) reopen.Focus(); });
        }
        private void DisposeView()
        {
            if (_view == null) return;
            _appearance = _view.Appearance;
            _panel = _view.Panel;
            _presentation = _view.DialoguePresentation;
            _view.CloseRequested -= Close;
            _view.Dispose();
            _view = null;
        }
        private void DisposeReopen()
        {
            _reopenScope?.Dispose();
            _reopenScope = null;
            _reopen = null;
        }
        private void FocusLater(Action focus)
        {
            CancelPendingFocus();
            var host = _host;
            _pendingFocus = host.schedule.Execute(() =>
            {
                _pendingFocus = null;
                if (isActiveAndEnabled && _host == host && host.panel != null) focus();
            });
        }
        private void CancelPendingFocus()
        {
            _pendingFocus?.Pause();
            _pendingFocus = null;
        }
        private void OnDisable()
        {
            CancelPendingFocus();
            DisposeView();
            DisposeReopen();
            _host = null;
        }
    }
}
