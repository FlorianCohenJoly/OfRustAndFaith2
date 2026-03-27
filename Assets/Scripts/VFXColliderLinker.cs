using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.VFX;

public class VFXColliderLinker : MonoBehaviour
{
    [Header("VFX Graph")]
    public VisualEffect vfxGraph;

    [Header("Collider")]
    public Collider targetCollider;

    // Update is called once per frame
    void Update()
    {
        
        if (vfxGraph != null && targetCollider != null)
        {
            // Use bounds.center instead of transform.position for better accuracy
            Vector3 center = targetCollider.bounds.center;
            Vector3 size = targetCollider.bounds.size;
            Vector3 rotation = targetCollider.transform.eulerAngles;
            
            vfxGraph.SetVector3("ShapeCenterPosition", center);
            vfxGraph.SetVector3("ShapeSize", size);
            vfxGraph.SetVector3("ShapeRotation", rotation);
            
        }
    }
}
