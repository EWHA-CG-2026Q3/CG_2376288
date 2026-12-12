using UnityEngine;

public class FinalFollowPosition : MonoBehaviour
{
    public Transform target;   // 따라갈 대상 (SceneWalker의 Main Camera)

    void LateUpdate()
    {
        if (target != null) transform.position = target.position; // 위치만 따라가고 회전은 안 따라감
    }
}