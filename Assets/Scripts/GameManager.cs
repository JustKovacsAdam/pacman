using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controls the game flow: main menu, countdown, pause, life lost, win and lose screens.
// It creates itself and all of its UI when the game scene loads, so nothing has to be
// added to the scene by hand.
public class GameManager : MonoBehaviour
{
    public enum State { Menu, Countdown, Playing, Paused, Dying, Won, Lost }

    public static GameManager Instance { get; private set; }
    public State CurrentState { get; private set; }
    public bool IsPlaying { get { return CurrentState == State.Playing; } }

    // Set before reloading the scene to skip the main menu ("Play again" / "Restart").
    static bool skipMenuOnLoad = false;

    const float CountdownSeconds = 3f;
    const float DeathFreezeSeconds = 1f;

    AudioSource music;
    PlayerGhostInteraction player;
    PlayerPickup pickup;
    PlayerScore playerScore;
    ResetGhosts ghosts;

    Font font;
    GameObject menuPanel;
    GameObject pausePanel;
    GameObject endPanel;
    Text endTitle;
    Text endScore;
    Text countdownText;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (FindObjectOfType<PlayerGhostInteraction>() != null && FindObjectOfType<GameManager>() == null)
        {
            new GameObject("GameManager").AddComponent<GameManager>();
        }
    }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 0f;

        music = FindObjectOfType<AudioSource>();
        player = FindObjectOfType<PlayerGhostInteraction>();
        pickup = FindObjectOfType<PlayerPickup>();
        playerScore = FindObjectOfType<PlayerScore>();
        ghosts = FindObjectOfType<ResetGhosts>();

        if (music != null)
        {
            music.Stop();
        }

        BuildUI();

        if (skipMenuOnLoad)
        {
            skipMenuOnLoad = false;
            StartGame();
        }
        else
        {
            ShowOnly(menuPanel);
            CurrentState = State.Menu;
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    void Update()
    {
        bool pauseKey = Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape);
        bool confirmKey = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);

        switch (CurrentState)
        {
            case State.Menu:
                if (confirmKey) StartGame();
                break;
            case State.Playing:
                if (pauseKey) Pause();
                break;
            case State.Paused:
                if (pauseKey) Resume();
                break;
            case State.Won:
            case State.Lost:
                if (confirmKey) PlayAgain();
                break;
        }
    }

    // ---------- Game flow ----------

    public void StartGame()
    {
        ShowOnly(null);
        StartCoroutine(Countdown());
    }

    IEnumerator Countdown()
    {
        CurrentState = State.Countdown;
        Time.timeScale = 0f;
        countdownText.gameObject.SetActive(true);

        for (int i = (int)CountdownSeconds; i > 0; i--)
        {
            countdownText.text = i.ToString();
            yield return new WaitForSecondsRealtime(1f);
        }

        countdownText.text = "GO!";
        CurrentState = State.Playing;
        Time.timeScale = 1f;
        if (player != null) player.Revive();
        if (music != null)
        {
            music.Stop();
            music.time = 0f;
            music.Play();
        }

        yield return new WaitForSecondsRealtime(0.7f);
        countdownText.gameObject.SetActive(false);
    }

    public void Pause()
    {
        if (CurrentState != State.Playing) return;
        CurrentState = State.Paused;
        Time.timeScale = 0f;
        if (music != null) music.Pause();
        ShowOnly(pausePanel);
    }

    public void Resume()
    {
        if (CurrentState != State.Paused) return;
        ShowOnly(null);
        CurrentState = State.Playing;
        Time.timeScale = 1f;
        if (music != null) music.UnPause();
    }

    // Called by PlayerGhostInteraction when a ghost catches the player.
    public void OnLifeLost(bool gameOver)
    {
        if (CurrentState != State.Playing) return;
        CurrentState = State.Dying;
        Time.timeScale = 0f;
        if (music != null) music.Stop();
        StartCoroutine(LifeLostSequence(gameOver));
    }

    IEnumerator LifeLostSequence(bool gameOver)
    {
        yield return new WaitForSecondsRealtime(DeathFreezeSeconds);

        if (gameOver)
        {
            ShowEndScreen(false);
            yield break;
        }

        ResetBoard();
        yield return Countdown();
    }

    void ResetBoard()
    {
        if (player != null) player.ResetPosition();
        if (ghosts != null) ghosts.ResetLocation();
        if (pickup != null) pickup.ResetScatter();
    }

    // Called by AllPelletsCollected.
    public void OnAllPelletsCollected()
    {
        if (CurrentState != State.Playing) return;
        Time.timeScale = 0f;
        if (music != null) music.Stop();
        ShowEndScreen(true);
    }

    void ShowEndScreen(bool won)
    {
        CurrentState = won ? State.Won : State.Lost;
        endTitle.text = won ? "YOU WIN!" : "YOU LOSE";
        endTitle.color = won ? new Color(1f, 0.9f, 0f) : new Color(1f, 0.2f, 0.2f);
        endScore.text = "SCORE  " + CurrentScore();
        ShowOnly(endPanel);
    }

    string CurrentScore()
    {
        if (playerScore != null && playerScore.score != null)
        {
            string[] lines = playerScore.score.text.Split('\n');
            if (lines.Length > 1) return lines[1].Trim();
        }
        return "";
    }

    public void PlayAgain()
    {
        skipMenuOnLoad = true;
        ReloadScene();
    }

    public void GoToMainMenu()
    {
        skipMenuOnLoad = false;
        ReloadScene();
    }

    void ReloadScene()
    {
        Time.timeScale = 0f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ---------- UI ----------

    void ShowOnly(GameObject panel)
    {
        menuPanel.SetActive(panel == menuPanel);
        pausePanel.SetActive(panel == pausePanel);
        endPanel.SetActive(panel == endPanel);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    void BuildUI()
    {
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        if (FindObjectOfType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        GameObject canvasObject = new GameObject("GameUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800, 600);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasObject.transform;

        Color yellow = new Color(1f, 0.9f, 0f);
        Color hintColor = new Color(0.75f, 0.75f, 0.75f);

        // Main menu
        menuPanel = CreatePanel(root, "MainMenu", 0.92f);
        CreateText(menuPanel.transform, "PACMAN", 90, yellow, new Vector2(0, 150), FontStyle.Bold);
        CreateButton(menuPanel.transform, "PLAY", new Vector2(0, 10), StartGame);
        CreateText(menuPanel.transform, "Press ENTER to start", 22, Color.white, new Vector2(0, -70), FontStyle.Normal);
        CreateText(menuPanel.transform, "Arrow keys / WASD to move     P to pause", 20, hintColor, new Vector2(0, -200), FontStyle.Normal);

        // Pause menu
        pausePanel = CreatePanel(root, "PauseMenu", 0.75f);
        CreateText(pausePanel.transform, "PAUSED", 70, yellow, new Vector2(0, 150), FontStyle.Bold);
        CreateButton(pausePanel.transform, "RESUME", new Vector2(0, 40), Resume);
        CreateButton(pausePanel.transform, "RESTART", new Vector2(0, -40), PlayAgain);
        CreateButton(pausePanel.transform, "MAIN MENU", new Vector2(0, -120), GoToMainMenu);
        CreateText(pausePanel.transform, "Press P to resume", 20, hintColor, new Vector2(0, -210), FontStyle.Normal);

        // Win / lose screen
        endPanel = CreatePanel(root, "EndScreen", 0.85f);
        endTitle = CreateText(endPanel.transform, "", 80, yellow, new Vector2(0, 150), FontStyle.Bold);
        endScore = CreateText(endPanel.transform, "", 34, Color.white, new Vector2(0, 60), FontStyle.Normal);
        CreateButton(endPanel.transform, "PLAY AGAIN", new Vector2(0, -30), PlayAgain);
        CreateButton(endPanel.transform, "MAIN MENU", new Vector2(0, -110), GoToMainMenu);
        CreateText(endPanel.transform, "Press ENTER to play again", 20, hintColor, new Vector2(0, -200), FontStyle.Normal);

        // Countdown
        countdownText = CreateText(root, "", 110, yellow, Vector2.zero, FontStyle.Bold);
        Outline outline = countdownText.gameObject.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(3, -3);
        countdownText.gameObject.SetActive(false);
    }

    GameObject CreatePanel(Transform parent, string name, float opacity)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, opacity);
        return panel;
    }

    Text CreateText(Transform parent, string content, int size, Color color, Vector2 position, FontStyle style)
    {
        GameObject textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(760, size * 1.4f);
        Text text = textObject.GetComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    void CreateButton(Transform parent, string label, Vector2 position, UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(260, 60);

        Image image = buttonObject.GetComponent<Image>();
        image.color = Color.white;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.1f, 0.1f, 0.85f);
        colors.highlightedColor = new Color(0.25f, 0.25f, 1f);
        colors.pressedColor = new Color(0.05f, 0.05f, 0.6f);
        colors.selectedColor = colors.normalColor;
        button.colors = colors;
        button.onClick.AddListener(onClick);

        Text text = CreateText(buttonObject.transform, label, 28, Color.white, Vector2.zero, FontStyle.Bold);
        RectTransform textRect = text.GetComponent<RectTransform>();
        textRect.sizeDelta = rect.sizeDelta;
    }
}
