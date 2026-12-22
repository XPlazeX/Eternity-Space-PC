using UnityEngine;

public sealed class RailwayPath
{
    private readonly Vector3[] _points;
    private readonly float[] _pointDistances;

    public float Length { get; }
    public bool IsLoop { get; }

    public RailwayPath(LineRenderer source)
    {
        IsLoop = source != null && source.loop;
        int pointCount = source != null ? source.positionCount : 0;
        _points = new Vector3[pointCount];
        _pointDistances = new float[pointCount];

        for (int i = 0; i < pointCount; i++)
        {
            Vector3 point = source.GetPosition(i);
            _points[i] = source.useWorldSpace ? point : source.transform.TransformPoint(point);

            if (i > 0)
                _pointDistances[i] = _pointDistances[i - 1] + Vector3.Distance(_points[i - 1], _points[i]);
        }

        Length = pointCount > 1
            ? _pointDistances[pointCount - 1] + (IsLoop ? Vector3.Distance(_points[pointCount - 1], _points[0]) : 0f)
            : 0f;
    }

    public float GetClosestDistance(Vector3 worldPosition)
    {
        if (_points.Length < 2)
            return 0f;

        float closestSqrDistance = float.MaxValue;
        float closestPathDistance = 0f;
        int segmentCount = IsLoop ? _points.Length : _points.Length - 1;

        for (int i = 0; i < segmentCount; i++)
        {
            Vector3 start = _points[i];
            Vector3 end = _points[(i + 1) % _points.Length];
            Vector3 segment = end - start;
            float segmentSqrLength = segment.sqrMagnitude;
            float t = segmentSqrLength > Mathf.Epsilon
                ? Mathf.Clamp01(Vector3.Dot(worldPosition - start, segment) / segmentSqrLength)
                : 0f;
            float sqrDistance = (worldPosition - (start + segment * t)).sqrMagnitude;

            if (sqrDistance < closestSqrDistance)
            {
                closestSqrDistance = sqrDistance;
                closestPathDistance = _pointDistances[i] + Mathf.Sqrt(segmentSqrLength) * t;
            }
        }

        return closestPathDistance;
    }

    public float GetForwardDistance(float fromDistance, float toDistance)
    {
        float result = toDistance - fromDistance;
        if (IsLoop && result < 0f)
            result += Length;
        return Mathf.Max(0f, result);
    }

    public float MoveDistance(float distance, float movement)
    {
        if (Length <= Mathf.Epsilon)
            return 0f;
        return IsLoop ? Mathf.Repeat(distance + movement, Length) : Mathf.Clamp(distance + movement, 0f, Length);
    }

    public void Evaluate(
        float distance,
        out Vector3 position,
        out Vector3 direction,
        int observingRailSegmentIndex = 0)
    {
        if (_points.Length == 0)
        {
            position = Vector3.zero;
            direction = Vector3.up;
            return;
        }

        if (_points.Length == 1 || Length <= Mathf.Epsilon)
        {
            position = _points[0];
            direction = Vector3.up;
            return;
        }

        distance = IsLoop ? Mathf.Repeat(distance, Length) : Mathf.Clamp(distance, 0f, Length);
        int segmentCount = IsLoop ? _points.Length : _points.Length - 1;

        for (int i = 0; i < segmentCount; i++)
        {
            Vector3 start = _points[i];
            Vector3 end = _points[(i + 1) % _points.Length];
            float segmentLength = Vector3.Distance(start, end);
            if (distance > _pointDistances[i] + segmentLength && i < segmentCount - 1)
                continue;

            float t = segmentLength > Mathf.Epsilon
                ? Mathf.Clamp01((distance - _pointDistances[i]) / segmentLength)
                : 0f;
            position = Vector3.Lerp(start, end, t);
            direction = GetObservedSegmentDirection(i, observingRailSegmentIndex, segmentCount);
            return;
        }

        position = _points[_points.Length - 1];
        direction = GetObservedSegmentDirection(
            segmentCount - 1, observingRailSegmentIndex, segmentCount);
    }

    private Vector3 GetObservedSegmentDirection(
        int currentSegmentIndex, int observingSegmentIndex, int segmentCount)
    {
        int observedSegmentIndex = currentSegmentIndex + Mathf.Max(0, observingSegmentIndex);
        observedSegmentIndex = IsLoop
            ? observedSegmentIndex % segmentCount
            : Mathf.Min(observedSegmentIndex, segmentCount - 1);

        Vector3 start = _points[observedSegmentIndex];
        Vector3 end = _points[(observedSegmentIndex + 1) % _points.Length];
        Vector3 segment = end - start;
        return segment.sqrMagnitude > Mathf.Epsilon ? segment.normalized : Vector3.up;
    }
}
