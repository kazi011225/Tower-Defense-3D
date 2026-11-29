using System.Collections.Generic;
using UnityEngine;

// An enemy walks from point to point along the path.
// If it gets to the last point, the player loses.
// Some enemies have armor, some heal friends, some split into smaller enemies when they die.
public class Enemy : MonoBehaviour
{
    // list of all enemies alive right now (towers use this to find targets)
    public static readonly List<Enemy> All = new List<Enemy>();

    public EnemyType Type { get; private set; }
    public float Hp { get; private set; }
    public float MaxHp { get; private set; }
    public bool IsDead { get; private set; }
    public float HalfHeight { get; private set; }
    public float DistanceTraveled { get; private set; }
    public int NextPoint => nextPoint;
    public bool IsSlowed => slowTimer > 0f;
    public Vector3 Velocity { get; private set; }               // towers read this to predict
    public Vector3 Position => rb != null ? rb.position : transform.position;

    Vector3[] path;
    int nextPoint;
    Rigidbody rb;
    float slowTimer;
    float slowAmount;
    float healTimer;

    // clear the list when you press Play (needed if "domain reload" is turned off)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetList() { All.Clear(); }

    public void Setup(EnemyType enemyType, Vector3[] pathPoints, float halfHeight, float hpScale, int startPoint, float traveled)
    {
        Type = enemyType;
        path = pathPoints;
        HalfHeight = halfHeight;
        MaxHp = Hp = Mathf.Round(enemyType.hp * hpScale);
        rb = GetComponent<Rigidbody>();
        nextPoint = Mathf.Clamp(startPoint, 1, path.Length - 1);
        DistanceTraveled = traveled;
        Velocity = DirectionToNextPoint(transform.position) * CurrentSpeed;
        All.Add(this);
    }

    // how fast we move right now (slower if a Frost tower hit us)
    float CurrentSpeed
    {
        get
        {
            if (slowTimer <= 0f) return Type.speed;
            float slow = slowAmount * (1f - Type.slowResist);
            return Type.speed * (1f - slow);
        }
    }

    void FixedUpdate()
    {
        if (IsDead || path == null || nextPoint >= path.Length) return;

        float dt = Time.fixedDeltaTime;
        if (slowTimer > 0f) slowTimer -= dt;

        // ---- healers fix up enemies around them ----
        if (Type.healPerSecond > 0f)
        {
            healTimer += dt;
            if (healTimer >= 0.5f)
            {
                healTimer = 0f;
                foreach (Enemy other in All)
                {
                    if (other == this || other.IsDead) continue;
                    if (Vector3.Distance(other.Position, Position) <= Type.healRadius)
                        other.Heal(Type.healPerSecond * 0.5f);
                }
            }
        }

        // ---- walk along the path ----
        float speed = CurrentSpeed;
        Vector3 pos = rb.position;
        Vector3 target = path[nextPoint] + Vector3.up * HalfHeight;
        Vector3 toTarget = target - pos;
        float dist = toTarget.magnitude;
        float step = speed * dt;

        Vector3 newPos;
        if (step >= dist)
        {
            // we reached this corner, go to the next one
            newPos = target;
            nextPoint++;
            if (nextPoint >= path.Length)
            {
                rb.MovePosition(newPos);
                Velocity = Vector3.zero;
                GameManager.Instance.OnEnemyReachedEnd();
                return;
            }
        }
        else
        {
            newPos = pos + toTarget / dist * step;
        }

        rb.MovePosition(newPos);
        DistanceTraveled += step;

        // velocity = which way we're going * how fast
        Vector3 dir = DirectionToNextPoint(newPos);
        Velocity = dir * speed;
        if (dir != Vector3.zero) rb.MoveRotation(Quaternion.LookRotation(dir));
    }

    Vector3 DirectionToNextPoint(Vector3 from)
    {
        if (nextPoint >= path.Length) return Vector3.zero;
        Vector3 d = path[nextPoint] + Vector3.up * HalfHeight - from;
        d.y = 0f;
        return d.normalized;
    }

    public void ApplySlow(float amount, float time)
    {
        slowAmount = slowTimer > 0f ? Mathf.Max(slowAmount, amount) : amount;
        slowTimer = Mathf.Max(slowTimer, time);
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Hp = Mathf.Min(MaxHp, Hp + amount);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;

        // armor blocks some damage, but every hit does at least a little
        float real = Mathf.Max(0.5f, amount - Type.armor);
        Hp -= real;
        HitEffect.Spawn(transform.position, Type.armor > 0f ? new Color(0.7f, 0.7f, 0.8f) : Color.white, 0.8f);

        if (Hp <= 0f)
        {
            IsDead = true;
            All.Remove(this);
            HitEffect.Spawn(transform.position, new Color(1f, 0.5f, 0.1f), HalfHeight * 3f);
            GameManager.Instance.OnEnemyKilled(this);
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        All.Remove(this);
    }
}