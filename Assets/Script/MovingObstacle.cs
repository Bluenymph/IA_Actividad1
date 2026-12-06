using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(NavMeshObstacle))]
public class MovingObstacle : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private Vector3 direction = Vector3.right; 
    [SerializeField] private float distance = 5f;               
    [SerializeField] private float speed = 3f;
    [SerializeField] private bool smooth = true;

    [Header("NavMesh")]
    [SerializeField] private bool carve = false;

    private Rigidbody rb;
    private Vector3 startPosition;
    private Vector3 dir;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;

        NavMeshObstacle obstacle = GetComponent<NavMeshObstacle>();
        obstacle.carving = carve;
        obstacle.carveOnlyStationary = false;

        startPosition = transform.position;
        dir = direction.normalized;
    }

    private void FixedUpdate()
    {
        float t = Mathf.PingPong(Time.fixedTime * speed, distance * 2f) / (distance * 2f); // 0..1..0
        if (smooth) t = Mathf.SmoothStep(0f, 1f, t);

        float offset = Mathf.Lerp(-distance, distance, t);
        rb.MovePosition(startPosition + dir * offset);
    }

    private void OnDrawGizmos()
    {
        Vector3 center = Application.isPlaying ? startPosition : transform.position;
        Vector3 d = direction.normalized * distance;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(center - d, center + d);
        Gizmos.DrawWireSphere(center - d, 0.2f);
        Gizmos.DrawWireSphere(center + d, 0.2f);
    }
}