using UnityEngine;
using UnityEngine.AI;

// Tres comportamientos pedidos por el profesor:
//SEEK   -> va hacia el punto de escape (el NavMesh calcula la ruta)
//EVADE  -> se desvia lateralmente respecto al jugador mientras avanza
//ARRIVE -> frena progresivamente al acercarse al punto y despues desaparece
[RequireComponent(typeof(NavMeshAgent))]
public class FleeNPC : MonoBehaviour
{
    private enum State { Idle, Fleeing, Arriving, Finished }

    [Header("Referencias")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform escapePoint;
    [SerializeField] private Renderer bodyRenderer; 

    [Header("Seek")]
    [SerializeField] private float detectionRadius = 10f;
    [SerializeField] private float fleeSpeed = 6f;
    [SerializeField] private float repathInterval = 0.25f;

    [Header("Evade")]
    [SerializeField] private float steerInterval = 0.5f;
    [SerializeField] private float veerStrength = 1.5f;
    [SerializeField] private float veerSmoothing = 5f;

    [Header("Arrive")]
    [SerializeField] private float slowRadius = 5f;
    [SerializeField] private float minSpeed = 1f;
    [SerializeField] private float arriveDistance = 0.5f;
    [SerializeField] private float disappearDelay = 1f;

    private NavMeshAgent agent;
    private State state = State.Idle;
    private Vector3 escapeDestination;
    private float repathTimer, steerTimer;
    private Vector3 targetVeer, veer;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = fleeSpeed;
        agent.acceleration = 40f;
        agent.angularSpeed = 360f;
        agent.autoBraking = false;
        SetColor(Color.white);
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            else Debug.LogWarning("FleeNPC: no hay jugador asignado ni objeto con tag 'Player'.", this);
        }
        if (escapePoint == null) Debug.LogWarning("FleeNPC: falta asignar el punto de escape.", this);
    }

    private void Update()
    {
        if (player == null || escapePoint == null || !agent.isOnNavMesh || state == State.Finished) return;

        if (state == State.Idle)
        {
            if (Vector3.Distance(transform.position, player.position) < detectionRadius) StartFleeing();
            return;
        }

        float remaining = FlatDistance(transform.position, escapeDestination);
        if (remaining <= arriveDistance) { Finish(); return; }

        //ARRIVE: cuanto mas cerca del punto, mas despacio
        if (remaining < slowRadius)
        {
            SetState(State.Arriving);
            agent.speed = Mathf.Lerp(minSpeed, fleeSpeed, remaining / slowRadius);
        }
        else
        {
            SetState(State.Fleeing);
            agent.speed = fleeSpeed;
        }

        //SEEK: solo pide ruta nueva si hace falta
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            if (!agent.pathPending && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete))
                agent.SetDestination(escapeDestination);
        }

        //EVADE: pequeño desvio lateral opuesto al jugador, sin recalcular ruta
        steerTimer -= Time.deltaTime;
        if (steerTimer <= 0f)
        {
            steerTimer = steerInterval;
            targetVeer = ComputeVeer() * Mathf.Clamp01(remaining / slowRadius);
        }
        veer = Vector3.Lerp(veer, targetVeer, Time.deltaTime * veerSmoothing);
        agent.Move(veer * Time.deltaTime);
    }

    private void StartFleeing()
    {
        if (!NavMesh.SamplePosition(escapePoint.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            Debug.LogWarning("FleeNPC: el punto de escape no esta sobre el NavMesh.", this);
            return;
        }

        escapeDestination = hit.position;
        agent.SetDestination(escapeDestination);
        SetState(State.Fleeing);
    }
    
    private Vector3 ComputeVeer()
    {
        Vector3 away = transform.position - player.position;
        away.y = 0f;
        float dist = away.magnitude;
        if (dist < 0.01f) return Vector3.zero;

        Vector3 forward = agent.desiredVelocity;
        forward.y = 0f;
        forward = forward.sqrMagnitude > 0.01f ? forward.normalized : transform.forward;

        Vector3 lateral = away - Vector3.Dot(away, forward) * forward;
        if (lateral.sqrMagnitude < 0.01f) return Vector3.zero;

        float proximity = Mathf.Clamp01(1f - dist / detectionRadius);
        return lateral.normalized * veerStrength * proximity;
    }

    private void Finish()
    {
        state = State.Finished;
        agent.ResetPath();
        agent.velocity = Vector3.zero;
        SetColor(Color.green);
        Destroy(gameObject, disappearDelay);
    }

    private void SetState(State s)
    {
        if (state == s) return;
        state = s;
        SetColor(s == State.Fleeing ? new Color(1f, 0.5f, 0f) : Color.yellow);
    }

    private void SetColor(Color c)
    {
        if (bodyRenderer != null) bodyRenderer.material.color = c;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        if (escapePoint == null) return;
        Vector3 goal = Application.isPlaying && state != State.Idle ? escapeDestination : escapePoint.position;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position, goal);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(goal, slowRadius);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(goal, arriveDistance);

        if (Application.isPlaying && state != State.Idle)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawRay(transform.position + Vector3.up, veer * 2f);
        }
    }
}
