using BoardUI;
using UnityEngine;

public class InventoryBody : ManipulatingBody
{
    [SerializeField] private string inventoryId = "_inventoryBody";
    [SerializeField] private bool fragile = false;
    [SerializeField] private KnoweledgeNode _knoweledgeNode;

    public bool IsFragile => fragile;
    public string InventoryId => inventoryId;
    public KnoweledgeNode HoldingKnoweledgeNode => _knoweledgeNode;
}
