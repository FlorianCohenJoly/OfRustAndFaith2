using UnityEngine;
using UnityEngine.VFX;


public class EnvironmentSDFLInker : MonoBehaviour
{
    [Header("VFX Graph")]
    public VisualEffect vfxGraph;

    [Header("Environent Collider Sizer")]
    public Collider environmentCollider;

    // Update is called once per frame
    void Update()
    {
        if (vfxGraph != null && environmentCollider != null)
        {
            // Use bounds.center instead of transform.position for better accuracy
            Vector3 center = environmentCollider.bounds.center;
            Vector3 size = environmentCollider.bounds.size;
            Vector3 rotation = environmentCollider.transform.eulerAngles;
            
            vfxGraph.SetVector3("EnvironmentCenterPosition", center);
            vfxGraph.SetVector3("EnvironmentSize", size);
            vfxGraph.SetVector3("EnvironmentRotation", rotation);
            
        }
    }
}
