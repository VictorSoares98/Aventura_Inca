using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

public class InventarioUI : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private Inventario inventario;
    [SerializeField] private GameObject painel;
    [SerializeField] private Transform contenedorSlots;
    [SerializeField] private SlotUI prefabSlot;

    [Header("Detalhes do item (opcional)")]
    [SerializeField] private TextMeshProUGUI textoNome;
    [SerializeField] private TextMeshProUGUI textoDescricao;

    [Header("Controle")]
    [SerializeField] private KeyCode teclaAbrir = KeyCode.I;
    [Tooltip("Components disabled while the panel is open (e.g. ControleJogador, CinemachineInputAxisController).")]
    [SerializeField] private Behaviour[] componentesBloqueados;
    [SerializeField] private bool pausarJogo = false;

    [Header("Troca por Sobrevivência")]
    [SerializeField, Min(1)] private int custoMoedasCura = 5;
    [SerializeField, Min(1f)] private float curaPorTroca = 25f;

    private readonly List<SlotUI> slotsUI = new List<SlotUI>();
    private readonly Dictionary<Behaviour, bool> estadoAnterior = new Dictionary<Behaviour, bool>();
    private float escalaTempoAnterior = 1f;
    private bool inscritoInventario;
    private VidaPersonagem vidaJogador;
    private Button botaoTrocaCura;
    private TextMeshProUGUI textoBotaoTrocaCura;

    public static event System.Action<bool> AoAlterarVisibilidade;
    public static event System.Action<int, float> AoTrocarMoedasPorCura;
    public static int UltimoFrameEscConsumido { get; private set; } = -1;

    public bool EstaAberto => painel != null && painel.activeSelf;

    private void Awake()
    {
        if (inventario == null)
            inventario = FindFirstObjectByType<Inventario>();

        if (inventario == null || painel == null || contenedorSlots == null || prefabSlot == null)
        {
            Debug.LogError("[InventarioUI] Missing references (inventario, painel, contenedorSlots or prefabSlot).", this);
            enabled = false;
            return;
        }

        GarantirComponentesBloqueados();
        CriarSlots();
        CriarBotaoTrocaSobrevivencia();
        painel.SetActive(false);
        ExibirDetalhes(null);
    }

    private void OnEnable()
    {
        InputMobileBridge.AoSolicitarInventario += AlternarInventario;

        if (inventario == null)
            inventario = FindFirstObjectByType<Inventario>();

        if (inventario != null && !inscritoInventario)
        {
            inventario.AoMudar += Atualizar;
            inscritoInventario = true;
        }
    }

    private void OnDisable()
    {
        InputMobileBridge.AoSolicitarInventario -= AlternarInventario;

        if (inventario != null && inscritoInventario)
        {
            inventario.AoMudar -= Atualizar;
            inscritoInventario = false;
        }

        if (EstaAberto)
        {
            if (gameObject.scene.isLoaded)
            {
                Fechar();
            }
            else
            {
                if (painel != null)
                    painel.SetActive(false);

                if (pausarJogo)
                    Time.timeScale = escalaTempoAnterior;

                AoAlterarVisibilidade?.Invoke(false);
            }
        }
    }

    private void GarantirComponentesBloqueados()
    {
        if (componentesBloqueados != null && componentesBloqueados.Length > 0)
            return;

        List<Behaviour> lista = new List<Behaviour>();

        ControleJogador controle = FindFirstObjectByType<ControleJogador>();
        if (controle != null)
            lista.Add(controle);

        CinemachineInputAxisController camInput = FindFirstObjectByType<CinemachineInputAxisController>();
        if (camInput != null)
            lista.Add(camInput);

        componentesBloqueados = lista.ToArray();
    }

    private void Update()
    {
        if (Input.GetKeyDown(teclaAbrir))
        {
            if (EstaAberto) Fechar();
            else Abrir();
        }
        else if (EstaAberto && Input.GetKeyDown(KeyCode.Escape))
        {
            UltimoFrameEscConsumido = Time.frameCount;
            Fechar();
        }
    }

    private void CriarSlots()
    {
        for (int i = 0; i < inventario.Capacidade; i++)
        {
            SlotUI slot = Instantiate(prefabSlot, contenedorSlots);
            slot.Inicializar(i, UsarItem, ExibirDetalhes);
            slotsUI.Add(slot);
        }

        Atualizar();
    }

    private void Atualizar()
    {
        IReadOnlyList<SlotInventario> slots = inventario.Slots;

        for (int i = 0; i < slotsUI.Count; i++)
            slotsUI[i].Exibir(i < slots.Count ? slots[i] : null);

        AtualizarBotaoTroca();
    }

    private void CriarBotaoTrocaSobrevivencia()
    {
        if (painel == null || painel.transform.Find("Btn_TrocarMoedasCura") != null)
            return;

        GameObject btnObj = new GameObject("Btn_TrocarMoedasCura", typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.layer = 5;
        btnObj.transform.SetParent(painel.transform, false);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(330f, 44f);
        rt.anchoredPosition = new Vector2(0f, 14f);

        Image img = btnObj.GetComponent<Image>();
        img.color = new Color(0.14f, 0.48f, 0.24f, 0.95f);

        botaoTrocaCura = btnObj.GetComponent<Button>();
        botaoTrocaCura.targetGraphic = img;
        botaoTrocaCura.onClick.AddListener(TentarTrocarMoedasPorCura);

        GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.layer = 5;
        txtObj.transform.SetParent(btnObj.transform, false);

        RectTransform rtTxt = txtObj.GetComponent<RectTransform>();
        rtTxt.anchorMin = Vector2.zero;
        rtTxt.anchorMax = Vector2.one;
        rtTxt.offsetMin = new Vector2(8f, 2f);
        rtTxt.offsetMax = new Vector2(-8f, -2f);

        textoBotaoTrocaCura = txtObj.GetComponent<TextMeshProUGUI>();
        textoBotaoTrocaCura.fontSize = 18f;
        textoBotaoTrocaCura.fontStyle = FontStyles.Bold;
        textoBotaoTrocaCura.alignment = TextAlignmentOptions.Center;
        textoBotaoTrocaCura.color = Color.white;

        AtualizarBotaoTroca();
    }

    private void AtualizarBotaoTroca()
    {
        if (botaoTrocaCura == null || textoBotaoTrocaCura == null || inventario == null)
            return;

        if (vidaJogador == null)
            vidaJogador = FindFirstObjectByType<VidaPersonagem>();

        int moedas = inventario.ContarPorTipo(TipoItem.Moeda);
        bool vidaDisponivel = vidaJogador != null && !vidaJogador.EstaMorto && !vidaJogador.EstaComVidaCheia;
        bool podeTrocar = moedas >= custoMoedasCura && vidaDisponivel;

        botaoTrocaCura.interactable = podeTrocar;

        int curaInt = Mathf.RoundToInt(curaPorTroca);
        if (vidaJogador != null && vidaJogador.EstaComVidaCheia)
            textoBotaoTrocaCura.text = $"VIDA CHEIA ({moedas}/{custoMoedasCura} MOEDAS)";
        else if (moedas < custoMoedasCura)
            textoBotaoTrocaCura.text = $"CURAR +{curaInt} HP ({moedas}/{custoMoedasCura} MOEDAS)";
        else
            textoBotaoTrocaCura.text = $"TROCAR {custoMoedasCura} MOEDAS -> +{curaInt} HP";
    }

    public void TentarTrocarMoedasPorCura()
    {
        if (inventario == null)
            return;

        if (vidaJogador == null)
            vidaJogador = FindFirstObjectByType<VidaPersonagem>();

        if (vidaJogador == null || vidaJogador.EstaMorto || vidaJogador.EstaComVidaCheia)
            return;

        if (!inventario.RemoverPorTipo(TipoItem.Moeda, custoMoedasCura))
            return;

        vidaJogador.RecuperarVida(curaPorTroca);
        AoTrocarMoedasPorCura?.Invoke(custoMoedasCura, curaPorTroca);
        AtualizarBotaoTroca();
    }

    private void UsarItem(int indice)
    {
        if (!inventario.Usar(indice))
            return;

        ExibirDetalhes(null);
    }

    private void ExibirDetalhes(SlotInventario slot)
    {
        bool temItem = slot != null && !slot.EstaVazio;

        if (textoNome != null)
            textoNome.text = temItem ? slot.Item.NomeExibicao : string.Empty;

        if (textoDescricao != null)
            textoDescricao.text = temItem ? slot.Item.Descricao : string.Empty;
    }

    private void AlternarInventario()
    {
        if (EstaAberto) Fechar();
        else Abrir();
    }

    public void Abrir()
    {
        GarantirComponentesBloqueados();
        painel.SetActive(true);
        Atualizar();

        // Remember previous state so we never re-enable something disabled elsewhere (car, death)
        estadoAnterior.Clear();
        foreach (Behaviour componente in componentesBloqueados)
        {
            if (componente == null) continue;
            estadoAnterior[componente] = componente.enabled;
            componente.enabled = false;
        }

        if (pausarJogo)
        {
            escalaTempoAnterior = Time.timeScale;
            Time.timeScale = 0f;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        AoAlterarVisibilidade?.Invoke(true);
    }

    public void Fechar()
    {
        painel.SetActive(false);
        ExibirDetalhes(null);

        foreach (KeyValuePair<Behaviour, bool> par in estadoAnterior)
        {
            if (par.Key != null)
                par.Key.enabled = par.Value;
        }
        estadoAnterior.Clear();

        if (pausarJogo)
            Time.timeScale = escalaTempoAnterior;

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

        AoAlterarVisibilidade?.Invoke(false);
    }
}
