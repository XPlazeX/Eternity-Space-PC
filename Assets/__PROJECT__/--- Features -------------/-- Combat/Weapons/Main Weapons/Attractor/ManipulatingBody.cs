using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ManipulatingBody : MonoBehaviour
{
    [SerializeField] private bool isLocked = false;
    [SerializeField] private float weight = 1f;

    private bool _isManipulating = false;
    private bool _manipulatingBuffer = false;

    public bool IsLocked => isLocked;
    public bool IsManipulating => _isManipulating;

    public void Lock() => isLocked = true;
    public void Unlock() => isLocked = false;

    void LateUpdate()
    {
        if (!_manipulatingBuffer)
        {
            _isManipulating = false;
        }
        else
        {
            _manipulatingBuffer = false;
        }
    }

    public void ApplySeparation(Vector3 offset)
    {
        if (isLocked) return;

        transform.position = SceneStatics.FlatVector(transform.position + offset);
    }

    public void ManipulateTo(Vector3 targetPoint, float force, 
        Vector2 workDistanceMinMax, AnimationCurve attractProgression, float dt)
    {
        if (isLocked) return;

        Vector3 forceVector = targetPoint - transform.position;
        float distance = forceVector.magnitude;

        bool workable = distance > workDistanceMinMax.x && distance < workDistanceMinMax.y;
        if (!workable) return;

        float p = Mathf.Clamp01((distance - workDistanceMinMax.x) / (workDistanceMinMax.y - workDistanceMinMax.x)); 

        float moddedForce = force * attractProgression.Evaluate(p) / weight;

        Vector3 targetPosition = Vector3.MoveTowards(transform.position, 
            targetPoint, moddedForce * dt);

        transform.position = SceneStatics.FlatVector(targetPosition);
        _isManipulating = true;
        _manipulatingBuffer = true;
    }
}
