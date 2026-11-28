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
        private Vector2 basePosition, lastOffset;

        internal void Sync(Minimap? map, bool visible, string text, Vector2 offset, ConfigEntry<bool> enabled)
        {
            if (!map) { Dispose(); return; }
            if (owner != map) Dispose();
            if (!toggle && visible) Create(map!, enabled);
            if (!toggle) return;
            toggle!.gameObject.SetActive(visible);
            toggle.SetIsOnWithoutNotify(enabled.Value);
            if (label && label!.text != text) label.text = text;
            // Native labels can finish auto-sizing after the map opens. Follow their rendered size, never shrink our text to fit.
            if (label && nativeLabel && label!.fontSize != nativeLabel!.fontSize)
                label.fontSize = nativeLabel.fontSize;
            if (offset != lastOffset)
            {
                ((RectTransform)toggle.transform).anchoredPosition = basePosition + offset;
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

            var clone = Object.Instantiate(source.gameObject, parent);
            clone.name = "DudeWheresMyBoatToggle";
            clone.SetActive(false);
            foreach (var component in clone.GetComponentsInChildren<Component>(true))
            {
                if (!component || (component.GetType().Name != "Localize" && component.GetType().Name != "UITooltip")) continue;
                if (component is Behaviour behaviour) behaviour.enabled = false;
                Object.Destroy(component);
            }
            toggle = clone.GetComponent<Toggle>();
            toggle.group = null;
            toggle.onValueChanged = new Toggle.ToggleEvent();
            toggle.SetIsOnWithoutNotify(enabled.Value);
            toggle.onValueChanged.AddListener(value => enabled.Value = value);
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
            float sourceY = parent.InverseTransformPoint(sourceRect.position).y;
            basePosition = sourceRect.anchoredPosition + new Vector2(0, top - sourceY + spacing);
            rect.anchoredPosition = basePosition;
            lastOffset = Vector2.zero;
            owner = map;
        }

        private static bool TargetsMap(Toggle control, Minimap map)
        {
            for (int i = 0; i < control.onValueChanged.GetPersistentEventCount(); i++)
                if (control.onValueChanged.GetPersistentTarget(i) == map) return true;
            return false;
        }

        internal void Dispose()
        {
            if (toggle) { toggle!.gameObject.SetActive(false); Object.Destroy(toggle.gameObject); }
            toggle = null; label = null; nativeLabel = null; owner = null;
        }
    }
}
