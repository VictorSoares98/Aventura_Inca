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
#if UNITY_EDITOR
    private bool ultimoSimularNoEditor;
    private bool ultimoModoMobileAtivo;
#endif

    private void Awake()
    {
        GarantirCanvasRaiz();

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
}
