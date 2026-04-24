using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[ImageEffectAllowedInSceneView]
public class BlurGrabPass : MonoBehaviour
{
    private static BlurGrabPass s_ActiveInstance;

    [Min(1)]
    public int downsample = 2;

    public Vector2 m_BlurAmount = new Vector2(4f, 4f);

    public static BlurGrabPass ActiveInstance
    {
        get
        {
            if (s_ActiveInstance != null && s_ActiveInstance.isActiveAndEnabled)
            {
                return s_ActiveInstance;
            }

            return null;
        }
    }

    private void OnEnable()
    {
        s_ActiveInstance = this;
    }

    private void OnDisable()
    {
        if (s_ActiveInstance == this)
        {
            s_ActiveInstance = null;
        }
    }
}
