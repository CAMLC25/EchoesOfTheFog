using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    /// <summary>
    /// Small, standalone native-control factory. Owns only its Root, paint layers and registered callbacks.
    /// Dispose in the host's OnDisable; do not nest it under a controller-owned Oddfolk root.
    /// </summary>
    public sealed class OddfolkComponentScope : IDisposable
    {
        private static readonly ConditionalWeakTable<VisualElement, OddfolkComponentScope> ComponentScopes
            = new ConditionalWeakTable<VisualElement, OddfolkComponentScope>();
        public VisualElement Root { get; }
        public VisualElement Content { get; }
        public bool IsDisposed { get; private set; }
        private readonly List<Action> _unbind = new List<Action>();
        private OddfolkControlStyling _styling;
        private readonly StyleSheet _common, _components;
        private VisualElement _panelRoot, _openPopup;
        private readonly ScrollView _scroll;
        private IVisualElementScheduledItem _focusedFieldVisibility, _popupRefresh;
        private DropdownField _pendingPopupField;
        private readonly List<Action> _popupRefreshUnbind = new List<Action>();
        private int _popupRefreshGeneration;
        private OddfolkSettings _appearance;
        private OddfolkAppearanceProfile _designProfile;

        public OddfolkComponentScope(VisualElement host, OddfolkSettings appearance) : this(host, appearance, null) { }
        public OddfolkComponentScope(VisualElement host, OddfolkSettings appearance, OddfolkAppearanceProfile profile)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            _common = Resources.Load<StyleSheet>("OddfolkUI/Oddfolk");
            _components = Resources.Load<StyleSheet>("OddfolkUI/OddfolkComponents");
            if (_common == null || _components == null)
                throw new InvalidOperationException("Keep Oddfolk.uss and OddfolkComponents.uss under Resources/OddfolkUI.");
            Root = new VisualElement { name = "oddComponents" };
            ComponentScopes.Add(Root, this);
            Root.AddToClassList("odd-root");
            Root.AddToClassList("component-root");
            Root.styleSheets.Add(_common);
            Root.styleSheets.Add(_components);
            _designProfile = profile;
            _designProfile?.ApplyTo(Root);
            _scroll = new ScrollView(ScrollViewMode.Vertical);
            _scroll.AddToClassList("settings-scroll");
            _scroll.AddToClassList("component-scroll");
            Root.Add(_scroll);
            Content = _scroll.contentContainer;
            _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(OnViewportGeometry);
            ApplyAppearance(appearance);
            Root.RegisterCallback<AttachToPanelEvent>(OnAttach);
            Root.RegisterCallback<DetachFromPanelEvent>(OnDetach);
            host.Add(Root);
        }

        /// <summary>Swaps designer assets without changing player preferences or audio.</summary>
        public void ApplyDesignProfile(OddfolkAppearanceProfile profile)
        {
            ThrowIfDisposed();
            _designProfile?.RemoveFrom(Root);
            if (_openPopup != null) _designProfile?.RemoveFrom(_openPopup);
            _designProfile = profile;
            _designProfile?.ApplyTo(Root);
            if (_openPopup != null) _designProfile?.ApplyTo(_openPopup);
            _styling?.Refresh();
        }

        /// <summary>Changes visual preferences only. Does not read or write PlayerPrefs, audio or game state.</summary>
        public void ApplyAppearance(OddfolkSettings appearance)
        {
            ThrowIfDisposed();
            _appearance = appearance.Normalized();
            ApplyAppearanceClasses(Root);
            if (_openPopup != null && _openPopup.panel != null) ApplyAppearanceClasses(_openPopup);
            _styling?.Refresh();
        }
        private void ApplyAppearanceClasses(VisualElement element)
        {
            foreach (OddfolkSkin skin in Enum.GetValues(typeof(OddfolkSkin)))
                element.EnableInClassList(OddfolkSkins.ClassName(skin), _appearance.skin == skin);
            element.EnableInClassList("high-contrast", _appearance.highContrast);
            element.EnableInClassList("reduced-motion", _appearance.reducedMotion);
            element.EnableInClassList("text-large", _appearance.textSize == 1);
            element.EnableInClassList("text-largest", _appearance.textSize == 2);
            _designProfile?.RefreshScope(element);
        }

        public VisualElement AddPanel(string heading)
        {
            ThrowIfDisposed();
            var panel = new VisualElement();
            panel.AddToClassList("paper-panel");
            panel.AddToClassList("component-panel");
            Content.Add(panel);
            var title = new Label(heading) { enableRichText = false };
            title.AddToClassList("heading");
            panel.Add(title);
            RefreshStructure();
            return panel;
        }
        public Label AddText(VisualElement parent, string text)
        {
            CheckParent(parent);
            var label = new Label(text) { enableRichText = false };
            label.AddToClassList("component-copy");
            parent.Add(label);
            return label;
        }
        public Button AddButton(VisualElement parent, string text, Action clicked = null, bool primary = false)
        {
            CheckParent(parent);
            var button = new Button { text = text, enableRichText = false };
            button.AddToClassList("button");
            button.EnableInClassList("primary", primary);
            if (clicked != null)
            {
                button.clicked += clicked;
                _unbind.Add(() => button.clicked -= clicked);
            }
            parent.Add(button);
            RefreshStructure();
            return button;
        }
        public Toggle AddToggle(VisualElement parent, string label, bool value, Action<bool> changed = null)
        {
            CheckParent(parent);
            var toggle = new Toggle(label);
            toggle.AddToClassList("toggle");
            toggle.SetValueWithoutNotify(value);
            Bind(toggle, changed);
            parent.Add(toggle);
            RefreshStructure();
            return toggle;
        }
        /// <summary>A native Toggle with the shared checkbox face and leading control layout.</summary>
        public Toggle AddCheckbox(VisualElement parent, string label, bool value, Action<bool> changed = null)
        {
            var toggle = AddToggle(parent, label, value, changed);
            toggle.AddToClassList("checkbox");
            return toggle;
        }
        public Slider AddSlider(VisualElement parent, string label, float low, float high, float value, Action<float> changed = null)
        {
            CheckParent(parent);
            CheckRange(low, high, value);
            var slider = new Slider(label, low, high);
            slider.AddToClassList("slider");
            slider.showInputField = true;
            ConfigureRangeReadout(slider, slider.Q<TextField>());
            slider.SetValueWithoutNotify(Mathf.Clamp(value, low, high));
            Bind(slider, changed);
            parent.Add(slider);
            RefreshStructure();
            return slider;
        }
        public SliderInt AddSliderInt(VisualElement parent, string label, int low, int high, int value, Action<int> changed = null)
        {
            CheckParent(parent);
            if (high <= low) throw new ArgumentOutOfRangeException(nameof(high), "Use an increasing range.");
            var slider = new SliderInt(label, low, high);
            slider.AddToClassList("slider");
            slider.showInputField = true;
            ConfigureRangeReadout(slider, slider.Q<TextField>());
            slider.SetValueWithoutNotify(Mathf.Clamp(value, low, high));
            Bind(slider, changed);
            parent.Add(slider);
            RefreshStructure();
            return slider;
        }
        /// <summary>The caller supplies localized visible text separately and updates title with the value.</summary>
        public ProgressBar AddProgress(VisualElement parent, float maximum, float value)
        {
            CheckParent(parent);
            CheckRange(0f, maximum, value);
            var progress = new ProgressBar { lowValue = 0f, highValue = maximum, value = Mathf.Clamp(value, 0f, maximum) };
            progress.AddToClassList("progress");
            parent.Add(progress);
            RefreshStructure();
            return progress;
        }
        /// <summary>Native single-line input. maxLength counts UTF-16 code units, like Unity's TextField.</summary>
        public TextField AddTextField(VisualElement parent, string label, string value, int maxLength = 32, Action<string> changed = null)
        {
            CheckParent(parent);
            if (maxLength < 1) throw new ArgumentOutOfRangeException(nameof(maxLength));
            var field = new TextField(label) { maxLength = maxLength, multiline = false };
            field.AddToClassList("component-text-field");
            field.SetValueWithoutNotify(value ?? string.Empty);
            BindFieldFocus(field);
            Bind(field, changed);
            parent.Add(field);
            return field;
        }
        /// <summary>Native dropdown. Labels must be distinct, nonempty menu items, not separator paths.</summary>
        public DropdownField AddDropdown(VisualElement parent, string label, IEnumerable<string> choices, int value, Action<string> changed = null)
        {
            CheckParent(parent);
            if (choices == null) throw new ArgumentNullException(nameof(choices));
            var options = new List<string>(choices);
            var unique = new HashSet<string>(StringComparer.Ordinal);
            if (options.Count == 0) throw new ArgumentException("At least one choice is required.", nameof(choices));
            foreach (var option in options)
                if (string.IsNullOrWhiteSpace(option) || option.EndsWith("/", StringComparison.Ordinal) || !unique.Add(option))
                    throw new ArgumentException("Dropdown labels must be distinct, nonempty menu items, not separators.", nameof(choices));
            if (value < 0 || value >= options.Count) throw new ArgumentOutOfRangeException(nameof(value));
            var field = new DropdownField(label, options, value);
            field.AddToClassList("component-dropdown");
            BindFieldFocus(field);
            Bind(field, changed);
            parent.Add(field);
            return field;
        }
        /// <summary>Refreshes localized options without a value callback. An open native menu is cancelled
        /// and rebuilt on the next UI update, so its callbacks cannot retain obsolete translated values.</summary>
        public void SetDropdownOptionsWithoutNotify(DropdownField field, IEnumerable<string> choices, int value)
        {
            CheckParent(field);
            if (choices == null) throw new ArgumentNullException(nameof(choices));
            var options = new List<string>(choices);
            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (var option in options)
                if (string.IsNullOrWhiteSpace(option) || option.EndsWith("/", StringComparison.Ordinal) || !unique.Add(option))
                    throw new ArgumentException("Dropdown labels must be distinct, nonempty menu items, not separators.", nameof(choices));
            if (value < 0 || value >= options.Count) throw new ArgumentOutOfRangeException(nameof(value));
            bool changed = options.Count != field.choices.Count;
            for (int i = 0; !changed && i < options.Count; i++) changed = options[i] != field.choices[i];
            VisualElement cancelledPopup = null;
            var menu = changed ? FindOpenDropdown(field, out cancelledPopup) : null;
            // A second localization replaces the pending request even when the native menu
            // is already closed. It must never replay a captured menu or selection callback.
            var reopen = menu != null || _pendingPopupField == field;
            if (reopen) CancelPendingPopupRefresh();
            if (menu != null)
            {
                // Let Unity release its menu, callbacks, active state and owner focus normally.
                using (var cancel = NavigationCancelEvent.GetPooled())
                { cancel.target = menu.contentContainer; menu.contentContainer.SendEvent(cancel); }
            }
            if (changed) field.choices = options;
            field.SetValueWithoutNotify(options[value]);
            if (!reopen) return;
            var expectedPanel = field.panel;
            var generation = _popupRefreshGeneration;
            _pendingPopupField = field;
            EventCallback<DetachFromPanelEvent> detach = evt =>
            { if (evt.target == field) CancelPendingPopupRefresh(); };
            field.RegisterCallback(detach);
            _popupRefreshUnbind.Add(() => field.UnregisterCallback(detach));
            // Foldout.value changes before computed visibility/layout. Observe semantic collapse,
            // including ancestors outside Root, so collapse/re-expand cannot revive an old request.
            for (var ancestor = field.parent; ancestor != null; ancestor = ancestor.parent)
            {
                if (!(ancestor is Foldout disclosure)) continue;
                EventCallback<ChangeEvent<bool>> collapse = evt =>
                {
                    if (evt.target == disclosure && !evt.newValue) CancelPendingPopupRefresh();
                };
                disclosure.RegisterValueChangedCallback(collapse);
                _popupRefreshUnbind.Add(() => disclosure.UnregisterValueChangedCallback(collapse));
            }
            _popupRefresh = Root.schedule.Execute(() =>
            {
                if (generation != _popupRefreshGeneration) return;
                CancelPendingPopupRefresh();
                var focused = expectedPanel?.focusController.focusedElement as VisualElement;
                if (IsDisposed || expectedPanel == null || field.panel != expectedPanel || Root.panel != expectedPanel
                    || !OwnsElement(field) || !field.enabledInHierarchy || !field.canGrabFocus
                    || !IsVisibleInHierarchy(field) || !OwnsFocus(field, focused)
                    || (cancelledPopup != null && cancelledPopup.panel != null)) return;
                using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = field; field.SendEvent(submit); }
            });
        }
        private GenericDropdownMenu FindOpenDropdown(DropdownField field, out VisualElement popup)
        {
            popup = null;
            if (field.panel == null || Root.panel != field.panel || !OwnsElement(field)) return null;
            GenericDropdownMenu found = null;
            VisualElement foundPopup = null;
            Action<VisualElement> inspect = element =>
            {
                if (found != null) return;
                if (element.userData is GenericDropdownMenu candidate && candidate.targetElement == field
                    && candidate.contentContainer == element)
                {
                    var container = element;
                    while (container != null && !container.ClassListContains(GenericDropdownMenu.ussClassName)) container = container.parent;
                    if (container == null || container.panel != field.panel) return;
                    found = candidate;
                    foundPopup = container;
                }
            };
            if (_openPopup != null && _openPopup.panel == field.panel)
                _openPopup.Query<VisualElement>().ForEach(inspect);
            // DropDown mounts the menu synchronously but schedules content focus. Localization
            // can run before OnPanelFocusIn has cached/styled it, so inspect the exact native owner.
            if (found == null) field.panel.visualTree.Query<VisualElement>().ForEach(inspect);
            popup = foundPopup;
            return found;
        }
        private void CancelPendingPopupRefresh()
        {
            ++_popupRefreshGeneration;
            _popupRefresh?.Pause();
            _popupRefresh = null;
            _pendingPopupField = null;
            foreach (var unbind in _popupRefreshUnbind) unbind();
            _popupRefreshUnbind.Clear();
        }
        private static bool OwnsFocus(VisualElement owner, VisualElement focused)
            => focused != null && (focused == owner || owner.Contains(focused));
        private static bool IsVisibleInHierarchy(VisualElement element)
        {
            for (var current = element; current != null; current = current.parent)
            {
                if (current is Foldout disclosure && !disclosure.value && disclosure.contentContainer.Contains(element)) return false;
                if (current.style.display == DisplayStyle.None || current.resolvedStyle.display == DisplayStyle.None
                    || current.style.visibility == Visibility.Hidden || current.resolvedStyle.visibility != Visibility.Visible) return false;
            }
            return true;
        }
        private void BindFieldFocus(VisualElement field)
        {
            EventCallback<FocusInEvent> focusIn = evt => {
                field.AddToClassList("component-focused");
                ScheduleFocusedFieldVisibility();
            };
            EventCallback<FocusOutEvent> focusOut = evt => {
                var next = evt.relatedTarget as VisualElement;
                if (next == null || !(next == field || field.Contains(next))) field.RemoveFromClassList("component-focused");
            };
            field.RegisterCallback(focusIn);
            field.RegisterCallback(focusOut);
            _unbind.Add(() => { field.UnregisterCallback(focusIn); field.UnregisterCallback(focusOut); field.RemoveFromClassList("component-focused"); });
        }
        private static void ConfigureRangeReadout(VisualElement slider, TextField readout)
        {
            if (readout == null) return;
            // Native Slider owns this value display, including SetValueWithoutNotify updates.
            // Native labels/readouts keep their cached owners. A flow row lets long float values
            // take their measured width while the label wraps and pushes the whole rail down.
            var header = new VisualElement();
            header.AddToClassList("component-range-header");
            var label = slider.Q<Label>(className: "unity-base-field__label");
            slider.hierarchy.Insert(0, header);
            if (label != null) header.Add(label);
            header.Add(readout);
            readout.AddToClassList("component-range-readout");
            readout.isReadOnly = true;
            readout.focusable = false;
            readout.tabIndex = -1;
            readout.pickingMode = PickingMode.Ignore;
            readout.Query<VisualElement>().ForEach(element => {
                element.focusable = false;
                element.tabIndex = -1;
                element.pickingMode = PickingMode.Ignore;
            });
        }
        private void OnViewportGeometry(GeometryChangedEvent evt)
        {
            if (evt.newRect.size != evt.oldRect.size) ScheduleFocusedFieldVisibility();
        }
        private void ScheduleFocusedFieldVisibility()
        {
            _focusedFieldVisibility?.Pause();
            _focusedFieldVisibility = Root.schedule.Execute(KeepFocusedFieldVisible);
        }
        private void KeepFocusedFieldVisible()
        {
            if (IsDisposed || Root.panel == null) return;
            var field = Root.panel.focusController.focusedElement as VisualElement;
            if (field == null || !OwnsElement(field)) return;
            while (field != null && field != Root && !field.ClassListContains("component-text-field")
                && !field.ClassListContains("component-dropdown")) field = field.parent;
            if (field == null || field == Root || field.resolvedStyle.display == DisplayStyle.None) return;
            var viewport = _scroll.contentViewport.worldBound;
            var bounds = field.worldBound;
            if (bounds.height > viewport.height - 8f) return;
            var delta = bounds.yMin < viewport.yMin + 4f ? bounds.yMin - viewport.yMin - 4f
                : bounds.yMax > viewport.yMax - 4f ? bounds.yMax - viewport.yMax + 4f : 0f;
            if (Mathf.Abs(delta) > .5f)
                _scroll.scrollOffset = new Vector2(_scroll.scrollOffset.x, Mathf.Max(0f, _scroll.scrollOffset.y + delta));
        }
        public RadioButtonGroup AddChoices(VisualElement parent, string label, IEnumerable<string> choices, int value, Action<int> changed = null)
        {
            CheckParent(parent);
            if (choices == null) throw new ArgumentNullException(nameof(choices));
            var options = new List<string>(choices);
            if (options.Count == 0) throw new ArgumentException("At least one choice is required.", nameof(choices));
            if (value < 0 || value >= options.Count) throw new ArgumentOutOfRangeException(nameof(value));
            var group = new RadioButtonGroup { label = label, choices = options };
            group.AddToClassList("choice-group");
            group.SetValueWithoutNotify(value);
            Bind(group, changed);
            parent.Add(group);
            RefreshStructure();
            return group;
        }
        private void Bind<T>(BaseField<T> field, Action<T> changed)
        {
            field.Query<TextElement>().ForEach(element => element.enableRichText = false);
            if (changed == null) return;
            // BaseField labels and native child inputs can bubble the same ChangeEvent<T>.
            // Only the owning field's value notification belongs to this binding.
            EventCallback<ChangeEvent<T>> callback = evt => { if (!IsDisposed && evt.target == field) changed(evt.newValue); };
            field.RegisterValueChangedCallback(callback);
            _unbind.Add(() => field.UnregisterValueChangedCallback(callback));
        }
        /// <summary>Call after adding/removing your own native controls or changing radio choices.</summary>
        public void RefreshStructure()
        {
            ThrowIfDisposed();
            _styling?.Dispose();
            _styling = null;
            if (Root.panel != null) _styling = new OddfolkControlStyling(Root);
            _styling?.Refresh();
        }
        private void OnAttach(AttachToPanelEvent evt)
        {
            if (evt.target != Root || IsDisposed) return;
            UnbindPanelFocus();
            _panelRoot = evt.destinationPanel.visualTree;
            _panelRoot.RegisterCallback<FocusInEvent>(OnPanelFocusIn, TrickleDown.TrickleDown);
            _panelRoot.RegisterCallback<NavigationCancelEvent>(OnPanelCancel, TrickleDown.TrickleDown);
            _panelRoot.RegisterCallback<PointerDownEvent>(OnPanelPointerDown, TrickleDown.TrickleDown);
            _panelRoot.RegisterCallback<NavigationSubmitEvent>(OnPanelSubmit, TrickleDown.TrickleDown);
            RefreshStructure();
        }
        private void OnPanelCancel(NavigationCancelEvent evt) => CancelPendingPopupRefresh();
        private void OnPanelPointerDown(PointerDownEvent evt) => CancelPendingPopupRefresh();
        private void OnPanelSubmit(NavigationSubmitEvent evt) => CancelPendingPopupRefresh();
        private void OnPanelFocusIn(FocusInEvent evt)
        {
            // Any newer focus owner cancels the old transaction, even if focus later returns.
            if (_pendingPopupField != null && !OwnsFocus(_pendingPopupField, evt.target as VisualElement))
                CancelPendingPopupRefresh();
            // Unity 6000.5 mounts native dropdowns outside this Root. Its public contentContainer
            // carries the native menu in userData. Style only our menu; do not replace its input.
            var content = evt.target as VisualElement;
            var menu = content?.userData as GenericDropdownMenu;
            if (menu == null || !(menu.targetElement is DropdownField field) || !OwnsElement(field)
                || !field.ClassListContains("component-dropdown")) return;
            var popup = content;
            while (popup != null && !popup.ClassListContains(GenericDropdownMenu.ussClassName)) popup = popup.parent;
            if (popup == null) return;
            if (!popup.styleSheets.Contains(_common)) popup.styleSheets.Add(_common);
            if (!popup.styleSheets.Contains(_components)) popup.styleSheets.Add(_components);
            popup.AddToClassList("odd-root");
            popup.AddToClassList("component-popup");
            ApplyAppearanceClasses(popup);
            _designProfile?.ApplyTo(popup);
            popup.Query<TextElement>().ForEach(element => element.enableRichText = false);
            _openPopup = popup;
        }
        private void UnbindPanelFocus()
        {
            CancelPendingPopupRefresh();
            _panelRoot?.UnregisterCallback<FocusInEvent>(OnPanelFocusIn, TrickleDown.TrickleDown);
            _panelRoot?.UnregisterCallback<NavigationCancelEvent>(OnPanelCancel, TrickleDown.TrickleDown);
            _panelRoot?.UnregisterCallback<PointerDownEvent>(OnPanelPointerDown, TrickleDown.TrickleDown);
            _panelRoot?.UnregisterCallback<NavigationSubmitEvent>(OnPanelSubmit, TrickleDown.TrickleDown);
            _panelRoot = null;
            _designProfile?.RemoveFrom(_openPopup);
            _openPopup = null;
        }
        private void OnDetach(DetachFromPanelEvent evt)
        {
            if (evt.target != Root) return;
            _focusedFieldVisibility?.Pause();
            CancelPendingPopupRefresh();
            UnbindPanelFocus();
            _styling?.Dispose();
            _styling = null;
        }
        private bool OwnsElement(VisualElement element)
        {
            return OddfolkStyleTokens.Owns(Root, element);
        }
        private void CheckParent(VisualElement parent)
        {
            ThrowIfDisposed();
            if (parent == null || !OwnsElement(parent))
                throw new ArgumentException("The parent must belong to this component scope.", nameof(parent));
        }
        private static void CheckRange(float low, float high, float value)
        {
            if (float.IsNaN(low) || float.IsInfinity(low) || float.IsNaN(high) || float.IsInfinity(high) || high <= low)
                throw new ArgumentOutOfRangeException(nameof(high), "Use a finite, increasing range.");
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
        }
        private void ThrowIfDisposed()
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(OddfolkComponentScope));
        }
        private sealed class IndependentScopeMount
        {
            public VisualElement Element, LogicalParent, PhysicalParent;
            public int Index;
            public OddfolkComponentScope Scope;
            public bool DetachStarted;

            public void Detach()
            {
                // Earlier boundary callbacks may legally move or dispose a sibling.
                if ((Scope != null && Scope.IsDisposed) || Element.hierarchy.parent != PhysicalParent
                    || Element.parent != LogicalParent) return;
                DetachStarted = true;
                Element.RemoveFromHierarchy();
            }
            public void Restore()
            {
                // Do not revive a disposed component or steal a currently parented boundary.
                if (!DetachStarted || (Scope != null && Scope.IsDisposed) || Element.hierarchy.parent != null) return;
                var index = Math.Min(Index, PhysicalParent.hierarchy.childCount);
                if (LogicalParent != null && LogicalParent != PhysicalParent && LogicalParent.contentContainer == PhysicalParent)
                    LogicalParent.Insert(index, Element);
                else
                    PhysicalParent.hierarchy.Insert(index, Element);
            }
        }
        private static void CollectIndependentScopeMounts(VisualElement parent, List<IndependentScopeMount> mounts)
        {
            for (var index = 0; index < parent.hierarchy.childCount; index++)
            {
                var child = parent.hierarchy[index];
                if (child.ClassListContains("odd-root"))
                {
                    ComponentScopes.TryGetValue(child, out var scope);
                    // A previously disposed root deliberately reattached by its host is
                    // an existing boundary. Only a live-to-disposed transition during
                    // this transaction invalidates restoration.
                    if (scope != null && scope.IsDisposed) scope = null;
                    mounts.Add(new IndependentScopeMount {
                        Element = child, LogicalParent = child.parent, PhysicalParent = parent, Index = index, Scope = scope
                    });
                    // The nearest boundary owns its entire subtree, including deeper scopes.
                    continue;
                }
                CollectIndependentScopeMounts(child, mounts);
            }
        }
        private static bool HasIndependentDescendant(VisualElement subtree)
        {
            if (subtree == null) return false;
            for (var i = 0; i < subtree.hierarchy.childCount; i++)
            {
                var child = subtree.hierarchy[i];
                if (child.ClassListContains("odd-root") || HasIndependentDescendant(child)) return true;
            }
            return false;
        }
        private void BlurOwnedBranches(VisualElement subtree)
        {
            if (!OwnsElement(subtree)) return;
            if (!HasIndependentDescendant(subtree)) { subtree.Blur(); return; }
            // Only needed if a lifecycle callback structurally changed a boundary after
            // our snapshot. Never cross that new independent boundary. The ambiguous
            // owned-ancestor case is deliberately not claimed for reentrant mutations.
            var children = new List<VisualElement>();
            for (var i = 0; i < subtree.hierarchy.childCount; i++) children.Add(subtree.hierarchy[i]);
            foreach (var child in children) BlurOwnedBranches(child);
        }
        private void ReleaseOwnedFocusAndDetach()
        {
            // Native Blur tests the latest pending target AND its physical ancestors.
            // Separate nearest independent roots for the focus-release transaction. Their
            // one native detach happens before ours; with a stable, non-throwing hierarchy,
            // restoration adds no extra panel cycle and needs no knowledge of pending state.
            var mounts = new List<IndependentScopeMount>();
            if (Root.panel != null) CollectIndependentScopeMounts(Root, mounts);
            Exception failure = null;
            try
            {
                foreach (var mount in mounts) mount.Detach();
                var focused = Root.panel?.focusController.focusedElement as VisualElement;
                if (OwnsElement(focused) && !HasIndependentDescendant(focused)) focused.Blur();
                BlurOwnedBranches(Root);
            }
            catch (Exception exception) { failure = exception; }
            finally
            {
                // A failed removal/restoration must not strand the other separated roots.
                // Keep the first exception and its stack; do not silently report success.
                try { Root.RemoveFromHierarchy(); }
                catch (Exception exception) { if (failure == null) failure = exception; }
                foreach (var mount in mounts)
                {
                    try { mount.Restore(); }
                    catch (Exception exception) { if (failure == null) failure = exception; }
                }
            }
            if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
        }
        /// <summary>Unbinds this scope, releases only its focus and detaches Root.
        /// Independent nested roots detach first, briefly without a parent, then regain their
        /// original hierarchy before this method returns. They are not disposed. Their native
        /// focus is preserved by an immediate same-panel reattach, with no fallback target.
        /// A component scope newly disposed by a lifecycle callback is not remounted. An
        /// already-disposed root deliberately present at entry remains an existing boundary. A boundary
        /// reparented before its detach turn, or still parented at restore time, is left alone.
        /// If callbacks structurally mutate scope boundaries, independent focus is protected
        /// conservatively; clearing an owned ancestor is not guaranteed in that reentrant case.
        /// Do not reparent the root currently receiving its attach/detach callback (Unity's
        /// hierarchy rule). Inspect restored ancestry after Dispose returns. If a callback
        /// throws, cleanup is best effort and non-atomic; the first exception is rethrown.</summary>
        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            _focusedFieldVisibility?.Pause();
            _focusedFieldVisibility = null;
            CancelPendingPopupRefresh();
            _scroll.contentViewport.UnregisterCallback<GeometryChangedEvent>(OnViewportGeometry);
            UnbindPanelFocus();
            Root.UnregisterCallback<AttachToPanelEvent>(OnAttach);
            Root.UnregisterCallback<DetachFromPanelEvent>(OnDetach);
            foreach (var unbind in _unbind) unbind();
            _unbind.Clear();
            _styling?.Dispose();
            _styling = null;
            ReleaseOwnedFocusAndDetach();
        }
    }
}
