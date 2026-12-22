using UnityEngine;
using static UnityEngine.Rendering.DebugUI;

public class ObjectEnable : MonoBehaviour
{
    public GameObject PanelToOpen;
    public GameObject PanelToOpen1;
    public GameObject PanelToOpen2;
    public GameObject PanelToOpen3;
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


        if (PanelToOpen1 != null)
        {
            bool isActive = PanelToOpen1.activeSelf;

            PanelToOpen1.SetActive(!isActive);
        }


        if (PanelToOpen2 != null)
        {
            bool isActive = PanelToOpen2.activeSelf;

            PanelToOpen2.SetActive(!isActive);
        }

        if (PanelToOpen3 != null)
        {
            bool isActive = PanelToOpen3.activeSelf;

            PanelToOpen3.SetActive(!isActive);
        }
    }


    public void OnButtonClickDelete()
    {
        if (StartButton != null)
        {
            StartButton.gameObject.SetActive(false);
        }
    }
}
