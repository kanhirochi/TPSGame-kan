using UnityEngine;

using System.Collections;

/// <summary>

/// 撃たれるとダメージを受け、HPが0になると破壊アニメのあと消える的のスクリプト

/// 消えるときに一定確率で回復アイテムなどを落とす

/// </summary>

public class Target : MonoBehaviour

{

    [Header("耐久力 -- 何回撃たれたら壊れるか")]

    [SerializeField] int maxHp = 3;

    [Header("アニメーター")]

    [SerializeField] Animator animator;

    [Header("サウンド -- ヒット")]

    [SerializeField] AudioClip hitSe;

    [Header("サウンド -- 破壊")]

    [SerializeField] AudioClip destroySe;

    [Header("演出 -- 破壊エフェクト（非アクティブで置いた子オブジェクト）")]

    [SerializeField] GameObject breakEffect;

    [Header("演出 -- エフェクトを消すまでの時間（秒）")]

    [SerializeField] float effectLifeTime = 3f;

    [Header("破壊アニメの長さ（秒）")]

    [SerializeField] float destroyDelay = 0.6f;

    [Header("ドロップ -- 落とすアイテムのプレハブ（回復アイテム）")]

    [SerializeField] GameObject dropPrefab;

    [Header("ドロップ -- 落とす確率（0〜1）")]

    [SerializeField][Range(0f, 1f)] float dropChance = 0.3f;

    [Header("ドロップ -- 出す高さ（的の足元からの高さ）")]

    [SerializeField] float dropHeight = 0.5f;

    int currentHp; // 現在のHP

    bool isDestroyed; // 同じ的から二重に通知しないためのフラグ

    AudioSource audioSource; // SE再生用

    Collider targetCollider; // 破壊後に当たり判定を消すため

    /// <summary>

    /// オブジェクトが読み込まれたとき、呼ばれる

    /// </summary>

    void Awake()

    {

        currentHp = maxHp;

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)

        {

            audioSource = gameObject.AddComponent<AudioSource>();

        }

        if (animator == null)

        {

            animator = GetComponentInChildren<Animator>();

        }

        // 当たり判定は子の Model に付いているので、子から探す

        targetCollider = GetComponentInChildren<Collider>();

    }

    /// <summary>

    /// 弾が当たったときに呼ばれる

    /// </summary>

    public void TakeDamage(int damage)

    {

        if (isDestroyed)

        {

            return;

        }

        currentHp -= damage;

        // ヒット音を鳴らす

        if (hitSe != null)

        {

            audioSource.PlayOneShot(hitSe);

        }

        if (currentHp <= 0)

        {

            isDestroyed = true;

            // これ以上撃てないように当たり判定を消す

            if (targetCollider != null)

            {

                targetCollider.enabled = false;

            }

            // 破壊アニメを再生

            if (animator != null)

            {

                animator.SetTrigger("Destroy");

            }

            // 破壊エフェクトを再生

            PlayBreakEffect();

            // 破壊音を鳴らす

            if (destroySe != null)

            {

                audioSource.PlayOneShot(destroySe);

            }

            // GameManager に「1体壊した」と伝える

            if (GameManager.Instance != null)

            {

                GameManager.Instance.OnTargetDestroyed();

            }

            // アニメが終わるまで待ってから、アイテムを落として消す

            StartCoroutine(DisableAfterDestroy());

        }

    }

    /// <summary>

    /// 非アクティブで置いたエフェクトを、的から切り離して再生する

    /// </summary>

    void PlayBreakEffect()

    {

        if (breakEffect == null)

        {

            return;

        }

        // 的を消してもエフェクトが残るように、親子関係を外す

        breakEffect.transform.SetParent(null);

        // アクティブにすると、エフェクトの再生が始まる

        breakEffect.SetActive(true);

        // 一定時間後にエフェクトを削除する

        Destroy(breakEffect, effectLifeTime);

    }

    /// <summary>

    /// 一定確率で回復アイテムなどを落とす

    /// </summary>

    void TryDropItem()

    {

        if (dropPrefab == null)

        {

            return;

        }

        // 0〜1 の乱数が確率以下なら当たり

        if (Random.value > dropChance)

        {

            return;

        }

        Vector3 position = transform.position + Vector3.up * dropHeight;

        GameObject item = Instantiate(dropPrefab, position, Quaternion.identity);

        // ドロップしたアイテムは、取ったら消える（復活しない）ようにする

        HealthPickup pickup = item.GetComponent<HealthPickup>();

        if (pickup != null)

        {

            pickup.DisableRespawn();

        }

    }

    /// <summary>

    /// 破壊アニメのあとアイテムを落として、的を消す

    /// </summary>

    IEnumerator DisableAfterDestroy()

    {

        yield return new WaitForSeconds(destroyDelay);

        TryDropItem();

        gameObject.SetActive(false);

    }

}
