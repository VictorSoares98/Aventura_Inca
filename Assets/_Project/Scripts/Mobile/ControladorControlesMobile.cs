using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Orchestrates Canvas_ControlesMobile visibility for Android devices and Editor simulation [F9],
/// coordinating contextual Collect/Respawn buttons and hiding controls during Inventory/Victory UI.
/// </summary>
[DefaultExecutionOrder(-100)]
public class ControladorControlesMobile : MonoBehaviour
{
    [Header("Plataforma e Teste no Editor")]
    [SerializeField] private bool simularNoEditor = false;
    [SerializeField] private KeyCode teclaAlternarSimulacao = KeyCode.F9;

    [Header("Contêineres e Botões")]
    [SerializeField] private GameObject raizMobile;
    [SerializeField] private GameObject grupoGameplay;
    [SerializeField] private GameObject botaoInventarioObj;
    [SerializeField] private GameObject botaoColetarObj;
    [SerializeField] private TextMeshProUGUI textoBotaoColetar;
    [SerializeField] private GameObject botaoRenascerObj;

    [Header("Indicador Visual de Corrida")]
    [SerializeField] private Image imagemBotaoCorrer;
    [SerializeField] private Color corCorrerInativo = new Color(0.22f, 0.28f, 0.36f, 0.85f);
    [SerializeField] private Color corCorrerAtivo = new Color(0.86f, 0.56f, 0.14f, 0.95f);

    private ItemColetavel coletavelEmFoco;
    private bool jogadorMorto;
    private bool inventarioAberto;
    private bool vitoriaExibida;
    private static Sprite spriteCirculoPreenchido;
    private static Sprite spriteAnelBorda;
    private static Sprite spriteRetanguloArredondado;
    private static Sprite spriteMolduraArredondada;
#if UNITY_EDITOR
    private bool ultimoSimularNoEditor;
    private bool ultimoModoMobileAtivo;
#endif

    private void Awake()
    {
        GarantirCanvasRaiz();
        AplicarVisualArredondadoEBordas();

#if UNITY_EDITOR
        SincronizarSimulacaoEditor(simularNoEditor, atualizarCursor: false);
#else
        InputMobileBridge.DefinirSimulacaoEditor(false);
#endif
        AplicarEstadoVisual();
    }

    private void Start()
    {
#if UNITY_EDITOR
        SincronizarSimulacaoEditor(simularNoEditor, atualizarCursor: InputMobileBridge.ModoMobileAtivo);
#endif
        AplicarEstadoVisual();
    }

    private void OnEnable()
    {
        ItemColetavel.AoEntrarAlcance += AoEntrarAlcanceItem;
        ItemColetavel.AoSairAlcance += AoSairAlcanceItem;
        VidaPersonagem.AoJogadorMorrer += AoMorrer;
        VidaPersonagem.AoJogadorRenascer += AoRenascer;
        InventarioUI.AoAlterarVisibilidade += AoAlterarInventario;
        PortalProximaFase.AoConcluirJogo += AoConcluirJogo;
    }

    private void OnDisable()
    {
        ItemColetavel.AoEntrarAlcance -= AoEntrarAlcanceItem;
        ItemColetavel.AoSairAlcance -= AoSairAlcanceItem;
        VidaPersonagem.AoJogadorMorrer -= AoMorrer;
        VidaPersonagem.AoJogadorRenascer -= AoRenascer;
        InventarioUI.AoAlterarVisibilidade -= AoAlterarInventario;
        PortalProximaFase.AoConcluirJogo -= AoConcluirJogo;

        InputMobileBridge.ResetarEstado();
    }

#if UNITY_EDITOR
    private void Update()
    {
        bool alterouPorTecla = Input.GetKeyDown(teclaAlternarSimulacao);
        if (alterouPorTecla)
            simularNoEditor = !simularNoEditor;

        bool modoAtual = InputMobileBridge.ModoMobileAtivo;
        if (alterouPorTecla || simularNoEditor != ultimoSimularNoEditor || modoAtual != ultimoModoMobileAtivo)
        {
            SincronizarSimulacaoEditor(simularNoEditor, atualizarCursor: true);
            AplicarEstadoVisual();
            Debug.Log($"[ControladorControlesMobile] Modo Mobile: {(InputMobileBridge.ModoMobileAtivo ? "ATIVADO" : "DESATIVADO")}");
        }
    }

    private void SincronizarSimulacaoEditor(bool ativo, bool atualizarCursor)
    {
        ultimoSimularNoEditor = ativo;
        InputMobileBridge.DefinirSimulacaoEditor(ativo);
        ultimoModoMobileAtivo = InputMobileBridge.ModoMobileAtivo;

        if (!InputMobileBridge.ModoMobileAtivo)
            InputMobileBridge.ResetarEstado();

        if (atualizarCursor)
            AtualizarCursorEditor();
    }

    private void AtualizarCursorEditor()
    {
        if (InputMobileBridge.ModoMobileAtivo || inventarioAberto || vitoriaExibida)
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
#endif

    public void AoPressionarPular()
    {
        InputMobileBridge.SolicitarPulo();
    }

    public void AoAlternarCorrer()
    {
        InputMobileBridge.Correndo = !InputMobileBridge.Correndo;
        AtualizarVisualCorrer();
    }

    public void AoTocarColetar()
    {
        if (coletavelEmFoco == null)
            return;

        if (coletavelEmFoco.TentarColetarPorBotao())
        {
            coletavelEmFoco = null;
            AplicarEstadoVisual();
        }
    }

    public void AoTocarInventario()
    {
        InputMobileBridge.DispararInventario();
    }

    public void AoTocarRenascer()
    {
        InputMobileBridge.DispararRenascer();
    }

    private void AoEntrarAlcanceItem(ItemColetavel coletavel)
    {
        coletavelEmFoco = coletavel;

        if (textoBotaoColetar != null && coletavel != null && coletavel.Item != null)
            textoBotaoColetar.text = $"COLETAR\n<size=72%>{coletavel.Item.NomeExibicao}</size>";

        AplicarEstadoVisual();
    }

    private void AoSairAlcanceItem(ItemColetavel coletavel)
    {
        if (coletavel != coletavelEmFoco)
            return;

        coletavelEmFoco = null;
        AplicarEstadoVisual();
    }

    private void AoMorrer()
    {
        jogadorMorto = true;
        coletavelEmFoco = null;
        InputMobileBridge.ResetarEstado();
        AplicarEstadoVisual();
    }

    private void AoRenascer()
    {
        jogadorMorto = false;
        InputMobileBridge.ResetarEstado();
        AplicarEstadoVisual();
    }

    private void AoAlterarInventario(bool aberto)
    {
        inventarioAberto = aberto;
        if (aberto)
            InputMobileBridge.ResetarEstado();
        AplicarEstadoVisual();
    }

    private void AoConcluirJogo()
    {
        vitoriaExibida = true;
        InputMobileBridge.ResetarEstado();
        AplicarEstadoVisual();
    }

    private void AplicarEstadoVisual()
    {
        bool ativo = InputMobileBridge.ModoMobileAtivo && !vitoriaExibida;

        if (raizMobile != null)
            raizMobile.SetActive(ativo);

        if (!ativo)
            return;

        if (grupoGameplay != null)
            grupoGameplay.SetActive(!jogadorMorto && !inventarioAberto);

        if (botaoInventarioObj != null)
            botaoInventarioObj.SetActive(!jogadorMorto);

        if (botaoColetarObj != null)
            botaoColetarObj.SetActive(!jogadorMorto && !inventarioAberto && coletavelEmFoco != null);

        if (botaoRenascerObj != null)
            botaoRenascerObj.SetActive(jogadorMorto);

        AtualizarVisualCorrer();
    }

    private void AtualizarVisualCorrer()
    {
        if (imagemBotaoCorrer != null)
            imagemBotaoCorrer.color = InputMobileBridge.Correndo ? corCorrerAtivo : corCorrerInativo;
    }

    private void GarantirCanvasRaiz()
    {
        if (transform.parent != null && transform.parent.GetComponentInParent<Canvas>() != null)
            transform.SetParent(null, false);

        RectTransform rt = GetComponent<RectTransform>();
        if (rt != null)
            rt.localScale = Vector3.one;

        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.enabled = true;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 40;
        }
    }

    private void AplicarVisualArredondadoEBordas()
    {
        GarantirSpritesProcedurais();
        Color corBordaClara = new Color(1f, 0.95f, 0.82f, 0.82f);

        // Analógico (base e alavanca) perfeitamente redondos com anel de borda nítido
        JoystickVirtualUI joystick = GetComponentInChildren<JoystickVirtualUI>(true);
        if (joystick != null)
        {
            Image imgBase = joystick.GetComponent<Image>();
            if (imgBase != null)
            {
                imgBase.sprite = spriteCirculoPreenchido;
                imgBase.type = Image.Type.Simple;
                imgBase.preserveAspect = true;
                AdicionarBordaOverlay(joystick.transform, spriteAnelBorda, Image.Type.Simple, corBordaClara);
            }

            Transform alavancaTr = joystick.transform.Find("Joystick_Alavanca");
            if (alavancaTr != null && alavancaTr.TryGetComponent(out Image imgAlavanca))
            {
                imgAlavanca.sprite = spriteCirculoPreenchido;
                imgAlavanca.type = Image.Type.Simple;
                imgAlavanca.preserveAspect = true;
                AdicionarBordaOverlay(alavancaTr, spriteAnelBorda, Image.Type.Simple, new Color(1f, 1f, 1f, 0.9f));
            }
        }

        // Todos os botões touch ganham formato arredondado e borda visível
        Button[] botoes = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < botoes.Length; i++)
        {
            Button btn = botoes[i];
            if (btn == null)
                continue;

            Image img = btn.GetComponent<Image>();
            RectTransform rt = btn.GetComponent<RectTransform>();
            if (img == null || rt == null)
                continue;

            bool ehQuadrado = Mathf.Abs(rt.sizeDelta.x - rt.sizeDelta.y) < 10f;
            if (ehQuadrado)
            {
                img.sprite = spriteCirculoPreenchido;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                AdicionarBordaOverlay(btn.transform, spriteAnelBorda, Image.Type.Simple, corBordaClara);
            }
            else
            {
                img.sprite = spriteRetanguloArredondado;
                img.type = Image.Type.Sliced;
                AdicionarBordaOverlay(btn.transform, spriteMolduraArredondada, Image.Type.Sliced, corBordaClara);
            }
        }
    }

    private static void AdicionarBordaOverlay(Transform pai, Sprite spriteBorda, Image.Type tipo, Color cor)
    {
        if (pai == null || spriteBorda == null || pai.Find("Borda_Visual") != null)
            return;

        GameObject bordaObj = new GameObject("Borda_Visual", typeof(RectTransform), typeof(Image));
        bordaObj.layer = 5;
        bordaObj.transform.SetParent(pai, false);
        bordaObj.transform.SetAsFirstSibling();

        RectTransform rt = bordaObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = bordaObj.GetComponent<Image>();
        img.sprite = spriteBorda;
        img.type = tipo;
        img.preserveAspect = (tipo == Image.Type.Simple);
        img.color = cor;
        img.raycastTarget = false;
    }

    private static void GarantirSpritesProcedurais()
    {
        if (spriteCirculoPreenchido == null)
            spriteCirculoPreenchido = CriarSpriteCirculo(128, somenteAnel: false, espessuraBorda: 0f);

        if (spriteAnelBorda == null)
            spriteAnelBorda = CriarSpriteCirculo(128, somenteAnel: true, espessuraBorda: 4.5f);

        if (spriteRetanguloArredondado == null)
            spriteRetanguloArredondado = CriarSpriteRetangulo(128, 24f, somenteBorda: false, espessuraBorda: 0f);

        if (spriteMolduraArredondada == null)
            spriteMolduraArredondada = CriarSpriteRetangulo(128, 24f, somenteBorda: true, espessuraBorda: 4.5f);
    }

    private static Sprite CriarSpriteCirculo(int tamanho, bool somenteAnel, float espessuraBorda)
    {
        Texture2D tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float centro = (tamanho - 1) * 0.5f;
        float raioExterno = centro - 1f;
        float raioInterno = raioExterno - espessuraBorda;
        Color[] pixels = new Color[tamanho * tamanho];

        for (int y = 0; y < tamanho; y++)
        {
            for (int x = 0; x < tamanho; x++)
            {
                float dx = x - centro;
                float dy = y - centro;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                float alphaExt = Mathf.Clamp01(raioExterno - dist + 0.75f);
                if (alphaExt <= 0f)
                {
                    pixels[y * tamanho + x] = Color.clear;
                    continue;
                }

                float alpha = somenteAnel
                    ? alphaExt * Mathf.Clamp01(dist - raioInterno + 0.75f)
                    : alphaExt;

                pixels[y * tamanho + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CriarSpriteRetangulo(int tamanho, float raioCanto, bool somenteBorda, float espessuraBorda)
    {
        Texture2D tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float metade = (tamanho - 1) * 0.5f;
        float limite = metade - raioCanto - 1f;
        Color[] pixels = new Color[tamanho * tamanho];

        for (int y = 0; y < tamanho; y++)
        {
            for (int x = 0; x < tamanho; x++)
            {
                float px = Mathf.Abs(x - metade) - limite;
                float py = Mathf.Abs(y - metade) - limite;
                float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                           + Mathf.Min(Mathf.Max(px, py), 0f) - raioCanto;

                float alphaExt = Mathf.Clamp01(-dist + 0.75f);
                if (alphaExt <= 0f)
                {
                    pixels[y * tamanho + x] = Color.clear;
                    continue;
                }

                float alpha = somenteBorda
                    ? alphaExt * Mathf.Clamp01(dist + espessuraBorda + 0.75f)
                    : alphaExt;

                pixels[y * tamanho + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        float b = raioCanto + Mathf.Max(espessuraBorda, 4.5f) + 2f;
        return Sprite.Create(
            tex,
            new Rect(0, 0, tamanho, tamanho),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            new Vector4(b, b, b, b));
    }
}
