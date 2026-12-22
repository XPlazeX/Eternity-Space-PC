using UnityEngine;
using UnityEngine.UI;

public class InventoryIcon : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private LocalInventory bindedInventory;
    [SerializeField] private Sprite emptySprite;

    void OnValidate()
    {
        if (icon == null && GetComponent<Image>() != null)
        {
            icon = GetComponent<Image>();
        }
    }

    private void OnEnable() {
        if (bindedInventory == null) return;

        bindedInventory.StateChanged += OnInventoryStateChanged;
        OnInventoryStateChanged();
    }

    void OnDisable()
    {
        if (bindedInventory == null) return;

        bindedInventory.StateChanged -= OnInventoryStateChanged;
    }

    private void OnInventoryStateChanged()
    {
        InventoryBody inventoryBody = bindedInventory.HoldingInventoryBody;

        if (inventoryBody == null)
        {
            icon.sprite = emptySprite;
        } else
        {
            icon.sprite = inventoryBody.HoldingKnoweledgeNode.icon;
        }
    }
}
