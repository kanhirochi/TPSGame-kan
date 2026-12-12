using UnityEngine;

using UnityEngine.AI;

/// <summary>

/// プレイヤーを追跡し、射程に入ったら撃つ敵AI（HPも管理）

/// </summary>

[RequireComponent(typeof(NavMeshAgent))]

public class EnemyAI : MonoBehaviour

{

    [Header("HP")]

    [SerializeField] int maxHp = 3;

    [Header("索敵 -- プレイヤーを見つける距離")]

    [SerializeField] float detectRange = 20f;

    [Header("攻撃 -- 撃ち始める距離")]

    [SerializeField] float attackRange = 10f;

    [Header("攻撃 -- 1発のダメージ")]

    [SerializeField] int damage = 1;

    [Header("攻撃 -- 連射間隔（秒）")]

    [SerializeField] float fireInterval = 1f;

    [Header("攻撃 -- 命中率（0〜1）")]

    [SerializeField][Range(0f, 1f)] float accuracy = 0.5f;

    [Header("攻撃 -- 向きを変える速さ（度/秒）")]

    [SerializeField] float aimTurnSpeed = 360f;

    [Header("目の高さ（視線・射撃の起点）")]

    [SerializeField] float eyeHeight = 1.5f;

    [Header("視線を遮る物のレイヤー")]

    [SerializeField] LayerMask obstacleMask = ~0;

    [Header("プレイヤー（未設定なら Player タグから取得）")]

    [SerializeField] Transform player;

    [Header("アニメーター（子オブジェクトから自動取得も可）")]

    [SerializeField] Animator animator;

    [Header("エフェクト")]

    [SerializeField] GameObject hitEffectPrefab;

    [SerializeField] float hitEffectLifeTime = 1f;

    NavMeshAgent agent;

    int currentHp;

    float nextFireTime;

    void Awake()

    {

        agent = GetComponent<NavMeshAgent>();

        currentHp = maxHp;

        if (player == null)

        {

            GameObject p = GameObject.FindGameObjectWithTag("Player");

            if (p != null) player = p.transform;

        }

        if (animator == null)

        {

            animator = GetComponentInChildren<Animator>();

        }

    }

    void Update()

    {

        if (player == null) return;

        float dist = Vector3.Distance(transform.position, player.position);

        bool canSee = dist <= detectRange && HasLineOfSight();

        if (canSee && dist <= attackRange)

        {

            // 射程内：止まって向きを合わせて撃つ

            agent.isStopped = true;

            AimAtPlayer();

            if (Time.time >= nextFireTime)

            {

                nextFireTime = Time.time + fireInterval;

                Shoot();

            }

        }

        else if (dist <= detectRange)

        {

            // 索敵範囲内：追いかける

            agent.isStopped = false;

            agent.SetDestination(player.position);

        }

        else

        {

            // 範囲外：待機

            agent.isStopped = true;

        }

        // 実際の移動速度をアニメーターへ（0〜1）

        if (animator != null)

        {

            float speed = agent.velocity.magnitude / agent.speed;

            animator.SetFloat("Speed", speed, 0.1f, Time.deltaTime);

        }

    }

    /// <summary>

    /// 壁などで遮られていないか確認

    /// </summary>

    bool HasLineOfSight()

    {

        Vector3 origin = transform.position + Vector3.up * eyeHeight;

        Vector3 target = player.position + Vector3.up * eyeHeight;

        Vector3 dir = target - origin;

        if (Physics.Raycast(origin, dir.normalized, out RaycastHit hit, dir.magnitude, obstacleMask))

        {

            return hit.transform == player || hit.transform.IsChildOf(player);

        }

        return true;

    }

    /// <summary>

    /// プレイヤーの方向（水平）へ回転

    /// </summary>

    void AimAtPlayer()

    {

        Vector3 dir = player.position - transform.position;

        dir.y = 0f;

        if (dir.sqrMagnitude <= 0.001f) return;

        Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);

        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, aimTurnSpeed * Time.deltaTime);

    }

    /// <summary>

    /// 射撃：命中率で当たり外れを決める

    /// </summary>

    void Shoot()

    {

        if (animator != null)

        {

            animator.SetTrigger("Shoot");

        }

        Vector3 origin = transform.position + Vector3.up * eyeHeight;

        Vector3 target = player.position + Vector3.up * eyeHeight;

        bool isHit = Random.value <= accuracy;

        if (!isHit)

        {

            // 外れ：少しズラした方向へ撃つ（見た目用）

            target += Random.insideUnitSphere * 1.5f;

        }

        Vector3 dir = (target - origin).normalized;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, attackRange * 1.5f, obstacleMask))

        {

            SpawnHitEffect(hit);

            if (isHit)

            {

                PlayerHealth health = hit.collider.GetComponentInParent<PlayerHealth>();

                if (health != null)

                {

                    health.TakeDamage(damage);

                }

            }

        }

    }

    void SpawnHitEffect(RaycastHit hit)

    {

        if (hitEffectPrefab == null) return;

        Quaternion rotation = Quaternion.LookRotation(hit.normal);

        Vector3 position = hit.point + hit.normal * 0.02f;

        GameObject effect = Instantiate(hitEffectPrefab, position, rotation);

        Destroy(effect, hitEffectLifeTime);

    }

    /// <summary>

    /// プレイヤーの弾が当たったときに呼ばれる（Target と同じ名前）

    /// </summary>

    public void TakeDamage(int damage)

    {

        currentHp -= damage;

        if (currentHp <= 0)

        {

            gameObject.SetActive(false);

        }

    }

}
