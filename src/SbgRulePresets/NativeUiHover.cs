using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SbgRulePresets
{
    /// <summary>Reuses the game's existing Highlight child for pointer hover feedback.</summary>
    internal sealed class NativeUiHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private CanvasGroup _highlight;

        private void Awake()
        {
            FindHighlight();
        }

        private void OnEnable()
        {
            FindHighlight();
            SetHighlight(0f);
        }

        private void OnDisable()
        {
            SetHighlight(0f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            var selectable = GetComponent<Selectable>();
            if (selectable == null || selectable.IsInteractable())
            {
                SetHighlight(1f);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetHighlight(0f);
        }

        private void FindHighlight()
        {
            if (_highlight != null)
            {
                return;
            }

            var child = transform.Find("Highlight");
            if (child != null)
            {
                _highlight = child.GetComponent<CanvasGroup>();
            }
        }

        private void SetHighlight(float alpha)
        {
            if (_highlight != null)
            {
                _highlight.alpha = alpha;
            }
        }
    }
}
