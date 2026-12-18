using UnityEngine;

// UnityのInputSystemを使用する

using UnityEngine.InputSystem;

/// <summary>

/// 画面中央に向かって射撃し、的や敵にダメージを与えるスクリプト

/// </summary>

public class PlayerShooter : MonoBehaviour

{

    [Header("射撃 -- 届く距離")]

    [SerializeField] float shootRange = 50f;

    [Header("射撃 -- 1発のダメージ")]

    [SerializeField] int damage = 1;

    [Header("射撃 -- 連射間隔（秒）")]

    [SerializeField] float fireInterval = 0.2f;

    [Header("射撃 -- 照準方向へ向く速さ（度/秒）")]

    [SerializeField] float aimTurnSpeed = 720f;

    [Header("リコイル -- 1発ごとに上がる角度（最小・度）")]

    [SerializeField] float recoilPitchMin = 0.8f;

    [Header("リコイル -- 1発ごとに上がる角度（最大・度）")]

    [SerializeField] float recoilPitchMax = 1.6f;

    [Header("リコイル -- 左右のブレ幅（度）")]

    [SerializeField] float recoilYawRange = 0.4f;

    [Header("カメラ（未設定なら Main Camera）")]

    [SerializeField] Camera mainCamera;

    [Header("TPSカメラ（未設定なら Main Camera から取得）")]

    [SerializeField] TpsCamera tpsCamera;

    [Header("アニメーター（子オブジェクトから自動取得も可）")]

    [SerializeField] Animator animator;

    [Header("エフェクト -- 当たった所に出す（Project のプレハブ）")]

    [SerializeField] GameObject hitEffectPrefab;

    [Header("エフェクト -- 消えるまでの時間（秒）")]

    [SerializeField] float hitEffectLifeTime = 1f;

    [Header("サウンド -- 発射音")]

    [SerializeField] AudioClip shootSound;

    [Header("サウンド -- 発射音の音量（0〜1）")]

    [SerializeField][Range(0f, 1f)] float shootVolume = 0.7f;

    AudioSource audioSource; // 効果音を鳴らす

    InputAction attackAction; // 射撃入力

    float nextFireTime; // 次に撃てる時刻

    float aimRemainTime; // 撃ったあと、しばらく照準方向を向き続ける残り時間

    /// <summary>

    /// 射撃ボタンを押している間は true（この間プレイヤーは移動できない）

    /// </summary>

    public bool IsShooting => attackAction != null && attackAction.IsPressed();

    /// <summary>

    /// オブジェクトが読み込まれたとき、呼ばれる

    /// </summary>

    void Awake()

    {

        attackAction = InputSystem.actions.FindAction("Player/Attack");

        if (mainCamera == null)

        {

            mainCamera = Camera.main;

        }

        if (tpsCamera == null && mainCamera != null)

        {

            tpsCamera = mainCamera.GetComponent<TpsCamera>();

        }

        if (animator == null)

        {

            animator = GetComponentInChildren<Animator>();

        }

        // 効果音用の AudioSource（無ければ自動で追加）

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)

        {

            audioSource = gameObject.AddComponent<AudioSource>();

        }

        audioSource.playOnAwake = false;

        audioSource.spatialBlend = 0f; // 2D（常に同じ音量で聞こえる）

    }

    /// <summary>

    /// オブジェクトやスクリプトが有効になったとき、呼ばれる

    /// </summary>

    void OnEnable()

    {

        if (attackAction != null)

        {

            attackAction.Enable();

        }

    }

    /// <summary>

    /// オブジェクトやスクリプトが無効・消えるときに呼ばれる

    /// </summary>

    void OnDisable()

    {

        if (attackAction != null)

        {

            attackAction.Disable();

        }

    }

    /// <summary>

    /// 毎フレーム呼ばれる

    /// </summary>

    void Update()

    {

        // 撃った直後は、カメラの前方向へぐるっと滑らかに回転させる

        if (aimRemainTime > 0f)

        {

            aimRemainTime -= Time.deltaTime;

            RotateTowardCamera();

        }

        if (!IsShooting)

        {

            return;

        }

        // 射撃ボタンを押している間は照準方向へ向き続ける

        aimRemainTime = 0.35f;

        // 連射間隔が経っていなければ撃たない

        if (Time.time < nextFireTime)

        {

            return;

        }

        nextFireTime = Time.time + fireInterval;

        Shoot();

    }

    /// <summary>

    /// キャラクターをカメラの前方向（水平）へ滑らかに回転させる

    /// </summary>

    void RotateTowardCamera()

    {

        Vector3 lookDir = mainCamera.transform.forward;

        lookDir.y = 0f;

        if (lookDir.sqrMagnitude <= 0.001f)

        {

            return;

        }

        Quaternion targetRot = Quaternion.LookRotation(lookDir, Vector3.up);

        // RotateTowards は1秒あたり aimTurnSpeed 度の速さでぐるっと回す

        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, aimTurnSpeed * Time.deltaTime);

    }

    /// <summary>

    /// 射撃アニメを再生し、Ray で当たり判定を行う

    /// </summary>

    void Shoot()

    {

        // 射撃アニメーションを再生

        if (animator != null)

        {

            animator.SetTrigger("Shoot");

        }

        // 発射音（連射でも単調にならないよう、音程を少しだけ変える）

        if (shootSound != null)

        {

            audioSource.pitch = Random.Range(0.95f, 1.05f);

            audioSource.PlayOneShot(shootSound, shootVolume);

        }

        // Viewport の (0.5, 0.5) は画面のど真ん中

        Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, shootRange, ~0, QueryTriggerInteraction.Ignore))

        {

            // 当たった所にエフェクトを出す

            SpawnHitEffect(hit);

            // 的に当たったらダメージ

            Target target = hit.collider.GetComponentInParent<Target>();

            if (target != null)

            {

                target.TakeDamage(damage);

            }

            // 敵に当たったらダメージ

            EnemyAI enemy = hit.collider.GetComponentInParent<EnemyAI>();

            if (enemy != null)

            {

                enemy.TakeDamage(damage);

            }

        }

        // 発射のたびにリコイル（ランダムに少し視点が上がる）

        if (tpsCamera != null)

        {

            float pitchUp = Random.Range(recoilPitchMin, recoilPitchMax);

            float yawShake = Random.Range(-recoilYawRange, recoilYawRange);

            tpsCamera.AddRecoil(pitchUp, yawShake);

        }

    }

    /// <summary>

    /// 当たった位置に、当たった面の向きでエフェクトを出す

    /// </summary>

    void SpawnHitEffect(RaycastHit hit)

    {

        if (hitEffectPrefab == null)

        {

            return;

        }

        // 当たった面の向き（法線）にエフェクトを向ける

        Quaternion rotation = Quaternion.LookRotation(hit.normal);

        // 面にめり込まないよう、少しだけ手前に出す

        Vector3 position = hit.point + hit.normal * 0.02f;

        GameObject effect = Instantiate(hitEffectPrefab, position, rotation);

        // 一定時間後にエフェクトを削除する

        Destroy(effect, hitEffectLifeTime);

    }

}
