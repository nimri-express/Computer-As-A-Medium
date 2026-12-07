using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public GameObject playerPrefab;
    public GameObject enemyOnePrefab;
    public GameObject cloudPrefab;
    public GameObject coinPrefab;

    public GameObject powerupPrefab;
    public GameObject audioPlayer;
    public AudioClip powerupSound;
    public AudioClip powerdownSound;
    public TextMeshProUGUI powerupText;

    public TextMeshProUGUI livesText;
    public TextMeshProUGUI scoreText;

    public float horizontalScreenSize;
    public float verticalScreenSize;

    public int score;

    // Local high score persists across runs and scene reloads.
    private const string HighScoreKey = "FighterPlanes.HighScore";
    public int HighScore { get; private set; }
    private int highScoreAtStart;

    [Header("Main Menu Audio")]
    public AudioClip menuMusic;
    [Range(0f, 1f)] public float menuMusicVolume = 0.6f;
    private AudioSource menuMusicSource;

    [Min(1)] public int enemiesRequiredForBoss = 15;
    public int EnemiesDefeated { get; private set; }
    public bool BossReady { get; private set; }
    public event System.Action BossUnlocked;
    private TextMeshProUGUI bossCounterText;

    [Range(0f, 1f)] public float heartDropChance = 0.25f;

    private readonly RawImage[] lifeHearts = new RawImage[3];
    private Texture2D fullHeartTexture;
    private Texture2D emptyHeartTexture;
    private Sprite heartPickupSprite;

    private GameObject startMenu;
    private bool startingGame;
    private bool gameEnded;
    private bool gameplayStarted;
    private static bool retryOnLoad;
    public bool GameEnded => gameEnded;

    void Start()
    {
        horizontalScreenSize = 10f;
        verticalScreenSize = 6.5f;
        score = 0;
        HighScore = Mathf.Max(0, PlayerPrefs.GetInt(HighScoreKey, 0));
        highScoreAtStart = HighScore;
        if (scoreText != null) scoreText.text = "Score: 0";
        EnemiesDefeated = 0;
        BossReady = false;
        CreateBossCounter();
        RefreshBossCounter();
        if (powerupText != null) powerupText.text = "";
        CreateSky();
        SetHudVisible(false);
        // Retry goes straight into gameplay, without briefly playing menu music.
        if (retryOnLoad)
        {
            retryOnLoad = false;
            StartGame();
        }
        else
        {
            CreateStartMenu();
            if (startMenu != null && startMenu.activeSelf) PlayMenuMusic();
        }
    }

    void SetHudVisible(bool visible)
    {
        if (livesText != null) livesText.gameObject.SetActive(visible);
        if (scoreText != null) scoreText.gameObject.SetActive(visible);
        if (bossCounterText != null) bossCounterText.gameObject.SetActive(visible);
        if (powerupText != null) powerupText.gameObject.SetActive(visible);
    }

    void CreateStartMenu()
    {
        Canvas canvas = scoreText != null ? scoreText.GetComponentInParent<Canvas>(true) : FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("No Canvas found for start menu. Starting gameplay directly.");
            StartGame();
            return;
        }

        startMenu = new GameObject("StartMenu", typeof(RectTransform));
        RectTransform menuRect = startMenu.GetComponent<RectTransform>();
        menuRect.SetParent(canvas.transform, false);
        menuRect.anchorMin = Vector2.zero;
        menuRect.anchorMax = Vector2.one;
        menuRect.offsetMin = menuRect.offsetMax = Vector2.zero;
        menuRect.SetAsLastSibling();

        TextMeshProUGUI title = CreateMenuText(menuRect, "GameTitle", "FIGHTER PLANES", 52f, new Vector2(0f, 80f), new Vector2(720f, 95f));
        title.fontStyle = FontStyles.Bold;
        title.enableAutoSizing = true;
        title.fontSizeMin = 24f;
        title.fontSizeMax = 52f;
        title.rectTransform.anchorMin = new Vector2(0.05f, 0.5f);
        title.rectTransform.anchorMax = new Vector2(0.95f, 0.5f);
        title.rectTransform.sizeDelta = new Vector2(0f, 95f);

        GameObject buttonObject = new GameObject("StartGameButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.SetParent(menuRect, false);
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(250f, 58f);
        buttonRect.anchoredPosition = new Vector2(0f, -35f);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.94f, 0.96f, 1f, 1f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(StartGame);
        TextMeshProUGUI label = CreateMenuText(buttonRect, "Label", "START GAME", 27f, Vector2.zero, new Vector2(240f, 54f));
        label.color = new Color(0.12f, 0.22f, 0.36f, 1f);
        label.fontStyle = FontStyles.Bold;
        CreateMenuText(menuRect, "SavedHighScore", "High score: " + HighScore,
            23f, new Vector2(0f, -105f), new Vector2(380f, 44f));
    }

    void PlayMenuMusic()
    {
        if (menuMusic == null)
        {
            Debug.LogWarning("Assign the existing Assets/Audio/music clip to GameManager > Menu Music.");
            return;
        }
        if (menuMusicSource == null)
        {
            menuMusicSource = gameObject.AddComponent<AudioSource>();
            menuMusicSource.playOnAwake = false;
            menuMusicSource.spatialBlend = 0f;
        }
        menuMusicSource.clip = menuMusic;
        menuMusicSource.loop = true;
        menuMusicSource.volume = menuMusicVolume;
        menuMusicSource.Play();
    }

    void StopMenuMusic()
    {
        if (menuMusicSource != null) menuMusicSource.Stop();
    }

    TextMeshProUGUI CreateMenuText(RectTransform parent, string objectName, string text, float fontSize, Vector2 position, Vector2 size)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        TextMeshProUGUI label = obj.GetComponent<TextMeshProUGUI>();
        if (scoreText != null) label.font = scoreText.font;
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    public void StartGame()
    {
        if (startingGame) return;
        startingGame = true;
        bool fromMenu = startMenu != null && startMenu.activeSelf;
        StopMenuMusic();
        if (startMenu != null) startMenu.SetActive(false);
        if (fromMenu) PlaySound(1); // Existing power-up sound on Start Game.
        StartCoroutine(EnterPlayer());
    }

    IEnumerator EnterPlayer()
    {
        Camera cam = Camera.main;
        Vector3 target = transform.position;
        Vector3 entry = target;
        if (cam != null && cam.orthographic)
        {
            target = new Vector3(cam.transform.position.x, cam.transform.position.y - cam.orthographicSize * 0.65f, 0f);
            entry = new Vector3(target.x, cam.transform.position.y - cam.orthographicSize - 2f, 0f);
        }
        GameObject playerObject = Instantiate(playerPrefab, entry, Quaternion.identity);
        PlayerController player = playerObject.GetComponent<PlayerController>();
        Rigidbody2D rb = playerObject.GetComponent<Rigidbody2D>();
        bool wasSimulated = rb != null && rb.simulated;
        if (player != null)
        {
            player.enabled = false;
            if (player.shieldPrefab != null) player.shieldPrefab.SetActive(false);
            if (player.thrusterPrefab != null) player.thrusterPrefab.SetActive(false);
        }
        if (rb != null) rb.simulated = false;

        const float duration = 0.65f;
        float elapsed = 0f;
        while (elapsed < duration && playerObject != null)
        {
            elapsed += Time.deltaTime;
            playerObject.transform.position = Vector3.Lerp(entry, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        if (playerObject == null) yield break;
        playerObject.transform.position = target;
        SetHudVisible(true);
        if (rb != null) rb.simulated = wasSimulated;
        if (player != null) player.enabled = true;
        gameplayStarted = true;
        InvokeRepeating(nameof(CreateEnemy), 1f, 3f);
        InvokeRepeating(nameof(CreateCoin), 2f, 5f);
        StartCoroutine(SpawnPowerup());
    }

    void CreateEnemy()
    {
        if (BossReady || gameEnded) return;
        Instantiate(enemyOnePrefab,
            new Vector3(Random.Range(-horizontalScreenSize, horizontalScreenSize) * 0.9f, verticalScreenSize, 0),
            Quaternion.Euler(180, 0, 0));
    }

    void CreateBossCounter()
    {
        if (scoreText == null) return;
        bossCounterText = Instantiate(scoreText, scoreText.transform.parent, false);
        bossCounterText.gameObject.name = "BossCountdown";
        RectTransform scoreRect = scoreText.rectTransform;
        RectTransform counterRect = bossCounterText.rectTransform;
        counterRect.anchoredPosition3D = scoreRect.anchoredPosition3D + new Vector3(0f, -32f, 0f);
        counterRect.sizeDelta = new Vector2(Mathf.Max(300f, scoreRect.rect.width), 30f);
        bossCounterText.fontSize = 18f;
        bossCounterText.enableAutoSizing = false;
        bossCounterText.enableWordWrapping = false;
        bossCounterText.alignment = TextAlignmentOptions.Right;
        bossCounterText.raycastTarget = false;
    }

    void RefreshBossCounter()
    {
        if (bossCounterText == null) return;
        int remaining = Mathf.Max(0, Mathf.Max(1, enemiesRequiredForBoss) - EnemiesDefeated);
        bossCounterText.text = "Enemies until boss: " + remaining;
    }

    public void RegisterEnemyDefeat()
    {
        if (BossReady || gameEnded) return;
        EnemiesDefeated++;
        RefreshBossCounter();
        if (EnemiesDefeated >= Mathf.Max(1, enemiesRequiredForBoss))
        {
            BossReady = true;
            CancelInvoke(nameof(CreateEnemy));
            BossUnlocked?.Invoke();
            StartBossEntrance();
        }
    }

    void StartBossEntrance()
    {
        if (bossCounterText != null) bossCounterText.text = "BOSS INCOMING!";
        TVBossEntrance entrance = gameObject.AddComponent<TVBossEntrance>();
        entrance.Begin(scoreText, bossCounterText);
    }

    // Coins only spawn where the player can actually reach them.
    void CreateCoin()
    {
        if (gameEnded || coinPrefab == null) return;
        Camera cam = Camera.main;
        PlayerController player = FindObjectOfType<PlayerController>();
        if (cam == null || !cam.orthographic || player == null) return;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        float left = cam.transform.position.x - halfWidth;
        float right = cam.transform.position.x + halfWidth;
        float bottom = cam.transform.position.y - halfHeight;
        float middle = cam.transform.position.y;

        SpriteRenderer body = player.GetComponent<SpriteRenderer>();
        float lowerPadding = body != null ? Mathf.Max(0f, player.transform.position.y - body.bounds.min.y) : 0f;
        float upperPadding = body != null ? Mathf.Max(0f, body.bounds.max.y - player.transform.position.y) : 0f;
        const float coinMargin = 0.4f;
        float minX = left + coinMargin;
        float maxX = right - coinMargin;
        float minY = bottom + Mathf.Max(lowerPadding, coinMargin);
        float maxY = middle - Mathf.Max(upperPadding, coinMargin);
        if (minX > maxX || minY > maxY) return;

        float x = Random.Range(minX, maxX);
        float y = Random.Range(minY, maxY);
        Instantiate(coinPrefab, new Vector3(x, y, 0f), Quaternion.identity);
    }

    void CreateSky()
    {
        for (int i = 0; i < 30; i++)
        {
            Instantiate(cloudPrefab,
                new Vector3(Random.Range(-horizontalScreenSize, horizontalScreenSize), Random.Range(-verticalScreenSize, verticalScreenSize), 0),
                Quaternion.identity);
        }
    }

    public void AddScore(int earnedScore)
    {
        if (gameEnded) return;
        score += earnedScore;
        if (scoreText != null) scoreText.text = "Score: " + score;
        SaveHighScore();
    }

    void SaveHighScore()
    {
        if (score <= HighScore) return;
        HighScore = score;
        PlayerPrefs.SetInt(HighScoreKey, HighScore);
        PlayerPrefs.Save();
    }

    void CreatePowerup()
    {
        if (gameEnded || powerupPrefab == null) return;
        Instantiate(powerupPrefab,
            new Vector3(Random.Range(-horizontalScreenSize * 0.8f, horizontalScreenSize * 0.8f), verticalScreenSize, 0f),
            Quaternion.identity);
    }

    IEnumerator SpawnPowerup()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(3f, 5f));
            CreatePowerup();
        }
    }

    public void ManagePowerupText(int kind)
    {
        if (powerupText == null) return;
        switch (kind)
        {
            case 1: powerupText.text = "Speed!"; break;
            case 2: powerupText.text = "Double Weapon!"; break;
            case 3: powerupText.text = "Triple Weapon!"; break;
            case 4: powerupText.text = "Shield!"; break;
            case 5: powerupText.text = "Rapid Fire!"; break;
            default: powerupText.text = ""; break;
        }
    }

    public void PlaySound(int kind)
    {
        AudioSource speaker = audioPlayer != null ? audioPlayer.GetComponent<AudioSource>() : null;
        if (speaker == null) return;
        if (kind == 1 && powerupSound != null) speaker.PlayOneShot(powerupSound);
        if (kind == 2 && powerdownSound != null) speaker.PlayOneShot(powerdownSound);
    }

    bool CreateHeartHUD()
    {
        if (livesText == null) return false;
        if (lifeHearts[0] != null) return true;

        fullHeartTexture = Resources.Load<Texture2D>("FinalHeartHUD/HeartRed");
        emptyHeartTexture = Resources.Load<Texture2D>("FinalHeartHUD/HeartGray");
        if (fullHeartTexture == null || emptyHeartTexture == null)
        {
            Debug.LogWarning("Heart HUD textures not found. Keeping numeric lives display.");
            return false;
        }

        RectTransform label = livesText.rectTransform;
        for (int i = 0; i < lifeHearts.Length; i++)
        {
            GameObject icon = new GameObject("LifeHeart" + (i + 1), typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            icon.layer = livesText.gameObject.layer;
            RectTransform rect = icon.GetComponent<RectTransform>();
            rect.SetParent(label, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(42f, 42f * 350f / 369f);
            rect.anchoredPosition3D = new Vector3(21f + i * 50f, 0f, 0f);
            RawImage image = icon.GetComponent<RawImage>();
            image.raycastTarget = false;
            image.color = Color.white;
            lifeHearts[i] = image;
        }
        livesText.enabled = false;
        return true;
    }

    public void ChangeLivesText(int currentLives)
    {
        if (livesText == null) return;
        if (!CreateHeartHUD())
        {
            livesText.text = "Lives: " + currentLives;
            return;
        }
        int visibleLives = Mathf.Clamp(currentLives, 0, lifeHearts.Length);
        for (int i = 0; i < lifeHearts.Length; i++)
            lifeHearts[i].texture = i < visibleLives ? fullHeartTexture : emptyHeartTexture;
    }

    public void TrySpawnHeartPickup(Vector3 spawnPosition)
    {
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player == null || player.lives >= player.maxLives) return;
        if (Random.value > heartDropChance) return;

        SpawnHeartPickup(spawnPosition, false);
    }

    public void SpawnGuaranteedHeart(Vector3 spawnPosition)
    {
        // Always drop one heart for a broken weapon, even at full health.
        SpawnHeartPickup(spawnPosition, true);
    }

    private void SpawnHeartPickup(Vector3 spawnPosition, bool guaranteed)
    {
        if (heartPickupSprite == null)
        {
            Sprite[] frames = HeartPickup.GetAnimationFrames();
            if (frames.Length > 0) heartPickupSprite = frames[0];
        }
        if (heartPickupSprite == null)
        {
            Debug.LogWarning("Heart animation frames missing from Assets/Resources/HeartPickup/Animation.");
            return;
        }

        GameObject heart = new GameObject("HeartPickup",
            typeof(SpriteRenderer), typeof(CircleCollider2D), typeof(Rigidbody2D), typeof(HeartPickup), typeof(Glider));
        heart.tag = "Untagged";
        if (guaranteed)
        {
            Camera cam = Camera.main;
            if (cam != null && cam.orthographic)
            {
                float halfWidth = cam.orthographicSize * cam.aspect;
                spawnPosition.x = Mathf.Clamp(spawnPosition.x, cam.transform.position.x - halfWidth + 0.55f, cam.transform.position.x + halfWidth - 0.55f);
                // Drop into the reachable area, rather than behind the boss.
                spawnPosition.y = cam.transform.position.y + 0.3f;
            }
        }
        heart.transform.position = spawnPosition;

        SpriteRenderer sr = heart.GetComponent<SpriteRenderer>();
        sr.sprite = heartPickupSprite;
        sr.sortingOrder = 2;
        sr.transform.localScale = Vector3.one * (0.8f / Mathf.Max(0.01f, heartPickupSprite.bounds.size.x));

        CircleCollider2D col = heart.GetComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.45f;

        Rigidbody2D rb = heart.GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.simulated = true;

        Glider glider = heart.GetComponent<Glider>();
        glider.goingUp = false;
        glider.speed = guaranteed ? 1.25f : 2.2f;
        if (guaranteed) { sr.sortingOrder = 14; heart.GetComponent<HeartPickup>().lifetime = 8f; }
    }
    void Update()
    {
        if (gameplayStarted && !gameEnded && FindObjectOfType<PlayerController>() == null)
            EndGame(false);
    }

    public void EndGame(bool won)
    {
        if (gameEnded) return;
        gameEnded = true;
        SaveHighScore();
        StopMenuMusic();
        CancelInvoke();
        StopAllCoroutines();
        if (bossCounterText != null) bossCounterText.text = "";
        if (powerupText != null) powerupText.text = "";
        TVBossEntrance boss = GetComponent<TVBossEntrance>();
        if (!won && boss != null) boss.AbortEncounter();
        PlayerController player = FindObjectOfType<PlayerController>();
        if (player != null) player.enabled = false;
        foreach (GameObject bullet in GameObject.FindGameObjectsWithTag("Weapons")) Destroy(bullet);
        Canvas canvas = scoreText != null ? scoreText.GetComponentInParent<Canvas>(true) : FindObjectOfType<Canvas>();
        if (canvas == null) return;
        GameObject panel = new GameObject("ResultsMenu", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.SetAsLastSibling();
        panel.GetComponent<Image>().color = new Color(0.08f, 0.10f, 0.15f, 0.86f);
        TextMeshProUGUI heading = CreateMenuText(rect, "ResultTitle", won ? "YOU WIN!" : "GAME OVER", 52f, new Vector2(0f, 112f), new Vector2(700f, 75f));
        heading.fontStyle = FontStyles.Bold;
        CreateMenuText(rect, "FinalScore", "Final score: " + score, 30f, new Vector2(0f, 46f), new Vector2(500f, 48f));
        bool newRecord = HighScore > highScoreAtStart;
        TextMeshProUGUI best = CreateMenuText(rect, "ResultHighScore",
            (newRecord ? "NEW HIGH SCORE: " : "High score: ") + HighScore,
            23f, new Vector2(0f, 5f), new Vector2(500f, 40f));
        if (newRecord) best.color = new Color(1f, 0.86f, 0.45f);
        CreateResultButton(rect, "RETRY", -60f, () => ReloadGame(true));
        CreateResultButton(rect, "MAIN MENU", -125f, () => ReloadGame(false));
    }

    void CreateResultButton(RectTransform parent, string label, float y, UnityEngine.Events.UnityAction action)
    {
        GameObject obj = new GameObject(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        RectTransform rect = obj.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(250f, 54f); rect.anchoredPosition = new Vector2(0f, y);
        Image image = obj.GetComponent<Image>(); image.color = new Color(0.94f, 0.96f, 1f);
        Button button = obj.GetComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
        TextMeshProUGUI text = CreateMenuText(rect, "Label", label, 25f, Vector2.zero, new Vector2(240f, 50f));
        text.color = new Color(0.12f, 0.22f, 0.36f); text.fontStyle = FontStyles.Bold;
    }

    void ReloadGame(bool retry)
    {
        retryOnLoad = retry;
        Time.timeScale = 1f;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
        else
        {
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            Debug.LogError("Add the Game scene to Build Settings before building.");
#endif
        }
    }
}
