#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BuildUncutSmartphone
{
    [MenuItem("Tools/UNCUT/Create Smartphone")]
    public static void Build()
    {
        UncutLab lab = Object.FindFirstObjectByType<UncutLab>();
        if (lab == null) { Debug.LogError("UNCUT: Kriminallabor in Scene2 fehlt."); return; }
        Transform canvas = lab.transform.Find("Labor HUD");
        if (canvas == null) { Debug.LogError("UNCUT: Labor HUD fehlt."); return; }
        if (canvas.Find("Smartphone Vorlage") != null) { Debug.LogError("UNCUT: Smartphone-Vorlage existiert bereits."); return; }

        RectTransform root = Panel(canvas, "Smartphone Vorlage", 90, 95, 440, 570, "#080f14");
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Create UNCUT smartphone");
        Panel(root, "Rahmen Metall", 5, 5, 430, 560, "#53646a");
        Panel(root, "Display", 11, 11, 418, 548, "#10262f");
        Panel(root, "Kamera Ausschnitt", 164, 11, 112, 16, "#080f14");
        Label(root, "Status Uhr", "17:51", 28, 27, 90, 22, 14, "#e5f3ee", true);
        Label(root, "Status Symbole", "LTE   ▰", 325, 27, 86, 22, 13, "#e5f3ee", true);
        Panel(root, "Home Indikator", 163, 541, 114, 4, "#a9c5c0");

        UncutSmartphone phone = root.gameObject.AddComponent<UncutSmartphone>();
        RectTransform locked = Page(root, "Sperrbildschirm");
        phone.lockScreen = locked.gameObject;
        phone.clock = Label(locked, "Uhrzeit", "17:51", 40, 70, 360, 82, 54, "#f2f7f2", true);
        phone.clock.alignment = TextAnchor.MiddleCenter;
        phone.date = Label(locked, "Datum", "", 40, 150, 360, 30, 18, "#b8d5d0", false);
        phone.date.alignment = TextAnchor.MiddleCenter;
        Panel(locked, "Benachrichtigung", 26, 245, 388, 95, "#304a50");
        phone.notification = Label(locked, "Benachrichtigung Text", "", 42, 258, 352, 65, 16, "#edf6f1", true);
        phone.unlockButton = Button(locked, "Entsperren", "ENTSPERREN  ›", 54, 412, 332, 58, "#54817e");

        RectTransform home = Page(root, "Homescreen");
        phone.homeScreen = home.gameObject;
        Label(home, "Homescreen Titel", "DEIN ARBEITSBEREICH", 30, 57, 380, 35, 18, "#cde1d9", true);
        phone.messagesButton = Button(home, "App Nachrichten", "✉\nNACHRICHTEN", 35, 125, 172, 125, "#4f7978");
        phone.callsButton = Button(home, "App Anrufe", "☎\nANRUFE", 232, 125, 172, 125, "#95775c");
        phone.galleryButton = Button(home, "App Galerie", "▣\nGALERIE", 35, 278, 172, 125, "#647486");
        phone.caseButton = Button(home, "App Fallakte", "▤\nFALLAKTE", 232, 278, 172, 125, "#986b61");
        Label(home, "Homescreen Hinweis", "WÄHLE EINE APP", 45, 445, 350, 30, 14, "#a9c5c0", true).alignment = TextAnchor.MiddleCenter;

        RectTransform app = Page(root, "App Ansicht");
        phone.appScreen = app.gameObject;
        phone.appTitle = Label(app, "App Titel", "", 25, 55, 390, 40, 17, "#9cd8d2", true);
        Panel(app, "Trennlinie", 25, 103, 390, 2, "#5a7978");
        phone.appBody = Label(app, "App Inhalt", "", 30, 120, 380, 255, 18, "#edf4ef", false);
        RectTransform picture = Panel(app, "Foto", 30, 215, 380, 150, "#0b151a");
        Object.DestroyImmediate(picture.GetComponent<Image>());
        RawImage image = picture.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        phone.photo = image;
        phone.actionButton = Button(app, "Hinweis pruefen", "PRÜFEN", 30, 390, 380, 50, "#54817e");
        phone.actionLabel = phone.actionButton.GetComponentInChildren<Text>();
        phone.homeButton = Button(app, "Home", "‹  ALLE APPS", 30, 455, 380, 46, "#354f55");

        PolishTemplate(phone);
        root.gameObject.SetActive(false);
        SerializedObject serializedLab = new SerializedObject(lab);
        serializedLab.FindProperty("smartphoneTemplate").objectReferenceValue = phone;
        serializedLab.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(lab.gameObject.scene);
        if (!EditorSceneManager.SaveScene(lab.gameObject.scene))
            Debug.LogError("UNCUT: Scene2 konnte nicht gespeichert werden.");
        else Debug.Log("UNCUT: Smartphone-Hierarchie erstellt und Scene2 gespeichert.");
    }

    [MenuItem("Tools/UNCUT/Polish Smartphone")]
    public static void Polish()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("UNCUT: Smartphone nur außerhalb des Play-Modus überarbeiten.");
            return;
        }
        UncutLab lab = Object.FindFirstObjectByType<UncutLab>();
        Transform canvas = lab != null ? lab.transform.Find("Labor HUD") : null;
        Transform template = canvas != null ? canvas.Find("Smartphone Vorlage") : null;
        UncutSmartphone phone = template != null ? template.GetComponent<UncutSmartphone>() : null;
        if (phone == null) { Debug.LogError("UNCUT: Smartphone-Vorlage fehlt in Scene2."); return; }
        if (phone.bodyCard != null) { Debug.LogWarning("UNCUT: Smartphone-Vorlage ist bereits überarbeitet."); return; }
        Undo.RegisterFullObjectHierarchyUndo(phone.gameObject, "Polish UNCUT smartphone");
        PolishTemplate(phone);
        EditorUtility.SetDirty(phone);
        EditorSceneManager.MarkSceneDirty(lab.gameObject.scene);
        if (!EditorSceneManager.SaveScene(lab.gameObject.scene))
            Debug.LogError("UNCUT: Scene2 konnte nicht gespeichert werden.");
        else Debug.Log("UNCUT: Smartphone-Hierarchie überarbeitet und Scene2 gespeichert.");
    }

    private static void PolishTemplate(UncutSmartphone phone)
    {
        Font sans = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Uncut/Fonts/IBMPlexSans-Regular.ttf");
        Font mono = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Uncut/Fonts/IBMPlexMono-Regular.ttf");
        Sprite rounded = SpriteAsset("rounded");
        if (sans == null || mono == null || rounded == null)
            throw new System.InvalidOperationException("UNCUT: Schrift oder UI-Sprite für das Smartphone fehlt.");

        RectTransform root = phone.GetComponent<RectTransform>();
        Place(root, 90, 95, 350, 570);
        StylePanel(root, rounded, "#071016");
        StylePanel(Move(root, "Rahmen Metall", 5, 5, 340, 560), rounded, "#647B7D");
        StylePanel(Move(root, "Display", 10, 10, 330, 550), rounded, "#10262E");
        StylePanel(Move(root, "Kamera Ausschnitt", 133, 11, 84, 15), rounded, "#071016");
        StylePanel(Move(root, "Home Indikator", 128, 543, 94, 4), rounded, "#A9C9C1");
        Move(root, "Status Uhr", 27, 24, 80, 22);
        Move(root, "Status Symbole", 263, 24, 68, 22);
        root.Find("Status Uhr").GetComponent<Text>().font = mono;
        root.Find("Status Symbole").GetComponent<Text>().text = "5G  ▰";

        foreach (Text text in root.GetComponentsInChildren<Text>(true)) text.font = sans;
        root.Find("Status Uhr").GetComponent<Text>().font = mono;
        root.Find("Status Symbole").GetComponent<Text>().font = mono;
        foreach (GameObject page in new[] { phone.lockScreen, phone.homeScreen, phone.appScreen })
            Place(page.GetComponent<RectTransform>(), 0, 0, 350, 570);

        Place(phone.clock.rectTransform, 20, 72, 310, 80);
        phone.clock.font = mono;
        phone.clock.fontSize = 48;
        Place(phone.date.rectTransform, 20, 153, 310, 30);
        phone.date.fontSize = 15;
        RectTransform notification = Move(phone.lockScreen.transform, "Benachrichtigung", 24, 245, 302, 92);
        StylePanel(notification, rounded, "#234148");
        Icon(notification, "Benachrichtigung Icon", "bell", 14, 17, 26);
        Place(phone.notification.rectTransform, 68, 256, 240, 70);
        phone.notification.fontSize = 14;
        StyleButton(phone.unlockButton, rounded, "#4E807B", 34, 430, 282, 52);
        SetButtonLabel(phone.unlockButton, "ENTSPERREN", 14);
        ButtonIcon(phone.unlockButton, "lock-keyhole-open");

        Text homeTitle = phone.homeScreen.transform.Find("Homescreen Titel").GetComponent<Text>();
        Place(homeTitle.rectTransform, 27, 61, 296, 28);
        homeTitle.text = "DEIN SMARTPHONE";
        homeTitle.fontSize = 15;
        RectTransform widget = RoundedPanel(phone.homeScreen.transform, "Fall Widget", 24, 103, 302, 78, rounded, "#1B3940");
        Label(widget, "Widget Kennung", "ERMITTLUNG  /  01", 15, 11, 270, 22, 12, "#9EC6BC", true).font = mono;
        Label(widget, "Widget Titel", "Nachrichten & Anrufe", 15, 36, 270, 30, 16, "#ECF3ED", true).font = sans;
        AppButton(phone.messagesButton, "NACHRICHTEN", "message-circle", "#356968", 30, 204, rounded, sans);
        AppButton(phone.callsButton, "ANRUFE", "phone-call", "#795847", 190, 204, rounded, sans);
        AppButton(phone.galleryButton, "GALERIE", "images", "#455F73", 30, 332, rounded, sans);
        AppButton(phone.caseButton, "FALLAKTE", "folder-search", "#79544F", 190, 332, rounded, sans);
        phone.messageBadge = Badge(phone.messagesButton.transform, rounded, sans);
        phone.callsBadge = Badge(phone.callsButton.transform, rounded, sans);
        Text homeHint = phone.homeScreen.transform.Find("Homescreen Hinweis").GetComponent<Text>();
        Place(homeHint.rectTransform, 25, 478, 300, 30);
        homeHint.text = "WÄHLE EINE APP";
        homeHint.font = mono;
        homeHint.fontSize = 12;

        Place(phone.appTitle.rectTransform, 22, 60, 306, 36);
        phone.appTitle.fontSize = 17;
        Move(phone.appScreen.transform, "Trennlinie", 22, 102, 306, 2);
        RectTransform body = RoundedPanel(phone.appScreen.transform, "App Inhalt Karte", 20, 120, 310, 245, rounded, "#1C3940");
        body.SetSiblingIndex(phone.appBody.transform.GetSiblingIndex());
        phone.appBody.transform.SetParent(body, false);
        Place(phone.appBody.rectTransform, 14, 12, 282, 221);
        phone.appBody.fontSize = 15;
        phone.bodyCard = body;
        RectTransform history = RoundedPanel(phone.appScreen.transform, "Nachrichtenverlauf", 20, 120, 310, 96, rounded, "#315B5A");
        Text historyText = Label(history, "Nachricht", "MAYA  ·  17:50\nIch habe einen Hinweis aus dem Sekretariat.", 14, 12, 282, 72, 15, "#F0F5EF", false);
        historyText.font = sans;
        phone.messageHistory = history.gameObject;
        history.gameObject.SetActive(false);
        Place(phone.photo.rectTransform, 22, 220, 306, 172);
        StyleButton(phone.actionButton, rounded, "#4E807B", 20, 395, 310, 48);
        phone.actionLabel.fontSize = 14;
        ButtonIcon(phone.actionButton, "check");
        StyleButton(phone.homeButton, rounded, "#2A474E", 20, 455, 310, 45);
        SetButtonLabel(phone.homeButton, "ALLE APPS", 13);
        ButtonIcon(phone.homeButton, "arrow-left");
    }

    private static void AppButton(Button button, string caption, string icon, string color, float x, float y, Sprite rounded, Font font)
    {
        Place(button.GetComponent<RectTransform>(), x, y, 130, 110);
        button.GetComponent<Image>().color = Color.clear;
        RectTransform tile = RoundedPanel(button.transform, "App Symbol Hintergrund", 28, 0, 74, 74, rounded, color);
        Icon(tile, "App Icon", icon, 17, 17, 40);
        Text label = button.GetComponentInChildren<Text>();
        Place(label.rectTransform, 0, 80, 130, 25);
        label.font = font;
        label.fontSize = 12;
        label.text = caption;
        label.alignment = TextAnchor.MiddleCenter;
        if (button.GetComponent<UncutUiFeedback>() == null) button.gameObject.AddComponent<UncutUiFeedback>();
    }

    private static GameObject Badge(Transform parent, Sprite rounded, Font font)
    {
        RectTransform badge = RoundedPanel(parent, "Ungelesen", 92, -4, 25, 25, rounded, "#D17358");
        Text label = Label(badge, "Anzahl", "1", 0, 0, 25, 25, 12, "#FFFFFF", true);
        label.font = font;
        label.alignment = TextAnchor.MiddleCenter;
        return badge.gameObject;
    }

    private static void StyleButton(Button button, Sprite rounded, string color, float x, float y, float width, float height)
    {
        Place(button.GetComponent<RectTransform>(), x, y, width, height);
        StylePanel(button.GetComponent<RectTransform>(), rounded, color);
        button.GetComponent<Image>().raycastTarget = true;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
        colors.pressedColor = new Color(0.82f, 0.88f, 0.85f, 1f);
        colors.disabledColor = new Color(0.6f, 0.65f, 0.64f, 0.75f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        if (button.GetComponent<UncutUiFeedback>() == null) button.gameObject.AddComponent<UncutUiFeedback>();
    }

    private static void SetButtonLabel(Button button, string caption, int size)
    {
        Text label = button.GetComponentInChildren<Text>();
        label.text = caption;
        label.fontSize = size;
    }

    private static void ButtonIcon(Button button, string icon)
    {
        RectTransform rect = button.GetComponent<RectTransform>();
        Text label = button.GetComponentInChildren<Text>();
        Place(label.rectTransform, 38, 0, rect.sizeDelta.x - 48, rect.sizeDelta.y);
        Icon(button.transform, "Button Icon", icon, 14, (rect.sizeDelta.y - 22) * 0.5f, 22);
    }

    private static Sprite SpriteAsset(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Uncut/Icons/Polish/" + name + ".png");
    }

    private static void Icon(Transform parent, string name, string spriteName, float x, float y, float size)
    {
        Sprite sprite = SpriteAsset(spriteName);
        if (sprite == null) throw new System.InvalidOperationException("UNCUT: UI-Symbol fehlt: " + spriteName);
        RectTransform rect = Panel(parent, name, x, y, size, size, "#D8EEE5");
        Image image = rect.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
    }

    private static RectTransform RoundedPanel(Transform parent, string name, float x, float y, float width, float height, Sprite sprite, string color)
    {
        RectTransform rect = Panel(parent, name, x, y, width, height, color);
        StylePanel(rect, sprite, color);
        Undo.RegisterCreatedObjectUndo(rect.gameObject, "Create UNCUT UI detail");
        return rect;
    }

    private static void StylePanel(RectTransform rect, Sprite sprite, string color)
    {
        Image image = rect.GetComponent<Image>();
        Color value;
        if (!ColorUtility.TryParseHtmlString(color, out value)) throw new System.ArgumentException(color);
        image.color = value;
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
    }

    private static RectTransform Move(Transform parent, string name, float x, float y, float width, float height)
    {
        Transform child = parent.Find(name);
        if (child == null) throw new System.InvalidOperationException("UNCUT: UI-Element fehlt: " + name);
        RectTransform rect = child.GetComponent<RectTransform>();
        Place(rect, x, y, width, height);
        return rect;
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static RectTransform Page(Transform parent, string name)
    {
        RectTransform page = Panel(parent, name, 0, 0, 440, 570, "#00000000");
        page.gameObject.AddComponent<CanvasGroup>();
        return page;
    }

    private static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, string color)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(Image));
        item.transform.SetParent(parent, false);
        RectTransform rect = item.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
        Color c;
        if (!ColorUtility.TryParseHtmlString(color, out c)) throw new System.ArgumentException(color);
        item.GetComponent<Image>().color = c;
        item.GetComponent<Image>().raycastTarget = false;
        return rect;
    }

    private static Text Label(Transform parent, string name, string value, float x, float y, float w, float h, int size, string color, bool bold)
    {
        RectTransform rect = Panel(parent, name, x, y, w, h, "#00000000");
        Object.DestroyImmediate(rect.GetComponent<Image>());
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        Color c;
        if (!ColorUtility.TryParseHtmlString(color, out c)) throw new System.ArgumentException(color);
        text.color = c;
        text.raycastTarget = false;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static Button Button(Transform parent, string name, string caption, float x, float y, float w, float h, string color)
    {
        RectTransform rect = Panel(parent, name, x, y, w, h, color);
        rect.GetComponent<Image>().raycastTarget = true;
        Button button = rect.gameObject.AddComponent<Button>();
        Text text = Label(rect, "Label", caption, 10, 0, w - 20, h, 17, "#f1f8f3", true);
        text.alignment = TextAnchor.MiddleCenter;
        return button;
    }
}
#endif
