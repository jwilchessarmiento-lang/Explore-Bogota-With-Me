using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameBootstrap : MonoBehaviour
{
    public static GameBootstrap Instance;

    Sprite player, houseA, houseB, tree, memory;
    Sprite groundSprite, grassSprite, plazaSprite, whiteSprite, markerSprite, puddleSprite;

    AudioClip sound, correctSound, incorrectSound, plazaMusic;
    AudioClip victorySound, defeatSound, pauseSound, restartSound;
    AudioSource audioOut, musicOut, uiAudioOut;
    bool isRestarting = false;

    Text hud, objective, msg, question, feedback, prompt;
    Text[] choices = new Text[3];
    GameObject[] answerObjects = new GameObject[3];
    GameObject panel, actionObject;
    Button actionButton;
    Text actionText;
    GameObject promptBackground, audioPanel, controlsPanel;
    Slider musicSlider, effectsSlider;

    SpriteRenderer[] markerRenderers = new SpriteRenderer[3];
    TextMesh[] markerLabels = new TextMesh[3];

    int found = 0;
    int active = -1;
    int feedbackMode = 0;
    bool[] done = new bool[3];

    // Player opportunities: incorrect answers consume one chance.
    const int maxOpportunities = 3;
    int opportunities = maxOpportunities;
    bool gameOver = false;

    // Historical clues
    bool[] cluesFound = new bool[3];

    string[] clueNames =
    {
        "Mapa antiguo",
        "Pieza dorada",
        "Documento histórico"
    };

    // Obstacles and restricted access
    SpriteRenderer accessGateRenderer;
    BoxCollider2D accessGateCollider;
    bool accessGateOpen = false;

    // Main menu and player control
    PlayerController playerController;
    GameObject mainMenuPanel;
    bool gameStarted = false;

    // Pause menu
    GameObject pausePanel;
    GameObject pauseButtonObject;
    GameObject endGamePanel;
    bool isPaused = false;

    string[] qs =
    {
        "¿Qué sector de Bogotá conserva calles y arquitectura colonial?",
        "¿Qué museo conserva una importante colección de orfebrería prehispánica?",
        "¿Cuál es la plaza principal del centro histórico de Bogotá?"
    };

    string[][] ans =
    {
        new[] { "La Candelaria", "Zona T", "Parque Simón Bolívar" },
        new[] { "Museo del Oro", "Museo Nacional", "Planetario" },
        new[] { "Plaza de Bolívar", "Plaza de Lourdes", "Parque de los Novios" }
    };

    string[] explanations =
    {
        "¡Correcto! La Candelaria conserva un valioso patrimonio colonial.",
        "¡Correcto! El Museo del Oro divulga el legado orfebre prehispánico.",
        "¡Correcto! La Plaza de Bolívar es un espacio cívico central."
    };

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        // P toggles pause. ESC remains available for closing the discovery album.
        if (gameStarted && !gameOver && Input.GetKeyDown(KeyCode.P))
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    void OnDisable()
    {
        // Prevent the game from staying paused when this object is disabled/reloaded.
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (DiscoveryAlbum.Instance == null)
        {
            GameObject albumObject = new GameObject("DiscoveryAlbum");
            albumObject.AddComponent<DiscoveryAlbum>();
        }

        Load();
        CreateTextures();
        BuildWorld();
        BuildUI();
        UpdateHUD();
    }

    void Load()
    {
        player = Resources.Load<Sprite>("Art/Player");
        houseA = Resources.Load<Sprite>("Art/Building1");
        houseB = Resources.Load<Sprite>("Art/Building2");
        tree = Resources.Load<Sprite>("Art/Tree");
        memory = Resources.Load<Sprite>("Art/Memory");

        sound = Resources.Load<AudioClip>("Audio/Collect/Collect");
        correctSound = Resources.Load<AudioClip>("Audio/Answers/Correct");
        incorrectSound = Resources.Load<AudioClip>("Audio/Answers/Incorrect");
        plazaMusic = Resources.Load<AudioClip>("Audio/Music/Plaza");

        // Original interface sound effects generated for this project.
        victorySound = Resources.Load<AudioClip>("Audio/Game/Victory");
        defeatSound = Resources.Load<AudioClip>("Audio/Game/Defeat");
        pauseSound = Resources.Load<AudioClip>("Audio/Game/Pause");
        restartSound = Resources.Load<AudioClip>("Audio/Game/Restart");

        audioOut = gameObject.AddComponent<AudioSource>();
        audioOut.playOnAwake = false;
        audioOut.volume = 1f;

        // UI sounds remain audible when AudioListener.pause is enabled.
        uiAudioOut = gameObject.AddComponent<AudioSource>();
        uiAudioOut.playOnAwake = false;
        uiAudioOut.ignoreListenerPause = true;
        uiAudioOut.volume = 1f;

        musicOut = gameObject.AddComponent<AudioSource>();
        musicOut.clip = plazaMusic;
        musicOut.loop = true;
        musicOut.playOnAwake = false;
        musicOut.volume = 0.12f;

        if (plazaMusic != null)
            musicOut.Play();
        else
            Debug.LogWarning("No se encontró Audio/Music/Plaza.");

        if (!correctSound)
            Debug.LogWarning("No se encontró Audio/Answers/Correct.");

        if (!incorrectSound)
            Debug.LogWarning("No se encontró Audio/Answers/Incorrect.");

        if (!victorySound || !defeatSound || !pauseSound || !restartSound)
            Debug.LogWarning("Falta uno o más sonidos en Resources/Audio/Game. Revisa Victory, Defeat, Pause y Restart.");

        if (!player) Debug.LogError("No se encontró Art/Player");
        if (!houseA) Debug.LogError("No se encontró Art/Building1");
        if (!houseB) Debug.LogError("No se encontró Art/Building2");
        if (!tree) Debug.LogError("No se encontró Art/Tree");
        if (!memory) Debug.LogError("No se encontró Art/Memory");
    }

    // TEXTURES

    Sprite MakeTexture(int width, int height, Color baseColor,
        Color detailColor, int ppu)
    {
        Texture2D tex = new Texture2D(width, height);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Repeat;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color c = baseColor;

                if (x % 16 == 0 || y % 16 == 0)
                    c = detailColor;

                if ((x + y) % 31 == 0)
                    c = Color.Lerp(baseColor, detailColor, .5f);

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0, 0, width, height),
            new Vector2(.5f, .5f),
            ppu,
            0,
            SpriteMeshType.FullRect
        );
    }

    Sprite MakeSolid(Color color)
    {
        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.filterMode = FilterMode.Point;
        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0, 0, 1, 1),
            new Vector2(.5f, .5f),
            1
        );
    }

    Sprite MakePuddleSprite()
    {
        int size = 96;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color edge = new Color(.10f, .30f, .39f, .88f);
        Color water = new Color(.20f, .55f, .66f, .82f);
        Color shine = new Color(.72f, .91f, .94f, .82f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - 48f) / 43f;
                float dy = (y - 48f) / 25f;
                float d = dx * dx + dy * dy;
                Color c = Color.clear;

                if (d <= 1f)
                {
                    c = d > .78f ? edge : water;
                    if (x > 20 && x < 48 && y > 55 && y < 65 && d < .55f)
                        c = shine;
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size),
            new Vector2(.5f, .5f), 64, 0, SpriteMeshType.FullRect);
    }

    Sprite MakeCircleSprite()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size);
        tex.filterMode = FilterMode.Point;

        Color yellow = new Color(1f, .78f, .16f);
        Color outline = new Color(.20f, .15f, .08f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - size / 2f;
                float dy = y - size / 2f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);

                if (distance < 29)
                    tex.SetPixel(x, y, distance > 25 ? outline : yellow);
                else
                    tex.SetPixel(x, y, Color.clear);
            }
        }

        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(.5f, .5f),
            64
        );
    }

    void CreateTextures()
    {
        groundSprite = MakeTexture(
            32, 32,
            new Color(.78f, .72f, .59f),
            new Color(.60f, .55f, .46f),
            16
        );

        plazaSprite = MakeTexture(
            32, 32,
            new Color(.88f, .82f, .70f),
            new Color(.70f, .65f, .55f),
            16
        );

        grassSprite = MakeTexture(
            32, 32,
            new Color(.28f, .52f, .27f),
            new Color(.20f, .40f, .19f),
            16
        );

        whiteSprite = MakeSolid(Color.white);
        markerSprite = MakeCircleSprite();
        puddleSprite = MakePuddleSprite();
    }

    GameObject SpriteObj(string n, Sprite s, Vector2 p,
        Vector2 scale, int order)
    {
        var g = new GameObject(n);
        g.transform.position = p;
        g.transform.localScale = scale;

        var r = g.AddComponent<SpriteRenderer>();
        r.sprite = s;
        r.sortingOrder = order;

        return g;
    }

    GameObject TiledObj(string n, Sprite s, Vector2 p,
        Vector2 size, int order)
    {
        var g = SpriteObj(n, s, p, Vector2.one, order);
        var r = g.GetComponent<SpriteRenderer>();

        r.drawMode = SpriteDrawMode.Tiled;
        r.size = size;

        return g;
    }

    void Wall(string n, Vector2 p, Vector2 size)
    {
        var g = new GameObject(n);
        g.transform.position = p;
        g.transform.localScale = size;
        g.AddComponent<BoxCollider2D>();
    }

    // ROADWORK BARRIERS

    void RoadBarrier(string n, Vector2 p, float width)
    {
        var barrier = ColoredBlock(
            n,
            p,
            new Vector2(width, .24f),
            new Color(.95f, .38f, .08f),
            6
        );

        var collider = barrier.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(1f, 1f);

        int stripeCount = Mathf.Max(3, Mathf.RoundToInt(width * 2f));

        for (int i = 0; i < stripeCount; i++)
        {
            float x = -width * .5f + (i + .5f) * width / stripeCount;

            if (i % 2 == 0)
            {
                var stripe = SpriteObj(
                    n + " stripe " + i,
                    whiteSprite,
                    p + new Vector2(x, 0),
                    new Vector2(width / stripeCount * .42f, .24f),
                    7
                );

                stripe.GetComponent<SpriteRenderer>().color = Color.white;
            }
        }
    }

    // PHYSICAL OBSTACLES: ONE MANDATORY ROUTE TO THE HISTORICAL SITES

    void RouteBlock(string n, Vector2 position, Vector2 size, Color color)
    {
        GameObject block = ColoredBlock(
            n,
            position,
            size,
            color,
            6
        );

        BoxCollider2D collider = block.AddComponent<BoxCollider2D>();
        collider.size = Vector2.one;
    }

    void CreateSingleRouteObstacles()
    {
        Color barrierColor = new Color(.85f, .34f, .10f);

        // Medium-difficulty roadworks barriers.
        // Their staggered positions preserve space to walk around them.
        RouteBlock(
            "Primera barricada del recorrido",
            new Vector2(-3.4f, 1.15f),
            new Vector2(.55f, .95f),
            barrierColor
        );

        RouteBlock(
            "Segunda barricada del recorrido",
            new Vector2(3.0f, 1.65f),
            new Vector2(.55f, .95f),
            barrierColor
        );

        RouteBlock(
            "Tercera barricada del recorrido",
            new Vector2(-1.2f, .25f),
            new Vector2(.48f, .78f),
            barrierColor
        );

        RouteBlock(
            "Cuarta barricada del recorrido",
            new Vector2(4.8f, .25f),
            new Vector2(.48f, .78f),
            barrierColor
        );
    }


    // ROAD CLOSURE SIGNS AND RAIN PUDDLES

    void RoadClosedSign(string n, Vector2 position, float rotation = 0f)
    {
        GameObject sign = ColoredBlock(
            n,
            position,
            new Vector2(1.65f, .62f),
            new Color(.72f, .08f, .07f),
            8
        );
        sign.transform.rotation = Quaternion.Euler(0, 0, rotation);

        TextMesh label = new GameObject(n + " label").AddComponent<TextMesh>();
        label.transform.SetParent(sign.transform, false);
        label.transform.localPosition = new Vector3(0, 0, -0.02f);
        label.transform.localRotation = Quaternion.identity;
        label.characterSize = .105f;
        label.fontSize = 34;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;
        label.text = "VIA CERRADA";
        label.GetComponent<MeshRenderer>().sortingOrder = 10;

        // Small support legs make the closure sign look like a temporary street barrier.
        ColoredBlock(n + " soporte izquierdo", position + new Vector2(-.62f, -.43f),
            new Vector2(.10f, .35f), new Color(.25f, .25f, .25f), 7);
        ColoredBlock(n + " soporte derecho", position + new Vector2(.62f, -.43f),
            new Vector2(.10f, .35f), new Color(.25f, .25f, .25f), 7);
    }

    void Puddle(string n, Vector2 position, Vector2 size, float rotation)
    {
        GameObject puddle = SpriteObj(n, puddleSprite, position, size, -11);
        puddle.transform.rotation = Quaternion.Euler(0, 0, rotation);

        // Solid collision: the player must walk around each puddle.
        // The collider is slightly smaller than the visual sprite so its edges feel fair.
        BoxCollider2D puddleCollider = puddle.AddComponent<BoxCollider2D>();
        puddleCollider.isTrigger = false;
        puddleCollider.size = new Vector2(.82f, .72f);
    }

    void CreateRoadWorkDetails()
    {
        // Closure signs near the work zones, with space left to walk around them.
        RoadClosedSign("Aviso via cerrada oeste", new Vector2(-.5f, -0.35f), -3f);
        RoadClosedSign("Aviso via cerrada este", new Vector2(5.2f, -0.35f), 2f);
        RoadClosedSign("Aviso obras sector norte", new Vector2(-6.0f, 2.65f), -2f);

        // Puddles scattered around the plaza and side paths.
        Puddle("Charco grande zona oeste", new Vector2(-8.4f, .0f), new Vector2(1.35f, .72f), -12f);
        Puddle("Charco camino oeste", new Vector2(-5.1f, -1.0f), new Vector2(1.10f, .58f), 18f);
        Puddle("Charco centro", new Vector2(1.0f, -3.55f), new Vector2(1.45f, .72f), -8f);
        Puddle("Charco camino central", new Vector2(2.2f, .55f), new Vector2(1.15f, .58f), 14f);
        Puddle("Charco sector oriental", new Vector2(7.8f, .0f), new Vector2(1.35f, .68f), -16f);
        Puddle("Charco jardin norte", new Vector2(-3.8f, 3.0f), new Vector2(1.05f, .55f), 8f);
        Puddle("Charco jardin sur", new Vector2(6.0f, -4.9f), new Vector2(1.30f, .65f), -5f);
        Puddle("Charco lateral", new Vector2(-9.2f, -5.2f), new Vector2(.95f, .50f), 20f);
    }

    // RESTRICTED ACCESS

    void CreateAccessGate()
    {
        var gate = ColoredBlock(
            "Acceso restringido - Plaza de Bolivar",
            new Vector2(6f, 1.4f),
            new Vector2(2.4f, .28f),
            new Color(.78f, .12f, .10f),
            7
        );

        accessGateRenderer = gate.GetComponent<SpriteRenderer>();
        accessGateCollider = gate.AddComponent<BoxCollider2D>();

        for (int i = -1; i <= 1; i++)
        {
            var stripe = SpriteObj(
                "Access gate stripe " + i,
                whiteSprite,
                new Vector2(6f + i * .65f, 1.4f),
                new Vector2(.16f, .28f),
                8
            );

            stripe.GetComponent<SpriteRenderer>().color = Color.white;
        }
    }

    void OpenAccessGate()
    {
        if (accessGateOpen) return;

        accessGateOpen = true;

        if (accessGateCollider)
            accessGateCollider.enabled = false;

        if (accessGateRenderer)
            accessGateRenderer.color = new Color(.20f, .65f, .28f);

        Message("¡Acceso desbloqueado! Ya puedes llegar a la Plaza de Bolívar.");
    }

    // HISTORICAL CLUES

    void CreateHistoricalClues()
    {
        Vector2[] positions =
        {
            new Vector2(-7.5f, -5.2f),
            new Vector2(1.5f, -5.2f),
            new Vector2(7.5f, -5.2f)
        };

        Color[] clueColors =
        {
            new Color(.15f, .55f, .90f),
            new Color(1f, .75f, .12f),
            new Color(.55f, .32f, .16f)
        };

        string[] labels = { "M", "Au", "D" };

        for (int i = 0; i < 3; i++)
        {
            GameObject clue = SpriteObj(
                "Pista histórica - " + clueNames[i],
                whiteSprite,
                positions[i],
                new Vector2(.65f, .65f),
                9
            );

            clue.GetComponent<SpriteRenderer>().color = clueColors[i];

            CircleCollider2D trigger =
                clue.AddComponent<CircleCollider2D>();

            trigger.isTrigger = true;
            trigger.radius = .75f;

            HistoricalClue historicalClue =
                clue.AddComponent<HistoricalClue>();

            historicalClue.clueIndex = i;

            GameObject labelObject = new GameObject("Clue label");
            labelObject.transform.SetParent(clue.transform);
            labelObject.transform.localPosition = new Vector3(0, 0, -.1f);

            TextMesh label = labelObject.AddComponent<TextMesh>();
            label.text = labels[i];
            label.fontSize = 48;
            label.characterSize = .12f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;

            labelObject.GetComponent<MeshRenderer>().sortingOrder = 10;
        }
    }

    public void CollectClue(int index)
    {
        if (index < 0 || index >= cluesFound.Length)
            return;

        if (cluesFound[index])
            return;

        cluesFound[index] = true;

        if (audioOut && sound)
            audioOut.PlayOneShot(sound);

        Message(
            "¡Pista encontrada: " + clueNames[index] +
            "! Ya puedes resolver el reto correspondiente."
        );

        UpdateHUD();
    }

    int CountClues()
    {
        int total = 0;

        for (int i = 0; i < cluesFound.Length; i++)
        {
            if (cluesFound[i])
                total++;
        }

        return total;
    }

    // MAIN WORLD

    void BuildWorld()
    {
        var cam = Camera.main;

        if (!cam)
        {
            var c = new GameObject("Main Camera");
            cam = c.AddComponent<Camera>();
            c.tag = "MainCamera";
        }

        cam.orthographic = true;
        cam.orthographicSize = 6.4f;
        cam.transform.position = new Vector3(0, 0, -10);
        cam.backgroundColor = new Color(.72f, .84f, .88f);

        SpriteRenderer[] oldSprites =
            FindObjectsOfType<SpriteRenderer>();

        foreach (SpriteRenderer old in oldSprites)
        {
            if (old.GetComponent<MovingPlatform>() == null)
                old.sortingOrder = -30;
        }

        TiledObj(
            "Suelo de baldosas",
            groundSprite,
            Vector2.zero,
            new Vector2(22, 13),
            -20
        );

        TiledObj(
            "Camino inferior",
            plazaSprite,
            new Vector2(0, -2.8f),
            new Vector2(22, 2),
            -15
        );

        TiledObj(
            "Camino central",
            plazaSprite,
            new Vector2(0, .2f),
            new Vector2(22, 1.8f),
            -15
        );

        TiledObj(
            "Plaza principal",
            plazaSprite,
            new Vector2(0, 1.2f),
            new Vector2(8, 2.2f),
            -14
        );

        TiledObj(
            "Jardín izquierdo",
            grassSprite,
            new Vector2(-8.8f, -2.5f),
            new Vector2(3.5f, 3.5f),
            -13
        );

        TiledObj(
            "Jardín derecho",
            grassSprite,
            new Vector2(8.8f, -2.5f),
            new Vector2(3.5f, 3.5f),
            -13
        );

        Wall("North boundary",
            new Vector2(0, 6.7f), new Vector2(22, .5f));

        Wall("South boundary",
            new Vector2(0, -6.7f), new Vector2(22, .5f));

        Wall("West boundary",
            new Vector2(-10.8f, 0), new Vector2(.5f, 13));

        Wall("East boundary",
            new Vector2(10.8f, 0), new Vector2(.5f, 13));

        // Houses
        House("Casa colonial 1", new Vector2(-7, 4.8f), houseA);
        House("Casa colonial 2", new Vector2(-2.5f, 4.8f), houseB);
        House("Casa colonial 3", new Vector2(2.5f, 4.8f), houseA);
        House("Casa colonial 4", new Vector2(7, 4.8f), houseB);

        // Trees
        TreeObj("Árbol 1", new Vector2(-9, -4.2f));
        TreeObj("Árbol 2", new Vector2(-5, -4.2f));
        TreeObj("Árbol 3", new Vector2(0, -4.2f));
        TreeObj("Árbol 4", new Vector2(5, -4.2f));
        TreeObj("Árbol 5", new Vector2(9, -4.2f));

        Bench("Banca izquierda", new Vector2(-3.5f, -2.5f));
        Bench("Banca derecha", new Vector2(3.5f, -2.5f));

        Flag(new Vector2(0, 3.1f));
        AddBogotaDecor();

        // Road closures
        RoadBarrier(
            "Obras viales - tramo central",
            new Vector2(-.5f, -1.5f),
            2.2f
        );

        RoadBarrier(
            "Obras viales - tramo oriental",
            new Vector2(5.2f, -1.5f),
            2.2f
        );

        CreateSingleRouteObstacles();
        CreateRoadWorkDetails();
        CreateAccessGate();

        // Player
        var p = SpriteObj(
            "Player",
            player,
            new Vector2(-8, -1.5f),
            new Vector2(.50f, .50f),
            5
        );

        p.tag = "Player";

        var rb = p.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0;
        rb.freezeRotation = true;

        p.AddComponent<CircleCollider2D>();
        p.AddComponent<PlayerController>();

        playerController = p.GetComponent<PlayerController>();
        playerController.CanMove = false;

        // Memories
        Vector2[] pos =
        {
            new Vector2(-4, -1.5f),
            new Vector2(3, -1.5f),
            new Vector2(8, -1.5f)
        };

        for (int i = 0; i < 3; i++)
        {
            var m = SpriteObj(
                "Cultural memory " + i,
                memory,
                pos[i],
                Vector2.one * .6f,
                4
            );

            m.AddComponent<CircleCollider2D>().isTrigger = true;
            m.AddComponent<Collectible>();
        }

        // Historical clues
        CreateHistoricalClues();

        // Interaction points
        LandmarkObj("Casa cultural", new Vector2(-7, 1.4f), 0);
        LandmarkObj("Museo del Oro", new Vector2(0, 1.4f), 1);
        LandmarkObj("Plaza de Bolívar", new Vector2(7, 1.4f), 2);
    }

    // HOUSES

    void House(string n, Vector2 p, Sprite s)
    {
        var h = SpriteObj(n, s, p, new Vector2(1.5f, 1.5f), 1);

        var c = h.AddComponent<BoxCollider2D>();
        c.size = new Vector2(1.1f, .65f);
        c.offset = new Vector2(0, -.25f);
    }

    // TREES

    void TreeObj(string n, Vector2 p)
    {
        var t = SpriteObj(n, tree, p, new Vector2(.9f, .9f), 3);

        var c = t.AddComponent<BoxCollider2D>();
        c.size = new Vector2(.7f, .45f);
        c.offset = new Vector2(0, -.3f);
    }

    // BENCHES

    void Bench(string n, Vector2 p)
    {
        var seat = SpriteObj(
            n + " asiento", whiteSprite, p,
            new Vector2(1.1f, .16f), 2
        );

        seat.GetComponent<SpriteRenderer>().color =
            new Color(.45f, .23f, .10f);

        var back = SpriteObj(
            n + " respaldo", whiteSprite,
            p + new Vector2(0, .18f),
            new Vector2(1.1f, .12f), 2
        );

        back.GetComponent<SpriteRenderer>().color =
            new Color(.55f, .31f, .14f);

        for (int i = -1; i <= 1; i += 2)
        {
            var leg = SpriteObj(
                n + " pata", whiteSprite,
                p + new Vector2(i * .38f, -.15f),
                new Vector2(.10f, .30f), 2
            );

            leg.GetComponent<SpriteRenderer>().color =
                new Color(.25f, .22f, .18f);
        }
    }

    // COLOMBIAN FLAG

    void Flag(Vector2 p)
    {
        var pole = SpriteObj(
            "Asta de la bandera", whiteSprite,
            p, new Vector2(.09f, 2.3f), 3
        );

        pole.GetComponent<SpriteRenderer>().color =
            new Color(.75f, .72f, .65f);

        Color[] colors =
        {
            new Color(1f, .82f, .05f),
            new Color(.02f, .20f, .65f),
            new Color(.78f, .04f, .08f)
        };

        for (int i = 0; i < 3; i++)
        {
            var stripe = SpriteObj(
                "Bandera Colombia " + i,
                whiteSprite,
                p + new Vector2(.48f, .85f - i * .19f),
                new Vector2(.85f, .20f),
                4
            );

            stripe.GetComponent<SpriteRenderer>().color = colors[i];
        }
    }

    // DECORATION

    GameObject ColoredBlock(
        string n, Vector2 p, Vector2 scale,
        Color color, int order)
    {
        var g = SpriteObj(n, whiteSprite, p, scale, order);
        g.GetComponent<SpriteRenderer>().color = color;
        return g;
    }

    void Lamp(string n, Vector2 p)
    {
        ColoredBlock(
            n + " poste", p,
            new Vector2(.10f, 1.35f),
            new Color(.22f, .24f, .25f), 2
        );

        ColoredBlock(
            n + " base", p + new Vector2(0, -.62f),
            new Vector2(.38f, .14f),
            new Color(.25f, .26f, .27f), 2
        );

        ColoredBlock(
            n + " lámpara", p + new Vector2(0, .70f),
            new Vector2(.48f, .20f),
            new Color(1f, .85f, .35f), 4
        );
    }

    void Bin(string n, Vector2 p)
    {
        ColoredBlock(
            n + " cuerpo", p,
            new Vector2(.48f, .58f),
            new Color(.08f, .40f, .48f), 3
        );

        ColoredBlock(
            n + " tapa", p + new Vector2(0, .31f),
            new Vector2(.55f, .12f),
            new Color(.10f, .25f, .30f), 4
        );
    }

    void Sign(Vector2 p)
    {
        ColoredBlock(
            "Señal poste", p,
            new Vector2(.10f, 1.1f),
            new Color(.28f, .25f, .20f), 2
        );

        ColoredBlock(
            "Señal Bogotá",
            p + new Vector2(.35f, .38f),
            new Vector2(1.25f, .48f),
            new Color(.10f, .32f, .42f), 4
        );

        var labelObject = new GameObject("Texto señal Bogotá");
        labelObject.transform.position = p + new Vector2(.35f, .38f);

        var label = labelObject.AddComponent<TextMesh>();
        label.text = "BOGOTÁ";
        label.fontSize = 48;
        label.characterSize = .10f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;

        labelObject.GetComponent<MeshRenderer>().sortingOrder = 6;
    }

    void FlowerPlanter(string n, Vector2 p)
    {
        ColoredBlock(
            n + " matera", p,
            new Vector2(.85f, .28f),
            new Color(.55f, .27f, .13f), 3
        );

        Color[] flowers =
        {
            new Color(.90f, .25f, .35f),
            new Color(1f, .75f, .15f),
            new Color(.95f, .90f, .75f)
        };

        for (int i = 0; i < 3; i++)
        {
            ColoredBlock(
                n + " flor " + i,
                p + new Vector2((i - 1) * .25f, .25f),
                new Vector2(.16f, .20f),
                flowers[i], 4
            );
        }
    }

    void AddBogotaDecor()
    {
        Lamp("Farol izquierdo", new Vector2(-5.5f, .1f));
        Lamp("Farol derecho", new Vector2(5.5f, .1f));

        Bin("Caneca izquierda", new Vector2(-2.3f, -3.7f));
        Bin("Caneca derecha", new Vector2(2.3f, -3.7f));

        Sign(new Vector2(-9.2f, 1.3f));

        FlowerPlanter("Matera izquierda", new Vector2(-7.8f, -2.5f));
        FlowerPlanter("Matera derecha", new Vector2(7.8f, -2.5f));
    }

    // LANDMARKS

    void LandmarkObj(string n, Vector2 p, int i)
    {
        var g = new GameObject(n + " interaction");
        g.transform.position = p;

        var trigger = g.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 1.15f;

        var l = g.AddComponent<Landmark>();
        l.questionIndex = i;
        l.displayName = n;

        var marker = SpriteObj(
            "Marcador " + n,
            markerSprite,
            p + new Vector2(0, 1.05f),
            new Vector2(.55f, .55f),
            8
        );

        markerRenderers[i] = marker.GetComponent<SpriteRenderer>();

        var labelObject = new GameObject("Signo de pregunta");
        labelObject.transform.SetParent(marker.transform);
        labelObject.transform.localPosition = new Vector3(0, 0, -.1f);

        var label = labelObject.AddComponent<TextMesh>();
        label.text = "?";
        label.fontSize = 64;
        label.characterSize = .16f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = new Color(.12f, .15f, .18f);

        labelObject.GetComponent<MeshRenderer>().sortingOrder = 9;
        markerLabels[i] = label;
    }

    // INTERACTION PROMPT

    public void SetInteractionPrompt(string place, bool visible)
    {
        if (!prompt) return;

        prompt.gameObject.SetActive(visible);

        if (promptBackground)
            promptBackground.SetActive(visible);

        if (visible)
        {
            prompt.text = place.ToUpper() +
                "\nPulsa E / ESPACIO para interactuar";
        }
    }

    // USER INTERFACE

    void BuildUI()
    {
        if (EventSystem.current == null)
        {
            var eventObject = new GameObject("EventSystem");
            eventObject.AddComponent<EventSystem>();
            eventObject.AddComponent<StandaloneInputModule>();
        }

        var go = new GameObject("Game UI");

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        go.AddComponent<GraphicRaycaster>();

        PanelUI(
            go.transform, "Fondo del título",
            new Vector2(0, 1), new Vector2(1, 1),
            new Vector2(0, -78), Vector2.zero,
            new Color(.035f, .09f, .14f, .92f)
        );

        hud = TextUI(
            go.transform, "BOGOTÁ EXPLORA CONMIGO",
            36,
            new Vector2(0, 1), new Vector2(.82f, 1),
            new Vector2(0, -58), new Vector2(0, -5),
            TextAnchor.MiddleCenter
        );

        PanelUI(
            go.transform, "Fondo del objetivo",
            new Vector2(.02f, 1), new Vector2(.98f, 1),
            new Vector2(0, -111), new Vector2(0, -55),
            new Color(.035f, .09f, .14f, .88f)
        );

        objective = TextUI(
            go.transform, "Objetivo",
            30,
            new Vector2(.02f, 1), new Vector2(.98f, 1),
            new Vector2(0, -105), new Vector2(0, -58),
            TextAnchor.MiddleCenter
        );

        PanelUI(
            go.transform, "Fondo de mensajes",
            new Vector2(.05f, 0), new Vector2(.95f, 0),
            new Vector2(0, 7), new Vector2(0, 75),
            new Color(.035f, .09f, .14f, .90f)
        );

        msg = TextUI(
            go.transform, "",
            30,
            new Vector2(.05f, 0), new Vector2(.95f, 0),
            new Vector2(0, 12), new Vector2(0, 70),
            TextAnchor.MiddleCenter
        );

        promptBackground = PanelUI(
            go.transform, "Fondo de indicaciones",
            new Vector2(.15f, .08f), new Vector2(.85f, .20f),
            new Vector2(-10, -8), new Vector2(10, 8),
            new Color(.035f, .09f, .14f, .94f)
        );

        prompt = TextUI(
            go.transform, "",
            32,
            new Vector2(.15f, .08f), new Vector2(.85f, .20f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        prompt.color = new Color(1f, .91f, .45f);
        prompt.gameObject.SetActive(false);
        promptBackground.SetActive(false);

        // Question panel
        panel = new GameObject("Question panel");
        panel.transform.SetParent(go.transform, false);

        panel.AddComponent<Image>().color =
            new Color(.07f, .14f, .2f, .98f);

        var pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = new Vector2(.16f, .15f);
        pr.anchorMax = new Vector2(.84f, .85f);
        pr.offsetMin = Vector2.zero;
        pr.offsetMax = Vector2.zero;

        question = TextUI(
            panel.transform, "Pregunta",
            36,
            new Vector2(.06f, .85f), new Vector2(.94f, .98f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        for (int i = 0; i < 3; i++)
        {
            int ix = i;

            var b = new GameObject("Answer " + i);
            b.transform.SetParent(panel.transform, false);
            answerObjects[i] = b;

            var image = b.AddComponent<Image>();
            image.color = new Color(.2f, .43f, .55f);

            var br = b.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(.1f, .42f + i * .14f);
            br.anchorMax = new Vector2(.9f, .54f + i * .14f);
            br.offsetMin = Vector2.zero;
            br.offsetMax = Vector2.zero;

            choices[i] = TextUI(
                b.transform, "Opción",
                32,
                Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero,
                TextAnchor.MiddleCenter
            );

            var button = b.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => Answer(ix));
        }

        feedback = TextUI(
            panel.transform, "",
            30,
            new Vector2(.07f, .19f), new Vector2(.93f, .38f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        // Continue / retry button
        actionObject = new GameObject("Action button");
        actionObject.transform.SetParent(panel.transform, false);

        var actionImage = actionObject.AddComponent<Image>();
        actionImage.color = new Color(.12f, .55f, .35f);

        var actionRect = actionObject.GetComponent<RectTransform>();
        actionRect.anchorMin = new Vector2(.3f, .04f);
        actionRect.anchorMax = new Vector2(.7f, .16f);
        actionRect.offsetMin = Vector2.zero;
        actionRect.offsetMax = Vector2.zero;

        actionText = TextUI(
            actionObject.transform, "Continuar",
            30,
            Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        actionButton = actionObject.AddComponent<Button>();
        actionButton.targetGraphic = actionImage;
        actionButton.onClick.AddListener(ActionPressed);

        feedback.gameObject.SetActive(false);
        actionObject.SetActive(false);
        panel.SetActive(false);

        BuildAudioControls(go.transform);
        BuildControlsGuide(go.transform);
        BuildMainMenu(go.transform);
        BuildPauseMenu(go.transform);
        BuildEndGamePanel(go.transform);
    }

    // PAUSE MENU

    void BuildPauseMenu(Transform parent)
    {
        // Small pause button in the top bar.
        pauseButtonObject = new GameObject("Pause button");
        pauseButtonObject.transform.SetParent(parent, false);

        Image pauseButtonImage = pauseButtonObject.AddComponent<Image>();
        pauseButtonImage.color = new Color(.10f, .30f, .40f, .98f);

        RectTransform pauseButtonRect =
            pauseButtonObject.GetComponent<RectTransform>();

        pauseButtonRect.anchorMin = new Vector2(.55f, .80f);
        pauseButtonRect.anchorMax = new Vector2(.68f, .88f);
        pauseButtonRect.offsetMin = Vector2.zero;
        pauseButtonRect.offsetMax = Vector2.zero;

        TextUI(
            pauseButtonObject.transform, "PAUSAR",
            22,
            Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        Button pauseButton = pauseButtonObject.AddComponent<Button>();
        pauseButton.targetGraphic = pauseButtonImage;
        pauseButton.onClick.AddListener(PauseGame);
        pauseButtonObject.SetActive(false);

        // Full-screen overlay shown while the game is paused.
        pausePanel = new GameObject("Pause menu");
        pausePanel.transform.SetParent(parent, false);

        Image pauseBackground = pausePanel.AddComponent<Image>();
        pauseBackground.color = new Color(.015f, .045f, .07f, .94f);
        pauseBackground.raycastTarget = true;

        RectTransform pauseRect = pausePanel.GetComponent<RectTransform>();
        pauseRect.anchorMin = Vector2.zero;
        pauseRect.anchorMax = Vector2.one;
        pauseRect.offsetMin = Vector2.zero;
        pauseRect.offsetMax = Vector2.zero;

        TextUI(
            pausePanel.transform, "JUEGO EN PAUSA",
            52,
            new Vector2(.15f, .65f), new Vector2(.85f, .82f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        TextUI(
            pausePanel.transform,
            "Tu progreso se conserva mientras estás en pausa.",
            27,
            new Vector2(.15f, .55f), new Vector2(.85f, .65f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        CreatePauseMenuButton(
            pausePanel.transform, "CONTINUAR",
            new Vector2(.34f, .39f), new Vector2(.66f, .49f),
            ResumeGame
        );

        CreatePauseMenuButton(
            pausePanel.transform, "REINICIAR PARTIDA",
            new Vector2(.34f, .25f), new Vector2(.66f, .35f),
            RestartGame
        );

        TextUI(
            pausePanel.transform, "También puedes pulsar P para continuar.",
            22,
            new Vector2(.15f, .12f), new Vector2(.85f, .20f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        pausePanel.SetActive(false);
    }

    void CreatePauseMenuButton(
        Transform parent, string label,
        Vector2 anchorMin, Vector2 anchorMax,
        UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject(label);
        buttonObject.transform.SetParent(parent, false);

        Image buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(.12f, .55f, .35f, 1f);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = anchorMin;
        buttonRect.anchorMax = anchorMax;
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        TextUI(
            buttonObject.transform, label,
            27,
            Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(action);
    }

    void PlayUISound(AudioClip clip)
    {
        if (uiAudioOut && clip)
            uiAudioOut.PlayOneShot(clip);
    }

    void PauseGame()
    {
        if (!gameStarted || gameOver || isPaused || pausePanel == null)
            return;

        PlayUISound(pauseSound);
        isPaused = true;
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
        AudioListener.pause = true;

        if (audioPanel)
            audioPanel.SetActive(false);

        if (controlsPanel)
            controlsPanel.SetActive(false);
    }

    void ResumeGame()
    {
        if (!isPaused)
            return;

        isPaused = false;
        if (pausePanel)
            pausePanel.SetActive(false);

        AudioListener.pause = false;
        Time.timeScale = 1f;
        PlayUISound(pauseSound);
    }

    void RestartGame()
    {
        if (isRestarting)
            return;

        isRestarting = true;
        AudioListener.pause = false;
        Time.timeScale = 1f;
        PlayUISound(restartSound);
        StartCoroutine(RestartAfterSound());
    }

    IEnumerator RestartAfterSound()
    {
        // Realtime wait also works if the game was paused.
        yield return new WaitForSecondsRealtime(.55f);
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }

    // VICTORY AND DEFEAT SCREENS

    void BuildEndGamePanel(Transform parent)
    {
        endGamePanel = new GameObject("Victory and defeat screen");
        endGamePanel.transform.SetParent(parent, false);

        Image background = endGamePanel.AddComponent<Image>();
        background.color = new Color(.015f, .045f, .07f, .97f);
        background.raycastTarget = true;

        RectTransform rect = endGamePanel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextUI(
            endGamePanel.transform,
            "RESULTADO DE LA PARTIDA",
            48,
            new Vector2(.10f, .72f), new Vector2(.90f, .88f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        TextUI(
            endGamePanel.transform,
            "Aquí aparecerá el resultado de tu aventura.",
            28,
            new Vector2(.15f, .48f), new Vector2(.85f, .70f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        GameObject menuButtonObject = new GameObject("Return to main menu button");
        menuButtonObject.transform.SetParent(endGamePanel.transform, false);

        Image buttonImage = menuButtonObject.AddComponent<Image>();
        buttonImage.color = new Color(.12f, .55f, .35f, 1f);
        buttonImage.raycastTarget = true;

        RectTransform buttonRect = menuButtonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(.34f, .22f);
        buttonRect.anchorMax = new Vector2(.66f, .34f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        TextUI(
            menuButtonObject.transform,
            "VOLVER AL MENÚ",
            28,
            Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        Button menuButton = menuButtonObject.AddComponent<Button>();
        menuButton.targetGraphic = buttonImage;
        menuButton.onClick.AddListener(RestartGame);

        endGamePanel.SetActive(false);
    }

    void ShowEndGameScreen(bool victory)
    {
        if (gameOver && endGamePanel != null && endGamePanel.activeSelf)
            return;

        gameOver = true;
        isPaused = false;
        PlayUISound(victory ? victorySound : defeatSound);

        if (playerController != null)
            playerController.CanMove = false;

        if (pauseButtonObject)
            pauseButtonObject.SetActive(false);

        if (pausePanel)
            pausePanel.SetActive(false);

        if (panel)
            panel.SetActive(false);

        if (audioPanel)
            audioPanel.SetActive(false);

        if (controlsPanel)
            controlsPanel.SetActive(false);

        if (prompt)
            prompt.gameObject.SetActive(false);

        if (promptBackground)
            promptBackground.SetActive(false);

        if (endGamePanel)
        {
            Text[] texts = endGamePanel.GetComponentsInChildren<Text>(true);

            if (texts.Length >= 2)
            {
                texts[0].text = victory
                    ? "¡FELICITACIONES!"
                    : "¡FIN DE LA PARTIDA!";

                texts[1].text = victory
                    ? "Completaste los tres retos culturales y encontraste los tres recuerdos.\\n\\n¡Has descubierto parte de la historia de Bogotá!"
                    : "Te quedaste sin oportunidades.\\n\\nPuedes volver al menú e intentar nuevamente los retos culturales.";

                texts[1].color = victory
                    ? new Color(.55f, 1f, .65f)
                    : new Color(1f, .68f, .55f);
            }

            endGamePanel.SetActive(true);
        }

        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    // MAIN MENU

    void BuildMainMenu(Transform parent)
    {
        mainMenuPanel = new GameObject("Main Menu");
        mainMenuPanel.transform.SetParent(parent, false);

        Image background = mainMenuPanel.AddComponent<Image>();
        background.color = new Color(.025f, .07f, .11f, .96f);
        background.raycastTarget = true;

        RectTransform backgroundRect =
            mainMenuPanel.GetComponent<RectTransform>();

        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        TextUI(
            mainMenuPanel.transform, "BOGOTÁ EXPLORA CONMIGO",
            54,
            new Vector2(.08f, .72f), new Vector2(.92f, .91f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        TextUI(
            mainMenuPanel.transform,
            "Descubre la historia y los tesoros culturales de nuestra ciudad.",
            29,
            new Vector2(.12f, .59f), new Vector2(.88f, .72f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        TextUI(
            mainMenuPanel.transform,
            "TU MISIÓN\nEncuentra las 3 pistas históricas, recoge los 3 recuerdos "
            + "y completa los 3 retos.\n\n"
            + "CONTROLES\nWASD o flechas: moverte\n"
            + "E o ESPACIO: interactuar y usar la plataforma\n"
            + "J: abrir el álbum de recuerdos",
            25,
            new Vector2(.20f, .27f), new Vector2(.80f, .57f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        GameObject startButtonObject =
            new GameObject("Start Game Button");

        startButtonObject.transform.SetParent(mainMenuPanel.transform, false);

        Image buttonImage = startButtonObject.AddComponent<Image>();
        buttonImage.color = new Color(.12f, .55f, .35f, 1f);
        buttonImage.raycastTarget = true;

        RectTransform buttonRect =
            startButtonObject.GetComponent<RectTransform>();

        buttonRect.anchorMin = new Vector2(.34f, .10f);
        buttonRect.anchorMax = new Vector2(.66f, .22f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        TextUI(
            startButtonObject.transform, "INICIAR JUEGO",
            32,
            Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        Button startButton = startButtonObject.AddComponent<Button>();
        startButton.targetGraphic = buttonImage;
        startButton.onClick.AddListener(StartGame);
    }

    void StartGame()
    {
        if (gameStarted)
            return;

        gameStarted = true;
        if (pauseButtonObject)
            pauseButtonObject.SetActive(true);
        isPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (playerController != null)
            playerController.CanMove = true;

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        Message("¡Bienvenido! Busca las pistas históricas y explora la plaza.");

        if (musicOut != null && plazaMusic != null && !musicOut.isPlaying)
            musicOut.Play();
    }

    // AUDIO CONTROLS

    void BuildAudioControls(Transform parent)
    {
        var buttonObject = new GameObject("Audio settings button");
        buttonObject.transform.SetParent(parent, false);

        var buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(.10f, .30f, .40f, .98f);

        var buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(.84f, .80f);
        buttonRect.anchorMax = new Vector2(.98f, .88f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        TextUI(
            buttonObject.transform, "SONIDO",
            22,
            Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        var toggleButton = buttonObject.AddComponent<Button>();
        toggleButton.targetGraphic = buttonImage;
        toggleButton.onClick.AddListener(ToggleAudioPanel);

        audioPanel = PanelUI(
            parent, "Audio settings panel",
            new Vector2(.69f, .57f), new Vector2(.98f, .89f),
            Vector2.zero, Vector2.zero,
            new Color(.035f, .09f, .14f, .97f)
        );

        TextUI(
            audioPanel.transform, "AJUSTES DE SONIDO",
            25,
            new Vector2(.04f, .76f), new Vector2(.96f, .98f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        TextUI(
            audioPanel.transform, "Música",
            21,
            new Vector2(.06f, .52f), new Vector2(.42f, .72f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleLeft
        );

        musicSlider = CreateVolumeSlider(
            audioPanel.transform,
            new Vector2(.43f, .57f),
            new Vector2(.94f, .68f),
            musicOut ? musicOut.volume : .12f
        );

        musicSlider.onValueChanged.AddListener(SetMusicVolume);

        TextUI(
            audioPanel.transform, "Efectos",
            21,
            new Vector2(.06f, .22f), new Vector2(.42f, .43f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleLeft
        );

        effectsSlider = CreateVolumeSlider(
            audioPanel.transform,
            new Vector2(.43f, .27f),
            new Vector2(.94f, .38f),
            audioOut ? audioOut.volume : 1f
        );

        effectsSlider.onValueChanged.AddListener(SetEffectsVolume);

        TextUI(
            audioPanel.transform, "Ajusta el volumen a tu gusto",
            16,
            new Vector2(.04f, .02f), new Vector2(.96f, .19f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        audioPanel.SetActive(false);
    }

    Slider CreateVolumeSlider(
        Transform parent, Vector2 anchorMin,
        Vector2 anchorMax, float initialValue)
    {
        var sliderObject = new GameObject("Volume slider");
        sliderObject.transform.SetParent(parent, false);

        var sliderRect = sliderObject.AddComponent<RectTransform>();
        sliderRect.anchorMin = anchorMin;
        sliderRect.anchorMax = anchorMax;
        sliderRect.offsetMin = Vector2.zero;
        sliderRect.offsetMax = Vector2.zero;

        var background = sliderObject.AddComponent<Image>();
        background.color = new Color(.32f, .39f, .45f, 1f);
        background.raycastTarget = true;

        var slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;
        slider.value = Mathf.Clamp01(initialValue);
        slider.targetGraphic = background;

        var fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObject.transform, false);

        var fillAreaRect = fillArea.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(5f, 5f);
        fillAreaRect.offsetMax = new Vector2(-5f, -5f);

        var fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);

        var fillRect = fill.AddComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        var fillImage = fill.AddComponent<Image>();
        fillImage.color = new Color(.20f, .82f, .53f, 1f);
        fillImage.raycastTarget = false;

        slider.fillRect = fillRect;

        var handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderObject.transform, false);

        var handleAreaRect = handleArea.AddComponent<RectTransform>();
        handleAreaRect.anchorMin = Vector2.zero;
        handleAreaRect.anchorMax = Vector2.one;
        handleAreaRect.offsetMin = new Vector2(5f, 0f);
        handleAreaRect.offsetMax = new Vector2(-5f, 0f);

        var handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);

        var handleRect = handle.AddComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(24f, 24f);
        handleRect.anchorMin = new Vector2(0f, .5f);
        handleRect.anchorMax = new Vector2(0f, .5f);
        handleRect.anchoredPosition = Vector2.zero;

        var handleImage = handle.AddComponent<Image>();
        handleImage.color = Color.white;
        handleImage.raycastTarget = true;

        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;

        return slider;
    }

    void ToggleAudioPanel()
    {
        if (!audioPanel)
            return;

        bool show = !audioPanel.activeSelf;
        audioPanel.SetActive(show);

        if (show && controlsPanel)
            controlsPanel.SetActive(false);
    }

    void SetMusicVolume(float value)
    {
        if (musicOut)
            musicOut.volume = value;
    }

    void SetEffectsVolume(float value)
    {
        if (audioOut)
            audioOut.volume = value;
        if (uiAudioOut)
            uiAudioOut.volume = value;
    }

    // CONTROLS GUIDE

    void BuildControlsGuide(Transform parent)
    {
        var buttonObject = new GameObject("Controls guide button");
        buttonObject.transform.SetParent(parent, false);

        var buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(.10f, .30f, .40f, .98f);

        var buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(.70f, .80f);
        buttonRect.anchorMax = new Vector2(.82f, .88f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        TextUI(
            buttonObject.transform, "AYUDA",
            22,
            Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        var toggleButton = buttonObject.AddComponent<Button>();
        toggleButton.targetGraphic = buttonImage;
        toggleButton.onClick.AddListener(ToggleControlsPanel);

        controlsPanel = PanelUI(
            parent, "Controls guide panel",
            new Vector2(.62f, .25f), new Vector2(.98f, .89f),
            Vector2.zero, Vector2.zero,
            new Color(.035f, .09f, .14f, .98f)
        );

        TextUI(
            controlsPanel.transform, "GUÍA DE CONTROLES",
            29,
            new Vector2(.05f, .82f), new Vector2(.95f, .98f),
            Vector2.zero, Vector2.zero,
            TextAnchor.MiddleCenter
        );

        TextUI(
            controlsPanel.transform,
            "MOVERSE\nWASD o flechas del teclado\n\n"
            + "INTERACTUAR\nE o ESPACIO\n\n"
            + "RESPONDER\nHaz clic en una de las opciones\n\n"
            + "ÁLBUM DE RECUERDOS\nJ para abrirlo y ESC para cerrarlo\n\n"
            + "PAUSA\nPulsa PAUSAR o la tecla P\n\n"
            + "SONIDO\nPulsa SONIDO para ajustar música y efectos",
            23,
            new Vector2(.08f, .08f), new Vector2(.92f, .82f),
            new Vector2(4f, 0f), new Vector2(-4f, 0f),
            TextAnchor.MiddleLeft
        );

        controlsPanel.SetActive(false);
    }

    void ToggleControlsPanel()
    {
        if (!controlsPanel)
            return;

        bool show = !controlsPanel.activeSelf;
        controlsPanel.SetActive(show);

        if (show && audioPanel)
            audioPanel.SetActive(false);
    }

    // UI HELPERS

    GameObject PanelUI(
        Transform parent, string panelName,
        Vector2 amin, Vector2 amax,
        Vector2 omin, Vector2 omax,
        Color color)
    {
        var panelObject = new GameObject(panelName);
        panelObject.transform.SetParent(parent, false);

        var image = panelObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        var rect = panelObject.GetComponent<RectTransform>();
        rect.anchorMin = amin;
        rect.anchorMax = amax;
        rect.offsetMin = omin;
        rect.offsetMax = omax;

        return panelObject;
    }

    Text TextUI(
        Transform parent, string value, int size,
        Vector2 amin, Vector2 amax,
        Vector2 omin, Vector2 omax,
        TextAnchor align)
    {
        var g = new GameObject("Text");
        g.transform.SetParent(parent, false);

        var t = g.AddComponent<Text>();
        t.text = value;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = align;

        var shadow = g.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -2f);

        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;

        var r = g.GetComponent<RectTransform>();
        r.anchorMin = amin;
        r.anchorMax = amax;
        r.offsetMin = omin;
        r.offsetMax = omax;

        return t;
    }

    // QUESTIONS AND ANSWERS

    public void Message(string s)
    {
        if (msg)
            msg.text = s;
    }

    public void Collect()
    {
        found++;

        if (audioOut && sound)
            audioOut.PlayOneShot(sound);

        UpdateHUD();
        Message("¡Recuerdo cultural encontrado!");
    }

    public void Question(int i, string place)
    {
        if (i < 0 || i >= cluesFound.Length || i >= done.Length)
            return;

        // The player must find the clue before answering.
        if (!cluesFound[i])
        {
            Message("Todavía necesitas encontrar esta pista: " + clueNames[i] + ".");
            return;
        }

        // Plaza access requires completing the museum challenge first.
        if (i == 2 && !done[1])
        {
            Message("Acceso restringido. Primero completa el reto del Museo del Oro.");
            return;
        }

        if (done[i])
        {
            Message("Ya completaste el reto de " + place);
            return;
        }

        active = i;
        question.text = qs[i];

        for (int j = 0; j < 3; j++)
        {
            choices[j].text = ans[i][j];
            answerObjects[j].SetActive(true);
        }

        feedback.gameObject.SetActive(false);
        actionObject.SetActive(false);
        panel.SetActive(true);
    }

    void Answer(int a)
    {
        if (active < 0 || gameOver)
            return;

        int i = active;

        for (int j = 0; j < 3; j++)
            answerObjects[j].SetActive(false);

        feedback.gameObject.SetActive(true);
        actionObject.SetActive(true);

        if (a == 0)
        {
            if (audioOut && correctSound)
                audioOut.PlayOneShot(correctSound);

            done[i] = true;

            if (i == 1)
                OpenAccessGate();

            if (DiscoveryAlbum.Instance != null)
            {
                DiscoveryAlbum.Instance.Unlock(i);
                Debug.Log("Álbum desbloqueado: " + i);
            }
            else
            {
                Debug.LogError("No existe una instancia de DiscoveryAlbum.");
            }

            feedback.color = new Color(.45f, 1f, .55f);
            feedback.text = "✓ RESPUESTA CORRECTA\n" + explanations[i];

            actionText.text = "Continuar";
            feedbackMode = 1;

            if (markerLabels[i])
                markerLabels[i].text = "✓";

            if (markerRenderers[i])
                markerRenderers[i].color = new Color(.35f, 1f, .45f);
        }
        else
        {
            if (audioOut && incorrectSound)
                audioOut.PlayOneShot(incorrectSound);

            opportunities = Mathf.Max(0, opportunities - 1);
            UpdateHUD();
            feedback.color = new Color(1f, .55f, .45f);

            if (opportunities <= 0)
            {
                ShowEndGameScreen(false);
                return;
            }
            else
            {
                feedback.text =
                    "✕ RESPUESTA INCORRECTA\n" +
                    "Te quedan " + opportunities + " oportunidades.";
                actionText.text = "Intentar de nuevo";
                feedbackMode = 2;
            }
        }
    }

    void ActionPressed()
    {
        if (feedbackMode == 3)
        {
            RestartGame();
            return;
        }

        if (feedbackMode == 2)
        {
            for (int j = 0; j < 3; j++)
                answerObjects[j].SetActive(true);

            feedback.gameObject.SetActive(false);
            actionObject.SetActive(false);
        }
        else
        {
            panel.SetActive(false);
            active = -1;

            UpdateHUD();

            if (found >= 3 && done[0] && done[1] && done[2])
            {
                ShowEndGameScreen(true);
            }
        }
    }

    // HUD

    void UpdateHUD()
    {
        if (hud)
        {
            hud.text =
                "BOGOTÁ EXPLORA CONMIGO   |   Recuerdos: " + found + "/3" +
                "   |   Oportunidades: " + opportunities + "/" + maxOpportunities;
        }

        if (objective)
        {
            objective.text =
                "Pistas: " + CountClues() + "/3"
                + "   |   Recuerdos: " + found + "/3"
                + "   |   Oportunidades: " + opportunities + "/" + maxOpportunities
                + "   |   Completa los 3 retos culturales.";
        }
    }
}