using UnityEngine;
using UnityEngine.EventSystems;

public class SwipeController : MonoBehaviour, IEndDragHandler
{
    [SerializeField] int maxPage;
    int currentPage;
    Vector3 targetPos;
    [SerializeField] Vector3 pagestep;
    [SerializeField] RectTransform levelPagesRect;
    [SerializeField] float tweenTime;
    [SerializeField] LeanTweenType tweenType;
    float dragThreshould;

    private void Awake()
    {
        currentPage = 1;
        targetPos = levelPagesRect.localPosition;
        dragThreshould = Screen.height / 15;
    }


    public void Next()
    {
        if (currentPage < maxPage)

        {
            currentPage++;
            targetPos += pagestep;
            MovePage();
        }
    }

    public void Previous()
    {
        if (currentPage>1)
        {
            currentPage--;
            targetPos -= pagestep;
            MovePage();

        }
    }

    void MovePage()
    {
        levelPagesRect.LeanMoveLocal(targetPos, tweenTime).setEase(tweenType);
    }

    

    public void OnEndDrag(PointerEventData eventData)
    {
        if (Mathf.Abs(eventData.position.y - eventData.pressPosition.y)> dragThreshould)
   {
            if (eventData.position.y > eventData.pressPosition.y) Previous();
            else Next();
        }
    else
        {
            MovePage();
        }
    }
                }

