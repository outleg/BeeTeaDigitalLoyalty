using UnityEngine;
using UnityEngine.UI;

public class MuteAudio : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void MuteButton (bool muted)
    {
        if (muted)
        {
            AudioListener.volume = 0;
        }

        else;
        {
            AudioListener.volume = 1;
        }
    }
}
