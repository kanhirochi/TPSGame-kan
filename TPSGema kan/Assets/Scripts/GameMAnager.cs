using UnityEngine;

using UnityEngine.UI;

using UnityEngine.SceneManagement;

// UnityのInputSystemを使用する

using UnityEngine.InputSystem;

using TMPro;

/// <summary>

/// ゲームオーバー・ゲームクリア・リトライ・残り敵数の表示を管理する

/// </summary>

public class GameManager : MonoBehaviour

{

    [Header("プレイヤー（未設定なら Player タグから取得）")]

    [SerializeField] PlayerHealth playerHealth;

    [Header("的（Target）も残り数に数える")]

    [SerializeField] bool countTargets = true;

    /// <summary>Target などから GameManager.Instance で呼び出すための参照</summary>

    public static GameManager Instance { get; private set; }

    [Header("UI -- 残り敵数を表示するテキスト")]

    [SerializeField] TMP_Text enemyCountText;

    [Header("UI -- 残り敵数の表示形式（{0} が人数）")]

    [SerializeField] string enemyCountFormat = "ENEMIES: {0}";

    [Header("UI -- ゲームオーバー表示（Image などの親オブジェクト）")]

    [SerializeField] GameObject gameOverPanel;

    [Header("UI -- ゲームクリア表示（Image などの親オブジェクト）")]

    [SerializeField] GameObject gameClearPanel;

    [Header("UI -- リトライボタン（両方のパネルのボタンを登録）")]

    [SerializeField] Button[] retryButtons;

    int remainingEnemies; // 残りの敵の数

    bool isGameEnded; // ゲームオーバーまたはクリアになったか

    bool isRetrying; // リトライ処理の二重実行を防ぐ

    Behaviour[] controlsToDisable; // 終了時に止める操作系スクリプト

    void Awake()

    {

        Instance = this;

        // リトライ後に時間が止まったままにならないよう戻しておく

        Time.timeScale = 1f;

    }

    void OnEnable()

    {

        EnemyAI.OnAnyEnemyDied += HandleEnemyDied;

    }

    void OnDisable()

    {

        EnemyAI.OnAnyEnemyDied -= HandleEnemyDied;

    }

    void Start()

    {

        // プレイヤーを探して、死亡の通知を受け取る

        if (playerHealth == null)

        {

            GameObject p = GameObject.FindGameObjectWithTag("Player");

            if (p != null) playerHealth = p.GetComponent<PlayerHealth>();

        }

        if (playerHealth != null)

        {

            playerHealth.OnDied += HandlePlayerDied;

        }

        // シーン内の敵の数を数える

        remainingEnemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None).Length;

        if (countTargets)

        {

            remainingEnemies += FindObjectsByType<Target>(FindObjectsSortMode.None).Length;

        }

        UpdateEnemyText();

        // 終了時に止める操作系（プレイヤーが生きている今のうちに取得）

        controlsToDisable = new Behaviour[]

        {

            FindFirstObjectByType<TpsPlayer>(),

            FindFirstObjectByType<PlayerShooter>(),

            FindFirstObjectByType<TpsCamera>()

        };

        // パネルは最初は隠す

        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        if (gameClearPanel != null) gameClearPanel.SetActive(false);

        // リトライボタンに処理を登録

        foreach (Button b in retryButtons)

        {

            if (b != null) b.onClick.AddListener(Retry);

        }

    }

    void OnDestroy()

    {

        if (Instance == this) Instance = null;

        if (playerHealth != null)

        {

            playerHealth.OnDied -= HandlePlayerDied;

        }

    }

    void Update()

    {

        // 終了後は Enter キーでもリトライできる

        if (!isGameEnded || Keyboard.current == null) return;

        if (Keyboard.current.enterKey.wasPressedThisFrame ||

            Keyboard.current.numpadEnterKey.wasPressedThisFrame)

        {

            Retry();

        }

    }

    void HandleEnemyDied(EnemyAI enemy)

    {

        DecrementRemaining();

    }

    /// <summary>

    /// 的（Target）が壊れたときに Target から呼ばれる

    /// </summary>

    public void OnTargetDestroyed()

    {

        if (!countTargets) return;

        DecrementRemaining();

    }

    void DecrementRemaining()

    {

        remainingEnemies = Mathf.Max(remainingEnemies - 1, 0);

        UpdateEnemyText();

        if (remainingEnemies <= 0)

        {

            EndGame(gameClearPanel);

        }

    }

    void HandlePlayerDied()

    {

        EndGame(gameOverPanel);

    }

    void UpdateEnemyText()

    {

        if (enemyCountText != null)

        {

            enemyCountText.text = string.Format(enemyCountFormat, remainingEnemies);

        }

    }

    /// <summary>

    /// ゲーム終了：パネルを出して、操作と時間を止める

    /// </summary>

    void EndGame(GameObject panel)

    {

        // 先に終わった方だけを有効にする（同時にゼロになった場合の対策）

        if (isGameEnded) return;

        isGameEnded = true;

        if (panel != null) panel.SetActive(true);

        // 操作を止める（TpsCamera が無効になるとカーソルも解放される）

        foreach (Behaviour b in controlsToDisable)

        {

            if (b != null) b.enabled = false;

        }

        Time.timeScale = 0f;

    }

    /// <summary>

    /// 今のシーンを読み込み直して最初からやり直す

    /// </summary>

    public void Retry()

    {

        if (isRetrying) return;

        isRetrying = true;

        Time.timeScale = 1f;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

    }

}
