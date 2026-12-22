using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class AttractorPoint : MonoBehaviour
{
    [SerializeField] private ManipulatingSource manipulatingSource;
    [SerializeField] private float collectionUpdateTime = 1f;
    [SerializeField] private Transform tentaclesPivot;
    [SerializeField] private ManipulatingTentacle[] manipulatingTentacles;
    [SerializeField] private Transform tentaclesColorCalculatingPivot;
    [SerializeField] private Material tentaclesCommonMaterial;
    [SerializeField] private float commonScrollXSpeed;
    [SerializeField] private Material tentaclesMaxConnectionsMaterial;
    [SerializeField] private float maxConnectionsScrollXSpeed;
    [SerializeField] private Gradient tentaclesGradient;
    [SerializeField] private TMP_Text connectionsMonitorLabel;

    private bool _active;
    private float _collectionUpdateTimer;
    private List<ManipulatingBody> _connectedBodies = new List<ManipulatingBody>();

    public virtual Vector3 ManipulatingPoint {get {return transform.position;} set {}}
    public List<ManipulatingBody> ConnectedBodies => _connectedBodies;
    public ManipulatingSource Source => manipulatingSource;

    private List<ManipulatingBody> _manipulatingBodiesCache = new List<ManipulatingBody>();

    private void Update() 
    {
        _collectionUpdateTimer -= ESTime.worldDeltaTime;

        if (!_active)
        {
            UpdateTentacles(_connectedBodies);
            return;
        }

        if (_collectionUpdateTimer < 0f)
        {
            UpdateCache();
            _collectionUpdateTimer = collectionUpdateTime;
        }

        _connectedBodies = manipulatingSource.ProcessBodies(
            _manipulatingBodiesCache,
            ManipulatingPoint, gameObject,
            ESTime.worldDeltaTime);

        UpdateTentacles(_connectedBodies);
    }

    public void ToggleActive(bool tog)
    {
        _active = tog;
        if (!_active)
        {
            _connectedBodies = new List<ManipulatingBody>();
        }
    }

    private void UpdateTentacles(List<ManipulatingBody> connectedBodies)
    {
        Vector3 pivotPosition = tentaclesPivot != null ? tentaclesPivot.position : ManipulatingPoint;
        bool hasMaxConnections = manipulatingSource.maxConnections > 0 &&
                                 connectedBodies.Count >= manipulatingSource.maxConnections;
        Material tentaclesMaterial = hasMaxConnections
            ? tentaclesMaxConnectionsMaterial
            : tentaclesCommonMaterial;

        tentaclesMaterial.mainTextureOffset = new Vector2(hasMaxConnections ? maxConnectionsScrollXSpeed : commonScrollXSpeed, 0f) * ESTime.worldTime;

        for (int i = 0; i < manipulatingTentacles.Length; i++)
        {
            ManipulatingTentacle tentacle = manipulatingTentacles[i];
            bool isConnected = i < connectedBodies.Count;

            if (tentacle.lineRenderer != null)
                tentacle.lineRenderer.enabled = isConnected;
            if (tentacle.socketRenderer != null)
                tentacle.socketRenderer.enabled = isConnected;

            if (!isConnected)
                continue;

            Vector3 targetPosition = connectedBodies[i].transform.position;
            UpdateTentaclePositions(tentacle, pivotPosition, targetPosition);

            float forceProgress = manipulatingSource.GetForceProgress(tentaclesColorCalculatingPivot.position, targetPosition);
            Color color = tentaclesGradient.Evaluate(forceProgress);
            UpdateTentacleColor(tentacle, color, forceProgress);

            if (tentacle.lineRenderer != null)
                tentacle.lineRenderer.sharedMaterial = tentaclesMaterial;
        }

        if (connectionsMonitorLabel != null)
            connectionsMonitorLabel.text = $"{connectedBodies.Count}/{manipulatingSource.maxConnections}";
    }

    private static void UpdateTentaclePositions(ManipulatingTentacle tentacle, Vector3 pivotPosition, Vector3 targetPosition)
    {
        if (tentacle.lineRenderer != null)
        {
            tentacle.lineRenderer.positionCount = 2;

            if (tentacle.lineRenderer.useWorldSpace)
            {
                tentacle.lineRenderer.SetPosition(0, pivotPosition);
                tentacle.lineRenderer.SetPosition(1, targetPosition);
            }
            else
            {
                Transform lineTransform = tentacle.lineRenderer.transform;
                tentacle.lineRenderer.SetPosition(0, lineTransform.InverseTransformPoint(pivotPosition));
                tentacle.lineRenderer.SetPosition(1, lineTransform.InverseTransformPoint(targetPosition));
            }
        }

        if (tentacle.socketRenderer != null)
            tentacle.SocketTransform.position = targetPosition;
    }

    private static void UpdateTentacleColor(ManipulatingTentacle tentacle, Color color, float alpha)
    {
        if (tentacle.lineRenderer != null)
        {
            Gradient lineGradient = tentacle.lineRenderer.colorGradient;
            GradientColorKey[] colorKeys = lineGradient.colorKeys;
            GradientAlphaKey[] alphaKeys = lineGradient.alphaKeys;

            for (int i = 0; i < colorKeys.Length; i++)
                colorKeys[i].color = color;
            for (int i = 0; i < alphaKeys.Length; i++)
                alphaKeys[i].alpha = alpha;

            lineGradient.SetKeys(colorKeys, alphaKeys);
            tentacle.lineRenderer.colorGradient = lineGradient;
        }

        if (tentacle.socketRenderer != null)
        {
            Color socketColor = tentacle.socketRenderer.color;
            socketColor.r = color.r;
            socketColor.g = color.g;
            socketColor.b = color.b;
            socketColor.a = alpha;
            tentacle.socketRenderer.color = socketColor;
        }
    }

    private void UpdateCache()
    {
        _manipulatingBodiesCache.Clear();

        _manipulatingBodiesCache.AddRange(FindObjectsByType<ManipulatingBody>(FindObjectsSortMode.None));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(ManipulatingPoint, manipulatingSource.InnerRadius);
        Gizmos.color = Color.grey;
        Gizmos.DrawWireSphere(ManipulatingPoint, manipulatingSource.OuterRadius);
    }

    [System.Serializable]
    public struct ManipulatingTentacle
    {
        public LineRenderer lineRenderer;
        public SpriteRenderer socketRenderer;

        public Transform SocketTransform => socketRenderer.transform;
    }
}

[System.Serializable]
public class ManipulatingSource
{
    public float force = 1f;
    public Vector2 workDistanceMinMax = new Vector2(0f, 5f);
    public AnimationCurve attractProgression = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
    public int maxConnections = 3;
    [Min(0f)] public float bodySeparationStopDistance = 0.5f;
    [Min(0f)] public float bodySeparationStartDistance = 1f;
    [Min(0f)] public float bodySeparationSpeed = 2f;
    public Impact[] impacts;

    public float InnerRadius => workDistanceMinMax.x;
    public float OuterRadius => workDistanceMinMax.y;

    public bool CheckInRadius(Vector3 target, Vector3 point)
    {
        float d = (target - point).magnitude;
        return  d > InnerRadius && d < OuterRadius;
    }

    public float GetForceProgress(Vector3 from, Vector3 to)
    {
        float distance = (to - from).magnitude;
        return attractProgression.Evaluate(Mathf.Clamp01((distance - workDistanceMinMax.x) / (workDistanceMinMax.y - workDistanceMinMax.x)));
    }

    public List<ManipulatingBody> ProcessBodies(List<ManipulatingBody> manipulatingBodies, Vector3 manipulationPoint, GameObject dealer, float dt = 1f)
    {
        List<ManipulatingBody> candidates = new List<ManipulatingBody>();

        for (int i = 0; i < manipulatingBodies.Count; i++)
        {
            ManipulatingBody mb = manipulatingBodies[i];
            if (!CheckInRadius(mb.transform.position, manipulationPoint) || mb.IsLocked)
                continue;

            candidates.Add(mb);
        }

        candidates.Sort((a, b) =>
        {
            float distanceToA = (a.transform.position - manipulationPoint).sqrMagnitude;
            float distanceToB = (b.transform.position - manipulationPoint).sqrMagnitude;
            return distanceToA.CompareTo(distanceToB);
        });

        int connectionsCount = Mathf.Clamp(maxConnections, 0, candidates.Count);
        if (candidates.Count > connectionsCount)
            candidates.RemoveRange(connectionsCount, candidates.Count - connectionsCount);

        float[] separationModifiers = GetSeparationModifiers(candidates);

        for (int i = 0; i < candidates.Count; i++)
        {
            candidates[i].ManipulateTo(
                manipulationPoint,
                force * separationModifiers[i],
                workDistanceMinMax,
                attractProgression,
                dt);

            ImpactDealer.DealImpact(candidates[i].gameObject, dealer, impacts, 
                GetForceProgress(candidates[i].transform.position, manipulationPoint));
        }
            

        SeparateBodies(candidates, dt);

        return candidates;
    }

    private void SeparateBodies(List<ManipulatingBody> candidates, float dt)
    {
        float separationDistance = Mathf.Max(bodySeparationStopDistance, bodySeparationStartDistance);
        if (separationDistance <= 0f || bodySeparationSpeed <= 0f)
            return;

        float separationDistanceSqr = separationDistance * separationDistance;

        for (int i = 0; i < candidates.Count; i++)
        {
            for (int j = i + 1; j < candidates.Count; j++)
            {
                ManipulatingBody first = candidates[i];
                ManipulatingBody second = candidates[j];
                Vector3 delta = first.transform.position - second.transform.position;
                float distanceSqr = delta.sqrMagnitude;

                if (distanceSqr >= separationDistanceSqr || first.IsLocked && second.IsLocked)
                    continue;

                float distance = Mathf.Sqrt(distanceSqr);
                Vector3 direction = distance > Mathf.Epsilon
                    ? delta / distance
                    : GetFallbackSeparationDirection(i, j);
                float overlap = separationDistance - distance;
                float separationStep = Mathf.Min(overlap, bodySeparationSpeed * dt);

                if (first.IsLocked)
                {
                    second.ApplySeparation(-direction * separationStep);
                }
                else if (second.IsLocked)
                {
                    first.ApplySeparation(direction * separationStep);
                }
                else
                {
                    Vector3 offset = direction * (separationStep * 0.5f);
                    first.ApplySeparation(offset);
                    second.ApplySeparation(-offset);
                }
            }
        }
    }

    private static Vector3 GetFallbackSeparationDirection(int firstIndex, int secondIndex)
    {
        float angle = (firstIndex * 17 + secondIndex * 31) * 2.399963f;
        return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
    }

    private float[] GetSeparationModifiers(List<ManipulatingBody> candidates)
    {
        float[] modifiers = new float[candidates.Count];
        for (int i = 0; i < modifiers.Length; i++)
            modifiers[i] = 1f;

        float stopDistance = Mathf.Min(bodySeparationStopDistance, bodySeparationStartDistance);
        float startDistance = Mathf.Max(bodySeparationStopDistance, bodySeparationStartDistance);
        if (startDistance <= 0f)
            return modifiers;

        float startDistanceSqr = startDistance * startDistance;

        for (int i = 0; i < candidates.Count; i++)
        {
            for (int j = i + 1; j < candidates.Count; j++)
            {
                float distanceSqr = (candidates[i].transform.position - candidates[j].transform.position).sqrMagnitude;
                if (distanceSqr >= startDistanceSqr)
                    continue;

                float modifier = Mathf.InverseLerp(stopDistance, startDistance, Mathf.Sqrt(distanceSqr));
                modifiers[i] = Mathf.Min(modifiers[i], modifier);
                modifiers[j] = Mathf.Min(modifiers[j], modifier);
            }
        }

        return modifiers;
    }
}
