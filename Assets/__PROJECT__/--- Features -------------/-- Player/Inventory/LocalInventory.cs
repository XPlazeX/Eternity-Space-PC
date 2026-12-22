using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class LocalInventory : MonoBehaviour
{
    public UnityAction StateChanged;

    [SerializeField] private bool active = true;
    [SerializeField] private InventoryDock inventoryDock;
    [SerializeField] private bool hideDockedObject = false;
    [SerializeField] private bool strongGrip;
    [SerializeField] private bool tryDropBeforeDestroy = true;
    [SerializeField] private float dropDistance = 0.3f;
    [SerializeField] private float stabilizeSpeed = 4f;
    [SerializeField] private GameObject dockedIndicator;
    [SerializeField] private GameObject emptyIndicator;
    [Space()]
    [SerializeField] private UnityEvent onPutted;
    [SerializeField] private UnityEvent onDropped;
    [Header("Доступ")]
    [SerializeField] private AccessListedMode accessListedMode;
    [SerializeField] private string[] accessList;

    protected InventoryBody _holdingInventoryBody;
    protected bool _wasManipulating;

    public InventoryBody HoldingInventoryBody => _holdingInventoryBody;
    public bool IsFull => _holdingInventoryBody != null;

    void Start()
    {
        if (_holdingInventoryBody == null)
        {
            dockedIndicator.SetActive(false);
            emptyIndicator.SetActive(true);
        }
    }

    void Update()
    {
        if (!active || _holdingInventoryBody == null || strongGrip || hideDockedObject) return;

        if ((_holdingInventoryBody.transform.position - inventoryDock.transform.position).sqrMagnitude > dropDistance * dropDistance)
        {
            TryDrop(out InventoryBody ib);
        }
        else if (!_holdingInventoryBody.IsManipulating && (_holdingInventoryBody.transform.position - inventoryDock.transform.position).sqrMagnitude > 0.001f)
        {
            _holdingInventoryBody.transform.position = Vector2.Lerp(_holdingInventoryBody.transform.position, inventoryDock.transform.position, stabilizeSpeed * ESTime.worldDeltaTime);
        }
        else if (!_holdingInventoryBody.IsManipulating)
        {
            _holdingInventoryBody.transform.position = inventoryDock.transform.position;
        }
    }

    public bool TryPut(InventoryBody inventoryBody)
    {
        if (!CanPut(inventoryBody)) return false;

        _holdingInventoryBody = inventoryBody;
        _holdingInventoryBody.transform.SetParent(inventoryDock.transform);
        _holdingInventoryBody.transform.localPosition = Vector3.zero;
        if (hideDockedObject)
        {
            _holdingInventoryBody.gameObject.SetActive(false);
        }

        ReserveManipulating();

        dockedIndicator.SetActive(true);
        emptyIndicator.SetActive(false);
        StateChanged?.Invoke();
        onPutted?.Invoke();
            
        return true;    
    }

    public bool TryDrop(out InventoryBody droppedBody)
    {
        droppedBody = null;
        if (_holdingInventoryBody == null) return false;

        _holdingInventoryBody.transform.SetParent(null);
        if (hideDockedObject)
        {
            _holdingInventoryBody.gameObject.SetActive(true);
        }

        ReleaseManipulating();

        dockedIndicator.SetActive(false);
        emptyIndicator.SetActive(true);

        droppedBody = _holdingInventoryBody;
        _holdingInventoryBody = null;

        StateChanged?.Invoke();
        onDropped?.Invoke();
        return true;
    }

    public bool CanDrop() => _holdingInventoryBody != null;
    public bool CanPut(InventoryBody inventoryBody) => active 
        && _holdingInventoryBody == null 
        && inventoryBody != null
        && inventoryBody.InventoryId != _holdingInventoryBody?.InventoryId
        && CompareAccess(inventoryBody);

    private void ReserveManipulating()
    {
        if (_holdingInventoryBody == null) return;

        _wasManipulating = !_holdingInventoryBody.IsLocked;

        if (hideDockedObject || strongGrip)
        {
            _holdingInventoryBody.Lock();
        }
    }

    private void ReleaseManipulating()
    {
        if (_holdingInventoryBody == null) return;

        if (_wasManipulating)
        {
            _holdingInventoryBody.Unlock();
        }
    }

    private bool CompareAccess(InventoryBody inventoryBody)
    {
        string id = inventoryBody.InventoryId;

        switch (accessListedMode)
        {
            case AccessListedMode.BlackList:
                return !accessList.Contains(id);
            case AccessListedMode.WhiteList:
                return accessList.Contains(id);
            default:
                return true;
        }
    }

    public void ToggleActive(bool tog)
    {
        active = tog;
        if (!active)
        {
            TryDrop(out InventoryBody ib);
            dockedIndicator.SetActive(false);
            emptyIndicator.SetActive(false);
        } else
        {
            dockedIndicator.SetActive(_holdingInventoryBody != null);
            emptyIndicator.SetActive(_holdingInventoryBody == null);
        }
    }

    void OnDestroy()
    {
        if (!tryDropBeforeDestroy || _holdingInventoryBody == null || _holdingInventoryBody.IsFragile) return;

        TryDrop(out InventoryBody ib);
    }
}

public enum AccessListedMode
{
    PublicAccess,
    BlackList,
    WhiteList
}
