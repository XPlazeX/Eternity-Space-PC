using System.Collections.Generic;
using UnityEngine;

public class SectorEnergyConnector : MonoBehaviour
{
    [SerializeField] private SectorEnergyPort sectorEnergyPort;
    [Header("Manual Connection")]
    [SerializeField] private SectorEnergySource[] manualSectorEnergySources;
    [Header("Automatic Connection")]
    [SerializeField] private bool autoConnect = true;
    [SerializeField] private float autoConnectRadius = 10f;
    [SerializeField] private int maxConnections = 3;
    [SerializeField] private float refreshTime = 0.3f;
    [Header("Visual")]
    [Header("LineRenderer должен быть на дочернем объекте")]
    [SerializeField] private LineRenderer lineRendererSample;

    private float _refreshTimer;
    private readonly List<SectorEnergySource> _automaticSources = new List<SectorEnergySource>();
    private readonly List<SectorEnergySource> _visibleSources = new List<SectorEnergySource>();
    private readonly List<LineRenderer> _lineRenderers = new List<LineRenderer>();

    private void Awake()
    {
        if (lineRendererSample != null)
        {
            _lineRenderers.Add(lineRendererSample);
            lineRendererSample.enabled = false;
        }
    }

    private void OnEnable()
    {
        _refreshTimer = 0f;
        RefreshConnections();
    }

    private void Update()
    {
        _refreshTimer -= Time.deltaTime;
        if (_refreshTimer > 0f)
            return;

        _refreshTimer = Mathf.Max(0.01f, refreshTime);
        RefreshConnections();
    }

    private void LateUpdate()
    {
        DrawConnections();
    }

    private void OnDisable()
    {
        DisconnectOwnedSources();
        SetVisibleLineCount(0);
    }

    private void RefreshConnections()
    {
        if (sectorEnergyPort == null)
            return;

        ConnectManualSources();
        RemoveInvalidAutomaticSources();

        if (!autoConnect)
            return;

        int freeSlots = Mathf.Max(0, maxConnections - _automaticSources.Count);
        if (freeSlots == 0)
            return;

        float radiusSqr = autoConnectRadius * autoConnectRadius;
        SectorEnergySource[] candidates = FindObjectsByType<SectorEnergySource>(FindObjectsSortMode.None);
        System.Array.Sort(candidates, CompareCandidates);

        for (int i = 0; i < candidates.Length && freeSlots > 0; i++)
        {
            SectorEnergySource candidate = candidates[i];
            if (candidate == null || candidate.EnergyProduction <= 0f ||
                candidate.IsConnectedToPort || IsManualSource(candidate))
                continue;

            if ((candidate.transform.position - transform.position).sqrMagnitude > radiusSqr)
                continue;

            if (candidate.TryConnect(sectorEnergyPort))
            {
                _automaticSources.Add(candidate);
                freeSlots--;
            }
        }
    }

    private void ConnectManualSources()
    {
        if (manualSectorEnergySources == null)
            return;

        for (int i = 0; i < manualSectorEnergySources.Length; i++)
        {
            SectorEnergySource source = manualSectorEnergySources[i];
            if (source == null)
                continue;

            if (source.EnergyProduction <= 0f)
            {
                if (source.ConnectedPort == sectorEnergyPort)
                    source.Disconnect();

                continue;
            }

            if (!source.IsConnectedToPort)
                source.TryConnect(sectorEnergyPort);
        }
    }

    private void RemoveInvalidAutomaticSources()
    {
        float radiusSqr = autoConnectRadius * autoConnectRadius;

        for (int i = _automaticSources.Count - 1; i >= 0; i--)
        {
            SectorEnergySource source = _automaticSources[i];
            if (source == null)
            {
                _automaticSources.RemoveAt(i);
                continue;
            }

            bool belongsToThisPort = source.ConnectedPort == sectorEnergyPort;
            bool isOutsideRadius = (source.transform.position - transform.position).sqrMagnitude > radiusSqr;
            bool hasNoEnergyProduction = source.EnergyProduction <= 0f;

            if (!belongsToThisPort)
            {
                _automaticSources.RemoveAt(i);
            }
            else if (isOutsideRadius || hasNoEnergyProduction || !autoConnect)
            {
                source.Disconnect();
                _automaticSources.RemoveAt(i);
            }
        }
    }

    private int CompareCandidates(SectorEnergySource left, SectorEnergySource right)
    {
        if (left == null) return 1;
        if (right == null) return -1;

        float leftDistance = (left.transform.position - transform.position).sqrMagnitude;
        float rightDistance = (right.transform.position - transform.position).sqrMagnitude;
        return leftDistance.CompareTo(rightDistance);
    }

    private bool IsManualSource(SectorEnergySource source)
    {
        if (manualSectorEnergySources == null)
            return false;

        for (int i = 0; i < manualSectorEnergySources.Length; i++)
        {
            if (manualSectorEnergySources[i] == source)
                return true;
        }

        return false;
    }

    private void DrawConnections()
    {
        _visibleSources.Clear();

        if (manualSectorEnergySources != null)
        {
            for (int i = 0; i < manualSectorEnergySources.Length; i++)
            {
                SectorEnergySource source = manualSectorEnergySources[i];
                if (source != null && source.ConnectedPort == sectorEnergyPort && !_visibleSources.Contains(source))
                    _visibleSources.Add(source);
            }
        }

        for (int i = 0; i < _automaticSources.Count; i++)
        {
            SectorEnergySource source = _automaticSources[i];
            if (source != null && source.ConnectedPort == sectorEnergyPort && !_visibleSources.Contains(source))
                _visibleSources.Add(source);
        }

        SetVisibleLineCount(_visibleSources.Count);

        for (int i = 0; i < _visibleSources.Count; i++)
        {
            LineRenderer line = _lineRenderers[i];
            line.positionCount = 2;
            line.SetPosition(0, transform.position);
            line.SetPosition(1, _visibleSources[i].transform.position);
        }
    }

    private void SetVisibleLineCount(int count)
    {
        if (lineRendererSample == null)
            return;

        while (_lineRenderers.Count < count)
        {
            LineRenderer line = Instantiate(lineRendererSample, lineRendererSample.transform.parent);
            _lineRenderers.Add(line);
        }

        for (int i = 0; i < _lineRenderers.Count; i++)
            _lineRenderers[i].enabled = i < count;
    }

    private void DisconnectOwnedSources()
    {
        for (int i = _automaticSources.Count - 1; i >= 0; i--)
        {
            SectorEnergySource source = _automaticSources[i];
            if (source != null && source.ConnectedPort == sectorEnergyPort)
                source.Disconnect();
        }

        _automaticSources.Clear();

        if (manualSectorEnergySources == null)
            return;

        for (int i = 0; i < manualSectorEnergySources.Length; i++)
        {
            SectorEnergySource source = manualSectorEnergySources[i];
            if (source != null && source.ConnectedPort == sectorEnergyPort)
                source.Disconnect();
        }
    }
}
