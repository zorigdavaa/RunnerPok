using UnityEngine;

/// <summary>Rolls a cylinder's mesh to match how far its parent has travelled along Z.</summary>
public class RollVisual : MonoBehaviour
{
    public float radius = 1.5f;
    float lastZ;

    void OnEnable() => lastZ = transform.position.z;

    void LateUpdate()
    {
        float delta = transform.position.z - lastZ;
        lastZ = transform.position.z;
        transform.Rotate(Vector3.right, delta / radius * Mathf.Rad2Deg, Space.World);
    }
}
