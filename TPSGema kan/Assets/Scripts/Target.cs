using UnityEngine;

/// <summary>
/// 撃たれるとダメージを受け、HPが0になると消える的のスクリプト
/// </summary>
public class Target : MonoBehaviour
{
    [Header("耐久力 -- 何回撃たれたら壊れるか")]
    [SerializeField] int maxHp = 3;

    int currentHp; // 現在のHP

    /// <summary>
    /// オブジェクトが読み込まれたとき、呼ばれる
    /// </summary>
    void Awake()
    {
        currentHp = maxHp;
    }

    /// <summary>
    /// 弾が当たったときに呼ばれる
    /// </summary>
    public void TakeDamage(int damage)
    {
        currentHp -= damage;
        if (currentHp <= 0)
        {
            // HPが0以下になったら的を消す
            gameObject.SetActive(false);
        }
    }
}

