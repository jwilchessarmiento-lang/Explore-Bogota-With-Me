using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class GameBootstrap : MonoBehaviour
{
    public static GameBootstrap Instance;

    Sprite player, houseA, houseB, tree, memory;
    Sprite groundSprite, grassSprite, plazaSprite, whiteSprite, markerSprite;

    AudioClip sound;
    AudioClip correctSound;
    AudioClip incorrectSound;
    AudioClip plazaMusic;
    AudioSource audioOut;
    AudioSource musicOut;

    Text hud, objective, msg, question, feedback, prompt;
    Text[] choices = new Text[3];
    GameObject[] answerObjects = new GameObject[3];
    GameObject panel, actionObject;
    Button actionButton;
    Text actionText;
    GameObject promptBackground;
    GameObject audioPanel;
    GameObject controlsPanel;
    Slider musicSlider;
    Slider effectsSlider;

    SpriteRenderer[] markerRenderers = new SpriteRenderer[3];
    TextMesh[] markerLabels = new TextMesh[3];

    int found = 0;
    int active = -1;
    int feedbackMode = 0;
    bool[] done = new bool[3];

    // Obstacles and restricted access.
    SpriteRenderer accessGateRenderer;
    BoxCollider2D accessGateCollider;
    bool accessGateOpen = false;

    // Main menu and player control.
    PlayerController playerController;
    GameObject mainMenuPanel;
    bool gameStarted = false;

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

    void Start()
    {
        // CREAR EL ÁLBUM SI TODAVÍA NO EXISTE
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

        // Efectos de sonido: recuerdos y respuestas.
        audioOut = gameObject.AddComponent<AudioSource>();
        audioOut.playOnAwake = false;
        audioOut.volume = 1f;

        // Música ambiental en un AudioSource independiente.
        musicOut = gameObject.AddComponent<AudioSource>();
        musicOut.clip = plazaMusic;
        musicOut.loop = true;
        musicOut.playOnAwake = false;
        musicOut.volume = 0.12f;

        if (plazaMusic != null)
            musicOut.Play();
        else
            Debug.LogWarning("No se encontró Audio/Music/Plaza. Revisa el nombre y la carpeta del MP3.");

        if (!correctSound)
            Debug.LogWarning("No se encontró Audio/Answers/Correct.");
        if (!incorrectSound)
            Debug.LogWarning("No se encontró Audio/Answers/Incorrect.");

        if (!player) Debug.LogError("No se encontró Art/Player");
        if (!houseA) Debug.LogError("No se encontró Art/Building1");
        if (!houseB) Debug.LogError("No se encontró Art/Building2");
        if (!tree) Debug.LogError("No se encontró Art/Tree");
        if (!memory) Debug.LogError("No se encontró Art/Memory");
    }

    // TEXTURAS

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

    // MARCADOR CIRCULAR CON BORDE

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
                {
                    tex.SetPixel(x, y,
                        distance > 25 ? outline : yellow);
                }
                else
                {
                    tex.SetPixel(x, y, Color.clear);
                }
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

    // ROADWORK BARRIERS: the player must find another route around them.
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

    // A locked entrance that opens after completing the Museo del Oro challenge.
    void CreateAccessGate()
    {
        var gate = ColoredBlock(
            "Acceso restringido - Plaza de Bolivar",
            new Vector2(7f, -.05f),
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
                new Vector2(7f + i * .65f, -.05f),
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
        if (accessGateCollider) accessGateCollider.enabled = false;
        if (accessGateRenderer)
            accessGateRenderer.color = new Color(.20f, .65f, .28f);

        Message("¡Acceso desbloqueado! Ya puedes llegar a la Plaza de Bolívar.");
    }

    // ESCENARIO PRINCIPAL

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

        // CASAS CONSERVADAS

        House("Casa colonial 1", new Vector2(-7, 4.8f), houseA);
        House("Casa colonial 2", new Vector2(-2.5f, 4.8f), houseB);
        House("Casa colonial 3", new Vector2(2.5f, 4.8f), houseA);
        House("Casa colonial 4", new Vector2(7, 4.8f), houseB);

        // ÁRBOLES CONSERVADOS

        TreeObj("Árbol 1", new Vector2(-9, -4.2f));
        TreeObj("Árbol 2", new Vector2(-5, -4.2f));
        TreeObj("Árbol 3", new Vector2(0, -4.2f));
        TreeObj("Árbol 4", new Vector2(5, -4.2f));
        TreeObj("Árbol 5", new Vector2(9, -4.2f));

        Bench("Banca izquierda", new Vector2(-3.5f, -2.5f));
        Bench("Banca derecha", new Vector2(3.5f, -2.5f));

        Flag(new Vector2(0, 3.1f));

        // NUEVA DECORACIÓN DE BOGOTÁ

        AddBogotaDecor();

        // CALLES BLOQUEADAS: roadworks force the player to take another route.
        RoadBarrier("Obras viales - tramo central", new Vector2(-.5f, -1.5f), 2.2f);
        RoadBarrier("Obras viales - tramo oriental", new Vector2(5.2f, -1.5f), 2.2f);

        // ACCESO RESTRINGIDO: unlocked after the Museo del Oro challenge.
        CreateAccessGate();

        // PERSONAJE MÁS GRANDE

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

        // RECUERDOS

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

        // PUNTOS DE INTERACCIÓN

        LandmarkObj("Casa cultural", new Vector2(-7, 1.4f), 0);
        LandmarkObj("Museo del Oro", new Vector2(0, 1.4f), 1);
        LandmarkObj("Plaza de Bolívar", new Vector2(7, 1.4f), 2);
    }

    // CASAS

    void House(string n, Vector2 p, Sprite s)
    {
        var h = SpriteObj(
            n, s, p,
            new Vector2(1.5f, 1.5f),
            1
        );

        var c = h.AddComponent<BoxCollider2D>();
        c.size = new Vector2(1.1f, .65f);
        c.offset = new Vector2(0, -.25f);
    }

    // ÁRBOLES

    void TreeObj(string n, Vector2 p)
    {
        var t = SpriteObj(
            n, tree, p,
            new Vector2(.9f, .9f),
            3
        );

        var c = t.AddComponent<BoxCollider2D>();
        c.size = new Vector2(.7f, .45f);
        c.offset = new Vector2(0, -.3f);
    }

    // BANCAS

    void Bench(string n, Vector2 p)
    {
        var seat = SpriteObj(
            n + " asiento",
            whiteSprite,
            p,
            new Vector2(1.1f, .16f),
            2
        );

        seat.GetComponent<SpriteRenderer>().color =
            new Color(.45f, .23f, .10f);

        var back = SpriteObj(
            n + " respaldo",
            whiteSprite,
            p + new Vector2(0, .18f),
            new Vector2(1.1f, .12f),
            2
        );

        back.GetComponent<SpriteRenderer>().color =
            new Color(.55f, .31f, .14f);

        for (int i = -1; i <= 1; i += 2)
        {
            var leg = SpriteObj(
                n + " pata",
                whiteSprite,
                p + new Vector2(i * .38f, -.15f),
                new Vector2(.10f, .30f),
                2
            );

            leg.GetComponent<SpriteRenderer>().color =
                new Color(.25f, .22f, .18f);
        }
    }

    // BANDERA DE COLOMBIA

    void Flag(Vector2 p)
    {
        var pole = SpriteObj(
            "Asta de la bandera",
            whiteSprite,
            p,
            new Vector2(.09f, 2.3f),
            3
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

    // ELEMENTOS DECORATIVOS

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
            n + " poste",
            p,
            new Vector2(.10f, 1.35f),
            new Color(.22f, .24f, .25f),
            2
        );

        ColoredBlock(
            n + " base",
            p + new Vector2(0, -.62f),
            new Vector2(.38f, .14f),
            new Color(.25f, .26f, .27f),
            2
        );

        ColoredBlock(
            n + " lámpara",
            p + new Vector2(0, .70f),
            new Vector2(.48f, .20f),
            new Color(1f, .85f, .35f),
            4
        );
    }

    void Bin(string n, Vector2 p)
    {
        ColoredBlock(
            n + " cuerpo",
            p,
            new Vector2(.48f, .58f),
            new Color(.08f, .40f, .48f),
            3
        );

        ColoredBlock(
            n + " tapa",
            p + new Vector2(0, .31f),
            new Vector2(.55f, .12f),
            new Color(.10f, .25f, .30f),
            4
        );
    }

    void Sign(Vector2 p)
    {
        ColoredBlock(
            "Señal poste",
            p,
            new Vector2(.10f, 1.1f),
            new Color(.28f, .25f, .20f),
            2
        );

        var board = ColoredBlock(
            "Señal Bogotá",
            p + new Vector2(.35f, .38f),
            new Vector2(1.25f, .48f),
            new Color(.10f, .32f, .42f),
            4
        );

        var labelObject = new GameObject("Texto señal Bogotá");
        labelObject.transform.position =
            p + new Vector2(.35f, .38f);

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
            n + " matera",
            p,
            new Vector2(.85f, .28f),
            new Color(.55f, .27f, .13f),
            3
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
                flowers[i],
                4
            );
        }
    }

    void AddBogotaDecor()
    {
        // Faroles de una plaza urbana
        Lamp("Farol izquierdo", new Vector2(-5.5f, .1f));
        Lamp("Farol derecho", new Vector2(5.5f, .1f));

        // Canecas públicas
        Bin("Caneca izquierda", new Vector2(-2.3f, -3.7f));
        Bin("Caneca derecha", new Vector2(2.3f, -3.7f));

        // Señal urbana
        Sign(new Vector2(-9.2f, 1.3f));

        // Materas con flores
        FlowerPlanter("Matera izquierda", new Vector2(-7.8f, -2.5f));
        FlowerPlanter("Matera derecha", new Vector2(7.8f, -2.5f));
    }

    // PUNTOS DE INTERACCIÓN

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
        labelObject.transform.localPosition = new Vector3(0, 0, -0.1f);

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

    // AVISO DE PROXIMIDAD

    public void SetInteractionPrompt(string place, bool visible)
    {
        if (!prompt) return;

        prompt.gameObject.SetActive(visible);
        if (promptBackground) promptBackground.SetActive(visible);

        if (visible)
            prompt.text = place.ToUpper() +
                "\nPulsa E / ESPACIO para interactuar";
    }

    // INTERFAZ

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
            go.transform,
            "Fondo del título",
            new Vector2(0, 1),
            new Vector2(1, 1),
            new Vector2(0, -78),
            new Vector2(0, 0),
            new Color(.035f, .09f, .14f, .92f)
        );

        hud = TextUI(
            go.transform,
            "BOGOTÁ EXPLORA CONMIGO",
            36,
            new Vector2(0, 1),
            new Vector2(.82f, 1),
            new Vector2(0, -58),
            new Vector2(0, -5),
            TextAnchor.MiddleCenter
        );

        PanelUI(
            go.transform,
            "Fondo del objetivo",
            new Vector2(.02f, 1),
            new Vector2(.98f, 1),
            new Vector2(0, -111),
            new Vector2(0, -55),
            new Color(.035f, .09f, .14f, .88f)
        );

        objective = TextUI(
            go.transform,
            "Objetivo",
            30,
            new Vector2(.02f, 1),
            new Vector2(.98f, 1),
            new Vector2(0, -105),
            new Vector2(0, -58),
            TextAnchor.MiddleCenter
        );

        PanelUI(
            go.transform,
            "Fondo de mensajes",
            new Vector2(.05f, 0),
            new Vector2(.95f, 0),
            new Vector2(0, 7),
            new Vector2(0, 75),
            new Color(.035f, .09f, .14f, .90f)
        );

        msg = TextUI(
            go.transform,
            "",
            30,
            new Vector2(.05f, 0),
            new Vector2(.95f, 0),
            new Vector2(0, 12),
            new Vector2(0, 70),
            TextAnchor.MiddleCenter
        );

        promptBackground = PanelUI(
            go.transform,
            "Fondo de indicaciones",
            new Vector2(.15f, .08f),
            new Vector2(.85f, .20f),
            new Vector2(-10, -8),
            new Vector2(10, 8),
            new Color(.035f, .09f, .14f, .94f)
        );

        prompt = TextUI(
            go.transform,
            "",
            32,
            new Vector2(.15f, .08f),
            new Vector2(.85f, .20f),
            Vector2.zero,
            Vector2.zero,
            TextAnchor.MiddleCenter
        );

        prompt.color = new Color(1f, .91f, .45f);
        prompt.gameObject.SetActive(false);
        if (promptBackground) promptBackground.SetActive(false);

        // PANEL DE PREGUNTAS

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
            panel.transform,
            "Pregunta",
            36,
            new Vector2(.06f, .85f),
            new Vector2(.94f, .98f),
            Vector2.zero,
            Vector2.zero,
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
                b.transform,
                "Opción",
                32,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                TextAnchor.MiddleCenter
            );

            var button = b.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => Answer(ix));
        }

        feedback = TextUI(
            panel.transform,
            "",
            30,
            new Vector2(.07f, .19f),
            new Vector2(.93f, .38f),
            Vector2.zero,
            Vector2.zero,
            TextAnchor.MiddleCenter
        );

        // BOTÓN CONTINUAR / INTENTAR DE NUEVO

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
            actionObject.transform,
            "Continuar",
            30,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero,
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
            mainMenuPanel.transform,
            "BOGOTÁ EXPLORA CONMIGO",
            54,
            new Vector2(.08f, .72f),
            new Vector2(.92f, .91f),
            Vector2.zero,
            Vector2.zero,
            TextAnchor.MiddleCenter
        );

        TextUI(
            mainMenuPanel.transform,
            "Descubre la historia y los tesoros culturales de nuestra ciudad.",
            29,
            new Vector2(.12f, .59f),
            new Vector2(.88f, .72f),
            Vector2.zero,
            Vector2.zero,
            TextAnchor.MiddleCenter
        );

        TextUI(
            mainMenuPanel.transform,
            "TU MISIÓN\nRecoge los 3 recuerdos culturales y completa los 3 retos.\n\n"
            + "CONTROLES\nWASD o flechas: moverte\n"
            + "E o ESPACIO: interactuar y usar la plataforma\n"
            + "J: abrir el álbum de recuerdos",
            25,
            new Vector2(.20f, .27f),
            new Vector2(.80f, .57f),
            Vector2.zero,
            Vector2.zero,
            TextAnchor.MiddleCenter
        );

        GameObject startButtonObject =
            new GameObject("Start Game Button");

        startButtonObject.transform.SetParent(
            mainMenuPanel.transform,
            false
        );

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
            startButtonObject.transform,
            "INICIAR JUEGO",
            32,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero,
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

        if (playerController != null)
            playerController.CanMove = true;

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        Message("¡Bienvenido! Explora la plaza y descubre sus tesoros culturales.");

        if (musicOut != null && plazaMusic != null && !musicOut.isPlaying)
            musicOut.Play();
    }

    void BuildAudioControls(Transform parent)
    {
        // Botón visible para abrir y cerrar los ajustes de sonido.
        var buttonObject = new GameObject("Audio settings button");
        buttonObject.transform.SetParent(parent, false);

        var buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(.10f, .30f, .40f, .98f);

        var buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(.84f, .91f);
        buttonRect.anchorMax = new Vector2(.98f, .99f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        var buttonText = TextUI(
            buttonObject.transform,
            "SONIDO",
            22,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero,
            TextAnchor.MiddleCenter
        );

        var toggleButton = buttonObject.AddComponent<Button>();
        toggleButton.targetGraphic = buttonImage;
        toggleButton.onClick.AddListener(ToggleAudioPanel);

        // Panel de ajustes, oculto hasta que el jugador pulse SONIDO.
        audioPanel = PanelUI(
            parent,
            "Audio settings panel",
            new Vector2(.69f, .57f),
            new Vector2(.98f, .89f),
            Vector2.zero,
            Vector2.zero,
            new Color(.035f, .09f, .14f, .97f)
        );

        TextUI(
            audioPanel.transform,
            "AJUSTES DE SONIDO",
            25,
            new Vector2(.04f, .76f),
            new Vector2(.96f, .98f),
            Vector2.zero,
            Vector2.zero,
            TextAnchor.MiddleCenter
        );

        TextUI(
            audioPanel.transform,
            "Música",
            21,
            new Vector2(.06f, .52f),
            new Vector2(.42f, .72f),
            Vector2.zero,
            Vector2.zero,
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
            audioPanel.transform,
            "Efectos",
            21,
            new Vector2(.06f, .22f),
            new Vector2(.42f, .43f),
            Vector2.zero,
            Vector2.zero,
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
            audioPanel.transform,
            "Ajusta el volumen a tu gusto",
            16,
            new Vector2(.04f, .02f),
            new Vector2(.96f, .19f),
            Vector2.zero,
            Vector2.zero,
            TextAnchor.MiddleCenter
        );

        audioPanel.SetActive(false);
    }

    void BuildControlsGuide(Transform parent)
    {
        // Botón de ayuda, ubicado al lado del botón SONIDO.
        var buttonObject = new GameObject("Controls guide button");
        buttonObject.transform.SetParent(parent, false);

        var buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(.10f, .30f, .40f, .98f);

        var buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(.70f, .91f);
        buttonRect.anchorMax = new Vector2(.82f, .99f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        TextUI(
            buttonObject.transform,
            "AYUDA",
            22,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero,
            TextAnchor.MiddleCenter
        );

        var toggleButton = buttonObject.AddComponent<Button>();
        toggleButton.targetGraphic = buttonImage;
        toggleButton.onClick.AddListener(ToggleControlsPanel);

        // Panel de ayuda inicialmente oculto.
        controlsPanel = PanelUI(
            parent,
            "Controls guide panel",
            new Vector2(.62f, .25f),
            new Vector2(.98f, .89f),
            Vector2.zero,
            Vector2.zero,
            new Color(.035f, .09f, .14f, .98f)
        );

        TextUI(
            controlsPanel.transform,
            "GUÍA DE CONTROLES",
            29,
            new Vector2(.05f, .82f),
            new Vector2(.95f, .98f),
            Vector2.zero,
            Vector2.zero,
            TextAnchor.MiddleCenter
        );

        TextUI(
            controlsPanel.transform,
            "MOVERSE\nWASD o flechas del teclado\n\nINTERACTUAR\nE o ESPACIO\n\nRESPONDER\nHaz clic en una de las opciones\n\nÁLBUM DE RECUERDOS\nJ para abrirlo y ESC para cerrarlo\n\nSONIDO\nPulsa SONIDO para ajustar música y efectos",
            23,
            new Vector2(.08f, .08f),
            new Vector2(.92f, .82f),
            new Vector2(4f, 0f),
            new Vector2(-4f, 0f),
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

        // Evita que los paneles de ayuda y sonido se superpongan.
        if (show && audioPanel)
            audioPanel.SetActive(false);
    }

    Slider CreateVolumeSlider(
        Transform parent, Vector2 anchorMin, Vector2 anchorMax, float initialValue)
    {
        var sliderObject = new GameObject("Volume slider");
        sliderObject.transform.SetParent(parent, false);

        var sliderRect = sliderObject.AddComponent<RectTransform>();
        sliderRect.anchorMin = anchorMin;
        sliderRect.anchorMax = anchorMax;
        sliderRect.offsetMin = Vector2.zero;
        sliderRect.offsetMax = Vector2.zero;

        // Pista de fondo visible.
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

        // Área del relleno.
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

        // Área y círculo deslizante visibles.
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

        // Evita que los paneles de ayuda y sonido se superpongan.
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
    }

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

        // Sombra oscura para mejorar el contraste del texto.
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

    // PREGUNTAS Y RESPUESTAS

    public void Message(string s)
    {
        if (msg) msg.text = s;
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
        // The Plaza de Bolivar entrance stays locked until the Museo del Oro challenge is done.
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
        if (active < 0) return;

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

            // DESBLOQUEAR LUGAR EN EL ÁLBUM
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

            feedback.color = new Color(1f, .55f, .45f);
            feedback.text =
                "✕ RESPUESTA INCORRECTA\nPuedes intentarlo otra vez.";

            actionText.text = "Intentar de nuevo";
            feedbackMode = 2;
        }
    }

    void ActionPressed()
    {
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
                Message(
                    "¡Misión cumplida! Descubriste los tesoros culturales de la plaza."
                );
            }
        }
    }

    void UpdateHUD()
    {
        if (hud)
            hud.text =
                "BOGOTÁ EXPLORA CONMIGO   |   Recuerdos: " + found + "/3";

        if (objective)
            objective.text =
                "Objetivo: recoge 3 recuerdos y completa 3 retos culturales. Controles: WASD/Flechas · E/Espacio";
    }
}