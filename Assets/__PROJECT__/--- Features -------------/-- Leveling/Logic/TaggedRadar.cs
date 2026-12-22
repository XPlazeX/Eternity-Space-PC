using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class TaggedRadar : MonoBehaviour
{
    [SerializeField] private bool active = true;
    [SerializeField] private string[] radaringTags;
    [SerializeField] private float checkTime = 0.1f;
    [SerializeField] private float radius = 50f;
    [Header("Logic")]
    [SerializeField] private RadarRequirementMode requirementMode;
    [SerializeField] private int requirementNumber;
    [SerializeField] private GameObject satisfactoryUndicator;
    [SerializeField] private GameObject unsatisfactorilyIndicator;
    [SerializeField] private UnityEvent onSatisfactory;
    [SerializeField] private UnityEvent onUnsatisfactorily;
    [Header("Visual")]
    [SerializeField] private Transform[] rotatingTransforms;
    [SerializeField] private float rotationSpeed = 2f;
    [SerializeField] private TMP_Text textIndicator;

    private float _checkTimer;
    private List<GameObject> _observingObjects = new List<GameObject>();
    private bool _satisfying = false;

    void Start()
    {
        if (active)
        {
            EnableRadar();
        }

        CheckRequirements();
    }

    public void EnableRadar()
    {
        active = true;
    }

    public void DisableRadar()
    {
        active = false;
    }

    void Update()
    {
        _checkTimer -= ESTime.unscaledDeltaTime;

        if (_checkTimer <= 0f)
        {
            UpdateTargets();
            _checkTimer = checkTime;
        }

        CheckRequirements();
        UpdateVisual();
    }

    private void CheckRequirements()
    {
        if (!active)
        {
            satisfactoryUndicator.SetActive(false);
            unsatisfactorilyIndicator.SetActive(false);
            return;
        }

        bool satis = false;
        switch (requirementMode)
        {
            case RadarRequirementMode.NeedLessOrEqual:
                satis = _observingObjects == null ? true : _observingObjects.Count <= requirementNumber;
                break;
            case RadarRequirementMode.NeedMoreOrEqual:
                satis = _observingObjects == null ? false : _observingObjects.Count >= requirementNumber;
                break;
            default:
                break;
        }

        if (satis != _satisfying)
        {
            satisfactoryUndicator.SetActive(satis);
            unsatisfactorilyIndicator.SetActive(!satis);

            _satisfying = satis;
            if (_satisfying)
            {
                onSatisfactory?.Invoke();
            } else
            {
                onUnsatisfactorily?.Invoke();
            }
        }
    }

    private void UpdateVisual()
    {
        Vector3[] targetDirections = new Vector3[rotatingTransforms.Length];

        for (int i = 0; i < targetDirections.Length; i++)
        {
            if (_observingObjects == null || _observingObjects.Count < i + 1 || _observingObjects[i] == null)
            {
                targetDirections[i] = transform.up;
                continue;
            }

            targetDirections[i] = (_observingObjects[i].transform.position - transform.position).normalized;
        }

        for (int i = 0; i < rotatingTransforms.Length; i++)
        {
            rotatingTransforms[i].up = SceneStatics.FlatVector(Vector3.RotateTowards(
                rotatingTransforms[i].up,
                targetDirections[i],
                rotationSpeed * ESTime.worldDeltaTime, 100f
            ));
        }

        if (textIndicator != null)
        {
            textIndicator.text = _observingObjects.Count.ToString();
        }
    }

    private void UpdateTargets()
    {
        _observingObjects = new List<GameObject>();

        if (!active) return;

        for (int i = 0; i < radaringTags.Length; i++)
        {
            GameObject[] taggedCandidates = GameObject.FindGameObjectsWithTag(radaringTags[i]);
            for (int j = 0; j < taggedCandidates.Length; j++)
            {
                if (Vector3.Distance(taggedCandidates[j].transform.position, transform.position) <= radius)
                {
                    _observingObjects.Add(taggedCandidates[j]);
                }
            }
        }

        Vector3 radarPosition = transform.position;
        _observingObjects.Sort((first, second) =>
            (first.transform.position - radarPosition).sqrMagnitude.CompareTo(
                (second.transform.position - radarPosition).sqrMagnitude));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
    }

    public enum RadarRequirementMode
    {
        NeedLessOrEqual,
        NeedMoreOrEqual
    }
}
