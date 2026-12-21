using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SbgRulePresets
{
    /// <summary>
    /// Builds the Rules-page strip. The numbered pills and arrows are clones of the Dress Shop's
    /// native widgets; the Save button is cloned from the Rules page's own selected preset button.
    /// </summary>
    internal sealed class RulePresetsPanel : MonoBehaviour
    {
        private const float BarHeight = 102f;
        private const float VerticallyReservedGap = 6f;
        private const float HorizontalPadding = 12f;
        private const float VerticalPadding = 5f;
        private const float RowHeight = 44f;
        private const float RowsGap = 4f;
        private const float SelectorSpacing = 5f;
        private const float ActionSpacing = 8f;
        private const float ActionButtonsGap = 12f;
        private const float ArrowWidth = 30f;
        private const float SlotWidth = 40f;
        private const float ActionButtonWidth = 164f;
        private const float ActionButtonHeight = 40f;
        private const float TitleWidth = 150f;

        private static readonly Color BarBorderColor = Rgb(221, 215, 195);
        private static readonly Color BarFillColor = Rgb(255, 249, 235);
        private static readonly Color TitleColor = Rgb(66, 112, 33);
        private static readonly Color StatusColor = Rgb(112, 59, 36);
        private static readonly FieldInfo FullScreenMessageInputField =
            AccessTools.Field(typeof(FullScreenMessage), "inputField");
        private static readonly FieldInfo FullScreenMessageButtonBackground =
            AccessTools.Field(typeof(FullScreenMessageButton), "background");
        private static readonly FieldInfo FullScreenMessageButtonText =
            AccessTools.Field(typeof(FullScreenMessageButton), "text");
        private static ClearButtonStyleSnapshot _styledClearStyle;

        private readonly List<Toggle> _slotToggles = new List<Toggle>();
        private RulePresetsController _controller;
        private ManualLogSource _log;
        private TMP_Text _statusText;
        private Button _editButton;
        private CanvasGroup _editButtonGroup;
        private bool _refreshing;
        private bool _built;
        private VerticalLayoutGroup _reservedLayout;
        private int _originalTopPadding;

        private sealed class ClearButtonStyleSnapshot
        {
            public Button Button;
            public ColorBlock Colors;
            public SpriteState SpriteState;
            public Selectable.Transition Transition;
            public Image Background;
            public Sprite Sprite;
            public Image.Type ImageType;
            public Color ImageColor;
            public Material ImageMaterial;
            public float PixelsPerUnitMultiplier;
            public bool PreserveAspect;
            public TMP_Text Text;
            public Material FontMaterial;
            public Color TextColor;
            public FontStyles TextStyle;
        }

        public static RulePresetsPanel Create(
            Transform rulesRoot,
            RulePresetsController controller,
            ManualLogSource log)
        {
            if (rulesRoot == null)
            {
                return null;
            }

            var existing = rulesRoot.GetComponentInChildren<RulePresetsPanel>(includeInactive: true);
            if (existing != null)
            {
                existing.Refresh(controller.DescribeSelectedSlot());
                return existing;
            }

            var panelObject = new GameObject("Rule Presets", typeof(RectTransform));
            panelObject.layer = rulesRoot.gameObject.layer;
            panelObject.transform.SetParent(rulesRoot, false);
            var panel = panelObject.AddComponent<RulePresetsPanel>();
            try
            {
                panel.Build(rulesRoot, controller, log);
                return panel;
            }
            catch (Exception exception)
            {
                log.LogError("Rule Presets: could not build the native UI strip: " + exception);
                RestoreClearButtonStyle();
                panel.ReleaseReservedLayout();
                Destroy(panelObject);
                return null;
            }
        }

        public void Refresh(string message = null)
        {
            if (!_built || _controller == null)
            {
                return;
            }

            var selected = RulePresetsController.ClampSlot(_controller.SelectedSlot);
            _refreshing = true;
            try
            {
                for (var i = 0; i < _slotToggles.Count; i++)
                {
                    _slotToggles[i].SetIsOnWithoutNotify(i == selected);
                }
            }
            finally
            {
                _refreshing = false;
            }

            if (_statusText != null)
            {
                _statusText.text = string.IsNullOrEmpty(message)
                    ? _controller.DescribeSelectedSlot()
                    : message;
            }

            if (_editButton != null)
            {
                var editEnabled = _controller.IsSlotOccupied(selected);
                _editButton.interactable = editEnabled;
                if (_editButtonGroup != null)
                {
                    _editButtonGroup.alpha = editEnabled ? 1f : 0.55f;
                }
            }
        }

        private void Build(Transform rulesRoot, RulePresetsController controller, ManualLogSource log)
        {
            _controller = controller ?? throw new ArgumentNullException(nameof(controller));
            _log = log;

            var customization = FindCustomizationTemplate();
            if (customization == null)
            {
                throw new InvalidOperationException("The Dress Shop loadout widget is not loaded, so its native controls cannot be reused.");
            }

            var slotTemplate = customization.loadoutSelectToggles[0];
            if (slotTemplate == null)
            {
                throw new InvalidOperationException("The Dress Shop's first loadout toggle is missing.");
            }

            var widgetRoot = slotTemplate.transform.parent == null ? null : slotTemplate.transform.parent.parent;
            if (widgetRoot == null)
            {
                throw new InvalidOperationException("The Dress Shop loadout container could not be located.");
            }

            var leftTemplate = widgetRoot.Find("Buttons/Cycle team left");
            var rightTemplate = widgetRoot.Find("Buttons/Cycle team right");
            if (leftTemplate == null || rightTemplate == null)
            {
                throw new InvalidOperationException("The Dress Shop's loadout arrow buttons are missing.");
            }

            var titleFontTemplate = FindExtraBoldTitleTemplate(rulesRoot);
            var statusFontTemplate = widgetRoot.Find("Buttons/Loadout name")?.GetComponent<TMP_Text>() ?? titleFontTemplate;
            if (titleFontTemplate == null || titleFontTemplate.font == null || statusFontTemplate == null || statusFontTemplate.font == null)
            {
                throw new InvalidOperationException("The game's Gabarito TMP fonts could not be found.");
            }

            var roundedSprite = slotTemplate.transform.Find("Bg")?.GetComponent<Image>()?.sprite;
            if (roundedSprite == null)
            {
                throw new InvalidOperationException("The Dress Shop pill sprite is missing.");
            }

            var rootRect = rulesRoot as RectTransform;
            var rootLayout = rulesRoot.GetComponent<VerticalLayoutGroup>();
            var barWidth = rootRect == null ? 1048f : Mathf.Min(1048f, rootRect.rect.width - 24f);
            var barRect = (RectTransform)transform;
            barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.sizeDelta = new Vector2(barWidth, BarHeight);

            var ignoreLayout = gameObject.AddComponent<LayoutElement>();
            ignoreLayout.ignoreLayout = true;
            ignoreLayout.minWidth = ignoreLayout.preferredWidth = barWidth;
            ignoreLayout.flexibleWidth = 0f;
            ignoreLayout.minHeight = ignoreLayout.preferredHeight = BarHeight;
            ignoreLayout.flexibleHeight = 0f;

            if (rootLayout != null)
            {
                _originalTopPadding = rootLayout.padding.top;
                _reservedLayout = rootLayout;
                barRect.anchoredPosition = new Vector2(0f, -(_originalTopPadding + VerticallyReservedGap));
                rootLayout.padding.top = _originalTopPadding + Mathf.RoundToInt(BarHeight + VerticallyReservedGap * 2f);
            }
            else
            {
                barRect.anchoredPosition = new Vector2(0f, -152f);
                _log?.LogWarning("Rule Presets: Rules has no VerticalLayoutGroup; the preset strip was placed with fallback positioning.");
            }

            // Native field chrome: a muted rounded border behind a cream rounded fill.
            var border = CreateStretchedImage("Border", barRect, roundedSprite, BarBorderColor, 1.15f);
            border.raycastTarget = true;
            var fill = CreateStretchedImage("Fill", barRect, roundedSprite, BarFillColor, 1.15f);
            var fillRect = (RectTransform)fill.transform;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            fill.raycastTarget = false;

            var content = new GameObject("Controls", typeof(RectTransform));
            content.layer = gameObject.layer;
            content.transform.SetParent(barRect, false);
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = Vector2.zero;
            contentRect.anchorMax = Vector2.one;
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;
            var rows = content.AddComponent<VerticalLayoutGroup>();
            rows.padding = new RectOffset(0, 0, (int)VerticalPadding, (int)VerticalPadding);
            rows.spacing = RowsGap;
            rows.childAlignment = TextAnchor.MiddleCenter;
            rows.childControlWidth = true;
            rows.childControlHeight = true;
            rows.childForceExpandWidth = true;
            rows.childForceExpandHeight = false;

            var selectorRow = CreateRow("Selector Row", content.transform, SelectorSpacing, TextAnchor.MiddleCenter);
            AddFlexibleSpacer("Left Spacer", selectorRow);

            var title = CreateText(
                "Title",
                selectorRow,
                titleFontTemplate,
                "Rule Presets",
                24f,
                TitleColor,
                TextAlignmentOptions.Midline);
            title.overflowMode = TextOverflowModes.Overflow;
            const float titleWidth = TitleWidth;
            AddLayoutElement(title.gameObject, titleWidth, RowHeight, 0f);

            var previous = CloneButton(leftTemplate.GetComponent<Button>(), "Previous Preset", selectorRow, null, ArrowWidth, 40f);
            previous.onClick.RemoveAllListeners();
            previous.onClick.AddListener(() => SelectRelative(-1));

            for (var i = 0; i < PresetConstants.SlotCount; i++)
            {
                var toggle = CloneSlotToggle(slotTemplate, i, selectorRow);
                _slotToggles.Add(toggle);
                var captured = i;
                toggle.onValueChanged.AddListener(isOn => OnSlotToggled(captured, isOn));
            }

            var next = CloneButton(rightTemplate.GetComponent<Button>(), "Next Preset", selectorRow, null, ArrowWidth, 40f);
            next.onClick.RemoveAllListeners();
            next.onClick.AddListener(() => SelectRelative(1));
            AddFlexibleSpacer("Right Spacer", selectorRow);

            var actionRow = CreateRow("Action Row", content.transform, 0f, TextAnchor.MiddleLeft, withLayout: false);
            var buttonGroup = new GameObject("Action Buttons", typeof(RectTransform));
            buttonGroup.layer = gameObject.layer;
            buttonGroup.transform.SetParent(actionRow, false);
            var buttonsRect = (RectTransform)buttonGroup.transform;
            buttonsRect.anchorMin = buttonsRect.anchorMax = new Vector2(0f, 0.5f);
            buttonsRect.pivot = new Vector2(0f, 0.5f);
            buttonsRect.anchoredPosition = new Vector2(HorizontalPadding, 0f);
            buttonsRect.sizeDelta = new Vector2(ActionButtonWidth * 2f + ActionSpacing, ActionButtonHeight);
            var buttonsLayout = buttonGroup.AddComponent<HorizontalLayoutGroup>();
            buttonsLayout.padding = new RectOffset(0, 0, 0, 0);
            buttonsLayout.spacing = ActionSpacing;
            buttonsLayout.childAlignment = TextAnchor.MiddleLeft;
            buttonsLayout.childControlWidth = true;
            buttonsLayout.childControlHeight = true;
            buttonsLayout.childForceExpandWidth = false;
            buttonsLayout.childForceExpandHeight = false;

            var save = ClonePillButton(slotTemplate, "Save Preset", "Save Preset", ActionButtonWidth, buttonsRect);
            save.onClick.RemoveAllListeners();
            save.onClick.AddListener(SaveSelected);

            _editButton = ClonePillButton(slotTemplate, "Edit Preset", "Edit Preset", ActionButtonWidth, buttonsRect);
            _editButton.onClick.RemoveAllListeners();
            _editButton.onClick.AddListener(EditSelected);
            _editButtonGroup = _editButton.gameObject.AddComponent<CanvasGroup>();
            _editButtonGroup.interactable = true;
            _editButtonGroup.blocksRaycasts = true;

            // Center the name directly under the midpoint between pills 1 and 8.
            const float selectorGapCount = 1f + 2f + PresetConstants.SlotCount - 1f;
            var selectorGroupWidth = TitleWidth + ArrowWidth * 2f + SlotWidth * PresetConstants.SlotCount +
                                     SelectorSpacing * selectorGapCount;
            var numberGroupWidth = SlotWidth * PresetConstants.SlotCount +
                                   SelectorSpacing * (PresetConstants.SlotCount - 1f);
            var numberGroupCenterFromGroupLeft = TitleWidth + SelectorSpacing + ArrowWidth + SelectorSpacing +
                                                 numberGroupWidth * 0.5f;
            var numberCenterOffset = numberGroupCenterFromGroupLeft - selectorGroupWidth * 0.5f;
            var availableHalfWidth = barWidth * 0.5f + numberCenterOffset -
                                     (HorizontalPadding + ActionButtonWidth * 2f + ActionSpacing + ActionButtonsGap);
            var statusWidth = Mathf.Clamp(availableHalfWidth * 2f, 220f, 440f);
            _statusText = CreateText(
                "Status",
                actionRow,
                statusFontTemplate,
                _controller.DescribeSelectedSlot(),
                20f,
                StatusColor,
                TextAlignmentOptions.Center);
            _statusText.enableAutoSizing = true;
            _statusText.fontSizeMin = 14f;
            _statusText.fontSizeMax = 20f;
            _statusText.overflowMode = TextOverflowModes.Ellipsis;
            _statusText.margin = Vector4.zero;
            var statusRect = (RectTransform)_statusText.transform;
            statusRect.anchorMin = statusRect.anchorMax = new Vector2(0.5f, 0.5f);
            statusRect.pivot = new Vector2(0.5f, 0.5f);
            statusRect.anchoredPosition = new Vector2(numberCenterOffset, 0f);
            statusRect.sizeDelta = new Vector2(statusWidth, RowHeight);

            _built = true;
            LayoutRebuilder.MarkLayoutForRebuild(rootRect);
            Canvas.ForceUpdateCanvases();
            if (rootRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rootRect);
            }

            Refresh(_controller.DescribeSelectedSlot());
        }

        private Toggle CloneSlotToggle(Toggle template, int slotIndex, Transform parent)
        {
            var holder = new GameObject("Preset slot clone holder");
            holder.SetActive(false);
            var clone = Instantiate(template.gameObject, holder.transform, false);
            clone.name = "Preset " + (slotIndex + 1);
            StripGameplayBehavioursExceptUiSfx(clone);

            var toggle = clone.GetComponent<Toggle>() ?? throw new InvalidOperationException("Cloned loadout toggle is missing its Toggle component.");
            toggle.onValueChanged.RemoveAllListeners();
            toggle.group = null;
            toggle.SetIsOnWithoutNotify(false);
            toggle.navigation = new Navigation { mode = Navigation.Mode.None };

            var label = clone.GetComponentInChildren<TMP_Text>(includeInactive: true);
            if (label != null)
            {
                label.text = (slotIndex + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            foreach (var sfx in clone.GetComponentsInChildren<UiSfx>(includeInactive: true))
            {
                sfx.type = UiSfx.Type.GenericButton;
            }

            var element = clone.GetComponent<LayoutElement>() ?? clone.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = SlotWidth;
            element.flexibleWidth = 0f;
            element.minHeight = element.preferredHeight = SlotWidth;
            element.flexibleHeight = 0f;

            clone.transform.SetParent(parent, false);
            clone.layer = parent.gameObject.layer;
            SetLayerRecursively(clone, parent.gameObject.layer);
            clone.SetActive(true);
            clone.AddComponent<NativeUiHover>();
            Destroy(holder);
            return toggle;
        }

        /// <summary>
        /// Builds Save/Edit from a numbered loadout pill so the shape, sprite, font, colors, and
        /// hover outline match the 1-8 buttons instead of the larger green preset buttons.
        /// </summary>
        private Button ClonePillButton(Toggle template, string name, string label, float width, Transform parent)
        {
            var holder = new GameObject("Pill button clone holder");
            holder.SetActive(false);
            var clone = Instantiate(template.gameObject, holder.transform, false);
            clone.name = name;
            StripGameplayBehavioursExceptUiSfx(clone);

            var toggle = clone.GetComponent<Toggle>();
            var colors = toggle != null ? toggle.colors : ColorBlock.defaultColorBlock;
            if (toggle != null)
            {
                DestroyImmediate(toggle);
            }

            var background = clone.transform.Find("Bg")?.GetComponent<Image>();
            if (background == null)
            {
                throw new InvalidOperationException("The numbered pill template has no background image.");
            }

            var selected = clone.transform.Find("Selected");
            if (selected != null)
            {
                selected.gameObject.SetActive(false);
            }

            var text = clone.GetComponentInChildren<TMP_Text>(includeInactive: true);
            if (text == null)
            {
                throw new InvalidOperationException("The numbered pill template has no label.");
            }

            text.text = label;
            text.fontSize = 26f;
            text.enableAutoSizing = true;
            text.fontSizeMin = 18f;
            text.fontSizeMax = 26f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.Center;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.richText = false;
            text.margin = Vector4.zero;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(8f, 0f);
            text.rectTransform.offsetMax = new Vector2(-8f, 0f);

            foreach (var sfx in clone.GetComponentsInChildren<UiSfx>(includeInactive: true))
            {
                sfx.type = UiSfx.Type.GenericButton;
            }

            var button = clone.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            var element = clone.GetComponent<LayoutElement>() ?? clone.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = width;
            element.flexibleWidth = 0f;
            element.minHeight = element.preferredHeight = ActionButtonHeight;
            element.flexibleHeight = 0f;

            clone.transform.SetParent(parent, false);
            clone.layer = parent.gameObject.layer;
            SetLayerRecursively(clone, parent.gameObject.layer);
            clone.SetActive(true);
            clone.AddComponent<NativeUiHover>();
            Destroy(holder);
            return button;
        }

        private Button CloneButton(
            Button template,
            string name,
            Transform parent,
            string label,
            float width,
            float height,
            bool highlighted = true)
        {
            if (template == null)
            {
                throw new InvalidOperationException("A native button template is missing for " + name + ".");
            }

            var holder = new GameObject("Button clone holder");
            holder.SetActive(false);
            var clone = Instantiate(template.gameObject, holder.transform, false);
            clone.name = name;
            StripGameplayBehavioursExceptUiSfx(clone);

            var button = clone.GetComponent<Button>() ?? throw new InvalidOperationException("Cloned native button is missing its Button component.");
            button.onClick.RemoveAllListeners();
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            foreach (var sfx in clone.GetComponentsInChildren<UiSfx>(includeInactive: true))
            {
                sfx.type = UiSfx.Type.GenericButton;
            }

            if (!string.IsNullOrEmpty(label))
            {
                var text = clone.GetComponentInChildren<TMP_Text>(includeInactive: true);
                if (text == null)
                {
                    throw new InvalidOperationException("The native button template for " + name + " has no text label.");
                }

                text.text = label;
                text.fontSize = 22f;
                text.enableAutoSizing = true;
                text.fontSizeMin = 15f;
                text.fontSizeMax = 22f;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.alignment = TextAlignmentOptions.Center;
                text.overflowMode = TextOverflowModes.Overflow;
                text.raycastTarget = false;
                // The source preset buttons reserve 16 px above and below their label. At the
                // strip's compact height those offsets would leave a 12 px text box, so let the
                // label stretch across the full button face instead.
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = Vector2.zero;
                text.rectTransform.offsetMax = Vector2.zero;

                // New saves override the selected slot, so use the game's highlighted preset chrome.
                var selection = clone.transform.Find("Selection");
                if (selection != null)
                {
                    selection.gameObject.SetActive(highlighted);
                }
            }

            var element = clone.GetComponent<LayoutElement>() ?? clone.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = width;
            element.flexibleWidth = 0f;
            element.minHeight = element.preferredHeight = height;
            element.flexibleHeight = 0f;

            clone.transform.SetParent(parent, false);
            SetLayerRecursively(clone, parent.gameObject.layer);
            clone.SetActive(true);
            clone.AddComponent<NativeUiHover>();
            Destroy(holder);
            return button;
        }

        private static RectTransform CreateRow(
            string name,
            Transform parent,
            float spacing,
            TextAnchor alignment,
            bool withLayout = true)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var element = go.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = RowHeight;
            element.flexibleHeight = 0f;
            if (withLayout)
            {
                var row = go.AddComponent<HorizontalLayoutGroup>();
                row.padding = new RectOffset((int)HorizontalPadding, (int)HorizontalPadding, 0, 0);
                row.spacing = spacing;
                row.childAlignment = alignment;
                row.childControlWidth = true;
                row.childControlHeight = true;
                row.childForceExpandWidth = false;
                row.childForceExpandHeight = false;
            }

            return (RectTransform)go.transform;
        }

        private static void AddFlexibleSpacer(string name, Transform parent)
        {
            var spacer = new GameObject(name, typeof(RectTransform));
            spacer.layer = parent.gameObject.layer;
            spacer.transform.SetParent(parent, false);
            var element = spacer.AddComponent<LayoutElement>();
            element.minWidth = 0f;
            element.preferredWidth = 0f;
            element.flexibleWidth = 1f;
            element.minHeight = 0f;
            element.preferredHeight = 0f;
            element.flexibleHeight = 0f;
        }

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            TMP_Text fontTemplate,
            string value,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = fontTemplate.font;
            text.fontSharedMaterial = fontTemplate.fontSharedMaterial;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            text.richText = false;
            text.margin = Vector4.zero;
            return text;
        }

        private static Image CreateStretchedImage(string name, RectTransform parent, Sprite sprite, Color color, float pixelsPerUnitMultiplier)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            return image;
        }

        private static void AddLayoutElement(GameObject go, float width, float height, float flexibleWidth)
        {
            var element = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = width;
            element.flexibleWidth = flexibleWidth;
            element.minHeight = element.preferredHeight = height;
            element.flexibleHeight = 0f;
        }

        private static PlayerCustomizationMenu FindCustomizationTemplate()
        {
            var candidates = Resources.FindObjectsOfTypeAll<PlayerCustomizationMenu>();
            PlayerCustomizationMenu fallback = null;
            for (var i = 0; i < candidates.Length; i++)
            {
                var candidate = candidates[i];
                if (candidate == null || candidate.loadoutSelectToggles == null ||
                    candidate.loadoutSelectToggles.Length < PresetConstants.SlotCount ||
                    candidate.loadoutSelectToggles[0] == null ||
                    !candidate.loadoutSelectToggles[0].gameObject.scene.IsValid())
                {
                    continue;
                }

                if (fallback == null)
                {
                    fallback = candidate;
                }

                if (candidate.gameObject.activeInHierarchy)
                {
                    return candidate;
                }
            }

            return fallback;
        }

        private static Button FindSaveButtonTemplate(Transform rulesRoot)
        {
            var custom = rulesRoot.Find("Header/Presets/Custom");
            if (custom != null)
            {
                var button = custom.GetComponent<Button>();
                if (button != null)
                {
                    return button;
                }
            }

            var presets = rulesRoot.Find("Header/Presets");
            if (presets != null)
            {
                for (var i = 0; i < presets.childCount; i++)
                {
                    var candidate = presets.GetChild(i);
                    if (candidate.name == "Classic" || candidate.name == "Pro golf")
                    {
                        continue;
                    }

                    var button = candidate.GetComponent<Button>();
                    if (button != null)
                    {
                        return button;
                    }
                }
            }

            return null;
        }

        private static TMP_Text FindExtraBoldTitleTemplate(Transform rulesRoot)
        {
            var direct = rulesRoot.Find("Rules/Scroll View/Viewport/Content/Item probabilities/Background/Title");
            if (direct != null)
            {
                var title = direct.GetComponent<TMP_Text>();
                if (title != null && title.font != null)
                {
                    return title;
                }
            }

            var candidates = rulesRoot.GetComponentsInChildren<TMP_Text>(includeInactive: true);
            for (var i = 0; i < candidates.Length; i++)
            {
                var candidate = candidates[i];
                if (candidate != null && candidate.font != null &&
                    candidate.font.name.IndexOf("ExtraBold", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return candidate;
                }
            }

            return null;
        }

        private static void StripGameplayBehavioursExceptUiSfx(GameObject clone)
        {
            var behaviours = clone.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
            for (var i = 0; i < behaviours.Length; i++)
            {
                var behaviour = behaviours[i];
                if (behaviour == null || behaviour is UiSfx)
                {
                    continue;
                }

                var type = behaviour.GetType();
                var ns = type.Namespace;
                if (ns != null && ns.StartsWith("UnityEngine.Localization", StringComparison.Ordinal))
                {
                    // Localizers on the source buttons would immediately replace our "Save Preset"
                    // label with the original "Custom" table entry (or an empty value).
                    DestroyImmediate(behaviour);
                    continue;
                }

                if (ns != null && (ns.StartsWith("UnityEngine", StringComparison.Ordinal) || ns == "TMPro"))
                {
                    continue;
                }

                // Gameplay scripts on the Dress Shop widgets keep references to the Dress Shop or
                // move/highlight widgets in ways that must not run on cloned Rules-page controls.
                DestroyImmediate(behaviour);
            }
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            for (var i = 0; i < root.transform.childCount; i++)
            {
                SetLayerRecursively(root.transform.GetChild(i).gameObject, layer);
            }
        }

        private void OnSlotToggled(int index, bool isOn)
        {
            if (_refreshing || _controller == null)
            {
                return;
            }

            if (!isOn)
            {
                if (index != _controller.SelectedSlot)
                {
                    return;
                }

                // Clicking the already-selected pill reloads its saved contents. Keep the radio
                // pill on without re-notifying, because Toggle would otherwise simply turn off.
                if (index < _slotToggles.Count)
                {
                    _slotToggles[index].SetIsOnWithoutNotify(true);
                }
            }

            var result = _controller.Select(index);
            Refresh(result.Message);
        }

        private void SelectRelative(int offset)
        {
            if (_controller == null)
            {
                return;
            }

            var next = (_controller.SelectedSlot + offset) % PresetConstants.SlotCount;
            if (next < 0)
            {
                next += PresetConstants.SlotCount;
            }

            var result = _controller.Select(next);
            Refresh(result.Message);
        }

        private void SaveSelected()
        {
            if (_controller == null)
            {
                return;
            }

            var result = _controller.SaveSelected();
            Refresh(result.Message);
        }

        private void EditSelected()
        {
            if (_controller == null)
            {
                return;
            }

            var slotIndex = _controller.SelectedSlot;
            if (!_controller.IsSlotOccupied(slotIndex))
            {
                return;
            }

            try
            {
                OpenEditDialog(slotIndex);
            }
            catch (Exception exception)
            {
                _log?.LogError("Rule Presets: could not open the preset editor: " + exception);
                Refresh("Could Not Open Preset Editor");
            }
        }

        private void OpenEditDialog(int slotIndex)
        {
            RestoreClearButtonStyle();
            var options = new FullScreenMessage.TextFieldOptions(
                new FullScreenMessage.MessageOptions(
                    "Set a name for this preset or clear its saved rules.",
                    "Edit Preset " + (slotIndex + 1)),
                "Preset Name",
                _controller.GetName(slotIndex),
                false,
                PresetNames.MaxLength);

            FullScreenMessage.ShowTextField(
                options,
                new FullScreenMessage.ButtonEntry("Save Name", () => SubmitName(slotIndex), submit: true),
                new FullScreenMessage.ButtonEntry("Clear Preset", () => ConfirmClear(slotIndex)),
                new FullScreenMessage.ButtonEntry("Cancel", CancelDialog, cancel: true));
            StyleClearButtonLikeCancel();
            StartCoroutine(FocusNameFieldNextFrame());
        }

        private IEnumerator FocusNameFieldNextFrame()
        {
            yield return null;
            if (!FullScreenMessage.IsDisplayingAnyMessage || FullScreenMessageInputField == null)
            {
                yield break;
            }

            var input = FullScreenMessageInputField.GetValue(FullScreenMessage.Instance) as TMP_InputField;
            if (input != null && input.gameObject.activeInHierarchy && input.interactable)
            {
                input.ActivateInputField();
                input.MoveTextEnd(false);
            }
        }

        private void SubmitName(int slotIndex)
        {
            var rawName = FullScreenMessage.InputFieldText;
            RestoreClearButtonStyle();
            FullScreenMessage.Hide();
            var result = _controller.RenameSlot(slotIndex, rawName);
            Refresh(result.Message);
        }

        private void ConfirmClear(int slotIndex)
        {
            RestoreClearButtonStyle();
            var displayName = _controller.GetDisplayName(slotIndex);
            FullScreenMessage.Show(
                new FullScreenMessage.MessageOptions(
                    "Clear \"" + displayName +
                    "\"? Its saved rules and name will be removed. Your current rules will stay unchanged.",
                    "Clear Preset " + (slotIndex + 1),
                    useWarningColors: true),
                new FullScreenMessage.ButtonEntry(
                    "Clear Preset",
                    () => ClearSlot(slotIndex)),
                new FullScreenMessage.ButtonEntry("Cancel", CancelDialog, cancel: true));
            StyleClearButtonLikeCancel();
        }

        /// <summary>
        /// FullScreenMessage buttons have per-slot default art. Copy the Cancel button's sprite,
        /// material, and tint state so Clear Preset is the same neutral style in both dialogs.
        /// </summary>
        private static void StyleClearButtonLikeCancel()
        {
            RestoreClearButtonStyle();
            var dialog = FullScreenMessage.Instance;
            if (dialog == null)
            {
                return;
            }

            FullScreenMessageButton clear = null;
            FullScreenMessageButton cancel = null;
            var buttons = dialog.GetComponentsInChildren<FullScreenMessageButton>(includeInactive: true);
            for (var i = 0; i < buttons.Length; i++)
            {
                var entry = buttons[i];
                if (entry == null || !entry.gameObject.activeInHierarchy)
                {
                    continue;
                }

                var text = FullScreenMessageButtonText?.GetValue(entry) as TMP_Text;
                if (text == null)
                {
                    continue;
                }

                if (text.text == "Clear Preset")
                {
                    clear = entry;
                }
                else if (text.text == "Cancel")
                {
                    cancel = entry;
                }
            }

            if (clear == null || cancel == null || clear.Button == null || cancel.Button == null)
            {
                return;
            }

            var clearButton = clear.Button;
            var cancelButton = cancel.Button;
            var clearImage = FullScreenMessageButtonBackground?.GetValue(clear) as Image;
            var cancelImage = FullScreenMessageButtonBackground?.GetValue(cancel) as Image;
            var clearText = FullScreenMessageButtonText?.GetValue(clear) as TMP_Text;
            var cancelText = FullScreenMessageButtonText?.GetValue(cancel) as TMP_Text;

            _styledClearStyle = new ClearButtonStyleSnapshot
            {
                Button = clearButton,
                Colors = clearButton.colors,
                SpriteState = clearButton.spriteState,
                Transition = clearButton.transition,
                Background = clearImage,
                Sprite = clearImage == null ? null : clearImage.sprite,
                ImageType = clearImage == null ? Image.Type.Simple : clearImage.type,
                ImageColor = clearImage == null ? Color.white : clearImage.color,
                ImageMaterial = clearImage == null ? null : clearImage.material,
                PixelsPerUnitMultiplier = clearImage == null ? 1f : clearImage.pixelsPerUnitMultiplier,
                PreserveAspect = clearImage != null && clearImage.preserveAspect,
                Text = clearText,
                FontMaterial = clearText == null ? null : clearText.fontSharedMaterial,
                TextColor = clearText == null ? Color.white : clearText.color,
                TextStyle = clearText == null ? FontStyles.Normal : clearText.fontStyle
            };

            clearButton.colors = cancelButton.colors;
            clearButton.spriteState = cancelButton.spriteState;
            clearButton.transition = cancelButton.transition;

            if (clearImage != null && cancelImage != null)
            {
                clearImage.sprite = cancelImage.sprite;
                clearImage.type = cancelImage.type;
                clearImage.color = cancelImage.color;
                clearImage.material = cancelImage.material;
                clearImage.pixelsPerUnitMultiplier = cancelImage.pixelsPerUnitMultiplier;
                clearImage.preserveAspect = cancelImage.preserveAspect;
            }

            if (clearText != null && cancelText != null)
            {
                clearText.fontSharedMaterial = cancelText.fontSharedMaterial;
                clearText.color = cancelText.color;
                clearText.fontStyle = cancelText.fontStyle;
            }
        }

        private static void RestoreClearButtonStyle()
        {
            var snapshot = _styledClearStyle;
            if (snapshot == null)
            {
                return;
            }

            _styledClearStyle = null;
            if (snapshot.Button == null)
            {
                return;
            }

            snapshot.Button.colors = snapshot.Colors;
            snapshot.Button.spriteState = snapshot.SpriteState;
            snapshot.Button.transition = snapshot.Transition;
            if (snapshot.Background != null)
            {
                snapshot.Background.sprite = snapshot.Sprite;
                snapshot.Background.type = snapshot.ImageType;
                snapshot.Background.color = snapshot.ImageColor;
                snapshot.Background.material = snapshot.ImageMaterial;
                snapshot.Background.pixelsPerUnitMultiplier = snapshot.PixelsPerUnitMultiplier;
                snapshot.Background.preserveAspect = snapshot.PreserveAspect;
            }

            if (snapshot.Text != null)
            {
                snapshot.Text.fontSharedMaterial = snapshot.FontMaterial;
                snapshot.Text.color = snapshot.TextColor;
                snapshot.Text.fontStyle = snapshot.TextStyle;
            }
        }

        private static void CancelDialog()
        {
            RestoreClearButtonStyle();
            FullScreenMessage.Hide();
        }

        private void ClearSlot(int slotIndex)
        {
            RestoreClearButtonStyle();
            FullScreenMessage.Hide();
            var result = _controller.ClearSlot(slotIndex);
            Refresh(result.Message);
        }

        private void OnDestroy()
        {
            RestoreClearButtonStyle();
            ReleaseReservedLayout();
        }

        private void ReleaseReservedLayout()
        {
            var layout = _reservedLayout;
            _reservedLayout = null;
            if (layout == null)
            {
                return;
            }

            var padding = layout.padding;
            padding.top = _originalTopPadding;
            layout.padding = padding;
        }

        private static Color Rgb(byte red, byte green, byte blue)
        {
            return new Color(red / 255f, green / 255f, blue / 255f, 1f);
        }
    }
}
