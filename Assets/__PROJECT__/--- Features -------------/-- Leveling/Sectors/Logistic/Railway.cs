using System.Collections.Generic;
using UnityEngine;

public class Railway : MonoBehaviour
{
    [SerializeField] private LineRenderer _railwayLine;
    [SerializeField] private RailwayStop[] _stops;
    [SerializeField] private Train _train;
    [SerializeField] private TrainVagon[] _vagons;
    [Header("Debug")]
    [SerializeField, Min(0f)] private float autoRoundingDotsPerUnit = 10f;

    private RailwayPath _path;

    void Awake()
    {
        Initialize();
    }

    [ContextMenu("Initialize Railway")]
    public void Initialize()
    {
        if (_railwayLine == null || _railwayLine.positionCount < 2)
        {
            Debug.LogError("Railway needs a LineRenderer with at least two points.", this);
            return;
        }

        _path = new RailwayPath(_railwayLine);

        if (_train != null)
            _train.SetRailway(_path, GetFirstStop());

        if (_vagons == null)
            return;

        for (int i = 0; i < _vagons.Length; i++)
        {
            if (_vagons[i] != null)
                _vagons[i].SetRailway(_path);
        }
    }

    [ContextMenu("Auto Round Line")]
    private void AutoRoundLine()
    {
        if (_railwayLine == null || _railwayLine.positionCount < 2)
        {
            Debug.LogError("Railway needs a LineRenderer with at least two points.", this);
            return;
        }

        if (autoRoundingDotsPerUnit <= 0f)
        {
            Debug.LogWarning("Auto rounding dots per unit must be greater than zero.", this);
            return;
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(_railwayLine, "Auto Round Railway Line");
#endif

        int sourcePointCount = _railwayLine.positionCount;
        Vector3[] sourcePoints = new Vector3[sourcePointCount];
        _railwayLine.GetPositions(sourcePoints);

        bool isLoop = _railwayLine.loop;
        int segmentCount = isLoop ? sourcePointCount : sourcePointCount - 1;
        List<Vector3> roundedPoints = new List<Vector3>();
        roundedPoints.Add(sourcePoints[0]);

        for (int segmentIndex = 0; segmentIndex < segmentCount; segmentIndex++)
        {
            int nextIndex = (segmentIndex + 1) % sourcePointCount;
            float worldDistance = Vector3.Distance(
                GetWorldPoint(sourcePoints[segmentIndex]),
                GetWorldPoint(sourcePoints[nextIndex]));
            int addedPointCount = Mathf.CeilToInt(worldDistance * autoRoundingDotsPerUnit);

            Vector3 p0 = GetControlPoint(sourcePoints, segmentIndex - 1, isLoop);
            Vector3 p1 = sourcePoints[segmentIndex];
            Vector3 p2 = sourcePoints[nextIndex];
            Vector3 p3 = GetControlPoint(sourcePoints, segmentIndex + 2, isLoop);

            for (int pointIndex = 1; pointIndex <= addedPointCount; pointIndex++)
            {
                float t = pointIndex / (addedPointCount + 1f);
                roundedPoints.Add(EvaluateCatmullRom(p0, p1, p2, p3, t));
            }

            // A loop is closed by LineRenderer itself, so its first point must not
            // be duplicated at the end of the positions array.
            if (!isLoop || nextIndex != 0)
                roundedPoints.Add(p2);
        }

        _railwayLine.positionCount = roundedPoints.Count;
        _railwayLine.SetPositions(roundedPoints.ToArray());

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(_railwayLine);
#endif

        if (Application.isPlaying)
            Initialize();
    }

    private Vector3 GetWorldPoint(Vector3 linePoint)
    {
        return _railwayLine.useWorldSpace
            ? linePoint
            : _railwayLine.transform.TransformPoint(linePoint);
    }

    private static Vector3 GetControlPoint(Vector3[] points, int index, bool isLoop)
    {
        if (isLoop)
        {
            index = (index % points.Length + points.Length) % points.Length;
            return points[index];
        }

        return points[Mathf.Clamp(index, 0, points.Length - 1)];
    }

    private static Vector3 EvaluateCatmullRom(
        Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * ((2f * p1) +
                       (-p0 + p2) * t +
                       (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                       (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    private RailwayStop GetFirstStop()
    {
        if (_stops == null || _stops.Length == 0)
            return null;

        for (int i = 0; i < _stops.Length; i++)
        {
            if (_stops[i] != null)
                return _stops[i];
        }

        return null;
    }
}
