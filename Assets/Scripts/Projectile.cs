using System.Collections.Generic;
using UnityEngine;

// A cannon ball (or arrow, or boulder). It uses a real Rigidbody with gravity (3D physics).
// It can also do splash damage (Mortar) or slow enemies down (Frost).
public class Projectile : MonoBehaviour
{
    public static readonly List<Projectile> All = new List<Projectile>();

    float damage;
    float splashRadius;
    float slowAmount;
    float slowTime;
    float lifeLeft = 8f; // remove it after 8 seconds no matter what
    bool done;
    Rigidbody rb;
    Transform visual;    // the part we turn so arrows point where they fly

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetList() { All.Clear(); }

    public static void Spawn(Vector3 position, Vector3 velocity, float damage, TowerType type)
    {
        GameObject go = new GameObject("Projectile");
        go.transform.position = position;

        // the look: a Kenney ammo model, or a simple colored ball
        GameObject holder = new GameObject("Visual");
        holder.transform.SetParent(go.transform, false);
        GameObject model = GameManager.PlaceModel(type.ammoModel, holder.transform, type.ammoSize, float.NaN, type.ammoYaw);
        if (model == null)
        {
            GameObject ball = GameManager.MakeShape(PrimitiveType.Sphere, holder.transform, type.color);
            ball.transform.localScale = Vector3.one * type.ammoSize;
        }

        // trigger = it doesn't bounce off things, it just tells us when it touches something
        SphereCollider col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = Mathf.Max(0.22f, type.ammoSize * 0.5f);

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearVelocity = velocity;

        // a little tail behind the ball so you can see the arc
        Material lineMat = GameManager.LineMaterial;
        if (lineMat != null)
        {
            TrailRenderer trail = go.AddComponent<TrailRenderer>();
            trail.material = lineMat;
            trail.time = 0.25f;
            trail.widthMultiplier = 0.25f;
            trail.startColor = type.color;
            trail.endColor = new Color(type.color.r, type.color.g, type.color.b, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Projectile p = go.AddComponent<Projectile>();
        p.damage = damage;
        p.splashRadius = type.splashRadius;
        p.slowAmount = type.slowAmount;
        p.slowTime = type.slowTime;
        p.rb = rb;
        p.visual = holder.transform;
        p.PointAlongVelocity();
        All.Add(p);
    }

    void Update()
    {
        PointAlongVelocity();
        lifeLeft -= Time.deltaTime;
        if (lifeLeft <= 0f || transform.position.y < -5f) Destroy(gameObject);
    }

    // arrows and bullets face the way they are flying
    void PointAlongVelocity()
    {
        if (visual == null || rb == null) return;
        Vector3 v = rb.linearVelocity;
        if (v.sqrMagnitude > 0.01f) visual.rotation = Quaternion.LookRotation(v);
    }

    void OnTriggerEnter(Collider other)
    {
        if (done) return;

        // did we hit an enemy?
        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            if (enemy.IsDead) return; // it's already dying, keep flying
            Hit(enemy);
            return;
        }

        // did we hit the ground?
        if (other.gameObject.name == "Ground")
        {
            Hit(null);
        }
    }

    void Hit(Enemy directHit)
    {
        done = true;
        Vector3 point = transform.position;

        if (splashRadius > 0f)
        {
            // BOOM: hurt every enemy close to the hit point (copy the list, because enemies can die and split)
            foreach (Enemy e in new List<Enemy>(Enemy.All))
            {
                if (e == null || e.IsDead) continue;
                if (Vector3.Distance(e.Position, point) <= splashRadius) HurtEnemy(e);
            }
            HitEffect.Spawn(point, new Color(1f, 0.55f, 0.1f), splashRadius * 2f);
        }
        else if (directHit != null)
        {
            HurtEnemy(directHit);
        }
        else
        {
            HitEffect.Spawn(point, new Color(0.5f, 0.4f, 0.3f), 0.6f); // missed, hit the dirt
        }

        Destroy(gameObject);
    }

    void HurtEnemy(Enemy e)
    {
        if (slowAmount > 0f) e.ApplySlow(slowAmount, slowTime);
        e.TakeDamage(damage);
    }

    void OnDestroy()
    {
        All.Remove(this);
    }
}