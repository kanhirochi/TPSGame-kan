using UnityEngine;

// UnityのInputSystemを使用する

using UnityEngine.InputSystem;

/// <summary>

/// TPS視点のプレイヤー移動とアニメーション制御を行うスクリプト

/// </summary>

public class TpsPlayer : MonoBehaviour

{

    [Header("移動 -- 歩く速さ")]

    [SerializeField] float moveSpeed = 5f;

    [Header("移動 -- 体の向きを変える速さ")]

    [SerializeField] float turnSpeed = 12f;

    [Header("重力 -- 落下するときの強さ")]

    [SerializeField] float gravity = -20f;

    [Header("カメラ（前方向の基準。未設定なら Main Camera）")]

    [SerializeField] Transform cameraTransform;

    [Header("アニメーター（子オブジェクトのモデルから自動取得も可）")]

    [SerializeField] Animator animator;

    CharacterController controller; // キャラクターの移動と当たり判定を扱う変数

    PlayerShooter shooter; // 射撃中かどうかを調べる用

    InputAction moveAction; // 移動入力

    Vector2 moveInput; // 今の移動入力値

    float verticalVelocity; // 上下方向の速度（重力用）

    /// <summary>

    /// オブジェクトが読み込まれたとき、呼ばれる

    /// </summary>

    void Awake()

    {

        // コンポーネントと入力を取得して保持

        controller = GetComponent<CharacterController>();

        shooter = GetComponent<PlayerShooter>();

        moveAction = InputSystem.actions.FindAction("Player/Move");

        if (cameraTransform == null && Camera.main != null)

        {

            cameraTransform = Camera.main.transform;

        }

        if (animator == null)

        {

            animator = GetComponentInChildren<Animator>();

        }

    }

    /// <summary>

    /// オブジェクトやスクリプトが有効になったとき、呼ばれる

    /// </summary>

    void OnEnable()

    {

        if (moveAction != null)

        {

            moveAction.Enable();

        }

    }

    /// <summary>

    /// オブジェクトやスクリプトが無効・消えるときに呼ばれる

    /// </summary>

    void OnDisable()

    {

        if (moveAction != null)

        {

            moveAction.Disable();

        }

    }

    /// <summary>

    /// 毎フレーム呼ばれる

    /// </summary>

    void Update()

    {

        // 射撃中は移動入力を無視する

        bool isShooting = shooter != null && shooter.IsShooting;

        moveInput = (!isShooting && moveAction != null) ? moveAction.ReadValue<Vector2>() : Vector2.zero;

        // カメラの水平方向を基準に移動方向を作る

        Vector3 forward = cameraTransform.forward;

        Vector3 right = cameraTransform.right;

        forward.y = 0f;

        right.y = 0f;

        forward.Normalize();

        right.Normalize();

        Vector3 moveDir = forward * moveInput.y + right * moveInput.x;

        if (moveDir.sqrMagnitude > 1f)

        {

            moveDir.Normalize();

        }

        // 地面にいるときは下向き速度をリセットし、空中では重力を掛ける

        if (controller.isGrounded && verticalVelocity < 0f)

        {

            verticalVelocity = -2f;

        }

        verticalVelocity += gravity * Time.deltaTime;

        // 水平移動と重力をまとめて動かす

        Vector3 velocity = moveDir * moveSpeed + Vector3.up * verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

        // 進んでいる方向へ体をなめらかに向ける

        if (moveDir.sqrMagnitude > 0.01f)

        {

            Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);

            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);

        }

        // 移動の大きさ（0〜1）を Animator に渡してブレンドする

        if (animator != null)

        {

            animator.SetFloat("Speed", moveDir.magnitude, 0.1f, Time.deltaTime);

        }

    }

}
