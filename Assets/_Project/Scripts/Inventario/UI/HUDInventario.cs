using System.Collections;
using TMPro;
using UnityEngine;

public class HUDInventario : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private Inventario inventario;
    [SerializeField] private ObjetivoReliquias objetivo;

    [Header("Contadores")]
    [SerializeField] private TextMeshProUGUI textoMoedas;
    [SerializeField] private TextMeshProUGUI textoReliquias;

    [Header("Aviso de interação")]
    [SerializeField] private GameObject painelAviso;
    [SerializeField] private TextMeshProUGUI textoAviso;

    [Header("Notificação de coleta")]
    [SerializeField] private TextMeshProUGUI textoNotificacao;
    [SerializeField, Min(0.1f)] private float duracaoNotificacao = 2f;

    private ItemColetavel coletavelEmFoco;
    private Coroutine rotinaNotificacao;
    private bool inscritoInventario;
    private bool inscritoObjetivo;
    private bool inscritoEventosGlobais;
    private bool jogadorMorto;

    private void OnEnable()
    {
        GarantirReferencias();
        InscreverEventos();
    }

    private void OnDisable()
    {
        DesinscreverEventos();
    }

    private void Start()
    {
        GarantirReferencias();
        InscreverEventos();

        if (inventario == null)
            Debug.LogError("[HUDInventario] Inventario reference is missing.", this);

        if (painelAviso != null) painelAviso.SetActive(false);
        if (textoNotificacao != null) textoNotificacao.text = string.Empty;

        AtualizarContadores();
    }

    private void GarantirReferencias()
    {
        if (inventario == null)
            inventario = FindFirstObjectByType<Inventario>();

        if (objetivo == null)
            objetivo = FindFirstObjectByType<ObjetivoReliquias>();
    }

    private void InscreverEventos()
    {
        if (inventario != null && !inscritoInventario)
        {
            inventario.AoMudar += AtualizarContadores;
            inventario.AoItemAdicionado += MostrarNotificacao;
            inscritoInventario = true;
        }

        if (objetivo != null && !inscritoObjetivo)
        {
            objetivo.AoProgresso += AtualizarReliquias;
            inscritoObjetivo = true;
        }

        if (!inscritoEventosGlobais)
        {
            ItemColetavel.AoEntrarAlcance += MostrarAviso;
            ItemColetavel.AoSairAlcance += EsconderAviso;
            ItemColetavel.AoConsumirAoColetar += MostrarNotificacaoCura;
            InventarioUI.AoTrocarMoedasPorCura += MostrarNotificacaoTrocaCura;
            PortalProximaFase.AoExibirMensagemPortal += MostrarMensagemPortal;
            PortalProximaFase.AoOcultarMensagemPortal += EsconderMensagemPortal;
            VidaPersonagem.AoJogadorMorrer += ExibirMorte;
            VidaPersonagem.AoJogadorRenascer += EsconderMorte;
            inscritoEventosGlobais = true;
        }
    }

    private void DesinscreverEventos()
    {
        if (inventario != null && inscritoInventario)
        {
            inventario.AoMudar -= AtualizarContadores;
            inventario.AoItemAdicionado -= MostrarNotificacao;
            inscritoInventario = false;
        }

        if (objetivo != null && inscritoObjetivo)
        {
            objetivo.AoProgresso -= AtualizarReliquias;
            inscritoObjetivo = false;
        }

        if (inscritoEventosGlobais)
        {
            ItemColetavel.AoEntrarAlcance -= MostrarAviso;
            ItemColetavel.AoSairAlcance -= EsconderAviso;
            ItemColetavel.AoConsumirAoColetar -= MostrarNotificacaoCura;
            InventarioUI.AoTrocarMoedasPorCura -= MostrarNotificacaoTrocaCura;
            PortalProximaFase.AoExibirMensagemPortal -= MostrarMensagemPortal;
            PortalProximaFase.AoOcultarMensagemPortal -= EsconderMensagemPortal;
            VidaPersonagem.AoJogadorMorrer -= ExibirMorte;
            VidaPersonagem.AoJogadorRenascer -= EsconderMorte;
            inscritoEventosGlobais = false;
        }
    }

    private void AtualizarContadores()
    {
        if (inventario == null) return;

        int totalMoedas = inventario.ContarPorTipo(TipoItem.Moeda);
        int totalReliquias = inventario.ContarPorTipo(TipoItem.Reliquia);
        int metaReliquias = objetivo != null ? objetivo.Meta : 5;

        if (textoMoedas != null)
            textoMoedas.text = $"Moedas: {totalMoedas}";

        if (textoReliquias != null)
            textoReliquias.text = $"Relíquias: {totalReliquias}/{metaReliquias}";

        Debug.Log($"[HUDInventario] HUD Atualizado em tempo real: Moedas={totalMoedas} | Relíquias={totalReliquias}/{metaReliquias}");
    }

    private void AtualizarReliquias(int coletadas, int meta)
    {
        if (textoReliquias != null)
            textoReliquias.text = $"Relíquias: {coletadas}/{meta}";
    }

    private void MostrarAviso(ItemColetavel coletavel)
    {
        if (jogadorMorto)
            return;

        coletavelEmFoco = coletavel;

        if (textoAviso != null)
            textoAviso.text = $"Pressione [{coletavel.TeclaColeta}] para coletar {coletavel.Item.NomeExibicao}";

        if (painelAviso != null)
            painelAviso.SetActive(true);
    }

    private void EsconderAviso(ItemColetavel coletavel)
    {
        // Ignore exits from collectibles that are not the one being displayed
        if (coletavel != coletavelEmFoco)
            return;

        coletavelEmFoco = null;

        if (!jogadorMorto && painelAviso != null)
            painelAviso.SetActive(false);
    }

    private void MostrarMensagemPortal(string mensagem)
    {
        if (jogadorMorto)
            return;

        if (textoAviso != null)
            textoAviso.text = mensagem;

        if (painelAviso != null)
            painelAviso.SetActive(true);
    }

    private void EsconderMensagemPortal()
    {
        if (jogadorMorto || coletavelEmFoco != null)
            return;

        if (painelAviso != null)
            painelAviso.SetActive(false);

        if (textoAviso != null)
            textoAviso.text = string.Empty;
    }

    private void ExibirMorte()
    {
        jogadorMorto = true;
        coletavelEmFoco = null;

        if (textoAviso != null)
            textoAviso.text = "<color=#FF3333><b>💀 VOCÊ FOI ELIMINADO!</b></color>\nPressione <b>[R]</b> para Renascer";

        if (painelAviso != null)
            painelAviso.SetActive(true);
    }

    private void EsconderMorte()
    {
        jogadorMorto = false;

        if (painelAviso != null)
            painelAviso.SetActive(false);

        if (textoAviso != null)
            textoAviso.text = string.Empty;
    }

    private void MostrarNotificacao(ItemDados item, int quantidade)
    {
        if (textoNotificacao == null)
            return;

        if (rotinaNotificacao != null)
            StopCoroutine(rotinaNotificacao);

        rotinaNotificacao = StartCoroutine(RotinaNotificacao($"+{quantidade} {item.NomeExibicao}"));
    }

    private void MostrarNotificacaoCura(ItemDados item)
    {
        if (textoNotificacao == null || item == null)
            return;

        if (rotinaNotificacao != null)
            StopCoroutine(rotinaNotificacao);

        int cura = Mathf.RoundToInt(item.ValorCura);
        rotinaNotificacao = StartCoroutine(RotinaNotificacao($"+{cura} HP ({item.NomeExibicao})"));
    }

    private void MostrarNotificacaoTrocaCura(int moedasGastas, float curaAplicada)
    {
        if (textoNotificacao == null)
            return;

        if (rotinaNotificacao != null)
            StopCoroutine(rotinaNotificacao);

        int cura = Mathf.RoundToInt(curaAplicada);
        rotinaNotificacao = StartCoroutine(RotinaNotificacao($"+{cura} HP (-{moedasGastas} Moedas)"));
    }

    private IEnumerator RotinaNotificacao(string mensagem)
    {
        textoNotificacao.text = mensagem;
        yield return new WaitForSecondsRealtime(duracaoNotificacao);
        textoNotificacao.text = string.Empty;
        rotinaNotificacao = null;
    }
}
