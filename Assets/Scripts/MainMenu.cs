using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

// Title screen. Keeps the same look as the run so the game reads as one piece.
public class MainMenu : MonoBehaviour
{
    [SerializeField] string levelScene = "SampleScene";
    [SerializeField] TMP_Text bestTimeText;
    [SerializeField] Transform spinningLogo;
    [SerializeField] float logoSpin = 18f;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;

        if (bestTimeText != null)
        {
            float best = PlayerPrefs.GetFloat("best_" + levelScene, float.MaxValue);
            bestTimeText.text = best < float.MaxValue
                ? "BEST RUN   " + GameManager.FormatTime(best)
                : "NO RUN RECORDED";
        }
    }

    void Update()
    {
        if (spinningLogo != null)
            spinningLogo.Rotate(0f, logoSpin * Time.deltaTime, 0f, Space.World);

        var kb = Keyboard.current;
        var pad = Gamepad.current;

        bool start = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                  || (pad != null && pad.buttonSouth.wasPressedThisFrame);

        if (start) OnPlayButton();
    }

    public void OnPlayButton()
    {
        if (Application.CanStreamedLevelBeLoaded(levelScene)) SceneManager.LoadScene(levelScene);
        else Debug.LogWarning("Scene not in Build Settings: " + levelScene);
    }

    public void OnQuitButton()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
