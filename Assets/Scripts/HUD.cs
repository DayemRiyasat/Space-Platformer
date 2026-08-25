using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Everything the player needs to read while running. Replaces the Debug.Log
// feedback, which was invisible outside the editor.
public class HUD : MonoBehaviour
{
    [Header("Readouts")]
    [SerializeField] TMP_Text timerText;
    [SerializeField] TMP_Text deathsText;
    [SerializeField] TMP_Text shardsText;

    [Header("Toast")]
    [SerializeField] CanvasGroup toastGroup;
    [SerializeField] TMP_Text toastText;
    [SerializeField] float toastHold = 1.2f;
    [SerializeField] float toastFade = 0.5f;

    [Header("Panels")]
    [SerializeField] CanvasGroup finishPanel;
    [SerializeField] TMP_Text finishStats;
    [SerializeField] CanvasGroup pausePanel;

    [Header("Screen fade")]
    [SerializeField] Image fadeImage;
    [SerializeField] float fadeInSpeed = 3.5f;
    [SerializeField] float fadeOutSpeed = 2.2f;

    float toastTimer;
    float fadeAlpha;

    void OnEnable()
    {
        GameEvents.CheckpointReached += OnCheckpoint;
        GameEvents.Collected += OnCollected;
        GameEvents.Hint += OnHint;
        GameEvents.Died += OnDied;
        GameEvents.Finished += OnFinished;
    }

    void OnDisable()
    {
        GameEvents.CheckpointReached -= OnCheckpoint;
        GameEvents.Collected -= OnCollected;
        GameEvents.Hint -= OnHint;
        GameEvents.Died -= OnDied;
        GameEvents.Finished -= OnFinished;
    }

    void Start()
    {
        Show(finishPanel, false);
        Show(pausePanel, false);
        if (toastGroup != null) toastGroup.alpha = 0f;
        fadeAlpha = 1f;                       // fade up from black on level start
    }

    void OnCheckpoint(string label, Vector3 at) { Toast(label.ToUpperInvariant()); }
    void OnCollected(Vector3 at) { }
    void OnHint(string message) { Toast(message.ToUpperInvariant()); }
    void OnDied(Vector3 at) { fadeAlpha = 0.85f; }

    void OnFinished()
    {
        var manager = GameManager.Instance;
        Show(finishPanel, true);

        if (finishStats != null && manager != null)
        {
            string best = "";
            float bestTime;
            if (manager.TryGetBestTime(out bestTime))
                best = "\n<size=60%>BEST  " + GameManager.FormatTime(bestTime) + "</size>";

            finishStats.text = string.Format(
                "TIME  {0}\nDEATHS  {1}\nSHARDS  {2} / {3}{4}",
                GameManager.FormatTime(manager.RunTime),
                manager.Deaths,
                Collectible.Gathered,
                Collectible.TotalInLevel,
                best);
        }
    }

    void Toast(string message)
    {
        if (toastText == null) return;
        toastText.text = message;
        toastTimer = toastHold;
        if (toastGroup != null) toastGroup.alpha = 1f;
    }

    void Update()
    {
        var manager = GameManager.Instance;

        if (timerText != null && manager != null)
            timerText.text = GameManager.FormatTime(manager.RunTime);
        if (deathsText != null && manager != null)
            deathsText.text = manager.Deaths.ToString();
        if (shardsText != null)
            shardsText.text = Collectible.Gathered + " / " + Collectible.TotalInLevel;

        if (manager != null) Show(pausePanel, manager.Current == GameManager.State.Paused);

        // Unscaled so the toast and fade keep animating while paused.
        float dt = Time.unscaledDeltaTime;

        if (toastGroup != null)
        {
            if (toastTimer > 0f) toastTimer -= dt;
            else toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, 0f, dt / Mathf.Max(toastFade, 0.01f));
        }

        if (fadeImage != null)
        {
            float speed = fadeAlpha > 0.5f ? fadeOutSpeed : fadeInSpeed;
            fadeAlpha = Mathf.MoveTowards(fadeAlpha, 0f, speed * dt);
            var color = fadeImage.color;
            fadeImage.color = new Color(color.r, color.g, color.b, fadeAlpha);
            fadeImage.enabled = fadeAlpha > 0.002f;
        }
    }

    static void Show(CanvasGroup group, bool visible)
    {
        if (group == null) return;
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    // Wired to the on-screen buttons.
    public void OnResumeButton() { if (GameManager.Instance != null) GameManager.Instance.Resume(); }
    public void OnRestartButton() { if (GameManager.Instance != null) GameManager.Instance.Restart(); }
    public void OnMenuButton() { if (GameManager.Instance != null) GameManager.Instance.ToMenu(); }
    public void OnQuitButton() { if (GameManager.Instance != null) GameManager.Instance.Quit(); }
}
