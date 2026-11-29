using UnityEngine;

// A tower finds an enemy in range, turns its head to aim, and shoots at a set rate.
// Towers can be upgraded 2 times (level 1 -> 3).
public class Tower : MonoBehaviour
{
    public const int MaxLevel = 3;

    public TowerType Type { get; private set; }
    public int Level { get; private set; } = 1;
    public int TotalSpent { get; private set; }

    // stats get better with each level
    public float Damage => Type.damage * (1f + 0.5f * (Level - 1));
    public float Cooldown => Type.fireCooldown * Mathf.Pow(0.85f, Level - 1);
    public float Range => Type.range * (1f + 0.1f * (Level - 1));
    public int UpgradeCost => Mathf.RoundToInt(Type.cost * 0.75f * Level);
    public int SellValue => TotalSpent / 2;

    Transform head;
    Vector3 headStartScale;
    bool aimFlat;   // Kenney weapons only turn left/right (they would look broken if they tilted)
    float cooldown;

    public void Setup(TowerType towerType, Transform headPart, bool headIsModel)
    {
        Type = towerType;
        head = headPart;
        aimFlat = headIsModel;
        headStartScale = head.localScale;
        TotalSpent = towerType.cost;
        cooldown = 0f;
    }

    public void Upgrade()
    {
        if (Level >= MaxLevel) return;
        TotalSpent += UpgradeCost; // pay before level goes up
        Level++;
        head.localScale = headStartScale * (1f + 0.25f * (Level - 1)); // bigger head = stronger tower
        HitEffect.Spawn(head.position, new Color(1f, 0.85f, 0.2f), 2.5f);
    }

    void Update()
    {
        if (Type == null || GameManager.Instance == null || GameManager.Instance.IsGameOver) return;

        cooldown = Mathf.Max(0f, cooldown - Time.deltaTime);

        Enemy target = PickTarget();
        if (target == null) return;

        Vector3 firePoint = head.position;
        if (!AimAt(target, firePoint, out Vector3 launchVelocity)) return; // too far to reach

        // turn the head so it points the same way the ball will fly
        Vector3 look = launchVelocity;
        if (aimFlat) look.y = 0f;
        if (look.sqrMagnitude > 0.001f) head.rotation = Quaternion.LookRotation(look);

        // keep shooting at a fixed rate
        if (cooldown <= 0f)
        {
            Projectile.Spawn(firePoint, launchVelocity, Damage, Type);
            cooldown = Cooldown;
        }
    }

    // Pick the enemy in range that is FURTHEST along the path (the most dangerous one).
    // Frost towers try to pick an enemy that is NOT slowed yet, so they spread the slow around.
    Enemy PickTarget()
    {
        bool isFrost = Type.slowAmount > 0f;
        Enemy best = null;
        float bestScore = float.MinValue;

        foreach (Enemy e in Enemy.All)
        {
            if (e == null || e.IsDead) continue;
            Vector3 d = e.Position - transform.position;
            d.y = 0f;
            if (d.magnitude > Range) continue;

            float score = e.DistanceTraveled;
            if (isFrost && e.IsSlowed) score -= 10000f; // only pick slowed ones if nothing else
            if (score > bestScore)
            {
                best = e;
                bestScore = score;
            }
        }
        return best;
    }

    // Works out the launch velocity.
    // DIRECT mode: aim at where the enemy is right now.
    // PREDICTIVE mode: guess where the enemy will be when the ball lands,
    // using its current position + current velocity. We repeat the guess a few
    // times because a new aim point changes the flight time a little.
    bool AimAt(Enemy target, Vector3 firePoint, out Vector3 launch)
    {
        float g = -Physics.gravity.y;
        Vector3 aimPoint = target.Position;

        if (!Ballistics.Solve(aimPoint - firePoint, Type.projectileSpeed, g, Type.highArc, out launch, out float flightTime))
            return false;

        if (!GameManager.Instance.usePrediction) return true;

        for (int i = 0; i < 4; i++)
        {
            aimPoint = target.Position + target.Velocity * flightTime;
            if (!Ballistics.Solve(aimPoint - firePoint, Type.projectileSpeed, g, Type.highArc, out launch, out flightTime))
                return false;
        }
        return true;
    }
}