using UnityEngine;

public class InventoryDock : MonoBehaviour
{
    [SerializeField] private LocalInventory localInventory;
    [SerializeField] private float magnetSpeed = 4f;
    [SerializeField] private float magnetDropRange = 2f;
    [SerializeField] private GameObject putIndicator;
    [SerializeField] private GameObject dockFilledIndicator;
    [Space()]
    [SerializeField] private InventoryBody initialInventoryBody; 

    private InventoryBody _orderedInventoryBody;
    private bool _magnetting;
    private InventoryBody _magnettingBody;

    void Start()
    {
        putIndicator.SetActive(false);
        dockFilledIndicator.SetActive(false);

        if (initialInventoryBody != null)
        {
            TryMagnetteBody(initialInventoryBody);
        }
    }

    void Update()
    {
        if (_magnetting && _magnettingBody != null)
        {
            if (!localInventory.CanPut(_magnettingBody))
            {
                DropMagnetting();
            }
            else
            {
                _magnettingBody.transform.position = Vector2.Lerp(_magnettingBody.transform.position, transform.position, magnetSpeed * ESTime.worldDeltaTime);

                if ((_magnettingBody.transform.position - transform.position).sqrMagnitude < 0.001f)
                {
                    _magnettingBody.transform.position = transform.position;
                    localInventory.TryPut(_magnettingBody);
                    DropMagnetting();
                }
                else if ((_magnettingBody.transform.position - transform.position).sqrMagnitude > magnetDropRange * magnetDropRange)
                {
                    DropMagnetting();
                }
            }
        }

        if (_orderedInventoryBody == null) return;

        if (PlayerInput.SecondaryFireUp)
        {
            if (localInventory.CanPut(_orderedInventoryBody))
            {
                MagnetteBody(_orderedInventoryBody);
                _orderedInventoryBody = null;
                
                putIndicator.SetActive(false);
                dockFilledIndicator.SetActive(false);

            }
        }
    }

    private void MagnetteBody(InventoryBody inventoryBody)
    {
        _magnetting = true;
        _magnettingBody = inventoryBody;
    }

    private void DropMagnetting()
    {
        _magnetting = false;
        _magnettingBody = null;
    }

    public bool TryMagnetteBody(InventoryBody inventoryBody)
    {
        if (localInventory.CanPut(inventoryBody))
        {
            MagnetteBody(inventoryBody);
            return true;
        }

        return false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        InventoryBody inventoryBody = other.GetComponent<InventoryBody>();
        if (inventoryBody == null || _orderedInventoryBody != null
            || !inventoryBody.IsManipulating) return;

        if (PlayerInput.SecondaryFirePressed)
        {
            if (localInventory.CanPut(inventoryBody))
            {
                _orderedInventoryBody = inventoryBody;
                putIndicator.SetActive(true);
            } else
            {
                dockFilledIndicator.SetActive(true);
            }
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        InventoryBody inventoryBody = other.GetComponent<InventoryBody>();
        if (inventoryBody == null) return;

        putIndicator.SetActive(false);
        dockFilledIndicator.SetActive(false);

        if (_orderedInventoryBody == null) return;

        if (inventoryBody == _orderedInventoryBody)
        {
            _orderedInventoryBody = null;
        }
    }
        

}
