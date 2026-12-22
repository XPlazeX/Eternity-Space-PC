using UnityEngine;

public class PlayerInventory : LocalInventory
{

#if UNITY_EDITOR
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.I))
        {
            if (_holdingInventoryBody != null)
            {
                TryDrop(out InventoryBody ib);
            }
        }
    }
#endif

}
