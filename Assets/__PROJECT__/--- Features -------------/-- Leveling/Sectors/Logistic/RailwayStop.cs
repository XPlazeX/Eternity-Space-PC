using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

public class RailwayStop : MonoBehaviour
{
    [FormerlySerializedAs("nextStop"), SerializeField] private RailwayStop _nextStop;
    [FormerlySerializedAs("go"), SerializeField] private bool _go;
    [FormerlySerializedAs("goIndicator"), SerializeField] private GameObject _goIndicator;
    [FormerlySerializedAs("stopIndicator"), SerializeField] private GameObject _stopIndicator;
    [FormerlySerializedAs("onSetGoState"), SerializeField] private UnityEvent _onSetGoState;
    [FormerlySerializedAs("onSetStopState"), SerializeField] private UnityEvent _onSetStopState;

    public RailwayStop NextStop => _nextStop;
    public bool CanGo => _go;

    void Awake()
    {
        UpdateIndicators();
    }

    public void SetGoState(bool goState)
    {
        if (_go == goState)
        {
            UpdateIndicators();
            return;
        }

        _go = goState;
        UpdateIndicators();

        if (_go)
            _onSetGoState?.Invoke();
        else
            _onSetStopState?.Invoke();
    }

    private void UpdateIndicators()
    {
        if (_goIndicator != null)
            _goIndicator.SetActive(_go);
        if (_stopIndicator != null)
            _stopIndicator.SetActive(!_go);
    }

    void OnValidate()
    {
        UpdateIndicators();
    }
}
