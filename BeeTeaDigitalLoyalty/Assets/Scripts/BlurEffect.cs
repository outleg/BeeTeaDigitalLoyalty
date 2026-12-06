using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;


public class BlurEffect : MonoBehaviour
{

    Volume volume;

    DepthOfField dof;
    public void Blur()
    {
        if (volume == null) { return; }
        if (volume.profile.TryGet(out dof))
        {
            dof.active = true;
        }
    }

    public void Unblur()
    {
        if (volume == null) { return; }
        if (volume.profile.TryGet(out dof))
        {
            dof.active = false;
        }
    }
}
