using UnityEngine;

using UnityEngine.UI;

using TMPro;

/// <summary>

/// PlayerHealth の値を体力バーに表示するスクリプト

/// </summary>

public class HealthBarUI : MonoBehaviour

{

    [Header("監視するプレイヤー（未設定なら Player タグから取得）")]

    [SerializeField] PlayerHealth playerHealth;

    [Header("バー本体（Image Type を Filled にしたもの）")]

    [SerializeField] Image fillImage;

    [Header("HP数値の表示（任意）")]

    [SerializeField] TMP_Text hpText;

    [Header("バーが減る・増える速さ（割合/秒）")]

    [SerializeField] float smoothSpeed = 2f;

    [Header("色 -- HPが満タンのとき")]

    [SerializeField] Color fullColor = new Color(0.2f, 0.9f, 0.3f);

    [Header("色 -- HPが少ないとき")]

    [SerializeField] Color lowColor = new Color(0.95f, 0.2f, 0.2f);

    float targetRatio = 1f; // 本来のHP割合（0〜1）

    float displayRatio = 1f; // 画面に出している割合（なめらかに追従）

    void Start()

    {

        if (playerHealth == null)

        {

            GameObject p = GameObject.FindGameObjectWithTag("Player");

            if (p != null) playerHealth = p.GetComponent<PlayerHealth>();

        }

        if (playerHealth == null)

        {

            Debug.LogWarning("HealthBarUI: PlayerHealth が見つかりません");

            return;

        }

        playerHealth.OnHealthChanged += HandleHealthChanged;

        // 初期表示（アニメーションなしで合わせる）

        HandleHealthChanged(playerHealth.CurrentHp, playerHealth.MaxHp);

        displayRatio = targetRatio;

        Apply();

    }

    void OnDestroy()

    {

        if (playerHealth != null)

        {

            playerHealth.OnHealthChanged -= HandleHealthChanged;

        }

    }

    void Update()

    {

        // 表示割合を目標値へなめらかに近づける

        displayRatio = Mathf.MoveTowards(displayRatio, targetRatio, smoothSpeed * Time.deltaTime);

        Apply();

    }

    void HandleHealthChanged(int current, int max)

    {

        targetRatio = max > 0 ? (float)current / max : 0f;

        if (hpText != null)

        {

            hpText.text = $"{current} / {max}";

        }

    }

    void Apply()

    {

        if (fillImage == null) return;

        fillImage.fillAmount = displayRatio;

        fillImage.color = Color.Lerp(lowColor, fullColor, displayRatio);

    }

}
