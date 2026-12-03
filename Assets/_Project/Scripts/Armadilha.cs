using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

public class Armadilha : MonoBehaviour
{
    [Header("Configuração de Dano")]
    [SerializeField] private float dano = 20f;

    [Tooltip("Intervalo mínimo entre ativações consecutivas para evitar dano duplicado ao encostar na borda.")]
    [SerializeField, Min(0.1f)] private float cooldownDano = 1.2f;

    [Tooltip("Destruir o objeto após causar dano? (Ex: um projétil ou espinho que quebra)")]
    [SerializeField] private bool destruirAoTocar = false;

    [Header("Visibilidade no Terreno")]
    [Tooltip("Alinha a armadilha à inclinação do terreno e garante que o modelo 3D fique sempre visível acima da areia.")]
    [SerializeField] private bool autoAlinharNoTerreno = true;
    [SerializeField, Range(0.02f, 0.40f)] private float elevacaoAcimaDoSolo = 0.16f;
    [Tooltip("Exibe uma placa 3D de 'DANGER' acima da grama para identificar a armadilha.")]
    [SerializeField] private bool exibirPlacaDanger = true;
    [SerializeField, Range(0.5f, 1.8f)] private float alturaPlacaDanger = 0.95f;

    [Header("Áudio")]
    [SerializeField] private AudioClip somAtivacao;
    [SerializeField, Range(0f, 1f)] private float volumeSom = 0.85f;

    private float proximoDanoPermitido;

    private void Start()
    {
        if (autoAlinharNoTerreno)
            AjustarVisibilidadeNoTerreno();

        AjustarTriggerAoModelo();

        if (exibirPlacaDanger)
            CriarPlacaDanger();
    }

    private void CriarPlacaDanger()
    {
        if (transform.Find("Placa_Danger_Armadilha") != null)
            return;

        GameObject raizPlaca = new GameObject("Placa_Danger_Armadilha");
        raizPlaca.transform.SetParent(transform, false);
        raizPlaca.transform.localPosition = new Vector3(0.65f, 0f, 0f);
        raizPlaca.transform.localRotation = Quaternion.identity;

        Material matHaste = CriarMaterialUnlit(new Color(0.22f, 0.22f, 0.24f, 1f));
        Material matBorda = CriarMaterialUnlit(new Color(0.85f, 0.12f, 0.08f, 1f));
        Material matFundo = CriarMaterialUnlit(new Color(0.98f, 0.78f, 0.08f, 1f));

        // Haste fina fincada ao lado da placa da armadilha
        GameObject haste = CriarPecaSemColisor(PrimitiveType.Cylinder, "Haste", raizPlaca.transform, matHaste);
        haste.transform.localPosition = new Vector3(0f, alturaPlacaDanger * 0.5f, 0f);
        haste.transform.localScale = new Vector3(0.055f, alturaPlacaDanger * 0.5f, 0.055f);

        // Moldura vermelha da placa
        GameObject borda = CriarPecaSemColisor(PrimitiveType.Cube, "Borda_Vermelha", raizPlaca.transform, matBorda);
        borda.transform.localPosition = new Vector3(0f, alturaPlacaDanger, 0f);
        borda.transform.localScale = new Vector3(1.06f, 0.48f, 0.045f);

        // Fundo amarelo de alerta
        GameObject fundo = CriarPecaSemColisor(PrimitiveType.Cube, "Fundo_Amarelo", raizPlaca.transform, matFundo);
        fundo.transform.localPosition = new Vector3(0f, alturaPlacaDanger, 0f);
        fundo.transform.localScale = new Vector3(0.96f, 0.38f, 0.058f);

        // Texto "DANGER" nos dois lados da placa (legível de qualquer direção)
        CriarTextoPlaca(raizPlaca.transform, "Texto_Frente", new Vector3(0f, alturaPlacaDanger, -0.035f), Quaternion.identity);
        CriarTextoPlaca(raizPlaca.transform, "Texto_Verso", new Vector3(0f, alturaPlacaDanger, 0.035f), Quaternion.Euler(0f, 180f, 0f));
    }

    private static GameObject CriarPecaSemColisor(PrimitiveType tipo, string nome, Transform pai, Material mat)
    {
        GameObject peca = GameObject.CreatePrimitive(tipo);
        peca.name = nome;
        peca.transform.SetParent(pai, false);

        Collider col = peca.GetComponent<Collider>();
        if (col != null)
            Destroy(col);

        Renderer rend = peca.GetComponent<Renderer>();
        if (rend != null)
        {
            if (mat != null)
                rend.sharedMaterial = mat;
            rend.shadowCastingMode = ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        return peca;
    }

    private static void CriarTextoPlaca(Transform pai, string nome, Vector3 posLocal, Quaternion rotLocal)
    {
        GameObject txtObj = new GameObject(nome);
        txtObj.transform.SetParent(pai, false);
        txtObj.transform.localPosition = posLocal;
        txtObj.transform.localRotation = rotLocal;

        TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
        tmp.text = "DANGER";
        tmp.fontSize = 2.3f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.75f, 0.05f, 0.05f, 1f);
        tmp.rectTransform.sizeDelta = new Vector2(0.95f, 0.36f);
    }

    private static Material CriarMaterialUnlit(Color cor)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Unlit/Color")
            ?? Shader.Find("Standard");

        if (shader == null)
            return null;

        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", cor);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", cor);
        return mat;
    }

    private void AjustarVisibilidadeNoTerreno()
    {
        Vector3 pos = transform.position;
        if (!TentarAmostrarTerreno(pos, out float yTerreno, out Vector3 normalTerreno))
            return;

        // Alinha a placa à inclinação da ladeira preservando o giro horizontal (Y)
        float yawAtual = transform.eulerAngles.y;
        Quaternion rotInclinacao = Quaternion.FromToRotation(Vector3.up, normalTerreno);
        transform.rotation = rotInclinacao * Quaternion.Euler(0f, yawAtual, 0f);

        // Garante que a base visual da malha fique acima da areia (nunca enterrada)
        pos.y = yTerreno + elevacaoAcimaDoSolo;
        transform.position = pos;

        Renderer[] renderers = GetComponentsInChildren<Renderer>(false);
        Bounds bounds = default;
        bool temBounds = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled || r.bounds.size == Vector3.zero)
                continue;

            if (!temBounds)
            {
                bounds = r.bounds;
                temBounds = true;
            }
            else
            {
                bounds.Encapsulate(r.bounds);
            }
        }

        if (temBounds)
        {
            float baseMinimaDesejada = yTerreno + elevacaoAcimaDoSolo;
            if (bounds.min.y < baseMinimaDesejada)
            {
                pos.y += (baseMinimaDesejada - bounds.min.y);
                transform.position = pos;
            }
        }
    }

    private void AjustarTriggerAoModelo()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null || !box.isTrigger)
            return;

        // Evita caixa invisível gigante acima da placa: limita o gatilho à área visível da armadilha
        box.size = new Vector3(
            Mathf.Min(box.size.x, 1.85f),
            Mathf.Min(box.size.y, 0.55f),
            Mathf.Min(box.size.z, 1.85f)
        );
        box.center = new Vector3(box.center.x, box.size.y * 0.5f, box.center.z);
    }

    private static bool TentarAmostrarTerreno(Vector3 pos, out float yTerreno, out Vector3 normalTerreno)
    {
        yTerreno = float.NegativeInfinity;
        normalTerreno = Vector3.up;
        bool encontrou = false;

        Terrain[] terrenos = Terrain.activeTerrains;
        if (terrenos == null)
            return false;

        for (int i = 0; i < terrenos.Length; i++)
        {
            Terrain t = terrenos[i];
            if (t == null || !t.gameObject.activeInHierarchy || t.terrainData == null)
                continue;

            Vector3 tPos = t.transform.position;
            Vector3 tSize = t.terrainData.size;
            if (pos.x < tPos.x || pos.x > tPos.x + tSize.x ||
                pos.z < tPos.z || pos.z > tPos.z + tSize.z)
            {
                continue;
            }

            float altura = t.SampleHeight(pos) + tPos.y;
            if (!encontrou || altura > yTerreno)
            {
                yTerreno = altura;
                float normX = Mathf.Clamp01((pos.x - tPos.x) / Mathf.Max(0.01f, tSize.x));
                float normZ = Mathf.Clamp01((pos.z - tPos.z) / Mathf.Max(0.01f, tSize.z));
                normalTerreno = t.terrainData.GetInterpolatedNormal(normX, normZ);
                encontrou = true;
            }
        }

        return encontrou;
    }

    private void OnTriggerEnter(Collider outro)
    {
        if (Time.time < proximoDanoPermitido)
            return;

        if (!outro.CompareTag("Player"))
            return;

        VidaPersonagem vida = outro.GetComponent<VidaPersonagem>() ?? outro.GetComponentInParent<VidaPersonagem>();
        if (vida == null || vida.EstaMorto)
            return;

        proximoDanoPermitido = Time.time + cooldownDano;
        Debug.LogWarning($"[Armadilha] '{name}' atingiu o jogador aplicando {dano} de dano.", this);
        vida.ReceberDano(dano);

        if (somAtivacao != null)
        {
            Vector3 posAudio = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(somAtivacao, posAudio, volumeSom);
        }

        if (destruirAoTocar)
        {
            Destroy(gameObject);
        }
    }
}