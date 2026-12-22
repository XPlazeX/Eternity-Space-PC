using UnityEngine;

public class TrailPrinter : MonoBehaviour
{
    private GameObject _trailObject;
    private float _trailTime;
    private GameObject _copy;

    private void OnEnable() {
        if (_trailObject == null)
        {
            TrailRenderer tr = GetComponentInChildren<TrailRenderer>();

            if (tr != null)
            {
                _trailTime = tr.time;
                _trailObject = tr.gameObject;
                _trailObject.SetActive(false);
            }
        }
    }

    private void LateUpdate() {
        if (_trailObject == null)
            return;

        // Pool objects can be briefly enabled before their final spawn position is set.
        // Creating the trail here prevents it from recording that temporary position.
        if (_copy == null)
            Print();
        else
            _copy.transform.position = transform.position;
    }

    void OnDisable()
    {
        if (_copy != null)
        {
            SelfDestruct selfDestruct = _copy.AddComponent<SelfDestruct>();
            selfDestruct.SetTimer(_trailTime);
            _copy = null;
        }
    }

    private void Print()
    {
        _copy = Instantiate(_trailObject, transform.position, Quaternion.identity);
        _copy.SetActive(true);
    }
}
