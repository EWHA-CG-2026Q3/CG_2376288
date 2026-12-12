using UnityEngine;

public class FinalBoatRock : MonoBehaviour
{
    public float rollAngle = 8f;    // 좌우로 흔들리는 각도(도)
    public float pitchAngle = 2f;   // 앞뒤 끄덕임 각도
    public float rollSpeed = 0.6f;  // 흔들리는 빠르기
    public float bobHeight = 0.03f; // 위아래로 뜨는 폭
    public float yaw = 0f;          // 배가 바라보는 방향(Y 회전, 도)

    Vector3 startPos;

    float[,] RotX(float deg)
    {
        float r = deg * Mathf.Deg2Rad;
        float c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new float[,] {
            { 1f, 0f, 0f },
            { 0f,  c, -s },
            { 0f,  s,  c } };
    }

    float[,] RotY(float deg)
    {
        float r = deg * Mathf.Deg2Rad;
        float c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new float[,] {
            {  c, 0f,  s },
            { 0f, 1f, 0f },
            { -s, 0f,  c } };
    }

    float[,] RotZ(float deg)
    {
        float r = deg * Mathf.Deg2Rad;
        float c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new float[,] {
            {  c, -s, 0f },
            {  s,  c, 0f },
            { 0f, 0f, 1f } };
    }

    float[,] Mul(float[,] A, float[,] B)
    {
        float[,] M = new float[3, 3];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                for (int k = 0; k < 3; k++)
                    M[i, j] += A[i, k] * B[k, j];
        return M;
    }

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        float t = Time.time;
        float roll = rollAngle * Mathf.Sin(2f * Mathf.PI * rollSpeed * t);
        float pitch = pitchAngle * Mathf.Sin(2f * Mathf.PI * rollSpeed * 0.7f * t + 1f);

        // 직접 곱한 회전 행렬: Y(방향) × X(좌우 기울임) × Z(앞뒤 끄덕임)
        float[,] M = Mul(RotY(yaw), Mul(RotX(roll), RotZ(pitch)));

        Vector3 y = new Vector3(M[0, 1], M[1, 1], M[2, 1]);
        Vector3 z = new Vector3(M[0, 2], M[1, 2], M[2, 2]);
        transform.rotation = Quaternion.LookRotation(z, y);

        transform.position = startPos + Vector3.up * Mathf.Sin(2f * Mathf.PI * rollSpeed * t + 0.5f) * bobHeight;
    }
}