using BepInEx.Configuration;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DudeWheresMyBoat
{
    // Reuses the game's checkbox styling and joins the same column as the native and Portal Lines map controls.
    internal sealed class MapToggle
    {
        private Minimap? owner;
        private Toggle? toggle;
        private TMP_Text? label;
        private TMP_Text? nativeLabel;
        private RectTransform? row;
        private Vector2 basePosition, lastOffset;

        internal void Sync(Minimap? map, bool visible, string text, Vector2 offset, ConfigEntry<bool> enabled)
        {
            if (!map) { Dispose(); return; }
            if (owner != map) Dispose();
            if (!toggle && visible) Create(map!, enabled);
            if (!toggle) return;
            row!.gameObject.SetActive(visible);
            toggle!.SetIsOnWithoutNotify(enabled.Value);
            if (label && label!.text != text) label.text = text;
            // Native labels can finish auto-sizing after the map opens. Follow their rendered size, never shrink our text to fit.
            if (label && nativeLabel && label!.fontSize != nativeLabel!.fontSize)
                label.fontSize = nativeLabel.fontSize;
            if (offset != lastOffset)
            {
                row.anchoredPosition = basePosition + offset;
                lastOffset = offset;
            }
        }

        private void Create(Minimap map, ConfigEntry<bool> enabled)
        {
            if (!map.m_publicPosition || !map.m_largeRoot) return;
            var source = map.m_publicPosition;
            var sourceRect = source.transform as RectTransform;
            var parent = source.transform.parent as RectTransform;
            if (!sourceRect || !parent) return;
            var style = CartographyToggle(map);
            if (!style) return;

            // The native row may wrap its Toggle in a background panel. Clone the whole row, not just the button.
            var template = CartographyRow(map, style!);

            float column = parent!.InverseTransformPoint(sourceRect!.position).x;
            float top = parent.InverseTransformPoint(sourceRect.position).y;
            var nativeRows = new List<float>();
            var allRows = new List<float>();
            foreach (var control in map.m_largeRoot.GetComponentsInChildren<Toggle>(true))
            {
                if (!control.gameObject.activeSelf) continue;
                var position = parent.InverseTransformPoint(control.transform.position);
                if (Mathf.Abs(position.x - column) <= Mathf.Max(40f, sourceRect.rect.width / 2f))
                {
                    top = Mathf.Max(top, position.y);
                    allRows.Add(position.y);
                    if (control == source || TargetsMap(control, map)) nativeRows.Add(position.y);
                }
            }
            float spacing = MapToggleLayout.RowSpacing(nativeRows);
            if (spacing <= 0) spacing = MapToggleLayout.RowSpacing(allRows);
            if (spacing <= 0) spacing = Mathf.Max(24f, sourceRect.rect.height + 6f);

            var clone = Object.Instantiate(template, parent);
            clone.name = "DudeWheresMyBoatToggle";
            clone.SetActive(false);
            foreach (var component in clone.GetComponentsInChildren<Component>(true))
            {
                if (!component || (component.GetType().Name != "Localize" && component.GetType().Name != "UITooltip")) continue;
                if (component is Behaviour behaviour) behaviour.enabled = false;
                Object.Destroy(component);
            }
            toggle = clone.GetComponentInChildren<Toggle>(true);
            toggle.name = "DudeWheresMyBoatToggle";
            toggle.interactable = true;
            toggle.group = null;
            toggle.onValueChanged = new Toggle.ToggleEvent();
            toggle.SetIsOnWithoutNotify(enabled.Value);
            toggle.onValueChanged.AddListener(value => enabled.Value = value);
            toggle.gameObject.SetActive(true);
            label = clone.GetComponentInChildren<TMP_Text>(true);
            nativeLabel = source.GetComponentInChildren<TMP_Text>(true);
            if (label)
            {
                label!.enableAutoSizing = false;
                if (nativeLabel) label.fontSize = nativeLabel!.fontSize;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Overflow;
            }
            var rect = (RectTransform)clone.transform;
            var buttonPosition = parent.InverseTransformPoint(toggle.transform.position);
            basePosition = rect.anchoredPosition + new Vector2(column - buttonPosition.x, top + spacing - buttonPosition.y);
            rect.anchoredPosition = basePosition;
            row = rect;
            lastOffset = Vector2.zero;
            owner = map;
        }

        private static Toggle? CartographyToggle(Minimap map)
        {
            foreach (var control in map.m_largeRoot.GetComponentsInChildren<Toggle>(true))
                for (int i = 0; i < control.onValueChanged.GetPersistentEventCount(); i++)
                    if (control.onValueChanged.GetPersistentTarget(i) == map
                        && control.onValueChanged.GetPersistentMethodName(i) == "OnToggleSharedMapData")
                        return control;
            // Also supports an inactive cartography hint with no shared data yet.
            return map.m_sharedMapHint ? map.m_sharedMapHint.GetComponentInChildren<Toggle>(true)
                ?? map.m_sharedMapHint.GetComponentInParent<Toggle>(true) : null;
        }

        private static GameObject CartographyRow(Minimap map, Toggle control)
        {
            if (map.m_sharedMapHint && control.transform.IsChildOf(map.m_sharedMapHint.transform)
                && map.m_sharedMapHint.GetComponentsInChildren<Toggle>(true).Length == 1)
                return map.m_sharedMapHint;
            // Some layouts put the row's background beside the Toggle rather than on the hint itself.
            for (var parent = control.transform.parent; parent && parent != map.m_largeRoot.transform; parent = parent.parent)
            {
                if (parent.GetComponentsInChildren<Toggle>(true).Length != 1) break;
                foreach (var image in parent.GetComponentsInChildren<Image>(true))
                    if (!image.transform.IsChildOf(control.transform)) return parent.gameObject;
            }
            return control.gameObject;
        }

        private static bool TargetsMap(Toggle control, Minimap map)
        {
            for (int i = 0; i < control.onValueChanged.GetPersistentEventCount(); i++)
                if (control.onValueChanged.GetPersistentTarget(i) == map) return true;
            return false;
        }

        internal void Dispose()
        {
            if (row) { row!.gameObject.SetActive(false); Object.Destroy(row.gameObject); }
            toggle = null; label = null; nativeLabel = null; row = null; owner = null;
        }
    }
}
