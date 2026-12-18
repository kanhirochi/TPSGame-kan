using UnityEngine;

// UnityのInputSystemを使用する

using UnityEngine.InputSystem;

/// <summary>

/// プレイヤーの肩越しから追従し、マウス・右スティックで視点を回す TPS カメラ

/// </summary>

public class TpsCamera : MonoBehaviour

{

    [Header("追う対象（Player）")]

    [SerializeField] Transform target;

    [Header("カメラ -- 肩越しオフセット（X:右寄り, Y:高さ）")]

    [SerializeField] Vector2 shoulderOffset = new Vector2(0.6f, 1.6f);

    [Header("カメラ -- 後ろへの距離")]

    [SerializeField] float distance = 3.5f;

    [Header("感度 -- マウス用")]

    [SerializeField] float mouseSensitivity = 0.15f;

    [Header("感度 -- コントローラー右スティック用")]

    [SerializeField] float padSensitivity = 120f;

    [Header("上下回転の制限 -- 下限（度）")]

    [SerializeField] float pitchMin = -30f;

    [Header("上下回転の制限 -- 上限（度）")]

    [SerializeField] float pitchMax = 60f;

    [Header("リコイル -- 反動が視点に反映される速さ")]

    [SerializeField] float recoilApplySpeed = 25f;

    [Header("リコイル -- 撃ち終わってから戻り始めるまで（秒）")]

    [SerializeField] float recoilRecoverDelay = 0.15f;

    [Header("リコイル -- 元の向きへ戻る速さ（度/秒）")]

    [SerializeField] float recoilRecoverSpeed = 6f;

    InputAction lookAction; // 視点回転入力

    float yaw; // 左右の角度

    float pitch = 10f; // 上下の角度

    float pendingPitch; // まだ反映していないリコイル（上方向・度）

    float pendingYaw; // まだ反映していないリコイル（左右・度）

    float recoilTotal; // 反映済みで、まだ戻していないリコイルの合計（度）

    float lastRecoilTime; // 最後にリコイルした時刻

    /// <summary>

    /// オブジェクトが読み込まれたとき、呼ばれる

    /// </summary>

    void Awake()

    {

        lookAction = InputSystem.actions.FindAction("Player/Look");

    }

    /// <summary>

    /// オブジェクトやスクリプトが有効になったとき、呼ばれる

    /// </summary>

    void OnEnable()

    {

        if (lookAction != null)

        {

            lookAction.Enable();

        }

        // ゲーム中はマウスカーソルを中央に固定して隠す

        Cursor.lockState = CursorLockMode.Locked;

        Cursor.visible = false;

    }

    /// <summary>

    /// オブジェクトやスクリプトが無効・消えるときに呼ばれる

    /// </summary>

    void OnDisable()

    {

        if (lookAction != null)

        {

            lookAction.Disable();

        }

        Cursor.lockState = CursorLockMode.None;

        Cursor.visible = true;

    }

    /// <summary>

    /// 射撃時に呼ばれる。視点を少し上へ跳ね上げる

    /// </summary>

    public void AddRecoil(float pitchUp, float yawShake)

    {

        pendingPitch += pitchUp;

        pendingYaw += yawShake;

        recoilTotal += pitchUp;

        lastRecoilTime = Time.time;

    }

    /// <summary>

    /// 全ての Update が終わった後に、毎フレーム呼ばれる

    /// </summary>

    void LateUpdate()

    {

        // Escape キーでカーソル固定を解除（デバッグ用）

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)

        {

            Cursor.lockState = CursorLockMode.None;

            Cursor.visible = true;

        }

        if (target == null)

        {

            return;

        }

        // マウス・右スティックで角度を更新

        UpdateLookAngles();

        // リコイルを視点へ反映し、時間が経ったら少しずつ戻す

        UpdateRecoil();

        // 真上・真下まで回りすぎないように制限

        pitch = Mathf.Clamp(pitch, pitchMin, pitchMax);

        // 肩の位置を基準に、回転させた後ろ側へカメラを置く

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

        Vector3 pivot = target.position + Vector3.up * shoulderOffset.y + rotation * (Vector3.right * shoulderOffset.x);

        transform.position = pivot + rotation * (Vector3.back * distance);

        transform.rotation = rotation;

    }

    /// <summary>

    /// 入力デバイスに合わせて左右・上下の角度を更新する

    /// </summary>

    void UpdateLookAngles()

    {

        if (lookAction == null)

        {

            return;

        }

        Vector2 look = lookAction.ReadValue<Vector2>();

        // マウスかコントローラーかで掛ける係数を切り替える

        bool isMouse = lookAction.activeControl != null && lookAction.activeControl.device is Mouse;

        float scale = isMouse ? mouseSensitivity : padSensitivity * Time.deltaTime;

        yaw += look.x * scale;

        pitch -= look.y * scale;

    }

    /// <summary>

    /// リコイルの反映と、元の向きへの復帰

    /// </summary>

    void UpdateRecoil()

    {

        // 溜まっているリコイルを素早く視点へ反映（pitch は小さいほど上向き）

        float t = 1f - Mathf.Exp(-recoilApplySpeed * Time.deltaTime);

        float applyPitch = pendingPitch * t;

        float applyYaw = pendingYaw * t;

        pitch -= applyPitch;

        yaw += applyYaw;

        pendingPitch -= applyPitch;

        pendingYaw -= applyYaw;

        // 撃ち終わってしばらくしたら、上がった分をゆっくり戻す

        if (recoilTotal > 0f && Time.time - lastRecoilTime > recoilRecoverDelay)

        {

            float back = Mathf.Min(recoilTotal, recoilRecoverSpeed * Time.deltaTime);

            pitch += back;

            recoilTotal -= back;

        }

    }

}
