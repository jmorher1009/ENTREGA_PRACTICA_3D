using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Gameplay Camera")]
    public Vector3 gameplayOffset = new Vector3(0, 6, -10);

    public Vector3 gameplayLookOffset = new Vector3(0, 1.5f, 0);

     [Header("Point Camera")]
    public Vector3 pointOffset = new Vector3(0, 14, -2);

    public Vector3 pointLookOffset = new Vector3(0, 0, 8);

    [Header("Settings")]
    public float smoothSpeed = 5f;

    bool pointView = false;

    void LateUpdate()
    {
        if (target == null)
            return;

        if (pointView)
        {
            UpdatePointView();
        }
        else
        {
            UpdateGameplayView();
        }
    }

    void UpdateGameplayView()
    {
        Vector3 desiredPosition = target.position + gameplayOffset;

        Vector3 smoothedPosition =
            Vector3.Lerp(
                transform.position,
                desiredPosition,
                smoothSpeed * Time.deltaTime
            );

        transform.position = smoothedPosition;

        transform.LookAt(target.position + gameplayLookOffset);
    }

    void UpdatePointView()
    {
        Vector3 desiredPosition = target.position + pointOffset;

        Vector3 smoothedPosition =
            Vector3.Lerp(
                transform.position,
                desiredPosition,
                smoothSpeed * Time.deltaTime
            );

        transform.position = smoothedPosition;

        transform.LookAt(target.position + pointLookOffset);
    }
    
    public void SetPointView(bool enabled)
    {
        pointView = enabled;
    }
}