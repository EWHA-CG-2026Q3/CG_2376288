using UnityEngine;

[ExecuteAlways]
public class FinalLotusBloom : MonoBehaviour
{
    public float closedAngle = 80f;  // 봉오리일 때 꽃잎이 서는 각도
    public float openAngle = 15f;    // 활짝 폈을 때 각도
    public float period = 8f;        // 한 번 피고 지는 데 걸리는 시간(초)
    public float phaseOffset = 0f;
    public bool randomPhase = true;

    void Awake()
    {
        if (randomPhase && Application.isPlaying)
            phaseOffset = Random.value * period;
    }

    // Y축 회전 행렬
    float[,] RotY(float deg)
    {
        float r = deg * Mathf.Deg2Rad;
        float c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new float[,] {
            {  c, 0f,  s },
            { 0f, 1f, 0f },
            { -s, 0f,  c } };
    }

    // Z축 회전 행렬
    float[,] RotZ(float deg)
    {
        float r = deg * Mathf.Deg2Rad;
        float c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new float[,] {
            {  c, -s, 0f },
            {  s,  c, 0f },
            { 0f, 0f, 1f } };
    }

    // 3x3 행렬 곱 A × B
    float[,] Mul(float[,] A, float[,] B)
    {
        float[,] M = new float[3, 3];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                for (int k = 0; k < 3; k++)
                    M[i, j] += A[i, k] * B[k, j];
        return M;
    }

    void Update()
    {
        float t = Application.isPlaying ? Time.time + phaseOffset : 0f;
        float k = (1f - Mathf.Cos(2f * Mathf.PI * t / period)) * 0.5f; // 0(닫힘) → 1(활짝)
        float phi = Mathf.Lerp(closedAngle, openAngle, k);

        int n = 0;
        foreach (Transform child in transform)
            if (child.name.StartsWith("PetalPivot")) n++;

        int idx = 0;
        foreach (Transform child in transform)
        {
            if (!child.name.StartsWith("PetalPivot")) continue;

            float alpha = 360f * idx / n;
            float[,] M = Mul(RotY(alpha), RotZ(phi)); // 직접 곱한 회전 행렬

            // 행렬의 열 = 회전된 x, y, z 축
            Vector3 y = new Vector3(M[0, 1], M[1, 1], M[2, 1]);
            Vector3 z = new Vector3(M[0, 2], M[1, 2], M[2, 2]);
            child.localRotation = Quaternion.LookRotation(z, y);
            idx++;
        }
    }
}