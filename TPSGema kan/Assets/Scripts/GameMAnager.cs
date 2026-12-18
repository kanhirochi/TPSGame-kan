using UnityEngine;
using UnityEngine.SceneManagement;
// UnityのInputSystemを使用する
using UnityEngine.InputSystem;
// Timeline（PlayableDirector）を再生する
using UnityEngine.Playables;
// UIのTextを扱う
using TMPro;
// 時間待ち（コルーチン）を使う
using System.Collections;

/// <summary>
/// ターゲット全滅ルール（制限時間内に的をすべて壊す）を管理する
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance; // 他スクリプトから呼ぶための入口

    [Header("Rule - Time Limit (sec)")]
    [SerializeField] float timeLimit = 60f;
    [Header("UI - Target Text")]
    [SerializeField] TMP_Text targetText;
    [Header("UI - Timer Text")]
    [SerializeField] TMP_Text timerText;
    [Header("UI - Result Panel")]
    [SerializeField] GameObject resultPanel;
    [Header("UI - Result Text")]
    [SerializeField] TMP_Text resultText;
    [Header("Result - Delay (sec)")]
    [SerializeField] float resultDelay = 1.5f;
    [Header("Boss - Appear Timeline (optional)")]
    [SerializeField] PlayableDirector bossTimeline;

    int remainingTargetCount; // 残っている的の数
    float remainingTime; // 残り時間
    bool isFinished; // 勝敗が決まったか
    bool isBossAppeared; // ボス登場演出を再生したか

    /// <summary>
    /// オブジェクトが読み込まれたとき、呼ばれる
    /// </summary>
    void Awake()
    {
        Instance = this;
    }

    /// <summary>
    /// 最初のフレームの前に呼ばれる
    /// </summary>
    void Start()
    {
        // シーン上の的の数を数える（非アクティブで待機しているボスも含める）
        Target[] targets = FindObjectsByType<Target>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        remainingTargetCount = targets.Length;
        remainingTime = timeLimit;
        isFinished = false;

        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }
        UpdateUI();
    }

    /// <summary>
    /// 毎フレーム呼ばれる
    /// </summary>
    void Update()
    {
        if (isFinished)
        {
            // Rキーで同じシーンをやり直す
            if (KeyboardReloadPressed())
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            return;
        }

        // 制限時間を減らす
        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            FinishGame(false);
        }
        UpdateUI();
    }

    /// <summary>
    /// 的が壊れたときに Target から呼ばれる
    /// </summary>
    public void OnTargetDestroyed()
    {
        if (isFinished)
        {
            return;
        }

        remainingTargetCount--;
        if (remainingTargetCount < 0)
        {
            remainingTargetCount = 0;
        }
        UpdateUI();

        // 残りがボスだけになったら、ボス登場演出を再生
        if (remainingTargetCount == 1 && bossTimeline != null && !isBossAppeared)
        {
            isBossAppeared = true;
            bossTimeline.Play();
        }

        // 残りの的が0ならクリア
        if (remainingTargetCount <= 0)
        {
            FinishGame(true);
        }
    }

    /// <summary>
    /// 勝敗を確定し、少し待ってから結果を表示する
    /// </summary>
    void FinishGame(bool isClear)
    {
        isFinished = true;
        // 破壊演出が見えるように、結果の表示を遅らせる
        StartCoroutine(ShowResultAfterDelay(isClear));
    }

    /// <summary>
    /// resultDelay 秒待ってから、結果パネルを表示する
    /// </summary>
    IEnumerator ShowResultAfterDelay(bool isClear)
    {
        yield return new WaitForSeconds(resultDelay);

        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
        }
        if (resultText != null)
        {
            resultText.text = isClear ? "Clear!\nPress R to Retry" : "Time Up!\nPress R to Retry";
        }
        // カーソルを出して結果を見やすくする
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>
    /// Target 数と Timer の表示を更新する
    /// </summary>
    void UpdateUI()
    {
        if (targetText != null)
        {
            targetText.text = "Target : " + remainingTargetCount;
        }
        if (timerText != null)
        {
            timerText.text = "Timer:" + Mathf.CeilToInt(remainingTime);
        }
    }

    /// <summary>
    /// Rキーが押されたか調べる（Input System）
    /// </summary>
    bool KeyboardReloadPressed()
    {
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
    }
}

