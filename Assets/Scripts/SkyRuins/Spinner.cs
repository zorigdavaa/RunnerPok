using UnityEngine;

/// <summary>Turns an object at a steady rate, in degrees per second.</summary>
public class Spinner : MonoBehaviour
{
    public Vector3 degreesPerSecond = new Vector3(0, 90, 0);
    public Space space = Space.Self;

    void Update()
    {
        transform.Rotate(degreesPerSecond * Time.deltaTime, space);
    }
}
