using System;

using UnityEngine;

/// <summary>

/// プレイヤーのHPを管理し、変化したらUIへ通知する

/// </summary>

public class PlayerHealth : MonoBehaviour

{

    [Header("HP")]

    [SerializeField] int maxHp = 10;

    int currentHp;

    /// <summary>現在のHP</summary>

    public int CurrentHp => currentHp;

    /// <summary>最大HP</summary>

    public int MaxHp => maxHp;

    /// <summary>HPが変わったとき呼ばれる（現在HP, 最大HP）</summary>

    public event Action<int, int> OnHealthChanged;

    /// <summary>HPが0になって死んだとき呼ばれる</summary>

    public event Action OnDied;

    void Awake()

    {

        currentHp = maxHp;

    }

    public void TakeDamage(int damage)

    {

        currentHp = Mathf.Max(currentHp - damage, 0);

        OnHealthChanged?.Invoke(currentHp, maxHp);

        if (currentHp <= 0)

        {

            // ゲームオーバー処理は GameManager が受け取る

            OnDied?.Invoke();

            gameObject.SetActive(false);

        }

    }

    /// <summary>

    /// 回復（回復アイテムなどを作るとき用）

    /// </summary>

    public void Heal(int amount)

    {

        currentHp = Mathf.Min(currentHp + amount, maxHp);

        OnHealthChanged?.Invoke(currentHp, maxHp);

    }

}
