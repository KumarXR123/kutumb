using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class LoginUI : MonoBehaviour
{
    [Header("Input Fields")]
    public TMP_InputField usernameInput;
    public TMP_InputField passwordInput;

    [Header("UI")]
    public Button loginButton;
    public TMP_Text errorText;

    [Header("Mock Credentials")]
    public string correctUsername = "kutumb";
    public string correctPassword = "1234";

    private void Start()
    {
        errorText.gameObject.SetActive(false);
        loginButton.onClick.AddListener(OnLoginPress);
    }

    void OnLoginPress()
    {
        string user = usernameInput.text.Trim();
        string pass = passwordInput.text.Trim();

        if (user == correctUsername && pass == correctPassword)
        {
            SceneManager.LoadScene("Humanoid");
        }
        else
        {
            StartCoroutine(ShowError());
        }
    }

    IEnumerator ShowError()
    {
        errorText.text = "Invalid Login";
        errorText.gameObject.SetActive(true);
        yield return new WaitForSeconds(2f);
        errorText.gameObject.SetActive(false);
    }
}
