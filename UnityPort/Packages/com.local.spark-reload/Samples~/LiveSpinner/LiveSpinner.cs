using UnityEngine;

public sealed class LiveSpinner : MonoBehaviour
{
    [SerializeField] int frames;

    void Update()
    {
        frames++;
        // Save with 90f changed to -180f. The counter keeps advancing.
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
