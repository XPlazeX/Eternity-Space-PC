using System;
using BoardUI;
using UnityEngine;

public class MainBoardPageCanvas : BoardPageCanvas
{
    [Serializable]
    private struct StartingFolder
    {
        public KnoweledgeNode node;
        public KnoweledgeNodeBubble bubble;
    }

    [Header("Prepared starting folders (right side)")]
    [Tooltip("Assign scene bubbles; MainPage never instantiates them.")]
    [SerializeField] private StartingFolder[] startingFolders = new StartingFolder[0];
    [Header("Map (left side)")]
    [SerializeField] private KnoweledgeNodeBubble mapBubble;
    [SerializeField] private Sprite mapIcon;
    [SerializeField] private string mapTitle = "Карта";
    [Tooltip("Degrees from the left direction: positive is up, negative is down.")]
    [SerializeField, Range(-90f, 90f)] private float mapAngle = 25f;
    [Header("Cargo hold (left side)")]
    [SerializeField] private KnoweledgeNodeBubble cargoBubble;
    [SerializeField, Range(-90f, 90f)] private float cargoAngle = -25f;
    [Tooltip("Optional: otherwise use Player.PlayerObject's inventory.")]
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private Sprite emptyCargoIcon;
    [SerializeField] private string emptyCargoTitle = "Трюм пуст";

    private BoardPageRenderer boardPageRenderer;
    private InventoryBody displayedCargo;
    private bool cargoInitialized;

    public void Initialize(BoardPageRenderer boardPageRenderer)
    {
        this.boardPageRenderer = boardPageRenderer;
        foreach (StartingFolder folder in startingFolders)
            HideBubble(folder.bubble);

        HideBubble(mapBubble);
        HideBubble(cargoBubble);
    }

    public void PrepareBubbles(float maxAngle, Action<KnoweledgeNodeBubble, Vector3> registerBubble)
    {
        int count = 0;
        foreach (StartingFolder folder in startingFolders)
            if (folder.node != null && folder.bubble != null)
                count++;

        int index = 0;
        foreach (StartingFolder folder in startingFolders)
        {
            if (folder.node == null || folder.bubble == null)
                continue;

            KnoweledgeNode node = folder.node;
            KnoweledgeNodeBubble bubble = folder.bubble;
            bubble.Setup(node, () => boardPageRenderer.OpenFromBubble(node, bubble));
            float angle = BoardPageRenderer.GetSectorCenterAngle(index++, count, maxAngle);
            registerBubble(bubble, GetDirection(angle, true));
        }

        if (mapBubble != null)
        {
            mapBubble.Setup(mapIcon, mapTitle, () => boardPageRenderer.OpenMapFromBubble(mapBubble));
            registerBubble(mapBubble, GetDirection(mapAngle, false));
        }

        if (cargoBubble != null)
        {
            RefreshCargo(true);
            registerBubble(cargoBubble, GetDirection(cargoAngle, false));
        }
    }

    protected override void Update()
    {
        base.Update();
        if (boardPageRenderer != null && boardPageRenderer.IsMainPage && !boardPageRenderer.IsTransitioning)
            RefreshCargo(false);
    }

    private void RefreshCargo(bool force)
    {
        if (cargoBubble == null)
            return;

        PlayerInventory inventory = GetInventory();
        InventoryBody cargo = inventory == null ? null : inventory.HoldingInventoryBody;
        if (!force && cargoInitialized && ReferenceEquals(cargo, displayedCargo))
            return;

        displayedCargo = cargo;
        cargoInitialized = true;
        KnoweledgeNode node = cargo == null ? null : cargo.HoldingKnoweledgeNode;
        cargoBubble.Setup(
            node == null ? emptyCargoIcon : node.icon,
            node == null ? (cargo == null ? emptyCargoTitle : cargo.name) : node.localizedName,
            OpenCargo, DropCargo);
    }

    private void OpenCargo()
    {
        PlayerInventory inventory = GetInventory();
        InventoryBody cargo = inventory == null ? null : inventory.HoldingInventoryBody;
        if (cargo != null && cargo.HoldingKnoweledgeNode != null)
            boardPageRenderer.OpenFromBubble(cargo.HoldingKnoweledgeNode, cargoBubble);
    }

    private void DropCargo()
    {
        PlayerInventory inventory = GetInventory();
        if (inventory == null || !inventory.TryDrop(out InventoryBody ib))
            return;

        RefreshCargo(true);
        boardPageRenderer.CloseBoard();
    }

    private PlayerInventory GetInventory()
    {
        if (playerInventory != null)
            return playerInventory;

        return Player.PlayerObject == null ? null : Player.PlayerObject.GetComponentInChildren<PlayerInventory>();
    }

    private static Vector3 GetDirection(float angle, bool right)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector3((right ? 1f : -1f) * Mathf.Cos(radians), Mathf.Sin(radians), 0f);
    }

    private static void HideBubble(KnoweledgeNodeBubble bubble)
    {
        if (bubble == null)
            return;

        bubble.SetInteractable(false);
        bubble.SetAlpha(0f);
    }
}
