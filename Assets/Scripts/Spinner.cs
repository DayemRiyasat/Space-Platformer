using UnityEngine;

// Rotates at a fixed rate. Angles are degrees per SECOND (multiplied by
// Time.deltaTime), so hazard timing is identical on a 30fps laptop and a
// 240fps desktop.
public class Spinner : MonoBehaviour
{
    [SerializeField] float xAngle = 0f;
    [SerializeField] float yAngle = 0f;
    [SerializeField] float zAngle = 0f;

    void Update()
    {
        transform.Rotate(
            xAngle * Time.deltaTime,
            yAngle * Time.deltaTime,
            zAngle * Time.deltaTime);
    }
}
