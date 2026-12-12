using UnityEngine;
using static UnityEngine.Rendering.DebugUI;

public class ObjectEnable : MonoBehaviour
{
    public GameObject PanelToOpen;
    public GameObject StartButton;
    public GameObject PanelToClose1;
    public GameObject PanelToClose2;
    public GameObject PanelToClose3;
    public GameObject PanelToClose4;
    public void OpenPanel()
    {
        if (PanelToOpen != null)

        {

            bool isActive = PanelToOpen.activeSelf;

            PanelToOpen.SetActive(!isActive);
        }
        if (PanelToClose1 != null) PanelToClose1.SetActive(false);
        if (PanelToClose2 != null) PanelToClose2.SetActive(false);
        if (PanelToClose3 != null) PanelToClose3.SetActive(false);
        if (PanelToClose4 != null) PanelToClose4.SetActive(false);
    }


    public void OnButtonClickDelete()
    {
        if (StartButton != null)
        {
            StartButton.gameObject.SetActive(false);
        }
    }
}
