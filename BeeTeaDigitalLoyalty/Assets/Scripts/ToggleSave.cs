using UnityEngine;
using UnityEngine.UI;

public class ToggleSave : MonoBehaviour
{
    public Toggle myToggle;
    private void OnEnable()
    {
        bool isSavedOn = PlayerPrefs.GetInt("NotificationsEnabled", 1) == 1;
        if (myToggle!=null)
        {
            myToggle.SetIsOnWithoutNotify(isSavedOn);
        }
    }
}
