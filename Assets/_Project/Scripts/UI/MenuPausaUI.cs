using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu de Pausa global acionado pela tecla ESC (e botão touch discreto no Android),
/// auto-instanciado em todas as cenas jogáveis sem necessidade de configuração manual por cena.
/// </summary>
public class MenuPausaUI : MonoBehaviour
{
    private const string NomeCenaMenuPrincipal = "Cena_MenuPrincipal";

    public static bool EstaPausado { get; private set; }

    private static MenuPausaUI instancia;

    private Canvas canvasPausa;
    private GameObject painelPausa;
    private GameObject botaoPausaMobile;
    private InventarioUI inventarioUI;
    private TelaVitoriaUI telaVitoriaUI;

    private readonly Dictionary<Behaviour, bool> estadoAnterior = new Dictionary<Behaviour, bool>();
    private float escalaTempoAnterior = 1f;
    private bool jogoPausado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InicializarAutomaticamente()
    {
        GarantirInstanciaParaCenaAtual();
        SceneManager.sceneLoaded -= AoCarregarCena;
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    private static void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        EstaPausado = false;
        GarantirInstanciaParaCenaAtual();
    }

    private static void GarantirInstanciaParaCenaAtual()
    {
        Scene cenaAtiva = SceneManager.GetActiveScene();
        if (!cenaAtiva.IsValid() || cenaAtiva.name == NomeCenaMenuPrincipal)
            return;

        if (instancia != null)
            return;

        GameObject obj = new GameObject("Sistema_MenuPausa");
        instancia = obj.AddComponent<MenuPausaUI>();
    }

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        instancia = this;
        ConstruirInterfacePausa();
        GarantirEventSystem();
        AtualizarVisibilidadeBotaoMobile();
    }

    private void OnDestroy()
    {
        if (jogoPausado)
        {
            Time.timeScale = 1f;
            jogoPausado = false;
            EstaPausado = false;
        }

        if (instancia == this)
            instancia = null;
    }

    private void Update()
    {
        AtualizarVisibilidadeBotaoMobile();

        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        // Se o inventário está aberto ou acabou de fechar com ESC neste frame, não abre a pausa
        if (inventarioUI == null)
            inventarioUI = FindFirstObjectByType<InventarioUI>();

        if ((inventarioUI != null && inventarioUI.EstaAberto) || InventarioUI.UltimoFrameEscConsumido == Time.frameCount)
            return;

        // Não pausar por cima da tela de vitória
        if (TelaVitoriaAberta())
            return;

        if (jogoPausado)
            ContinuarJogo();
        else
            PausarJogo();
    }

    public void PausarJogo()
    {
        if (jogoPausado || TelaVitoriaAberta())
            return;

        if (inventarioUI == null)
            inventarioUI = FindFirstObjectByType<InventarioUI>();

        if (inventarioUI != null && inventarioUI.EstaAberto)
            inventarioUI.Fechar();

        jogoPausado = true;
        EstaPausado = true;
        escalaTempoAnterior = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;

        BloquearControlesGameplay();
        InputMobileBridge.ResetarEstado();

        if (painelPausa != null)
            painelPausa.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ContinuarJogo()
    {
        if (!jogoPausado)
            return;

        jogoPausado = false;
        EstaPausado = false;

        if (painelPausa != null)
            painelPausa.SetActive(false);

        Time.timeScale = escalaTempoAnterior > 0f ? escalaTempoAnterior : 1f;
        RestaurarControlesGameplay();

        if (InputMobileBridge.ModoMobileAtivo)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void ReiniciarFase()
    {
        Time.timeScale = 1f;
        jogoPausado = false;
        EstaPausado = false;
        InputMobileBridge.ResetarEstado();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void VoltarAoMenuPrincipal()
    {
        Time.timeScale = 1f;
        jogoPausado = false;
        EstaPausado = false;
        InputMobileBridge.ResetarEstado();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (Application.CanStreamedLevelBeLoaded(NomeCenaMenuPrincipal))
            SceneManager.LoadScene(NomeCenaMenuPrincipal);
        else
            Debug.LogError($"[MenuPausaUI] Cena '{NomeCenaMenuPrincipal}' não encontrada no Build Settings.");
    }

    public void SairDoJogo()
    {
        Time.timeScale = 1f;
        jogoPausado = false;
        EstaPausado = false;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private bool TelaVitoriaAberta()
    {
        if (telaVitoriaUI == null)
            telaVitoriaUI = FindFirstObjectByType<TelaVitoriaUI>();

        if (telaVitoriaUI == null)
            return false;

        Transform painelVit = telaVitoriaUI.transform.Find("Painel_Vitoria");
        return painelVit != null && painelVit.gameObject.activeInHierarchy;
    }

    private void BloquearControlesGameplay()
    {
        estadoAnterior.Clear();

        ControleJogador controle = FindFirstObjectByType<ControleJogador>();
        if (controle != null)
        {
            estadoAnterior[controle] = controle.enabled;
            controle.enabled = false;
        }

        CinemachineInputAxisController camInput = FindFirstObjectByType<CinemachineInputAxisController>();
        if (camInput != null)
        {
            estadoAnterior[camInput] = camInput.enabled;
            camInput.enabled = false;
        }
    }

    private void RestaurarControlesGameplay()
    {
        foreach (KeyValuePair<Behaviour, bool> par in estadoAnterior)
        {
            if (par.Key != null)
                par.Key.enabled = par.Value;
        }

        estadoAnterior.Clear();
    }

    private void AtualizarVisibilidadeBotaoMobile()
    {
        if (botaoPausaMobile == null)
            return;

        bool mostrar = InputMobileBridge.ModoMobileAtivo && !jogoPausado && !TelaVitoriaAberta();
        if (botaoPausaMobile.activeSelf != mostrar)
            botaoPausaMobile.SetActive(mostrar);
    }

    private void ConstruirInterfacePausa()
    {
        gameObject.layer = 5;
        canvasPausa = gameObject.AddComponent<Canvas>();
        canvasPausa.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasPausa.sortingOrder = 120;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        // Botão discreto de pausa para dispositivos móveis (canto superior central)
        Button btnMobile = CriarBotao(
            transform,
            "Btn_PausaMobile",
            "II",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -46f),
            new Vector2(76f, 54f),
            new Color(0.12f, 0.10f, 0.08f, 0.78f),
            24f);
        btnMobile.onClick.AddListener(PausarJogo);
        botaoPausaMobile = btnMobile.gameObject;
        botaoPausaMobile.SetActive(false);

        // Fundo escurecido em tela cheia
        painelPausa = new GameObject("Painel_Pausa", typeof(RectTransform), typeof(Image));
        painelPausa.layer = 5;
        painelPausa.transform.SetParent(transform, false);
        RectTransform rtFundo = painelPausa.GetComponent<RectTransform>();
        rtFundo.anchorMin = Vector2.zero;
        rtFundo.anchorMax = Vector2.one;
        rtFundo.offsetMin = Vector2.zero;
        rtFundo.offsetMax = Vector2.zero;
        painelPausa.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.02f, 0.78f);

        // Caixa central do menu de pausa
        GameObject caixa = new GameObject("Caixa_Pausa", typeof(RectTransform), typeof(Image));
        caixa.layer = 5;
        caixa.transform.SetParent(painelPausa.transform, false);
        RectTransform rtCaixa = caixa.GetComponent<RectTransform>();
        rtCaixa.anchorMin = new Vector2(0.5f, 0.5f);
        rtCaixa.anchorMax = new Vector2(0.5f, 0.5f);
        rtCaixa.sizeDelta = new Vector2(460f, 440f);
        rtCaixa.anchoredPosition = Vector2.zero;
        caixa.GetComponent<Image>().color = new Color(0.14f, 0.10f, 0.06f, 0.96f);

        // Título
        GameObject tituloObj = new GameObject("Titulo_Pausa", typeof(RectTransform), typeof(TextMeshProUGUI));
        tituloObj.layer = 5;
        tituloObj.transform.SetParent(caixa.transform, false);
        RectTransform rtTitulo = tituloObj.GetComponent<RectTransform>();
        rtTitulo.anchorMin = new Vector2(0.5f, 0.5f);
        rtTitulo.anchorMax = new Vector2(0.5f, 0.5f);
        rtTitulo.sizeDelta = new Vector2(400f, 64f);
        rtTitulo.anchoredPosition = new Vector2(0f, 155f);

        TextMeshProUGUI txtTitulo = tituloObj.GetComponent<TextMeshProUGUI>();
        txtTitulo.text = "JOGO PAUSADO";
        txtTitulo.fontSize = 36f;
        txtTitulo.fontStyle = FontStyles.Bold;
        txtTitulo.alignment = TextAlignmentOptions.Center;
        txtTitulo.color = new Color(1f, 0.82f, 0.24f, 1f);

        // Botões do menu
        Button btnContinuar = CriarBotao(caixa.transform, "Btn_Continuar", "CONTINUAR",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(340f, 58f),
            new Color(0.76f, 0.54f, 0.14f, 1f), 22f);
        btnContinuar.onClick.AddListener(ContinuarJogo);

        Button btnReiniciar = CriarBotao(caixa.transform, "Btn_Reiniciar", "REINICIAR FASE",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(340f, 58f),
            new Color(0.24f, 0.34f, 0.44f, 1f), 22f);
        btnReiniciar.onClick.AddListener(ReiniciarFase);

        Button btnMenu = CriarBotao(caixa.transform, "Btn_MenuPrincipal", "MENU PRINCIPAL",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -78f), new Vector2(340f, 58f),
            new Color(0.26f, 0.24f, 0.24f, 1f), 22f);
        btnMenu.onClick.AddListener(VoltarAoMenuPrincipal);

        Button btnSair = CriarBotao(caixa.transform, "Btn_Sair", "SAIR DO JOGO",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -152f), new Vector2(340f, 58f),
            new Color(0.48f, 0.16f, 0.16f, 1f), 22f);
        btnSair.onClick.AddListener(SairDoJogo);

        painelPausa.SetActive(false);
    }

    private static Button CriarBotao(
        Transform pai,
        string nome,
        string rotulo,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pos,
        Vector2 tamanho,
        Color corFundo,
        float tamanhoFonte)
    {
        GameObject btnObj = new GameObject(nome, typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.layer = 5;
        btnObj.transform.SetParent(pai, false);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.sizeDelta = tamanho;
        rt.anchoredPosition = pos;

        Image img = btnObj.GetComponent<Image>();
        img.color = corFundo;

        Button btn = btnObj.GetComponent<Button>();
        btn.targetGraphic = img;

        GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.layer = 5;
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform rtTxt = txtObj.GetComponent<RectTransform>();
        rtTxt.anchorMin = Vector2.zero;
        rtTxt.anchorMax = Vector2.one;
        rtTxt.offsetMin = Vector2.zero;
        rtTxt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = rotulo;
        tmp.fontSize = tamanhoFonte;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        return btn;
    }

    private static void GarantirEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem_Pausa", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }
}
