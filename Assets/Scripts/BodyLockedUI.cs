using UnityEngine;

public class BodyLockedUI : MonoBehaviour
{
    public Transform acuanTubuh;
    public float followSpeed = 2.5f;
    // Jarak 1.5m di depan tubuh, di bawah ketinggian dada (Zona Nyaman)
    public Vector3 offset = new Vector3(0f, -0.25f, 1.5f);

    void Update()
    {
        if (acuanTubuh == null) return;
        Vector3 targetPosition = acuanTubuh.position + (acuanTubuh.forward * offset.z) + (acuanTubuh.up * offset.y);
        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * followSpeed);

        Vector3 lookAtPos = acuanTubuh.position;
        lookAtPos.y = transform.position.y;
        transform.LookAt(2 * transform.position - lookAtPos);
    }
}