using UnityEngine;

public class PlayerHealth : MonoBehaviour

{

    [Header("HP")]

    [SerializeField] int maxHp = 10;

    int currentHp;

    void Awake()

    {

        currentHp = maxHp;

    }

    public void TakeDamage(int damage)

    {

        currentHp -= damage;

        Debug.Log($"Player HP: {currentHp}");

        if (currentHp <= 0)

        {

            // とりあえず無効化。後でゲームオーバー処理に差し替え

            gameObject.SetActive(false);

        }

    }

}
