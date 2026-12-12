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
    public TMP_Text statusText;

    private FirebaseAuth auth;
    private FirebaseFirestore db;

    // Appends a hidden domain so users only have to type a simple username
    private const string FakeEmailDomain = "@bobashop.local";

    private void Start()
    {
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

    // Hook this to your "Create Account" Button
    public void OnRegisterClicked()
    {
        string username = usernameInput.text.Trim().ToLower();
        string password = passwordInput.text;

        if (string.IsNullOrEmpty(username) || password.Length < 6)
        {
            statusText.text = "Please choose username and password that are minimum 6 characters each and try again.";
            return;
        }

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
            CreateUserDatabaseProfile(newUser.UserId, username);
        });
    }

    private void CreateUserDatabaseProfile(string userId, string username)
    {
        DocumentReference docRef = db.Collection("users").Document(userId);
        Dictionary<string, object> userData = new Dictionary<string, object>
        {
            { "username", username },
            { "role", "customer" }, // Everyone registers as a customer by default
            { "stamps", 0 }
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
        statusText.text = "";
        ShowPanel(authPanel);
    }

    private void ShowPanel(GameObject activePanel)
    {
        authPanel.SetActive(activePanel == authPanel);
        customerPanel.SetActive(activePanel == customerPanel);
        employeePanel.SetActive(activePanel == employeePanel);
    }
}
