using UnityEngine;
using UnityEngine.UI;

public class DiscoveryAlbum : MonoBehaviour
{
    public static DiscoveryAlbum Instance;

    bool[] unlocked = new bool[3];
    GameObject panel;
    Text content;
    bool isOpen;

    string[] places =
    {
        "Casa cultural",
        "Museo del Oro",
        "Plaza de Bolivar"
    };

    string[] facts =
    {
        "Las casas culturales son espacios donde se promueven las tradiciones, el arte y la memoria de las comunidades.",
        "El Museo del Oro conserva piezas de orfebreria prehispanica que permiten conocer la historia y las culturas indigenas de Colombia.",
        "La Plaza de Bolivar es uno de los lugares historicos mas importantes de Bogota y esta rodeada de edificios emblematicos."
    };

    void Awake()
    {
        Instance = this;
        BuildAlbum();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.J))
        {
            isOpen = !isOpen;
            panel.SetActive(isOpen);
            Refresh();
        }

        if (isOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            isOpen = false;
            panel.SetActive(false);
        }
    }

    public void Unlock(int index)
    {
        if (index < 0 || index >= unlocked.Length) return;

        unlocked[index] = true;
        Refresh();
    }

    void BuildAlbum()
    {
        GameObject canvasObject = new GameObject("AlbumCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasObject.AddComponent<GraphicRaycaster>();

        panel = new GameObject("AlbumPanel");
        panel.transform.SetParent(canvasObject.transform, false);

        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.12f, 0.10f);
        rect.anchorMax = new Vector2(0.88f, 0.90f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image background = panel.AddComponent<Image>();
        background.color = new Color(0.06f, 0.12f, 0.19f, 0.97f);

        GameObject titleObject = new GameObject("Title");
        titleObject.transform.SetParent(panel.transform, false);

        Text title = titleObject.AddComponent<Text>();
        title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        title.text = "ALBUM DE DESCUBRIMIENTOS";
        title.fontSize = 38;
        title.fontStyle = FontStyle.Bold;
        title.color = Color.white;
        title.alignment = TextAnchor.MiddleCenter;

        RectTransform titleRect = title.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.05f, 0.83f);
        titleRect.anchorMax = new Vector2(0.95f, 0.97f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        GameObject contentObject = new GameObject("Content");
        contentObject.transform.SetParent(panel.transform, false);

        content = contentObject.AddComponent<Text>();
        content.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        content.fontSize = 25;
        content.color = Color.white;
        content.alignment = TextAnchor.UpperLeft;
        content.horizontalOverflow = HorizontalWrapMode.Wrap;
        content.verticalOverflow = VerticalWrapMode.Overflow;

        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0.07f, 0.13f);
        contentRect.anchorMax = new Vector2(0.93f, 0.80f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;

        panel.SetActive(false);
    }

    void Refresh()
    {
        if (content == null) return;

        string result = "";

        for (int i = 0; i < places.Length; i++)
        {
            if (unlocked[i])
            {
                result += "[DESCUBIERTO] " + places[i] + "\n";
                result += facts[i] + "\n\n";
            }
            else
            {
                result += "[BLOQUEADO] " + places[i] + "\n";
                result += "Supera el reto cultural para desbloquear este recuerdo.\n\n";
            }
        }

        result += "\nPresiona J o ESC para cerrar.";
        content.text = result;
    }
}