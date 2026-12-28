using Firebase.Auth;
using Firebase.Firestore;
using System.Collections.Generic;
using TMPro;
using UnityEngine;


using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;

public class AuthorizationManager : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject authPanel;
    public GameObject customerPanel;
    public GameObject employeePanel;

    [Header("Auth Inputs & Feedback")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;
    public TMP_InputField passwordcheckInput;
    public TMP_Dropdown genderDropdown;
    public TMP_Dropdown dayDropdown;
    public TMP_Dropdown monthDropdown;
    public TMP_Dropdown yearDropdown;
    public TMP_Text statusText;

    private FirebaseAuth auth;
    private FirebaseFirestore db;

    // Appends a hidden domain so users only have to type a simple username
    private const string FakeEmailDomain = "@bobashop.local";

    private void Start()
    {
        PopulateBirthdateDropdowns();
        ShowPanel(authPanel);
        statusText.text = "Connecting to server...";
        Screen.brightness = 1.0f;

        // Initialize Firebase and check dependencies
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.Result == DependencyStatus.Available)
            {
                auth = FirebaseAuth.DefaultInstance;
                db = FirebaseFirestore.DefaultInstance;
                statusText.text = "";

                // Auto-login if the user already logged in previously on this phone
                if (auth.CurrentUser != null)
                {
                    statusText.text = "Welcome back! Loading profile...";
                    RouteUserByRole(auth.CurrentUser.UserId);
                }
            }
            else
            {
                statusText.text = "Firebase Error: " + task.Result;
            }
        });
    }

    
    public void OnRegisterClicked()
    {
        string username = usernameInput.text.Trim().ToLower();
        string password = passwordInput.text;

        string checkpassword = passwordcheckInput.text != null ? passwordcheckInput.text : ""; 

        if (string.IsNullOrEmpty(username) || password.Length < 4)
        {
            statusText.text = "Please choose username and password that are minimum 4 characters each and try again.";
            return;
        }

        if (genderDropdown.value == 0)

        {
            statusText.text = "Please select your gender.";
            return;

        }

        if( password!= checkpassword)
        {
            statusText.text = "Passwords do not match";
            return; 
        }

        if (dayDropdown.value == 0 || monthDropdown.value == 0 || yearDropdown.value == 0)
        {
            statusText.text = "Please fill your bithdate";
            return;
        }

        int dayInt = int.Parse(dayDropdown.options[dayDropdown.value].text);
        int monthInt = monthDropdown.value;
        int yearInt= int.Parse(yearDropdown.options[yearDropdown.value].text);  
        
        if (dayInt>System.DateTime.DaysInMonth(yearInt,monthInt))
        {

            statusText.text = "Please select a valid calendar date";
                return;
        }

        System.DateTime birthDate = new System.DateTime(yearInt, monthInt, dayInt);
        if (birthDate>System.DateTime.Today.AddYears(-16))
        {
            statusText.text = "You must be at least 16 y.o. to create an account";
            return;
        }


        string selectedGender = genderDropdown.options[genderDropdown.value].text;
        string day = dayDropdown.options[dayDropdown.value].text;
        string month = monthDropdown.value.ToString("00");
        string year = yearDropdown.options[yearDropdown.value].text;
        string formattedBirthdate = $"{dayInt:00}-{monthInt:00}-{yearInt}";

        statusText.text = "Creating account...";
        string formattedEmail = username + FakeEmailDomain;

        auth.CreateUserWithEmailAndPasswordAsync(formattedEmail, password).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                statusText.text = "Registration failed (username may already be taken).";
                return;
            }

            FirebaseUser newUser = task.Result.User;
            CreateUserDatabaseProfile(newUser.UserId, username, formattedBirthdate, selectedGender);
        });
    }

    private void PopulateBirthdateDropdowns()

    {
        dayDropdown.ClearOptions();
        List<string> days = new List<string> { "Day" };
        for (int d = 1; d <= 31; d++) days.Add(d.ToString("00"));
        dayDropdown.AddOptions(days);

        monthDropdown.ClearOptions();
        List<string> months = new List<string> {
            "Month", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12" };
        monthDropdown.AddOptions(months);

        yearDropdown.ClearOptions();
        List<string> years = new List<string> { "Year" };
        int currentYear = System.DateTime.Now.Year-16;
        for (int y = currentYear; y >= 1930; y--) years.Add(y.ToString());
        yearDropdown.AddOptions(years);
    }

            private void CreateUserDatabaseProfile(string userId, string username, string birthdate, string gender)
            {
                DocumentReference docRef = db.Collection("users").Document(userId);
                Dictionary<string, object> userData = new Dictionary<string, object>
                {
                    { "username", username },
                    { "role", "customer" }, // Everyone registers as a customer by default
                    { "stamps", 0 },
                    {"spinsAvailable",0 },
                    { "discount50Redeemed", false },
                    { "birthdate", birthdate },
                    { "gender", gender }
                };

                docRef.SetAsync(userData).ContinueWithOnMainThread(task =>
                {
                    if (task.IsCompletedSuccessfully)
                    {
                        statusText.text = "";
                        RouteUserByRole(userId);
                    }
                    else
                    {
                        Debug.LogError("Firestore Write Error: " + task.Exception?.GetBaseException().Message);
                        statusText.text = "Failed to save profile data.";
                    }
                });
            }

    // Hook this to your "Login" Button
    public void OnLoginClicked()
    {
        string username = usernameInput.text.Trim().ToLower();
        string password = passwordInput.text;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            statusText.text = "Please enter both username and password.";
            return;
        }

        statusText.text = "Logging in...";
        string formattedEmail = username + FakeEmailDomain;

        auth.SignInWithEmailAndPasswordAsync(formattedEmail, password).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                statusText.text = "Invalid username or password.";
                return;
            }

            statusText.text = "";
            RouteUserByRole(task.Result.User.UserId);
        });
    }

    private void RouteUserByRole(string userId)
    {
        db.Collection("users").Document(userId).GetSnapshotAsync().ContinueWithOnMainThread(task =>
        {
            if (!task.IsCompletedSuccessfully || !task.Result.Exists)
            {
                statusText.text = "User profile not found.";
                return;
            }

            string role = task.Result.GetValue<string>("role");

            if (role == "employee")
            {
                ShowPanel(employeePanel);
            }
            else
            {
                ShowPanel(customerPanel);
            }
        });
    }

    // Hook this to a "Logout" Button on both Customer and Employee panels
    public void OnLogoutClicked()
    {
        auth.SignOut();
        usernameInput.text = "";
        passwordInput.text = "";
        passwordcheckInput.text = "";
        statusText.text = "";
        ShowPanel(authPanel);
    }

    private void ShowPanel(GameObject activePanel)
    {
        authPanel.SetActive(activePanel == authPanel);
        customerPanel.SetActive(activePanel == customerPanel);
        employeePanel.SetActive(activePanel == employeePanel);

        if (activePanel==authPanel||activePanel==customerPanel)

        {
            Screen.brightness = 1.0f;

        }
    }

   
}
