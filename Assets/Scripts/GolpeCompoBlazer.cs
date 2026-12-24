using UnityEngine;

/// <summary>
/// The blazer shot (BalaBlazer prefab, Fire2): the same as the punch shot (GolpeComportamiento), its own look.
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
public class GolpeCompoBlazer : MonoBehaviour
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
        GolpeComportamiento.ShotHit hit = GolpeComportamiento.Judge(other);
        if (hit == GolpeComportamiento.ShotHit.FlyThrough)
            return;
        done = true;
        if (hit == GolpeComportamiento.ShotHit.Destroy)
        {
            GameDiagnostics.Event("Shot", "Destroyed '" + other.name + "'");
            Destroy(other.gameObject);
        }
        GolpeComportamiento.Explode(explosion, transform.position, transform.rotation);
        Destroy(gameObject);
    }
}
