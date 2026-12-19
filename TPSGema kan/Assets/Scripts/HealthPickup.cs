using System.Collections;

using UnityEngine;

/// <summary>

/// 触れるとプレイヤーのHPを回復するアイテム（復活の有無を選べる）

/// </summary>

[RequireComponent(typeof(Collider))]

public class HealthPickup : MonoBehaviour

{

    [Header("回復量")]

    [SerializeField] int healAmount = 3;

    [Header("HPが満タンのときは取れない")]

    [SerializeField] bool ignoreWhenFull = true;

    [Header("復活 -- 取った後に復活するか")]

    [SerializeField] bool respawn = true;

    [Header("復活 -- 復活までの時間（秒）")]

    [SerializeField] float respawnTime = 15f;

    [Header("演出 -- 回転の速さ（度/秒）")]

    [SerializeField] float rotateSpeed = 90f;

    [Header("演出 -- 上下に揺れる幅")]

    [SerializeField] float bobHeight = 0.15f;

    [Header("演出 -- 上下に揺れる速さ")]

    [SerializeField] float bobSpeed = 2f;

    [Header("取ったときに出すエフェクト（任意）")]

    [SerializeField] GameObject pickupEffectPrefab;

    [SerializeField] float pickupEffectLifeTime = 1.5f;

    [Header("サウンド -- 取ったときの効果音")]

    [SerializeField] AudioClip pickupSound;

    [Header("サウンド -- 音量（0〜1）")]

    [SerializeField][Range(0f, 1f)] float pickupVolume = 0.8f;

    Collider triggerCollider;

    Renderer[] renderers;

    Vector3 startPos;

    bool isAvailable = true;

    void Awake()

    {

        triggerCollider = GetComponent<Collider>();

        triggerCollider.isTrigger = true;

        renderers = GetComponentsInChildren<Renderer>();

        startPos = transform.position;

    }

    void Update()

    {

        if (!isAvailable) return;

        // くるくる回しつつ、上下にふわふわさせる

        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

        float offset = Mathf.Sin(Time.time * bobSpeed) * bobHeight;

        transform.position = startPos + Vector3.up * offset;

    }

    void OnTriggerEnter(Collider other)

    {

        if (!isAvailable) return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();

        if (health == null) return;

        // 満タンなら取らずに残しておく

        if (ignoreWhenFull && health.CurrentHp >= health.MaxHp) return;

        health.Heal(healAmount);

        SpawnPickupEffect();

        // 効果音（アイテムが消えても鳴り続けるよう PlayClipAtPoint を使う）

        if (pickupSound != null)

        {

            AudioSource.PlayClipAtPoint(pickupSound, transform.position, pickupVolume);

        }

        if (respawn)

        {

            StartCoroutine(RespawnRoutine());

        }

        else

        {

            Destroy(gameObject);

        }

    }

    /// <summary>

    /// 復活なしにする（的からドロップしたアイテム用）

    /// </summary>

    public void DisableRespawn()

    {

        respawn = false;

    }

    /// <summary>

    /// 一定時間アイテムを隠して、復活させる

    /// </summary>

    IEnumerator RespawnRoutine()

    {

        SetAvailable(false);

        yield return new WaitForSeconds(respawnTime);

        SetAvailable(true);

    }

    /// <summary>

    /// 見た目と当たり判定だけ切り替える（オブジェクト自体は無効化しない）

    /// </summary>

    void SetAvailable(bool value)

    {

        isAvailable = value;

        triggerCollider.enabled = value;

        foreach (Renderer r in renderers)

        {

            r.enabled = value;

        }

    }

    void SpawnPickupEffect()

    {

        if (pickupEffectPrefab == null) return;

        GameObject effect = Instantiate(pickupEffectPrefab, transform.position, Quaternion.identity);

        Destroy(effect, pickupEffectLifeTime);

    }
}