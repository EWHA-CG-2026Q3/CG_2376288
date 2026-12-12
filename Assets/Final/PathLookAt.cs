using UnityEngine;
using UnityEngine.Splines;

/// <summary>
/// Spline Animate로 경로를 따라 움직이는 카메라가, 구간마다 정해 둔 지점(요건 항목)을 바라보게 한다.
/// 경로 진행도(NormalizedTime, 0~1)에 따라 바라볼 지점을 부드럽게 바꾸고, 회전도 천천히 따라가게 해 흔들림을 줄인다.
/// </summary>
[RequireComponent(typeof(SplineAnimate))]
public class PathLookAt : MonoBehaviour
{
    [Tooltip("바라볼 지점들 (월드 좌표)")]
    public Vector3[] lookPoints;
    [Tooltip("각 지점을 바라볼 경로 진행도 (0~1, 오름차순)")]
    public float[] lookTimes;
    [Tooltip("회전이 따라가는 빠르기 (클수록 빠르게 돌아봄)")]
    public float smoothing = 1.5f;

    SplineAnimate anim;
    bool snap;

    void OnEnable()
    {
        anim = GetComponent<SplineAnimate>();
        snap = true;   // 켜질 때는 바로 그 방향을 봄
    }

    void LateUpdate()
    {
        if (anim == null || lookPoints == null || lookPoints.Length == 0) return;
        float t = Mathf.Clamp01(anim.NormalizedTime);

        // 진행도 t가 어느 두 지점 사이인지 찾아 그 사이를 부드럽게 보간
        Vector3 target = lookPoints[lookPoints.Length - 1];
        if (lookTimes != null && lookTimes.Length == lookPoints.Length)
        {
            for (int i = 0; i < lookPoints.Length - 1; i++)
            {
                if (t <= lookTimes[i + 1])
                {
                    float k = Mathf.InverseLerp(lookTimes[i], lookTimes[i + 1], t);
                    target = Vector3.Lerp(lookPoints[i], lookPoints[i + 1], Mathf.SmoothStep(0f, 1f, k));
                    break;
                }
            }
        }

        Vector3 dir = target - transform.position;
        if (dir.sqrMagnitude < 0.0001f) return;
        Quaternion want = Quaternion.LookRotation(dir, Vector3.up);
        transform.rotation = snap ? want : Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
        snap = false;
    }
}
