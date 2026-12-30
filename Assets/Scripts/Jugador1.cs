using UnityEngine;

/// <summary>
/// The penguin (Player of Level 01): walks and turns (arrows / W A S D), jumps (Space), punches (Fire1 / Fire2, the
/// shots are Golpe / GolpeBlazer), picks up coins and notes (score), hearts (health), and dies at 0 health.
/// (2026-12-17 #AFRO-DEATH1) The game over was checked only when the penguin touched an enemy AND its health was already
/// at 0: Unity runs the two objects' trigger code in any order, so the hit that took the health to 0 often did not end
/// the game; the fires (DamageFuego) never did, the health went below 0 and the penguin went on. Every damage now goes
/// through TakeDamage, and health at 0 is a game over at once, whatever hurt it.
/// (2026-12-17 #AFRO-HEALTH1) Hearts could take the health over 100 (98 + 5 = 103), and then a heart was never
/// "full" again. Health stays between 0 and Max Health.
/// (2026-12-17 #AFRO-PAUSE1) No input while paused, after the end, or while the cheat panel is open (a jump pressed during
/// the pause went off when the game resumed; a click on the panel punched).
/// Pickups, hits and death go to the diagnostics log.
/// (2026-12-28 #TOUCH1) On a phone the fingers walk, turn and jump too (AfroPenguinTouchControls).
/// </summary>
public class Jugador1 : MonoBehaviour
{
    private CharacterController controlador;
    private Animator anim;

    [Tooltip("Sound of a 1 Euro coin.")]
    public AudioClip unEuro;
    [Tooltip("Sound of a 10 Pesos note.")]
    public AudioClip diezPesos;
    [Tooltip("Sound of a 100 Dollars note.")]
    public AudioClip cienDólares;
    [Tooltip("Sound of a 100 Pesos note.")]
    public AudioClip cienPesos;
    [Tooltip("Sound of a 500 Yen coin.")]
    public AudioClip quinientosYen;
    [Tooltip("Not used by the code (the game over music is on the Music Control).")]
    public AudioClip GameOver;
    [Tooltip("Sound of a heart, when it heals.")]
    public AudioClip miniHeart;
    [Tooltip("Sound of the cigarettes.")]
    public AudioClip Puchos;
    [Tooltip("Sound of a beer.")]
    public AudioClip Birra;
    [Tooltip("The penguin's own AudioSource (found at start).")]
    public AudioSource audioSource;
    [Tooltip("Not used by the code.")]
    public bool alreadyPlayed = false;

    [Header("Movimientos")]
    [Tooltip("Walking speed (units per second).")]
    public int Velocidad;
    [Tooltip("Gravity (units per second, per second).")]
    public float gravedad;
    [Tooltip("Jump strength (upward speed at the start of a jump).")]
    public float fuerzaSalto;
    [Tooltip("Turning speed in the air (degrees per second).")]
    public float VelGiroAire;
    [Tooltip("Turning speed on the ground (degrees per second).")]
    public float VelGiroPiso;

    [Header("Energía Personaje")]
    [Tooltip("Health at the start, and the most hearts can give back.")]
    public int maxHealth = 100;
    [Tooltip("Read-out (Play): health now. At 0: game over.")]
    public int currentHealth;
    [Tooltip("The health bar on the screen.")]
    public HealthBar healthBar;

    [Tooltip("Not used by the code (an explosion meant for the death).")]
    public ParticleSystem MorirEplosión;

    private Vector3 moverDireccion;
    private bool dead;
    private bool turnLeftover;   // (#AFRO-TURN1) the game was stopped: what is left of an old turn does not count
    private bool pressLeftover;  // (#AFRO-HELD1) the same for a jump or a punch held since then
    private bool walkWaits, turnWaits;   // (#AUTO-PAUSE1) held when the page was hidden: nothing until it is let go
    private float fallLimit = float.NegativeInfinity;   // (#AFRO-FALL1) under this height = out of the level

    /// <summary>The penguin of the level (null outside it).</summary>
    public static Jugador1 instance;

    void Awake()
    {
        instance = this;
        audioSource = GetComponent<AudioSource>();
        Time.timeScale = 1.0f;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Start()
    {
        controlador = GetComponent<CharacterController>();
        // (2026-12-25 #AFRO-FIRE-SOFT1) The glow of the campfires (FireSphere1) fades where it meets the ground, and needs this picture.
        if (Camera.main != null)
            Camera.main.depthTextureMode |= DepthTextureMode.Depth;
        // (#AFRO-FALL1) The ground can never be lower than the terrain's own position (its heights only go up from there).
        Terrain ground = Terrain.activeTerrain;
        float lowest = ground != null ? ground.transform.position.y : transform.position.y - 100f;
        fallLimit = lowest - AfroPenguinSettings.FallDepth;
        anim = GetComponent<Animator>();
        currentHealth = maxHealth;
        if (healthBar != null)
            healthBar.SetMaxHealth(maxHealth);
    }

    void Update()
    {
        if (healthBar != null)
            healthBar.SetHealth(currentHealth);

        if (!dead && currentHealth <= 0)
            Die("health at 0");

        // (2026-12-18 #AFRO-FALL1) Out of the level and falling: a game over (before: it fell for good).
        if (!dead && AfroPenguinSettings.FallIsGameOver && transform.position.y < fallLimit)
            Die("fell out of the level");

        walkWaits &= Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.01f;
        turnWaits &= Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f;

        if (!GameManager.Playing || AfroPenguinCheatPanel.BlocksGameInput || controlador == null)
        {
            turnLeftover = true;
            pressLeftover = true;
            return;
        }

        float girar = turnWaits ? 0f : Input.GetAxis("Horizontal");
        // (2026-12-26 #AFRO-TURN1) Unity's eased axis stands still while the time is stopped: a turn key let go in the pause
        // went on turning the penguin after it. Until it is back at 0, only a key or a stick that is held turns.
        if (turnLeftover && !turnWaits)
        {
            if (girar == 0f || Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f)
                turnLeftover = false;
            else
                girar = 0f;
        }
        girar = Mathf.Clamp(girar + AfroPenguinTouchControls.Turn, -1f, 1f);   // (#TOUCH1)
        float fingerWalk = AfroPenguinTouchControls.Walk;
        bool fingerJump = AfroPenguinTouchControls.Jump;
        bool punch = Input.GetButton("Fire1") && !AfroPenguinTouchControls.MouseIsAFinger;
        // (2026-12-26 #AFRO-HELD1) Space held while the pause or the cheat panel closes is not a new press: the penguin jumped.
        if (pressLeftover && !Input.GetButton("Jump") && !Input.GetButton("Fire1") && !Input.GetButton("Fire2"))
            pressLeftover = false;
        if (controlador.isGrounded)
        {
            // (2026-12-26 #AFRO-STICK1) A gamepad stick is never a "button": with only GetButton it turned but did not walk.
            bool keysWalk = !walkWaits && (Input.GetButton("Vertical") || Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.01f);
            if (keysWalk || fingerWalk != 0f)
            {
                moverDireccion = transform.forward * (keysWalk ? Input.GetAxis("Vertical") : fingerWalk) * Velocidad;
                SetAnim(1);
            }
            else
            {
                SetAnim(0);
                moverDireccion = Vector3.zero;
            }

            if (fingerJump || (Input.GetButton("Jump") && !pressLeftover && !MenuButtons.PressStillHeld))   // (#AFRO-MENUKEYS1) Resume with Space does not jump
            {
                SetAnim(2);
                moverDireccion.y = fuerzaSalto;
            }
            // Turning on the ground.
            transform.Rotate(0, VelGiroPiso * girar * Time.deltaTime, 0);
        }
        else
        {
            // Turning in the air.
            transform.Rotate(0, VelGiroAire * girar * Time.deltaTime, 0);
        }

        controlador.Move(moverDireccion * Time.deltaTime);
        moverDireccion.y -= gravedad * Time.deltaTime;

        if (punch && !pressLeftover && !MenuButtons.PressStillHeld)
            SetAnim(3);
        // (2026-12-30 #REVIEW-PHONE1) With two fingers down (stick and jump) the second one can come as the right mouse button, which
        // is this punch: with fingers it is not one, as the left button is not (#TOUCH1).
        else if (Input.GetButton("Fire2") && !pressLeftover && !(AfroPenguinTouchControls.InUse && Input.GetMouseButton(1)))
            SetAnim(5);
    }

    /// <summary>(2026-12-26 #AUTO-PAUSE1) The page was hidden and may never hear that a key was let go: the penguin walked on by itself
    /// after Resume. What is held now does nothing until it is let go.</summary>
    public void ForgetHeldKeys()
    {
        walkWaits = turnWaits = turnLeftover = pressLeftover = true;
    }

    // (2026-12-30 #HURT-THEN-MOVE1) Leo: the hurt animation "le cuesta salir si sigo caminando, solo si para", then "Que dure
    // un segundito y pico el dolor pero que transicione". The Animator's Hit state only went back to Idle (AnimaParam 0): walking
    // set 1 every frame and the penguin stayed hurt until it stopped. Now Hit also goes to Walk, and for Hurt Seconds after a
    // hit nothing but the hurt (or death) is asked of the Animator; then it goes to whatever the penguin is doing.
    [Tooltip("Seconds the hurt animation stays after an enemy touches the penguin; then walking, jumping, idle or punching take over.")]
    [Min(0f)] public float hurtSeconds = 1.2f;
    float hurtUntil = -1f;

    void SetAnim(int value)
    {
        if (value != 4 && Time.time < hurtUntil)
            return;   // (#HURT-THEN-MOVE1) still hurt
        if (anim != null)
            anim.SetInteger("AnimaParam", value);
    }

    /// <summary>(#AFRO-DEATH1) Takes health away (an enemy, a fire, the AFIP inspector); at 0 it is a game over. Nothing
    /// while God mode (cheat panel) is on.</summary>
    public void TakeDamage(int amount, string from)
    {
        if (dead || amount <= 0)
            return;
        if (AfroPenguinCheatPanel.GodMode)
        {
            GameDiagnostics.Event("Player", "Hit by '" + from + "' (" + amount + "): ignored, God mode");
            return;
        }
        currentHealth = Mathf.Max(0, currentHealth - amount);
        GameDiagnostics.Event("Player", "Hit by '" + from + "': -" + amount + ", health " + currentHealth);
        if (currentHealth <= 0)
            Die("hit by '" + from + "'");
        else
            AfroPenguinVibration.Hurt();   // (2026-12-25 #VIBRATE1)
    }

    /// <summary>(#AFRO-HEALTH1) Gives health back, never above Max Health.</summary>
    public void Heal(int amount)
    {
        if (dead)
            return;
        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
    }

    /// <summary>Health is below the top: a heart can heal it.</summary>
    public bool CanHeal { get { return !dead && currentHealth < maxHealth; } }

    /// <summary>(#AFRO-HEALTH1) A heart (DarVida) touched: heals and plays the heart sound when health is below the top;
    /// false (the heart stays) when it is full. One place, so the sound and the healing always agree (v2.0 decided them
    /// in two scripts that ran in any order).</summary>
    public bool PickHeart(int amount)
    {
        if (!CanHeal)
            return false;
        Heal(amount);
        Play(miniHeart, 0.3f);
        GameDiagnostics.Event("Player", "Heart +" + amount + ", health " + currentHealth);
        return true;
    }

    void Die(string why)
    {
        dead = true;
        AfroPenguinVibration.Death();   // (#VIBRATE1)
        SetAnim(4);
        GameDiagnostics.Event("Player", "Died (" + why + ")");
        if (GameManager.instance != null)
            GameManager.instance.GameOver();
    }

    public void OnTriggerEnter(Collider other)
    {
        if (dead)
            return;

        // Did I touch an enemy?
        if (other.CompareTag("Enemy"))
        {
            SetAnim(4);
            hurtUntil = Time.time + hurtSeconds;   // (#HURT-THEN-MOVE1)
            return;   // the damage itself comes from the enemy's Damage script (TakeDamage)
        }

        if (other.CompareTag("Heart"))
            return;   // DarVida calls PickHeart

        if (other.CompareTag("Goal"))
        {
            GameDiagnostics.Event("Level", "Goal reached");
            AfroPenguinVibration.Goal();   // (#VIBRATE1)
            if (GameManager.instance != null)
                GameManager.instance.LevelEnd();
            return;
        }

        int points;
        AudioClip clip;
        float volume = 0.3f;
        switch (other.tag)
        {
            case "Coin 500 Yen": points = 5; clip = quinientosYen; break;
            case "Note 100 Dólares": points = 100; clip = cienDólares; break;
            case "Note 10 Pesos": points = -50; clip = diezPesos; volume = 0.4f; break;
            case "Note 100 Pesos": points = -100; clip = cienPesos; break;
            case "Coin 1 Euro": points = 1; clip = unEuro; break;
            case "Puchos": points = -5; clip = Puchos; break;
            case "Cerveza": points = -2; clip = Birra; break;
            default: return;
        }
        if (GameManager.instance != null)
            GameManager.instance.AddScore(points);
        GameDiagnostics.Event("Score", other.tag + " " + (points > 0 ? "+" : "") + points + ": score "
            + (GameManager.instance != null ? GameManager.instance.score : 0));
        Destroy(other.gameObject);
        Play(clip, volume);
    }

    void Play(AudioClip clip, float volume)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, volume);
    }

    /// <summary>Kept for any old reference: the game over now.</summary>
    public void EjecutarGameOver()
    {
        if (GameManager.instance != null)
            GameManager.instance.GameOver();
    }
}
