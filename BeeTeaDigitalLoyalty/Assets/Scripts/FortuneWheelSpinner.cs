using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;

public class FortuneWheelSpinner : MonoBehaviour
{

    public Image CircleBase;
    public Image[] RewardsPictures;
    public GameObject RewardPanel;
    public TMP_Text RewardFinalText;
    public Image RewardFinalImage;
    public bool IsSpinning = false;
    public float SpinSpeed = 0;
    public float Rotation = 0;
    public int RewardNumber = -1;
    public Button SpinButton;


    public TMP_Text SpinsAvailableText;

    private int availableSpins = 0;
    private bool rewardHandled = false;
    private FirebaseFirestore db;
    private FirebaseUser user;
    private ListenerRegistration spinsListener;


    public CollectionManager collectionManager;


    public string[] SlicePrizeIds = new string[8]

        {
        "wheelDiscount30",
            "wheelDiscount50",
            "collectionItem1",
             "collectionItem2",
             "collectionItem3",
             "collectionItem4",
             "collectionItem5",
             "collectionItem6"

        };



    void OnEnable()
    {
        db = FirebaseFirestore.DefaultInstance;
        user = FirebaseAuth.DefaultInstance.CurrentUser;

        Rotation = 0;
        if (CircleBase != null) CircleBase.transform.localRotation = Quaternion.identity;
        IsSpinning = false;
        RewardNumber = -1;
        rewardHandled = false;
        if (RewardPanel != null) RewardPanel.SetActive(false);

        if (collectionManager != null) collectionManager.LoadCollectionFromFirestore();
        StartListeningForSpins();


    }

    private void StartListeningForSpins()

    {
        if (user == null) return;
        if (SpinButton != null) SpinButton.interactable = false;
        if (SpinsAvailableText != null) SpinsAvailableText.text = "Loading spins";

        DocumentReference docRef = db.Collection("users").Document(user.UserId);
        spinsListener = docRef.Listen(snapshot =>
        {
            if (snapshot.Exists)
            {
                availableSpins = snapshot.ContainsField("spinsAvailable")
                ? (int)snapshot.GetValue<long>("spinsAvailable") : 0;
                UpdateSpinUI();

            }

        });



    }

    private void UpdateSpinUI()
    {
        if (SpinsAvailableText != null)
            SpinsAvailableText.text = $"Spins Available:{availableSpins}";

        if (SpinButton != null)
            SpinButton.interactable = (availableSpins > 0) && !IsSpinning;
    }


    void Update()
    {
        if (IsSpinning)
        {
            if (SpinSpeed > 2f)
            {
                SpinSpeed -= 2f * Time.deltaTime;
            }
            else
            {
                SpinSpeed -= 0.3f * Time.deltaTime;
            }


            Rotation += 100f * Time.deltaTime * SpinSpeed;
            CircleBase.transform.localRotation = Quaternion.Euler(0, 0, -Rotation);

            if (SpinSpeed <= 0f)

            {
                SpinSpeed = 0f;
                IsSpinning = false;

                float  normalizedAngle = Mathf.Repeat(Rotation, 360f);
                RewardNumber = Mathf.Clamp((int)(normalizedAngle / 45f), 0, RewardsPictures.Length - 1);

                if (!rewardHandled)

                {

                    rewardHandled = true;
                    ProcessWinningSlice(RewardNumber);
                }

            }

        }

        else if (RewardNumber != -1)


        {

            RewardsPictures[RewardNumber].transform.localScale = (1f + 0.2f * Mathf.Sin(10f * Time.time)) * Vector3.one;

        }
    }


    private void ProcessWinningSlice(int sliceIndex)

    {
        string prizeId = SlicePrizeIds[sliceIndex];
        DocumentReference docRef = db.Collection("users").Document(user.UserId);

        Dictionary<string, object> updates = new Dictionary<string, object>

        {
            {"spinsAvailable", FieldValue.Increment(-1) }


        };

        if (prizeId == "wheelDiscount30")

        {
            updates["wheeldiscount30"] = true;
            docRef.UpdateAsync(updates).ContinueWithOnMainThread(_
                =>
            {
                StartCoroutine(ShowRewardPanel(1.5f, "30 discount is available", RewardsPictures[sliceIndex].sprite));


            });


        }
        else
        {
            CollectionItemUI wonItem = collectionManager != null
            ? collectionManager.PickRandomLockedItemFromDivision(prizeId) : null;

            if (wonItem != null)

            {
                updates["unlockedItems"] = FieldValue.ArrayUnion(wonItem.itemId);
                docRef.UpdateAsync(updates).ContinueWithOnMainThread(_ =>

                {
                    if (collectionManager != null) collectionManager.LoadCollectionFromFirestore();
                    StartCoroutine(ShowRewardPanel(1.5f, $"Unlocked: {wonItem.itemName}!", wonItem.unlockedSprite));


                });


            }
            else
            {
                docRef.UpdateAsync(updates).ContinueWithOnMainThread(_ =>
                {
                    StartCoroutine(ShowRewardPanel(1.5f, "Division complete", RewardsPictures[sliceIndex].sprite));



                });



            }
        }
    }

    IEnumerator ShowRewardPanel(float seconds, string message, Sprite prizeSprite)

    {
        yield return new WaitForSeconds(seconds);
        RewardPanel.SetActive(true);
        RewardFinalText.text = message;
        RewardFinalImage.sprite = prizeSprite;
        UpdateSpinUI();


    }

    public void StartSpin()
    {
        if (!IsSpinning && availableSpins > 0 && user != null)

        {
            if (RewardNumber != -1)
                RewardsPictures[RewardNumber].transform.localScale = Vector3.one;

            RewardPanel.SetActive(false);
            availableSpins--;
            rewardHandled = false;
            SpinSpeed = Random.Range(4f, 14f);
            IsSpinning = true;
            RewardNumber = -1;
            UpdateSpinUI();


        }


    }

     void OnDisable()
    {
        if (spinsListener!=null)
        {
            spinsListener.Stop();
            spinsListener = null;
        }
    }


}



//    void Start()
//    {
//        Rotation = 0;
//        IsSpinning = false;
//        RewardNumber = -1;

//    }

//    // Update is called once per frame
//    void Update()
//    {
        
//        if (IsSpinning)
//        {
//            RewardPanel.gameObject.SetActive(false);

//            if( SpinSpeed >2)
//            {
//               SpinSpeed -= 2 * Time.deltaTime;


//            }
//            else
//            {
//                SpinSpeed -= .3f * Time.deltaTime;


//            }

//            Rotation += 100 * Time.deltaTime * SpinSpeed;
//            CircleBase.transform.localRotation = Quaternion.Euler(0, 0, -Rotation);


//            if (SpinSpeed <= 0)
//            {
//                SpinSpeed = 0;
//                IsSpinning = false;
//                RewardNumber = (int)((Rotation % 360) / 45);

//            }


//        }

//        else
//        {
//            if (RewardNumber!=-1)
//            {
//                RewardsPictures[RewardNumber].transform.localScale = (1 + 0.2f * Mathf.Sin(10 * Time.time)) * Vector3.one;
//                StartCoroutine(ShowRewardPanel(3));

//            }

//        }
//    }
//    IEnumerator ShowRewardPanel(int seconds)

//    {
//        yield return new WaitForSeconds(seconds);
//        RewardPanel.gameObject.SetActive(true);
//        RewardFinalText.text = RewardsPictures[RewardNumber].transform.GetComponentInChildren<Text>().text;
//        RewardFinalImage.sprite = RewardsPictures[RewardNumber].sprite;


//    }

//    public void StartSpin()

//    {
//        if (!IsSpinning)
//        {
//            SpinSpeed = Random.Range(4f, 14f);
//            IsSpinning = true;
//            RewardNumber = -1;
//        }
//    }

//}
