
using UnityEngine;
using UnityEngine.EventSystems;

// Attach this to a full-screen background Image placed BEHIND your popup panel
public class PanelClose : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private GameObject panelToClose;

    public void OnPointerClick(PointerEventData eventData)
    {
        panelToClose.SetActive(false);
    }
}
