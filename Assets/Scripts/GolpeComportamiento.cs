using UnityEngine;

/// <summary>
/// The punch shot (Bala prefab, Fire1): flies forward, and on a hit destroys what it hit (an enemy) with an explosion.
/// (2026-12-17 #AFRO-SHOTS1) v2.0 destroyed ANYTHING the shot touched but the penguin: the platforms, the floor pieces
/// and the goal too (shooting the goal made the level impossible to finish). It also asked for a tag "Escena" that does
/// not exist, which writes an error in the Console on every hit. Now AfroPenguinSettings > Level > Shots Destroy decides
/// (default Enemies Only: never the pickups, the scenery or the goal); a trigger of the scenery stops the shot.
/// (2026-12-18 #AFRO-SHOTS2) In v2.0 the shots never hit anything: no Rigidbody on the shots, the enemies or the pickups,
/// so Unity sent no OnTriggerEnter. The shot prefab now has a kinematic Rigidbody (no gravity) and a trigger collider: it
/// hits the triggers it flies into (enemies, fires, pickups) and stops on solid scenery; the penguin never bumps into it.
/// (2026-12-18 #AFRO-PUNCH-OFF1) Nothing spawns a shot in play: the Golpe and GolpeBlazer components on the penguin are
/// off in 06 - Level 01 (since v1.0), so Fire1 / Fire2 only play the punch animation. Turning them on is Leo's call.
/// (2026-12-17 #AFRO-LEAK1) The explosion is removed when it is over (v2.0 kept every one in the scene).
/// </summary>
public class GolpeComportamiento : MonoBehaviour
{
    [Tooltip("Seconds before the shot disappears by itself.")]
    public float tiempoDeVidaBala;
    [Tooltip("Speed of the shot (units per second, forward).")]
    public float velocidadBala;
    [Tooltip("Explosion when the shot hits something.")]
    public ParticleSystem explosion;

    private bool done;

    private void Awake()
    {
        Destroy(gameObject, tiempoDeVidaBala);
    }

    void Update()
    {
        transform.Translate(0, 0, velocidadBala * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (done)
            return;
        GolpeComportamiento.ShotHit hit = Judge(other);
        if (hit == GolpeComportamiento.ShotHit.FlyThrough)
            return;
        done = true;
        if (hit == GolpeComportamiento.ShotHit.Destroy)
        {
            GameDiagnostics.Event("Shot", "Destroyed '" + other.name + "'");
            Destroy(other.gameObject);
        }
        Explode(explosion, transform.position, transform.rotation);
        Destroy(gameObject);
    }

    /// <summary>(#AFRO-SHOTS1) What a shot does to what it touched: destroys it (an enemy, a fire, and the pickups while
    /// AfroPenguinSettings > Shots Destroy allows), stops on it (solid scenery: the shot ends there and nothing is
    /// destroyed), or flies through (the penguin, other triggers: the goal, pickups the setting keeps).</summary>
    public enum ShotHit { FlyThrough, Stop, Destroy }

    public static ShotHit Judge(Collider other)
    {
        if (other == null || other.CompareTag("Player") || other.GetComponentInParent<Jugador1>() != null)
            return ShotHit.FlyThrough;
        if (other.GetComponentInParent<GolpeComportamiento>() != null || other.GetComponentInParent<GolpeCompoBlazer>() != null)
            return ShotHit.FlyThrough;   // another shot
        AfroPenguinSettings.ShotTargets rule = AfroPenguinSettings.ShotsDestroy;
        if (rule == AfroPenguinSettings.ShotTargets.EverythingAsV2)
            return ShotHit.Destroy;
        string tag = other.tag;
        bool enemy = tag == "Enemy" || other.GetComponentInParent<DamageEnemigosComunes>() != null
            || other.GetComponentInParent<DamageEnemigosAFIP>() != null || other.GetComponentInParent<DamageFuego>() != null;
        if (enemy)
            return ShotHit.Destroy;
        bool pickup = tag == "Coin 500 Yen" || tag == "Note 100 Dólares" || tag == "Note 10 Pesos" || tag == "Note 100 Pesos"
            || tag == "Coin 1 Euro" || tag == "Puchos" || tag == "Cerveza" || tag == "Heart";
        if (pickup)
            return rule == AfroPenguinSettings.ShotTargets.EnemiesAndPickups ? ShotHit.Destroy : ShotHit.FlyThrough;
        return other.isTrigger ? ShotHit.FlyThrough : ShotHit.Stop;
    }

    /// <summary>(#AFRO-LEAK1) The explosion of a hit, destroyed when its particles are over (v2.0 left every explosion
    /// in the scene for good: none of its particle systems ends itself).</summary>
    public static void Explode(ParticleSystem explosion, Vector3 position, Quaternion rotation)
    {
        if (explosion == null)
            return;
        ParticleSystem fx = Instantiate(explosion, position, rotation);
        float life = 1f;
        foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>(true))
        {
            ParticleSystem.MainModule main = ps.main;
            life = Mathf.Max(life, main.startDelay.constantMax + main.duration + main.startLifetime.constantMax);
        }
        Destroy(fx.gameObject, life + 0.5f);
    }
}
