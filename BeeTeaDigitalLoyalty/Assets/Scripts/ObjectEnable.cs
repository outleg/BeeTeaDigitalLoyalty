using UnityEngine;

public class ObjectEnable : MonoBehaviour
{
    
    public GameObject gameObject;

    public void EnableObject()
    {
        gameObject.SetActive(true);
    }
    public void DisableObject()
    {
        gameObject.SetActive(false);
    }
}
