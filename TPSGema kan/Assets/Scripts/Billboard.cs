using UnityEngine;

/// <summary>
/// ビルボード用スクリプト
/// 常にカメラの方向を向くようにする
/// </summary>
public class Billboard : MonoBehaviour
{
    // シーン内のメインカメラを保持する変数
    private Camera mainCamera;

    void Start()
    {
        // 毎フレーム探すと重いので、最初に1回だけ取得しておく
        mainCamera = Camera.main;
    }

    void LateUpdate()
    {
        // カメラの向いている方向（forward）をそのままコピーする
        // LateUpdate を使うことで、カメラ移動後に向きを合わせられる
        transform.forward = mainCamera.transform.forward;
    }
}

