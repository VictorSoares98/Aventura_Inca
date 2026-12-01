using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-click Editor generator and installer for Prefab_ControlesMobile (Stage 5 - Android Touch UI).
/// </summary>
public static class GeradorControlesMobile
{
    private const string PastaPrefabsSistema = "Assets/_Project/Prefabs/Sistema";
    private const string PathPrefabMobile = PastaPrefabsSistema + "/Prefab_ControlesMobile.prefab";

    private static readonly string[] CenasJogaveis =
    {
        "Assets/_Project/Scenes/Cena_Coletaveis_Inventario.unity",
        "Assets/_Project/Scenes/Cena_principal.unity",
        "Assets/_Project/Scenes/Cena_Fase2_Ruinas.unity",
        "Assets/_Project/Scenes/Cena_Fase3_Nave.unity"
    };

    [MenuItem("Aventura Inca/15. Gerar Prefab Controles Mobile (1 Clique)", false, 15)]
    public static void GerarPrefabControlesMobile()
    {
        if (EmPlayMode())
            return;

        GarantirPasta(PastaPrefabsSistema);
        CriarPrefabControlesMobile();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "Controles Mobile Gerados!",
            "Prefab criado/atualizado com sucesso em:\n" +
            $"{PathPrefabMobile}\n\n" +
            "Dica: Pressione [F9] no Play Mode do Editor para simular os controles Android no PC.",
            "OK");
    }

    [MenuItem("Aventura Inca/16. Instalar Controles Mobile nas Cenas Jogáveis", false, 16)]
    public static void InstalarNasCenasJogaveis()
    {
        if (EmPlayMode())
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        GarantirPasta(PastaPrefabsSistema);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PathPrefabMobile) == null)
        {
            CriarPrefabControlesMobile();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        GameObject prefabMobile = AssetDatabase.LoadAssetAtPath<GameObject>(PathPrefabMobile);
        if (prefabMobile == null)
        {
            EditorUtility.DisplayDialog("Erro", $"Não foi possível carregar '{PathPrefabMobile}'.", "OK");
            return;
        }

        string cenaOriginal = SceneManager.GetActiveScene().path;
        List<string> instaladas = new List<string>();
        List<string> jaPossuiam = new List<string>();

        try
        {
            for (int i = 0; i < CenasJogaveis.Length; i++)
            {
                string caminho = CenasJogaveis[i];
                if (!File.Exists(caminho))
                    continue;

                EditorUtility.DisplayProgressBar(
                    "Aventura Inca",
                    $"Verificando '{Path.GetFileNameWithoutExtension(caminho)}'...",
                    (float)(i + 1) / CenasJogaveis.Length);

                Scene cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Single);
                ControladorControlesMobile existente = Object.FindFirstObjectByType<ControladorControlesMobile>();

                if (existente != null)
                {
                    if (existente.transform.parent != null && existente.transform.parent.GetComponentInParent<Canvas>() != null)
                    {
                        existente.transform.SetParent(null, false);
                        EditorSceneManager.SaveScene(cena, caminho);
                    }
                    jaPossuiam.Add(Path.GetFileNameWithoutExtension(caminho));
                    continue;
                }

                GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefabMobile);
                if (instancia != null)
                {
                    instancia.name = "Prefab_ControlesMobile";
                    // Keep mobile Canvas at scene root so it never nests inside HUD Canvas
                    instancia.transform.SetParent(null, false);
                    EditorSceneManager.SaveScene(cena, caminho);
                    instaladas.Add(Path.GetFileNameWithoutExtension(caminho));
                }
            }

            if (!string.IsNullOrEmpty(cenaOriginal) && File.Exists(cenaOriginal))
                EditorSceneManager.OpenScene(cenaOriginal, OpenSceneMode.Single);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog(
            "Controles Mobile Instalados!",
            $"✔ Instalado em ({instaladas.Count}): {(instaladas.Count > 0 ? string.Join(", ", instaladas) : "nenhuma nova")}\n" +
            $"• Já possuíam ({jaPossuiam.Count}): {(jaPossuiam.Count > 0 ? string.Join(", ", jaPossuiam) : "nenhuma")}\n\n" +
            "Como testar no Editor:\n" +
            "Dê PLAY em qualquer fase e pressione [F9] para alternar a simulação Android.\n" +
            "*(Cena_MenuPrincipal não recebe controles de gameplay.)*",
            "Excelente!");
    }

    private static bool EmPlayMode()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
            return false;

        EditorUtility.DisplayDialog(
            "Saia do Play Mode Primeiro",
            "Esta ferramenta modifica prefabs e cenas do projeto e só pode ser executada fora do Play Mode.\n\n" +
            "Clique em Stop (parar Play Mode) e execute o menu novamente.",
            "OK");
        return true;
    }

    private static void CriarPrefabControlesMobile()
    {
        GameObject canvasObj = new GameObject(
            "Prefab_ControlesMobile",
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(ControladorControlesMobile));
        canvasObj.layer = 5;

        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 40;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        ControladorControlesMobile controlador = canvasObj.GetComponent<ControladorControlesMobile>();

        GameObject raizMobile = CriarRetanguloStretch(canvasObj.transform, "RaizMobile");
        GameObject grupoGameplay = CriarRetanguloStretch(raizMobile.transform, "GrupoGameplay");

        // 1st child of GrupoGameplay so camera drag sits BEHIND action buttons
        GameObject areaCamObj = new GameObject("AreaToqueCamera", typeof(RectTransform), typeof(Image), typeof(AreaToqueCameraMobile));
        areaCamObj.layer = 5;
        areaCamObj.transform.SetParent(grupoGameplay.transform, false);
        RectTransform rtCam = areaCamObj.GetComponent<RectTransform>();
        rtCam.anchorMin = new Vector2(0.45f, 0f);
        rtCam.anchorMax = new Vector2(1f, 1f);
        rtCam.offsetMin = Vector2.zero;
        rtCam.offsetMax = Vector2.zero;
        Image imgCam = areaCamObj.GetComponent<Image>();
        imgCam.color = new Color(0f, 0f, 0f, 0f);
        imgCam.raycastTarget = true;

        // Joystick virtual (bottom-left)
        GameObject joyBaseObj = new GameObject("Joystick_Base", typeof(RectTransform), typeof(Image), typeof(JoystickVirtualUI));
        joyBaseObj.layer = 5;
        joyBaseObj.transform.SetParent(grupoGameplay.transform, false);
        RectTransform rtJoyBase = joyBaseObj.GetComponent<RectTransform>();
        rtJoyBase.anchorMin = Vector2.zero;
        rtJoyBase.anchorMax = Vector2.zero;
        rtJoyBase.pivot = new Vector2(0.5f, 0.5f);
        rtJoyBase.anchoredPosition = new Vector2(190f, 190f);
        rtJoyBase.sizeDelta = new Vector2(240f, 240f);
        Image imgJoyBase = joyBaseObj.GetComponent<Image>();
        imgJoyBase.color = new Color(0.08f, 0.08f, 0.1f, 0.48f);
        imgJoyBase.raycastTarget = true;

        GameObject joyHandleObj = new GameObject("Joystick_Alavanca", typeof(RectTransform), typeof(Image));
        joyHandleObj.layer = 5;
        joyHandleObj.transform.SetParent(joyBaseObj.transform, false);
        RectTransform rtHandle = joyHandleObj.GetComponent<RectTransform>();
        rtHandle.anchorMin = new Vector2(0.5f, 0.5f);
        rtHandle.anchorMax = new Vector2(0.5f, 0.5f);
        rtHandle.anchoredPosition = Vector2.zero;
        rtHandle.sizeDelta = new Vector2(104f, 104f);
        Image imgHandle = joyHandleObj.GetComponent<Image>();
        imgHandle.color = new Color(0.95f, 0.72f, 0.18f, 0.9f);
        imgHandle.raycastTarget = false;

        JoystickVirtualUI joystickUI = joyBaseObj.GetComponent<JoystickVirtualUI>();
        SerializedObject soJoy = new SerializedObject(joystickUI);
        soJoy.FindProperty("areaBase").objectReferenceValue = rtJoyBase;
        soJoy.FindProperty("alavanca").objectReferenceValue = rtHandle;
        soJoy.ApplyModifiedProperties();

        // Action buttons (bottom-right)
        Button btnPular = CriarBotaoTouch(
            grupoGameplay.transform,
            "Btn_Pular",
            "PULAR",
            new Vector2(1f, 0f),
            new Vector2(-145f, 155f),
            new Vector2(150f, 150f),
            new Color(0.18f, 0.56f, 0.78f, 0.88f),
            out _);
        UnityEventTools.AddVoidPersistentListener(btnPular.onClick, controlador.AoPressionarPular);

        Button btnCorrer = CriarBotaoTouch(
            grupoGameplay.transform,
            "Btn_Correr",
            "CORRER",
            new Vector2(1f, 0f),
            new Vector2(-320f, 145f),
            new Vector2(130f, 130f),
            new Color(0.22f, 0.28f, 0.36f, 0.85f),
            out _);
        UnityEventTools.AddVoidPersistentListener(btnCorrer.onClick, controlador.AoAlternarCorrer);

        Button btnColetar = CriarBotaoTouch(
            grupoGameplay.transform,
            "Btn_Coletar",
            "COLETAR",
            new Vector2(1f, 0f),
            new Vector2(-225f, 330f),
            new Vector2(230f, 92f),
            new Color(0.84f, 0.6f, 0.12f, 0.95f),
            out TextMeshProUGUI txtColetar);
        UnityEventTools.AddVoidPersistentListener(btnColetar.onClick, controlador.AoTocarColetar);
        btnColetar.gameObject.SetActive(false);

        // Inventory toggle (top-right, outside GrupoGameplay so player can open AND close)
        Button btnInventario = CriarBotaoTouch(
            raizMobile.transform,
            "Btn_Inventario",
            "MOCHILA",
            new Vector2(1f, 1f),
            new Vector2(-180f, -125f),
            new Vector2(175f, 70f),
            new Color(0.32f, 0.24f, 0.14f, 0.9f),
            out _);
        UnityEventTools.AddVoidPersistentListener(btnInventario.onClick, controlador.AoTocarInventario);

        // Respawn button (bottom-center, visible only when dead)
        Button btnRenascer = CriarBotaoTouch(
            raizMobile.transform,
            "Btn_Renascer",
            "RENASCER",
            new Vector2(0.5f, 0f),
            new Vector2(0f, 190f),
            new Vector2(300f, 92f),
            new Color(0.76f, 0.18f, 0.2f, 0.95f),
            out _);
        UnityEventTools.AddVoidPersistentListener(btnRenascer.onClick, controlador.AoTocarRenascer);
        btnRenascer.gameObject.SetActive(false);

        SerializedObject soCtrl = new SerializedObject(controlador);
        soCtrl.FindProperty("raizMobile").objectReferenceValue = raizMobile;
        soCtrl.FindProperty("grupoGameplay").objectReferenceValue = grupoGameplay;
        soCtrl.FindProperty("botaoInventarioObj").objectReferenceValue = btnInventario.gameObject;
        soCtrl.FindProperty("botaoColetarObj").objectReferenceValue = btnColetar.gameObject;
        soCtrl.FindProperty("textoBotaoColetar").objectReferenceValue = txtColetar;
        soCtrl.FindProperty("botaoRenascerObj").objectReferenceValue = btnRenascer.gameObject;
        soCtrl.FindProperty("imagemBotaoCorrer").objectReferenceValue = btnCorrer.GetComponent<Image>();
        soCtrl.ApplyModifiedProperties();

        PrefabUtility.SaveAsPrefabAsset(canvasObj, PathPrefabMobile);
        Object.DestroyImmediate(canvasObj);
    }

    private static GameObject CriarRetanguloStretch(Transform pai, string nome)
    {
        GameObject obj = new GameObject(nome, typeof(RectTransform));
        obj.layer = 5;
        obj.transform.SetParent(pai, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return obj;
    }

    private static Button CriarBotaoTouch(
        Transform pai,
        string nome,
        string rotulo,
        Vector2 ancora,
        Vector2 posAncorada,
        Vector2 tamanho,
        Color corFundo,
        out TextMeshProUGUI textoTmp)
    {
        GameObject obj = new GameObject(nome, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.layer = 5;
        obj.transform.SetParent(pai, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = ancora;
        rt.anchorMax = ancora;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = posAncorada;
        rt.sizeDelta = tamanho;

        Image img = obj.GetComponent<Image>();
        img.color = corFundo;
        img.raycastTarget = true;

        Button btn = obj.GetComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        btn.colors = cb;

        GameObject txtObj = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.layer = 5;
        txtObj.transform.SetParent(obj.transform, false);
        RectTransform rtTxt = txtObj.GetComponent<RectTransform>();
        rtTxt.anchorMin = Vector2.zero;
        rtTxt.anchorMax = Vector2.one;
        rtTxt.offsetMin = new Vector2(8f, 6f);
        rtTxt.offsetMax = new Vector2(-8f, -6f);

        textoTmp = txtObj.GetComponent<TextMeshProUGUI>();
        textoTmp.text = rotulo;
        textoTmp.fontSize = 24f;
        textoTmp.fontStyle = FontStyles.Bold;
        textoTmp.color = Color.white;
        textoTmp.alignment = TextAlignmentOptions.Center;
        textoTmp.raycastTarget = false;

        return btn;
    }

    private static void GarantirPasta(string caminho)
    {
        if (AssetDatabase.IsValidFolder(caminho))
            return;

        string[] partes = caminho.Split('/');
        string atual = partes[0];
        for (int i = 1; i < partes.Length; i++)
        {
            string proxima = atual + "/" + partes[i];
            if (!AssetDatabase.IsValidFolder(proxima))
                AssetDatabase.CreateFolder(atual, partes[i]);
            atual = proxima;
        }
    }
}
