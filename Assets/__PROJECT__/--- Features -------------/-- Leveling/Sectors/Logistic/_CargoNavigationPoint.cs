using UnityEngine;

public class _CargoNavigationPoint : MonoBehaviour
{
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;

        const float sideLength = 3f;
        float height = Mathf.Sqrt(3f) * sideLength / 2f;

        Vector3 top = transform.position + transform.rotation * new Vector3(0f, height * 2f / 3f, 0f);
        Vector3 bottomLeft = transform.position + transform.rotation * new Vector3(-sideLength / 2f, -height / 3f, 0f);
        Vector3 bottomRight = transform.position + transform.rotation * new Vector3(sideLength / 2f, -height / 3f, 0f);

        Gizmos.DrawLine(top, bottomLeft);
        Gizmos.DrawLine(bottomLeft, bottomRight);
        Gizmos.DrawLine(bottomRight, top);
    }
}
