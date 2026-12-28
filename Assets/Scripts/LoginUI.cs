using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class LoginUI : MonoBehaviour
{
    [SerializeField] private string _nextSceneName;
    
    [SerializeField] private GameObject _loginPanel;
    [SerializeField] private TMP_InputField _emailInput;
    [SerializeField] private TMP_InputField _passwordInput;
    [SerializeField] private TMP_InputField _nameInput;
    [SerializeField] private Button _signUpButton;
    [SerializeField] private Button _loginButton;
    [SerializeField] private TextMeshProUGUI _statusText;

    [SerializeField] private GameObject _signedInPanel;
    [SerializeField] private TextMeshProUGUI _signedInText;
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _logOutButton;

    [SerializeField] private GameObject _verifyPanel;
    [SerializeField] private TextMeshProUGUI _verifyText;
    [SerializeField] private Button _checkButton;
    [SerializeField] private Button _resendButton;
    [SerializeField] private Button _verifyLogOutButton;

    private FirebaseAuth _auth;
    
    private void OnEnable() => BindButtonEvents();
    private async void Start() => await InitFirebaseAsync();
    private void OnDisable() => UnbindButtonEvents();
    private void OnDestroy() => UnbindAuthEvents();
    
    private void BindButtonEvents()
    {
        _signUpButton.onClick.AddListener(OnSignUpButtonClicked);
        _loginButton.onClick.AddListener(OnLoginButtonClicked);
        _logOutButton.onClick.AddListener(OnLogOutButtonClicked);
        _checkButton.onClick.AddListener(OnCheckButtonClicked);
        _resendButton.onClick.AddListener(OnResendButtonClicked);
        _verifyLogOutButton.onClick.AddListener(OnLogOutButtonClicked);
        _playButton.onClick.AddListener(OnPlayButtonClicked);
    }

    private void UnbindButtonEvents()
    {
        _signUpButton.onClick.RemoveListener(OnSignUpButtonClicked);
        _loginButton.onClick.RemoveListener(OnLoginButtonClicked);
        _logOutButton.onClick.RemoveListener(OnLogOutButtonClicked);
        _checkButton.onClick.RemoveListener(OnCheckButtonClicked);
        _resendButton.onClick.RemoveListener(OnResendButtonClicked);
        _verifyLogOutButton.onClick.RemoveListener(OnLogOutButtonClicked);
        _playButton.onClick.RemoveListener(OnPlayButtonClicked);
    }

    private void BindAuthEvents()
    {
        _auth.StateChanged += HandleStateChanged;
    }

    private void UnbindAuthEvents()
    {
        _auth.StateChanged -= HandleStateChanged;
    }
    
    private async Task InitFirebaseAsync()
    {
        SetButtonInteractable(false);
        _statusText.text = "Connecting...";

        DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync();
        if (status != DependencyStatus.Available)
        {
            Debug.LogError($"Login : Firebase 준비 실패 - {status}");
            _statusText.text = "Firebase is an available";
            return;
        }
        
        _auth = FirebaseAuth.DefaultInstance;
        
        // 자동 로그인을 끄려면
        // _auth.SignOut();
        // 근데 여기서 작동은 되지 않을거다
        // 논리상으로는 여기에 두면 작동해야 하는데 시스템상 되지 않는다
        // 방법 1. 초기화되는 씬을 따로 둔다.
        
        BindAuthEvents();
        _statusText.text = "";
        SetButtonInteractable(true);
    }

    private async void OnSignUpButtonClicked()
    {
        string playerName = _nameInput.text.Trim();
        if (string.IsNullOrEmpty(playerName))
        {
            _statusText.text = "Enter a name";
            return;
        }
        
        SetButtonInteractable(false);
        _statusText.text = "Signing up...";

        try
        {
            AuthResult result = await _auth.CreateUserWithEmailAndPasswordAsync(
                _emailInput.text.Trim(),
                _passwordInput.text.Trim()
                );
            
            
            // result.User가 null임
            await SetDisplayNameAsync(result.User, playerName);
            ShowAuthState();
            await SendVerificationMailAsync(result.User);
            Debug.Log($"LoginUI : 가입 완료 - {result.User.UserId} / {result.User.DisplayName}");
            _statusText.text = "";
        }
        catch (FirebaseException e)
        {
            Debug.LogWarning($"LoginUI : 가입 실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _statusText.text = "Sign up is failed";
        }
        
        SetButtonInteractable(true);
    }

    private async void OnLoginButtonClicked()
    {
        SetButtonInteractable(false);
        _statusText.text = "Logging in...";

        try
        {
            AuthResult result = await _auth.SignInWithEmailAndPasswordAsync(
                _emailInput.text.Trim(),
                _passwordInput.text.Trim()
                );
            
            Debug.Log($"LoginUI 로그인 완료 - {result.User.UserId}");
            _statusText.text = "";
        }
        catch (FirebaseException e)
        {
            Debug.LogWarning($"LoginUI : 로그인 실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _statusText.text = "Log in Failed";
        }
        
        SetButtonInteractable(true);
    }

    private async void OnCheckButtonClicked()
    {
        SetButtonInteractable(false);

        try
        {
            // 유저 정보 업데이트??
            await _auth.CurrentUser.ReloadAsync();
            if (!_auth.CurrentUser.IsEmailVerified)
            {
                _verifyText.text = "Not verified";
            }
            ShowAuthState();
        }
        catch (FirebaseException e)
        {
            Debug.Log($"LoginUI : 인증 확인 실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _verifyText.text = "Failed to check.";
        }
        
        SetButtonInteractable(true);
    }

    private async void OnResendButtonClicked()
    {
        SetButtonInteractable(false);
        await SendVerificationMailAsync(_auth.CurrentUser);
        SetButtonInteractable(true);
    }

    private async Task SendVerificationMailAsync(FirebaseUser user)
    {
        try
        {
            await user.SendEmailVerificationAsync();
            Debug.Log($"LoginUI : 인증 메일 전송 - {user.Email}");
            _verifyText.text = $"Mail sent to {user.Email}";
        }
        catch (FirebaseException e)
        {
            Debug.LogWarning($"LoginUI : 인증 메일 전송실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _verifyText.text = "Failed to send mail";
        }
    }
    
    private async Task SetDisplayNameAsync(FirebaseUser user, string name)
    {
        UserProfile profile = new();
        profile.DisplayName = name;
        
        await user.UpdateUserProfileAsync(profile);
    }

    private void OnLogOutButtonClicked()
    {
        // 로그아웃 처리
        _auth.SignOut();
        // 인풋필드 초기화
        _emailInput.text = "";
        _passwordInput.text = "";
        _statusText.text = "Logged Out";
        _verifyText.text = "Verify your Email";
        Debug.Log("LoginUI : 로그아웃");
    }

    // 자동 로그인 해제 관련
    [SerializeField] private bool _isSavedLogin;
    private void HandleStateChanged(object sender, EventArgs e)
    {
        // 이렇게 자동 로그인을 해제할 수 있다
        /*
        if (!_isSavedLogin)
        {
            if(_auth.CurrentUser != null) _auth.SignOut();
        }
        */

        ShowAuthState();
    }

    private void ShowAuthState()
    {
        FirebaseUser user = _auth.CurrentUser;
        bool isLoggedIn = user != null;
        bool isVerified = isLoggedIn && user.IsEmailVerified;
        
        // 로그인 안됐을 때
        _loginPanel.SetActive(!isLoggedIn);
        // 로그인 됐을 때 + 인증은 안됐을 때
        _verifyPanel.SetActive(isLoggedIn && !isVerified);
        // 로그인 됐을 때 + 인증까지 됐을 때
        _signedInPanel.SetActive(isVerified);
        
        
        if (!isLoggedIn) return;
        string userName = string.IsNullOrEmpty(user.DisplayName) ? user.Email : user.DisplayName;
        _signedInText.text = $"Welcome {userName}!";
    }

    private void OnPlayButtonClicked()
    {
        SceneManager.LoadScene(_nextSceneName);
    }
    
    private void SetButtonInteractable(bool isInteractable)
    {
        _signUpButton.interactable = isInteractable;
        _loginButton.interactable = isInteractable;
        _checkButton.interactable = isInteractable;
        _resendButton.interactable = isInteractable;
        _verifyLogOutButton.interactable = isInteractable;
    }
}
