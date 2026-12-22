using UnityEngine;
using UnityEngine.UIElements;

namespace OddfolkUI
{
    public sealed partial class OddfolkComponentShowcase
    {
        private bool _gallerySubtitles;
        private bool _galleryVisible = true;
        // A live specimen of the same controls and notices used by the game.
        // Values belong to this in-memory scope; no storage or audio owner is created.
        private void BuildComponentGallery()
        {
            var backdrop = new Image { name = "componentBackdrop", image = Resources.Load<Texture2D>("OddfolkUI/Painted/ApprovedLanternBackground"), scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
            backdrop.AddToClassList("scene-backdrop");
            _scope.Root.Insert(0, backdrop);
            var gallery = Box(_scope.Content, "component-gallery");
            gallery.name = "componentGallery";
            gallery.EnableInClassList("is-hidden", !_galleryVisible);
            _scope.Content.Insert(0, gallery);
            var panel = _scope.AddPanel(T("showcase.components"));
            panel.name = "componentGalleryPanel";
            panel.AddToClassList("component-gallery-panel");
            gallery.Add(panel);
            var heading = panel.Q<Label>(className: "heading");
            var header = Box(panel, "settings-header");
            panel.Insert(0, header);
            Box(header, "settings-lantern-emblem").pickingMode = PickingMode.Ignore;
            header.Add(heading);
            var close = _scope.AddButton(header, T("showcase.close.examples"), () => {
                _galleryVisible = false;
                gallery.AddToClassList("is-hidden");
                _scope.Root.Q<Button>("openComponentGallery").Focus();
            });
            close.name = "closeComponentGallery";
            close.AddToClassList("icon-button");
            close.AddToClassList("quiet-action");
            GalleryIcon(close, "icon-x");
            var tabs = Box(panel, "settings-tabs");
            var pages = new VisualElement[3];
            var tabButtons = new Button[3];
            var labels = new[] { T("showcase.audio"), T("showcase.display"), T("showcase.accessibility") };
            var icons = new[] { "icon-volume-2", "icon-monitor", "icon-accessibility" };
            for (var i = 0; i < 3; i++)
            {
                var index = i;
                tabButtons[i] = _scope.AddButton(tabs, labels[i], () => {
                    for (var j = 0; j < pages.Length; j++)
                    {
                        pages[j].EnableInClassList("is-hidden", j != index);
                        tabButtons[j].EnableInClassList("selected-tab", j == index);
                    }
                    _scope.ApplyAppearance(_appearance);
                });
                tabButtons[i].name = "galleryTab" + i;
                tabButtons[i].AddToClassList("settings-tab");
                tabButtons[i].AddToClassList("has-icon");
                tabButtons[i].EnableInClassList("selected-tab", i == 0);
                GalleryIcon(tabButtons[i], icons[i]);
            }
            GalleryDivider(panel);
            for (var i = 0; i < 3; i++)
            {
                pages[i] = Box(panel, "component-gallery-page");
                pages[i].EnableInClassList("is-hidden", i != 0);
            }
            var stack = Box(gallery, "component-gallery-notices");
            var cards = new VisualElement[3];
            var kinds = new[] { "success", "warning", "error" };
            var names = new[] { T("showcase.success"), T("showcase.warning"), T("showcase.error") };
            var messages = new[] {
                T("showcase.your.lantern.is.ready.for.the.trail"),
                T("showcase.the.light.is.fading.refill.your.lantern"),
                T("showcase.the.path.is.blocked.find.another.way")
            };
            for (var i = 0; i < cards.Length; i++)
                cards[i] = GalleryNotice(stack, kinds[i], names[i], messages[i], i);

            var top = Box(pages[0], "component-gallery-fields");
            var buttons = GalleryGroup(top, T("showcase.buttons"));
            var actions = Box(buttons, "component-gallery-actions");
            var forward = _scope.AddButton(actions, T("showcase.continue"), () => cards[0].RemoveFromClassList("is-hidden"), true);
            forward.name = "galleryContinue";
            forward.AddToClassList("has-icon");
            forward.AddToClassList("content-sized");
            GalleryIcon(forward, "icon-play");
            var back = _scope.AddButton(actions, T("showcase.back"), () => cards[0].AddToClassList("is-hidden"));
            back.AddToClassList("subtle");
            back.AddToClassList("has-icon");
            back.AddToClassList("content-sized");
            back.name = "galleryBack";
            GalleryIcon(back, "icon-back");
            var checks = GalleryGroup(top, T("showcase.checkboxes"));
            _scope.AddCheckbox(checks, T("showcase.ui.sounds"), _appearance.interfaceVolume > 0,
                value => _appearance.interfaceVolume = value ? 1 : 0).name = "galleryInterfaceSounds";
            _scope.AddCheckbox(checks, T("showcase.subtitles"), _gallerySubtitles,
                value => _gallerySubtitles = value).name = "gallerySubtitles";
            var audio = Box(pages[0], "component-gallery-fields");
            audio.AddToClassList("component-gallery-fields-last");
            var toggles = GalleryGroup(audio, T("showcase.toggle"));
            _scope.AddToggle(toggles, T("showcase.mute.in.background"), _appearance.muteUnfocused,
                value => _appearance.muteUnfocused = value).name = "galleryBackgroundMute";
            var volume = GalleryGroup(audio, T("showcase.slider"));
            var volumeLine = Box(volume, "component-gallery-volume");
            GalleryIcon(volumeLine, "icon-volume-2");
            _scope.AddSlider(volumeLine, T("showcase.volume"), 0, 100, _appearance.masterVolume * 100,
                value => _appearance.masterVolume = value / 100).name = "galleryVolume";
            _scope.AddChoices(pages[1], T("showcase.color.theme"), new[] {
                OddfolkLocalization.Get("skinEmber", locale), OddfolkLocalization.Get("skinMoss", locale), OddfolkLocalization.Get("skinDusk", locale)
            }, (int)_appearance.skin, value => { _appearance.skin = (OddfolkSkin)value; ApplyWorkbenchAppearance(); }).name = "galleryTheme";
            _scope.AddChoices(pages[1], T("showcase.text.size"), new[] {
                OddfolkLocalization.Get("sizeStandard", locale), OddfolkLocalization.Get("sizeLarge", locale), OddfolkLocalization.Get("sizeLargest", locale)
            }, _appearance.textSize, value => { _appearance.textSize = value; ApplyWorkbenchAppearance(); }).name = "galleryTextSize";
            _scope.AddToggle(pages[2], T("showcase.high.contrast"), _appearance.highContrast,
                value => { _appearance.highContrast = value; ApplyWorkbenchAppearance(); }).name = "galleryContrast";
            _scope.AddToggle(pages[2], T("showcase.reduce.motion"), _appearance.reducedMotion,
                value => { _appearance.reducedMotion = value; ApplyWorkbenchAppearance(); }).name = "galleryMotion";
            GalleryDivider(panel);
            GalleryHeading(panel, T("showcase.notification.triggers"));
            var examples = Box(panel, "notice-examples");
            examples.AddToClassList("component-gallery-examples");
            var sealIcons = new[] { "icon-circle-check", "icon-triangle-alert", "icon-octagon-x" };
            for (var i = 0; i < cards.Length; i++)
            {
                var index = i;
                var trigger = _scope.AddButton(examples, names[i], () => cards[index].RemoveFromClassList("is-hidden"));
                trigger.name = "gallery" + kinds[i];
                trigger.AddToClassList("has-icon");
                trigger.AddToClassList("compact");
                trigger.AddToClassList("semantic-" + kinds[i]);
                GalleryIcon(trigger, sealIcons[i]);
            }
            var appearance = _scope.Root.Q<VisualElement>("workbenchAppearanceActions");
            _scope.AddButton(appearance, T("showcase.open.component.examples"), () => {
                _galleryVisible = true;
                gallery.RemoveFromClassList("is-hidden");
                _scope.Root.Q<ScrollView>().scrollOffset = Vector2.zero;
                close.Focus();
            }).name = "openComponentGallery";
        }

        private VisualElement GalleryGroup(VisualElement parent, string title)
        {
            var group = Box(parent, "component-gallery-half");
            GalleryHeading(group, title);
            return group;
        }

        private void GalleryHeading(VisualElement parent, string text)
        {
            var heading = _scope.AddText(parent, text);
            heading.AddToClassList("heading");
            heading.AddToClassList("component-group-title");
        }

        private VisualElement GalleryNotice(VisualElement host, string kind, string title, string message, int index)
        {
            var card = Box(host, "notice-card");
            card.name = "galleryNotice" + index;
            card.AddToClassList("notice-" + kind);
            GalleryIcon(card, "notice-icon");
            var content = Box(card, "notice-content");
            var heading = new Label(title) { enableRichText = false };
            heading.AddToClassList("notice-title");
            content.Add(heading);
            var body = new Label(message) { enableRichText = false };
            body.AddToClassList("notice-message");
            content.Add(body);
            var close = _scope.AddButton(card, T("showcase.dismiss"), () => {
                card.AddToClassList("is-hidden");
                _scope.Root.Q<Button>("gallery" + kind).Focus();
            });
            close.name = "galleryDismiss" + index;
            close.AddToClassList("icon-button");
            close.AddToClassList("quiet-action");
            GalleryIcon(close, "icon-x");
            return card;
        }

        private static void GalleryIcon(VisualElement parent, string role)
        {
            var icon = Box(parent, "ui-icon");
            icon.AddToClassList(role);
            icon.pickingMode = PickingMode.Ignore;
        }

        private static void GalleryDivider(VisualElement parent)
        {
            var divider = Box(parent, "painted-divider");
            divider.AddToClassList("panel-divider");
            divider.pickingMode = PickingMode.Ignore;
            Box(divider, "divider-left"); Box(divider, "divider-center"); Box(divider, "divider-right");
        }
    }
}
