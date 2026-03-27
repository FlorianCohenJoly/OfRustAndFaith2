using UnityEngine;

public class SmpleRotation : MonoBehaviour
{
    public Vector3 rotation = Vector3.forward;
    public float rotationSpeed = 20f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void LateUpdate()
    {
        // rotation
        transform.Rotate(rotation * rotationSpeed * Time.deltaTime);
    }
}