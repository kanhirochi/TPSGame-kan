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

    [Header("追跡 -- この距離で止まる（攻撃距離より短めに）")]

    [SerializeField] float chaseStopDistance = 8f;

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

    [Header("サウンド -- 発射音")]

    [SerializeField] AudioClip shootSound;

    [Header("サウンド -- 発射音の音量（0〜1）")]

    [SerializeField][Range(0f, 1f)] float shootVolume = 0.8f;

    [Header("サウンド -- 足音")]

    [SerializeField] AudioClip footstepSe;

    [Header("サウンド -- 足音の音量（0〜1）")]

    [SerializeField][Range(0f, 1f)] float footstepVolume = 0.5f;

    [Header("サウンド -- 足音が聞こえる距離")]

    [SerializeField] float footstepMaxDistance = 15f;

    /// <summary>どの敵でも、倒されたときに呼ばれる（GameManager が受け取る）</summary>

    public static event System.Action<EnemyAI> OnAnyEnemyDied;

    bool isDead; // 二重に倒されないようにする

    AudioSource audioSource; // 効果音を鳴らす

    AudioSource footstepSource; // 足音専用（止めても発射音に影響しない）

    NavMeshAgent agent;

    int currentHp;

    float nextFireTime;

    void Awake()

    {

        agent = GetComponent<NavMeshAgent>();

        currentHp = maxHp;

        // 追跡時にプレイヤーへ密着しすぎないようにする

        agent.stoppingDistance = chaseStopDistance;

        if (player == null)

        {

            GameObject p = GameObject.FindGameObjectWithTag("Player");

            if (p != null) player = p.transform;

        }

        if (animator == null)

        {

            animator = GetComponentInChildren<Animator>();

        }

        // 効果音用の AudioSource（無ければ自動で追加）。距離で音が小さくなる3D設定

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)

        {

            audioSource = gameObject.AddComponent<AudioSource>();

        }

        audioSource.playOnAwake = false;

        audioSource.spatialBlend = 1f;

        audioSource.rolloffMode = AudioRolloffMode.Linear;

        audioSource.maxDistance = detectRange;

        // 足音専用の AudioSource を子オブジェクトとして作る（3D・ループ再生）

        GameObject footstepObj = new GameObject("FootstepAudio");

        footstepObj.transform.SetParent(transform, false);

        footstepSource = footstepObj.AddComponent<AudioSource>();

        footstepSource.clip = footstepSe;

        footstepSource.loop = true;

        footstepSource.playOnAwake = false;

        footstepSource.spatialBlend = 1f;

        footstepSource.rolloffMode = AudioRolloffMode.Linear;

        footstepSource.maxDistance = footstepMaxDistance;

    }

    void Update()

    {

        if (player == null) return;

        float dist = Vector3.Distance(transform.position, player.position);

        bool inDetect = dist <= detectRange;

        bool inAttack = dist <= attackRange;

        if (inAttack && HasLineOfSight())

        {

            // 射程内かつ見えている：止まって向きを合わせて撃つ

            agent.isStopped = true;

            agent.ResetPath();

            AimAtPlayer();

            if (Time.time >= nextFireTime)

            {

                nextFireTime = Time.time + fireInterval;

                Shoot();

            }

        }

        else if (inDetect)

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

        // 足音：実際に動いている間だけループ再生し、止まったら即停止する

        bool isMoving = agent.velocity.magnitude > 0.1f && footstepSe != null;

        footstepSource.volume = footstepVolume;

        if (isMoving && !footstepSource.isPlaying)

        {

            // 全員の足音が同じタイミングで揃わないよう、再生位置をずらす

            footstepSource.time = Random.Range(0f, footstepSe.length * 0.9f);

            footstepSource.Play();

        }

        else if (!isMoving && footstepSource.isPlaying)

        {

            footstepSource.Stop();

        }

    }

    /// <summary>

    /// 自分自身のコライダーを無視して、最も近い当たりを返す Raycast

    /// </summary>

    bool RaycastIgnoreSelf(Vector3 origin, Vector3 dir, float maxDistance, out RaycastHit result)

    {

        RaycastHit[] hits = Physics.RaycastAll(origin, dir, maxDistance, obstacleMask, QueryTriggerInteraction.Ignore);

        bool found = false;

        float nearest = float.MaxValue;

        result = default;

        foreach (RaycastHit h in hits)

        {

            // 自分自身（子オブジェクト含む）は無視

            if (h.transform == transform || h.transform.IsChildOf(transform)) continue;

            if (h.distance < nearest)

            {

                nearest = h.distance;

                result = h;

                found = true;

            }

        }

        return found;

    }

    /// <summary>

    /// 壁などで遮られていないか確認

    /// </summary>

    bool HasLineOfSight()

    {

        Vector3 origin = transform.position + Vector3.up * eyeHeight;

        Vector3 target = player.position + Vector3.up * eyeHeight;

        Vector3 dir = target - origin;

        if (RaycastIgnoreSelf(origin, dir.normalized, dir.magnitude, out RaycastHit hit))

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

        // 発射音

        if (shootSound != null)

        {

            audioSource.pitch = Random.Range(0.95f, 1.05f);

            audioSource.PlayOneShot(shootSound, shootVolume);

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

        if (RaycastIgnoreSelf(origin, dir, attackRange * 1.5f, out RaycastHit hit))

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

        if (isDead) return;

        currentHp -= damage;

        if (currentHp <= 0)

        {

            isDead = true;

            OnAnyEnemyDied?.Invoke(this);

            gameObject.SetActive(false);

        }

    }

}
