using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI.Samples
{
    /// <summary>Purchase presentation only. No inventory, currency, purchase success or save mutation is performed here.</summary>
    public sealed class OddfolkShopExampleView : IDisposable
    {
        private readonly OddfolkAgentSamplePresenter _presenter;
        private readonly OddfolkComponentScope _scope;
        private readonly Func<string, string> _text;
        private readonly Func<string, object[], string> _format;
        private readonly List<Button> _rows = new List<Button>();
        private readonly List<Action> _unbind = new List<Action>();
        private readonly VisualElement _list, _details, _quantityRow;
        private readonly Label _title, _description, _balance, _price, _quantity, _total, _empty, _feedback;
        private readonly Button _minus, _plus, _buy;
        private readonly Image _illustration;
        private SampleSnapshot _rendered;
        private bool _pendingFocus, _pendingFocusMoved;
        public VisualElement Root { get; }
        public OddfolkShopExampleView(VisualElement parent, OddfolkComponentScope scope, OddfolkAgentSamplePresenter presenter,
            Func<string, string> text, Func<string, object[], string> format)
        {
            _scope = scope; _presenter = presenter; _text = text; _format = format;
            Root = OddfolkSampleElements.Box(parent, "sample-view");
            _balance = scope.AddText(Root, ""); _balance.name = "shop-balance";
            var scroll = OddfolkSampleElements.Scroll(Root, "shop-body");
            var columns = OddfolkSampleElements.Box(scroll.contentContainer, "sample-columns");
            _list = OddfolkSampleElements.Box(columns, "sample-list"); _details = OddfolkSampleElements.Box(columns, "sample-details");
            var itemHeading = OddfolkSampleElements.Box(_details, "sample-item-heading");
            _illustration = new Image { name = "shop-item-illustration", scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            _illustration.AddToClassList("sample-illustration"); _illustration.AddToClassList("sample-item-art"); itemHeading.Add(_illustration);
            var itemSummary = OddfolkSampleElements.Box(itemHeading, "sample-item-summary");
            _title = scope.AddText(itemSummary, ""); _title.AddToClassList("heading"); _description = scope.AddText(_details, ""); _price = scope.AddText(itemSummary, "");
            _quantityRow = OddfolkSampleElements.Box(_details, "sample-actions");
            _minus = scope.AddButton(_quantityRow, "", () => presenter.SetQuantity(presenter.Quantity - 1)); _minus.name = "shop-quantity-minus";
            _quantity = scope.AddText(_quantityRow, ""); _quantity.AddToClassList("sample-quantity");
            _plus = scope.AddButton(_quantityRow, "", () => presenter.SetQuantity(presenter.Quantity + 1)); _plus.name = "shop-quantity-plus";
            _total = scope.AddText(_details, ""); _total.name = "shop-total";
            _empty = scope.AddText(scroll.contentContainer, ""); _empty.name = "shop-empty";
            var footer = OddfolkSampleElements.Box(Root, "sample-footer");
            _feedback = scope.AddText(footer, ""); _feedback.name = "shop-feedback"; _feedback.focusable = true;
            _buy = scope.AddButton(footer, "", () => { if (!presenter.CanPurchase) return; _pendingFocusMoved = false; _pendingFocus = _buy.panel?.focusController.focusedElement == _buy; _ = presenter.PurchaseAsync(); }, true); _buy.name = "shop-buy";
            Render();
        }
        public void Render()
        {
            var p = _presenter; if (_rendered != p.Snapshot) RebuildRows();
            _balance.text = _format("sample.shop.balance", new object[] { p.Snapshot.Coins });
            foreach (var row in _rows) { var item = p.Snapshot.Item((string)row.userData); row.text = _text(item.TitleKey); row.EnableInClassList("is-selected", item.Id == p.SelectedItemId); }
            _list.SetEnabled(p.Pending == null);
            var selected = p.SelectedItem;
            _details.style.display = selected == null ? DisplayStyle.None : DisplayStyle.Flex;
            // Only known demonstration IDs have supplied art. An adapter's other items never inherit a false illustration.
            var artPath = selected?.Id == "tonic" ? "OddfolkUI/ExpeditionTonicGarden" : selected?.Id == "seed" ? "OddfolkUI/SeedPouchTool"
                : selected?.Id == "relic" ? "OddfolkUI/RelicTool" : null;
            _illustration.image = artPath == null ? null : Resources.Load<Texture2D>(artPath);
            _illustration.style.display = _illustration.image == null ? DisplayStyle.None : DisplayStyle.Flex;
            _illustration.tooltip = selected == null ? "" : _text(selected.TitleKey);
            _empty.style.display = selected == null ? DisplayStyle.Flex : DisplayStyle.None; _empty.text = _text("sample.shop.empty");
            if (selected != null)
            {
                _title.text = _text(selected.TitleKey); _description.text = _text(selected.DescriptionKey);
                _price.text = _format("sample.shop.price.stock", new object[] { selected.UnitPrice, selected.Stock });
            }
            _minus.text = _text("sample.shop.less"); _plus.text = _text("sample.shop.more");
            _quantity.text = _format("sample.shop.quantity", new object[] { p.Quantity });
            _minus.SetEnabled(p.Pending == null && p.Quantity > 1); _plus.SetEnabled(p.Pending == null && p.Quantity < p.MaximumQuantity);
            _quantityRow.SetEnabled(selected != null && selected.Stock > 0);
            _total.text = _format("sample.shop.total", new object[] { p.Total });
            _buy.text = _text(p.FailedFor(SampleOperation.Purchase) ? "sample.retry" : "sample.shop.buy"); _buy.SetEnabled(p.CanPurchase);
            _feedback.text = p.FeedbackFor(SampleOperation.Purchase) != null ? _text(p.FeedbackFor(SampleOperation.Purchase)) : selected == null ? "" : selected.Stock == 0 ? _text("sample.shop.sold.out")
                : p.Total > p.Snapshot.Coins ? _text("sample.shop.unaffordable") : "";
            _feedback.EnableInClassList("sample-error", p.FailedFor(SampleOperation.Purchase));
            if (_pendingFocus && p.Pending != null)
            {
                // Move once on entry, never on a locale/theme refresh after the user moves away.
                if (!_pendingFocusMoved) { _pendingFocusMoved = true; _feedback.Focus(); }
            }
            else if (_pendingFocus)
            {
                if (_feedback.panel?.focusController.focusedElement == _feedback) (p.CanPurchase ? (VisualElement)_buy : _minus.enabledInHierarchy ? _minus : _scope.Root.Q<Button>("sample-close"))?.Focus();
                _pendingFocus = _pendingFocusMoved = false;
            }
        }
        private void RebuildRows()
        {
            var focus = _list.panel?.focusController.focusedElement as VisualElement;
            var name = focus != null && _list.Contains(focus) ? focus.name : null;
            foreach (var unbind in _unbind) unbind(); _unbind.Clear(); _rows.Clear(); _list.Clear();
            foreach (var item in _presenter.Snapshot.Items)
            {
                var row = new Button { name = "shop-item-" + item.Id, userData = item.Id, enableRichText = false };
                row.AddToClassList("button"); row.AddToClassList("sample-row"); var id = item.Id; Action click = () => _presenter.SelectItem(id);
                row.clicked += click; _unbind.Add(() => row.clicked -= click); _list.Add(row); _rows.Add(row);
            }
            _rendered = _presenter.Snapshot; _scope.RefreshStructure();
            if (name != null) (_list.Q<Button>(name) ?? _scope.Root.Q<Button>("sample-close"))?.Focus();
        }
        public void Dispose() { foreach (var unbind in _unbind) unbind(); _unbind.Clear(); Root.RemoveFromHierarchy(); }
    }
}
