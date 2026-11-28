using BepInEx.Configuration;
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
            foreach (var control in map.m_largeRoot.GetComponentsInChildren<Toggle>(true))
            {
                if (!control.gameObject.activeSelf) continue;
                var position = parent.InverseTransformPoint(control.transform.position);
                if (Mathf.Abs(position.x - column) <= Mathf.Max(40f, sourceRect.rect.width / 2f))
                    top = Mathf.Max(top, position.y);
            }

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
            if (label)
            {
                label!.enableAutoSizing = true;
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = Mathf.Min(12f, label.fontSize);
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            var rect = (RectTransform)clone.transform;
            float sourceY = parent.InverseTransformPoint(sourceRect.position).y;
            basePosition = sourceRect.anchoredPosition + new Vector2(0, top - sourceY + Mathf.Max(24f, sourceRect.rect.height + 6f));
            rect.anchoredPosition = basePosition;
            lastOffset = Vector2.zero;
            owner = map;
        }

        internal void Dispose()
        {
            if (toggle) Object.Destroy(toggle!.gameObject);
            toggle = null; label = null; owner = null;
        }
    }
}
