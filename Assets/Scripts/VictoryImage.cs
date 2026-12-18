using UnityEngine;

public class VictoryImage : MonoBehaviour
{
    float rotationSpeed = 30.0f;

    // Update is called once per frame
    void Update()
    {
        transform.Rotate(0.0f, 0.0f, rotationSpeed * Time.deltaTime);
    }
}
