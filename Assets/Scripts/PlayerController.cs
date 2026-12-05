
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] float moveSpeed = 4.2f;

    Rigidbody2D body;
    SpriteRenderer spriteRenderer;

    Vector2 input;
    Vector2 platformMovement;

    Landmark nearby;
    MovingPlatform nearbyPlatform;
    MovingPlatform ridingPlatform;

    Vector3 originalScale;
    float animationTime;

    Sprite[] allFrames;
    Sprite[] walkRight;
    Sprite[] walkLeft;
    Sprite[] walkUp;

    Sprite idleFront;
    Sprite idleRight;
    Sprite idleBack;

    int facing = 0;
    int previousFacing = -1;
    int frameIndex = 0;
    float frameTimer = 0f;
    bool wasMoving = false;

    // Allows GameBootstrap to control player movement.
    public bool CanMove { get; set; } = true;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalScale = transform.localScale;

        LoadAnimationFrames();
    }

    void LoadAnimationFrames()
    {
        allFrames = Resources.LoadAll<Sprite>(
            "Art/Player_Spritesheet_4x8"
        );

        idleFront = GetFrame(1);
        idleRight = GetFrame(7);
        idleBack = GetFrame(22);

        walkRight = new Sprite[]
        {
            GetFrame(0),
            GetFrame(4),
            GetFrame(14)
        };

        walkLeft = new Sprite[]
        {
            GetFrame(8),
            GetFrame(11)
        };

        walkUp = new Sprite[]
        {
            GetFrame(26),
            GetFrame(27),
            GetFrame(28),
            GetFrame(29)
        };

        if (allFrames.Length == 0)
            Debug.LogError("No se encontraron los fotogramas de Player.png");
    }

    Sprite GetFrame(int index)
    {
        string frameName = "Player_Spritesheet_4x8_" + index;

        foreach (Sprite s in allFrames)
        {
            if (s != null && s.name == frameName)
                return s;
        }

        Debug.LogWarning("No se encontró el fotograma: " + frameName);
        return null;
    }

    void Update()
    {
        // Keep the player still while movement is disabled.
        if (!CanMove)
        {
            input = Vector2.zero;
            UpdateSpriteAnimation();
            AnimatePlayer();
            return;
        }

        input = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        ).normalized;

        bool interactPressed =
            Input.GetKeyDown(KeyCode.E) ||
            Input.GetKeyDown(KeyCode.Space);

        if (interactPressed)
        {
            if (ridingPlatform != null)
            {
                ridingPlatform.Leave(this);
                ridingPlatform = null;

                if (GameBootstrap.Instance != null)
                    GameBootstrap.Instance.Message(
                        "Has bajado de la plataforma."
                    );
            }
            else if (nearbyPlatform != null)
            {
                if (nearbyPlatform.TryBoard(this))
                {
                    ridingPlatform = nearbyPlatform;
                    nearbyPlatform = null;

                    if (GameBootstrap.Instance != null)
                        GameBootstrap.Instance.Message(
                            "¡Estás a bordo! Pulsa E para bajar."
                        );
                }
                else if (GameBootstrap.Instance != null)
                {
                    GameBootstrap.Instance.Message(
                        "La plataforma está ocupada."
                    );
                }
            }
            else if (nearby != null)
            {
                nearby.Interact();
            }
        }

        UpdateFacing();
        UpdateSpriteAnimation();
        AnimatePlayer();
    }

    void UpdateFacing()
    {
        if (input.sqrMagnitude < 0.01f)
            return;

        if (Mathf.Abs(input.x) > Mathf.Abs(input.y))
            facing = input.x > 0 ? 1 : 3;
        else
            facing = input.y > 0 ? 2 : 0;
    }

    void UpdateSpriteAnimation()
    {
        bool moving = input.sqrMagnitude > 0.01f;

        if (!moving)
        {
            frameTimer = 0f;
            frameIndex = 0;
            SetIdleSprite();
        }
        else
        {
            Sprite[] sequence = null;

            if (facing == 1)
                sequence = walkRight;
            else if (facing == 3)
                sequence = walkLeft;
            else if (facing == 2)
                sequence = walkUp;

            if (sequence == null)
            {
                SetIdleSprite();
            }
            else
            {
                if (!wasMoving || previousFacing != facing)
                {
                    frameIndex = 0;
                    frameTimer = 0f;
                }

                frameTimer += Time.deltaTime;

                if (frameTimer >= 0.15f)
                {
                    frameTimer = 0f;
                    frameIndex = (frameIndex + 1) % sequence.Length;
                }

                spriteRenderer.flipX = false;

                if (sequence[frameIndex] != null)
                    spriteRenderer.sprite = sequence[frameIndex];
            }
        }

        wasMoving = moving;
        previousFacing = facing;
    }

    void SetIdleSprite()
    {
        spriteRenderer.flipX = false;

        Sprite idle = idleFront;

        if (facing == 1)
            idle = idleRight;
        else if (facing == 2)
            idle = idleBack;
        else if (facing == 3)
        {
            idle = idleRight;
            spriteRenderer.flipX = true;
        }

        if (idle != null)
            spriteRenderer.sprite = idle;
    }

    void FixedUpdate()
    {
        if (!CanMove)
        {
            platformMovement = Vector2.zero;
            return;
        }

        Vector2 movement =
            input * moveSpeed * Time.fixedDeltaTime;

        body.MovePosition(
            body.position + movement + platformMovement
        );

        platformMovement = Vector2.zero;
    }

    public void CarryBy(Vector2 movement)
    {
        if (CanMove)
            platformMovement += movement;
    }

    void AnimatePlayer()
    {
        animationTime += Time.deltaTime;

        float movement = input.sqrMagnitude > 0.01f
            ? Mathf.Abs(Mathf.Sin(animationTime * 11f)) * 0.025f
            : Mathf.Sin(animationTime * 2.5f) * 0.008f;

        transform.localScale = new Vector3(
            originalScale.x,
            originalScale.y * (1f + movement),
            originalScale.z
        );
    }

    void OnTriggerEnter2D(Collider2D c)
    {
        Landmark l = c.GetComponent<Landmark>();

        if (l != null)
        {
            nearby = l;

            if (GameBootstrap.Instance != null)
                GameBootstrap.Instance.Message(
                    "Pulsa E o ESPACIO para interactuar con " +
                    l.displayName
                );
        }

        MovingPlatform platform =
            c.GetComponentInParent<MovingPlatform>();

        if (platform != null && ridingPlatform == null)
        {
            nearbyPlatform = platform;

            if (GameBootstrap.Instance != null)
                GameBootstrap.Instance.Message(
                    "Pulsa E para subir a la plataforma."
                );
        }
    }

    void OnTriggerExit2D(Collider2D c)
    {
        Landmark l = c.GetComponent<Landmark>();

        if (l != null && nearby == l)
        {
            nearby = null;

            if (GameBootstrap.Instance != null)
                GameBootstrap.Instance.Message(
                    "Sigue explorando la plaza."
                );
        }

        MovingPlatform platform =
            c.GetComponentInParent<MovingPlatform>();

        if (platform != null && nearbyPlatform == platform)
        {
            nearbyPlatform = null;
        }
    }
}
