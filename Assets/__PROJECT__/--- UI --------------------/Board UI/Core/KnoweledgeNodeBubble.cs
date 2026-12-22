using TMPro;
using UnityEngine;
using UnityEngine.UI;
using BoardUI;
using UnityEngine.Events;

public class KnoweledgeNodeBubble : MonoBehaviour
{
    [SerializeField] private Transform movingTransform;
    [SerializeField] private Transform iconSizingTransform;
    [SerializeField] private Image iconImage;
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private CanvasGroup canvasGroup;

    private UnityAction secondaryClick;

    public Transform MovingTransform => movingTransform == null ? transform : movingTransform;
    public Transform IconSizingTransform => iconSizingTransform == null ? transform : iconSizingTransform;

    public void Setup(KnoweledgeNode node, UnityAction onClick, UnityAction onSecondaryClick = null)
    {
        Setup(node.icon, node.localizedName, onClick, onSecondaryClick);
    }

    public void Setup(Sprite icon, string title, UnityAction onClick, UnityAction onSecondaryClick = null)
    {
        iconImage.sprite = icon;
        titleLabel.text = title;
        secondaryClick = onSecondaryClick;

        button.onClick.RemoveAllListeners();
        if (onClick != null)
            button.onClick.AddListener(onClick);
    }

    public bool TrySecondaryClick()
    {
        if (secondaryClick == null || !button.IsActive() || !button.IsInteractable())
            return false;

        secondaryClick.Invoke();
        return true;
    }

    public void SetInteractable(bool value)
    {
        button.interactable = value;
        canvasGroup.interactable = value;
        canvasGroup.blocksRaycasts = value;
    }

    public void SetAlpha(float value)
    {
        canvasGroup.alpha = value;
    }
}
