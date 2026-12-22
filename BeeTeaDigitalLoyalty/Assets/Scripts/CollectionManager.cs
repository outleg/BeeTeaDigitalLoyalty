using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;

[System.Serializable]
public class CollectionItemUI
{
    public string itemId;
    public string itemName;
    public Image iconImage;
    public Sprite unlockedSprite;
}
[System.Serializable]
public class CollectionDivision
{
    public string divisionId;
    public string divisionName;
    public List<CollectionItemUI> items;

}

public class CollectionManager : MonoBehaviour
{

    public List<CollectionDivision> divisions;
    public TMP_Text progressText;
    private HashSet<string> unlockedSet = new HashSet<string>();

    private void OnEnable()
    {
        LoadCollectionFromFirestore();
    }

    public void LoadCollectionFromFirestore()
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        if (user == null) return;

        FirebaseFirestore.DefaultInstance.Collection("users").Document(user.UserId).GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (!task.IsCompletedSuccessfully || !task.Result.Exists) return;

            unlockedSet.Clear();

            if (task.Result.ContainsField("unlockedItems"))
            {

                List<object> rawList = task.Result.GetValue<List<object>>("unlockedItems");
                foreach (var obj in rawList)

                {
                    unlockedSet.Add(obj.ToString());

                }

            }

            RefreshCollectionVisuals();

        });

    }

    public void RefreshCollectionVisuals()

    {
        int totalItems = 0;
        int unlockedCount = 0;

        foreach (var div in divisions)

        {
            foreach (var item in div.items)
            {
                if (item.iconImage == null) continue;

                totalItems++;
                item.iconImage.sprite = item.unlockedSprite;

                if (unlockedSet.Contains(item.itemId))
                {
                    item.iconImage.color = Color.white;
                    unlockedCount++;
                }

                else
                {
                    item.iconImage.color = Color.black;


                }

            }

        }
        if (progressText != null)
            progressText.text = $"Collection:{unlockedCount}/{totalItems}";


    }

    public CollectionItemUI PickRandomLockedItemFromDivision(string divisionId)
    {

        CollectionDivision targetDiv = divisions.Find(d => d.divisionId == divisionId);
        if (targetDiv == null) return null;

        List<CollectionItemUI> lockedPool = new List<CollectionItemUI>();
        foreach (var item in targetDiv.items)
        {

            if (!unlockedSet.Contains(item.itemId))
                lockedPool.Add(item);
        }
        if (lockedPool.Count == 0 && targetDiv.items.Count > 0)
            return targetDiv.items[Random.Range(0, targetDiv.items.Count)];
        return lockedPool.Count > 0 ? lockedPool[Random.Range(0, lockedPool.Count)] : null;
    }

}
