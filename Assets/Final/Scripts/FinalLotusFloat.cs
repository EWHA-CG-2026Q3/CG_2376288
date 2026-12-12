using UnityEngine;

public class FinalLotusFloat : MonoBehaviour
{
    public float driftRadius = 0.25f;  // 떠다니는 원의 반지름
    public float driftSpeed = 0.05f;   // 원을 도는 빠르기(바퀴/초). 매우 느리게
    public float bobHeight = 0.015f;   // 위아래로 뜨는 폭
    public float bobSpeed = 0.3f;
    public float spinSpeed = 4f;       // 제자리에서 천천히 도는 속도(도/초)

    Vector3 startPos;
    float offset;

    void Start()
    {
        startPos = transform.position;
        offset = Random.value * 20f;   // 연꽃마다 움직임이 어긋나게
    }

    void Update()
    {
        float t = Time.time + offset;
        float th = 2f * Mathf.PI * driftSpeed * t;
        float c = Mathf.Cos(th), s = Mathf.Sin(th);

        // 직접 만든 Y축 회전 행렬로 원 위의 위치를 계산
        float[,] Ry = {
            {  c, 0f,  s },
            { 0f, 1f, 0f },
            { -s, 0f,  c } };
        Vector3 v = new Vector3(driftRadius, 0f, 0f);
        Vector3 p = new Vector3(
            Ry[0, 0] * v.x + Ry[0, 1] * v.y + Ry[0, 2] * v.z,
            Ry[1, 0] * v.x + Ry[1, 1] * v.y + Ry[1, 2] * v.z,
            Ry[2, 0] * v.x + Ry[2, 1] * v.y + Ry[2, 2] * v.z);
        p.y = Mathf.Sin(2f * Mathf.PI * bobSpeed * t) * bobHeight;

        transform.position = startPos + p;
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }
}