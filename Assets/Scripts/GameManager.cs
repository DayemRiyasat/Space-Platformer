using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Owns run state: the timer, the death count, pausing, restarting and the
// finish. Everything it needs to know arrives through GameEvents.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum State { Running, Paused, Finished }

    public State Current { get; private set; }
    public float RunTime { get; private set; }
    public int Deaths { get; private set; }

    [SerializeField] PlatformerController player;

    void Awake()
    {
        Instance = this;
        Current = State.Running;
        Time.timeScale = 1f;
    }

    void OnEnable()
    {
        GameEvents.Died += OnDied;
        GameEvents.Finished += OnFinished;
    }

    void OnDisable()
    {
        GameEvents.Died -= OnDied;
        GameEvents.Finished -= OnFinished;
        if (Instance == this) Instance = null;
    }

    void OnDied(Vector3 at)
    {
        if (Current == State.Running) Deaths++;
    }

    void OnFinished()
    {
        if (Current == State.Finished) return;

        Current = State.Finished;
        if (player != null) player.SetControlsLocked(true);
        SaveBestTime();
    }

    void Update()
    {
        if (Current == State.Running) RunTime += Time.unscaledDeltaTime;

        var kb = Keyboard.current;
        var pad = Gamepad.current;

        bool pausePressed = (kb != null && kb.escapeKey.wasPressedThisFrame)
                         || (pad != null && pad.startButton.wasPressedThisFrame);
        bool restartPressed = (kb != null && kb.rKey.wasPressedThisFrame)
                           || (pad != null && pad.selectButton.wasPressedThisFrame);

        if (restartPressed) { Restart(); return; }

        if (pausePressed)
        {
            if (Current == State.Running) Pause();
            else if (Current == State.Paused) Resume();
        }
    }

    public void Pause()
    {
        if (Current != State.Running) return;
        Current = State.Paused;
        Time.timeScale = 0f;
        if (player != null) player.SetControlsLocked(true);
    }

    public void Resume()
    {
        if (Current != State.Paused) return;
        Current = State.Running;
        Time.timeScale = 1f;
        if (player != null) player.SetControlsLocked(false);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ToMenu()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded("MainMenu")) SceneManager.LoadScene("MainMenu");
        else Restart();
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void SaveBestTime()
    {
        string key = "best_" + SceneManager.GetActiveScene().name;
        float best = PlayerPrefs.GetFloat(key, float.MaxValue);
        if (RunTime < best)
        {
            PlayerPrefs.SetFloat(key, RunTime);
            PlayerPrefs.Save();
        }
    }

    public bool TryGetBestTime(out float best)
    {
        string key = "best_" + SceneManager.GetActiveScene().name;
        best = PlayerPrefs.GetFloat(key, float.MaxValue);
        return best < float.MaxValue;
    }

    public static string FormatTime(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        float rest = seconds - minutes * 60f;
        return string.Format("{0}:{1:00.00}", minutes, rest);
    }
}
