using UnityEngine;

public class SectorEnergyPrismEmitter : MonoBehaviour
{
    [SerializeField] private SectorEnergySource senergySource;
    [SerializeField] private Transform rotatingTransform;
    [SerializeField] private LayerMask raycastMask;
    [Header("Visual")]
    [SerializeField] private LineRenderer activeLineRenderer;
    [SerializeField] private LineRenderer emptyLineRenderer;

    private SectorEnergyPrismReceiver _connectedReceiver;

    private void Awake()
    {
        if (rotatingTransform == null)
            rotatingTransform = transform;

        ShowEmptyLine();
    }

    private void Update()
    {
        UpdateRay();
    }

    private void OnDisable()
    {
        DisconnectCurrentReceiver();

        if (activeLineRenderer != null)
            activeLineRenderer.enabled = false;

        if (emptyLineRenderer != null)
            emptyLineRenderer.enabled = false;
    }

    private void UpdateRay()
    {
        if (rotatingTransform == null)
            return;

        Vector3 origin = rotatingTransform.position;
        Vector3 direction = rotatingTransform.up;
        RaycastHit2D hit = Physics2D.Raycast(origin, direction, Mathf.Infinity, raycastMask);

        SectorEnergyPrismReceiver receiver = null;
        if (hit.collider != null && hit.collider.GetComponent<_SectorEnergyPrismBlocker>() == null)
            receiver = hit.collider.GetComponent<SectorEnergyPrismReceiver>();

        if (receiver == null || receiver.EnergyPort == null)
        {
            DisconnectCurrentReceiver();
            ShowEmptyLine();
            return;
        }

        if (!TryKeepOrConnect(receiver))
        {
            ShowEmptyLine();
            return;
        }

        ShowActiveLine(origin, hit.point);
    }

    private bool TryKeepOrConnect(SectorEnergyPrismReceiver receiver)
    {
        if (senergySource == null)
            return false;

        if (_connectedReceiver == receiver && senergySource.ConnectedPort == receiver.EnergyPort)
            return true;

        DisconnectCurrentReceiver();

        if (senergySource.IsConnectedToPort || !senergySource.TryConnect(receiver.EnergyPort))
            return false;

        _connectedReceiver = receiver;
        return true;
    }

    private void DisconnectCurrentReceiver()
    {
        if (_connectedReceiver != null && senergySource != null &&
            senergySource.ConnectedPort == _connectedReceiver.EnergyPort)
        {
            senergySource.Disconnect();
        }

        _connectedReceiver = null;
    }

    private void ShowEmptyLine()
    {
        if (activeLineRenderer != null)
            activeLineRenderer.enabled = false;

        if (emptyLineRenderer == null || rotatingTransform == null)
            return;

        emptyLineRenderer.enabled = true;
        emptyLineRenderer.transform.position = rotatingTransform.position;
        emptyLineRenderer.transform.up = rotatingTransform.up;
    }

    private void ShowActiveLine(Vector3 start, Vector3 end)
    {
        if (emptyLineRenderer != null)
            emptyLineRenderer.enabled = false;

        if (activeLineRenderer == null)
            return;

        activeLineRenderer.enabled = true;
        activeLineRenderer.positionCount = 2;

        if (activeLineRenderer.useWorldSpace)
        {
            activeLineRenderer.SetPosition(0, start);
            activeLineRenderer.SetPosition(1, end);
        }
        else
        {
            Transform lineTransform = activeLineRenderer.transform;
            activeLineRenderer.SetPosition(0, lineTransform.InverseTransformPoint(start));
            activeLineRenderer.SetPosition(1, lineTransform.InverseTransformPoint(end));
        }
    }
}
