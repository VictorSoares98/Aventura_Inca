using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Utilitário Editor da Etapa 6 para auditoria completa das cenas oficiais,
/// contratos P1/P2, dependências reais de assets e limpeza segura de sobras órfãs.
/// </summary>
public static class AuditorQualidadeP2
{
    private const string PathRelatorio = "Logs/Relatorio_Auditoria_Etapa6.md";

    private static readonly string[] CenasOficiais =
    {
        "Assets/_Project/Scenes/Cena_MenuPrincipal.unity",
        "Assets/_Project/Scenes/Cena_principal.unity",
        "Assets/_Project/Scenes/Cena_Fase2_Ruinas.unity",
        "Assets/_Project/Scenes/Cena_Fase3_Nave.unity"
    };

    private static readonly string[] CenasAuditadas =
    {
        "Assets/_Project/Scenes/Cena_MenuPrincipal.unity",
        "Assets/_Project/Scenes/Cena_principal.unity",
        "Assets/_Project/Scenes/Cena_Fase2_Ruinas.unity",
        "Assets/_Project/Scenes/Cena_Fase3_Nave.unity",
        "Assets/_Project/Scenes/Cena_Coletaveis_Inventario.unity"
    };

    private static readonly string[] ItensSoltosParaAvaliacao =
    {
        "Assets/_Recovery",
        "Assets/_Project/Scripts/New Material.mat",
        "Assets/_Project/Animations/AC_TouroCibernetico.controller",
        "Assets/26118-2114-21492-1-10-20231122.pdf",
        "Assets/Mat_Dano.mat",
        "Assets/Readme.asset",
        "Assets/QuadradoLiso.png",
        "Assets/_Project/Scripts/Health.cs",
        "Assets/_Project/Scripts/IDamageable.cs"
    };

    private static readonly string[] SobrasSegurasParaLimpeza =
    {
        "Assets/_Recovery",
        "Assets/_Project/Scripts/New Material.mat",
        "Assets/_Project/Animations/AC_TouroCibernetico.controller",
        "Assets/26118-2114-21492-1-10-20231122.pdf",
        "Assets/Mat_Dano.mat",
        "Assets/Readme.asset",
        "Assets/_Project/Scripts/Health.cs",
        "Assets/_Project/Scripts/IDamageable.cs"
    };

    private sealed class ResultadoCena
    {
        public string Caminho;
        public bool Existe;
        public bool EhMenu;
        public int ObjetosAnalisados;
        public readonly List<string> MissingScripts = new List<string>();
        public readonly List<string> MissingPrefabs = new List<string>();
        public readonly List<string> MissingMeshes = new List<string>();
        public readonly List<string> MissingMaterials = new List<string>();
        public readonly List<string> MissingControllers = new List<string>();
        public readonly List<string> MissingAvatars = new List<string>();
        public bool TemPlayer;
        public bool TemCameraPrincipal;
        public bool TemMusicaLoop;
        public bool TemControlesMobile;
        public bool TemPortalOuVitoria;
        public int TotalColetaveis;
        public int TotalInimigos;

        public int TotalProblemasIntegridade =>
            MissingScripts.Count +
            MissingPrefabs.Count +
            MissingMeshes.Count +
            MissingMaterials.Count +
            MissingControllers.Count;
    }

    private sealed class EstatisticaPasta
    {
        public string Pasta;
        public int TotalArquivos;
        public int ArquivosUsados;
        public long BytesTotais;
        public long BytesUsados;
    }

    [MenuItem("Aventura Inca/17. Auditar Cenas Oficiais e Assets (Etapa 6)", false, 170)]
    public static void ExecutarAuditoriaCompleta()
    {
        if (EmPlayMode("Auditoria Etapa 6"))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string cenaOriginal = SceneManager.GetActiveScene().path;
        StringBuilder relatorio = new StringBuilder();
        relatorio.AppendLine("# Relatório de Auditoria — Etapa 6 (Entrega P2)");
        relatorio.AppendLine();
        relatorio.AppendLine($"> **Gerado em:** {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        relatorio.AppendLine();

        int problemasBuild = 0;
        int problemasCenas = 0;
        int avisosContratos = 0;
        int avisosAvatars = 0;
        HashSet<string> prefabsDistintosJogaveis = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        List<ResultadoCena> resultadosCenas = new List<ResultadoCena>();

        try
        {
            EditorUtility.DisplayProgressBar("Aventura Inca", "Auditando Build Settings...", 0.1f);
            problemasBuild = AuditarBuildSettings(relatorio);

            List<string> cenasExistentes = ColetarCenasExistentes();
            for (int i = 0; i < CenasAuditadas.Length; i++)
            {
                string caminhoCena = CenasAuditadas[i];
                float progresso = 0.15f + 0.55f * ((i + 1f) / CenasAuditadas.Length);
                EditorUtility.DisplayProgressBar(
                    "Aventura Inca",
                    $"Auditando cena '{Path.GetFileNameWithoutExtension(caminhoCena)}'...",
                    progresso);

                ResultadoCena resultado = AuditarCena(caminhoCena, prefabsDistintosJogaveis);
                resultadosCenas.Add(resultado);

                if (!resultado.Existe)
                {
                    if (Array.IndexOf(CenasOficiais, caminhoCena) >= 0)
                        problemasCenas++;
                    continue;
                }

                problemasCenas += resultado.TotalProblemasIntegridade;
                avisosAvatars += resultado.MissingAvatars.Count;

                if (!resultado.EhMenu)
                {
                    if (!resultado.TemPlayer) avisosContratos++;
                    if (!resultado.TemCameraPrincipal) avisosContratos++;
                    if (!resultado.TemMusicaLoop) avisosContratos++;
                    if (!resultado.TemControlesMobile) avisosContratos++;
                    if (!resultado.TemPortalOuVitoria) avisosContratos++;
                }
            }

            EscreverSecaoCenas(relatorio, resultadosCenas, prefabsDistintosJogaveis);

            EditorUtility.DisplayProgressBar("Aventura Inca", "Mapeando dependências reais dos assets...", 0.85f);
            HashSet<string> dependencias = ColetarDependenciasCenas(cenasExistentes);
            AuditarPastasExternas(relatorio, dependencias);
            AuditarItensSoltos(relatorio, dependencias);

            GarantirPastaLogs();
            File.WriteAllText(PathRelatorio, relatorio.ToString(), new UTF8Encoding(false));
        }
        finally
        {
            RestaurarCenaOriginal(cenaOriginal);
            EditorUtility.ClearProgressBar();
        }

        string resumo =
            $"Build Settings (problemas): {problemasBuild}\n" +
            $"Integridade das Cenas (Missing Script/Prefab/Mesh/Mat/Ctrl): {problemasCenas}\n" +
            $"Alertas de Contrato P1/P2 nas fases: {avisosContratos}\n" +
            $"Animators não-UI sem Avatar: {avisosAvatars}\n" +
            $"Assets/Prefabs distintos nas cenas jogáveis (P1 >= 20): {prefabsDistintosJogaveis.Count}\n\n" +
            $"Relatório completo salvo em:\n{PathRelatorio}";

        if (problemasBuild == 0 && problemasCenas == 0 && avisosContratos == 0 && prefabsDistintosJogaveis.Count >= 20)
            Debug.Log($"[AuditorQualidadeP2] Auditoria concluída sem bloqueios.\n{resumo}");
        else
            Debug.LogWarning($"[AuditorQualidadeP2] Auditoria concluída com apontamentos.\n{resumo}");

        EditorUtility.DisplayDialog("Auditoria Etapa 6 Concluída", resumo, "OK");
    }

    [MenuItem("Aventura Inca/18. Limpar Sobras Temporárias Sem Referência (Seguro)", false, 180)]
    public static void LimparSobrasSemReferencia()
    {
        if (EmPlayMode("Limpeza Segura"))
            return;

        List<string> cenasExistentes = ColetarCenasExistentes();
        if (cenasExistentes.Count == 0)
        {
            EditorUtility.DisplayDialog("Aviso", "Nenhuma cena de referência encontrada para validar dependências.", "OK");
            return;
        }

        EditorUtility.DisplayProgressBar("Aventura Inca", "Calculando dependências vivas das cenas...", 0.4f);
        HashSet<string> dependencias;
        try
        {
            dependencias = ColetarDependenciasCenas(cenasExistentes);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        List<string> aprovadosParaLixeira = new List<string>();
        List<string> protegidosPorUso = new List<string>();

        for (int i = 0; i < SobrasSegurasParaLimpeza.Length; i++)
        {
            string caminho = SobrasSegurasParaLimpeza[i];
            if (!CaminhoExiste(caminho))
                continue;

            if (EstaReferenciado(caminho, dependencias))
                protegidosPorUso.Add(caminho);
            else
                aprovadosParaLixeira.Add(caminho);
        }

        if (aprovadosParaLixeira.Count == 0)
        {
            string msg = "Nenhuma sobra órfã segura pendente de limpeza.";
            if (protegidosPorUso.Count > 0)
                msg += $"\n\nItens protegidos (referenciados): {protegidosPorUso.Count}";
            EditorUtility.DisplayDialog("Limpeza Segura — Nada a Remover", msg, "OK");
            return;
        }

        StringBuilder listaPreview = new StringBuilder();
        listaPreview.AppendLine("Os seguintes itens confirmados com ZERO referência nas cenas serão movidos para a Lixeira do sistema:");
        listaPreview.AppendLine();
        foreach (string item in aprovadosParaLixeira)
            listaPreview.AppendLine($"• {item}");

        if (protegidosPorUso.Count > 0)
        {
            listaPreview.AppendLine();
            listaPreview.AppendLine("Protegidos por estarem em uso:");
            foreach (string prot in protegidosPorUso)
                listaPreview.AppendLine($"• {prot}");
        }

        if (!EditorUtility.DisplayDialog("Confirmar Limpeza Segura (Lixeira)", listaPreview.ToString(), "Mover para Lixeira", "Cancelar"))
            return;

        int removidos = 0;
        List<string> falhas = new List<string>();
        foreach (string item in aprovadosParaLixeira)
        {
            if (AssetDatabase.MoveAssetToTrash(item))
                removidos++;
            else
                falhas.Add(item);
        }

        AssetDatabase.Refresh();

        string resultado = $"Itens movidos para a Lixeira com sucesso: {removidos}/{aprovadosParaLixeira.Count}.";
        if (falhas.Count > 0)
            resultado += "\n\nFalha ao mover:\n• " + string.Join("\n• ", falhas);

        Debug.Log($"[AuditorQualidadeP2] {resultado}");
        EditorUtility.DisplayDialog("Limpeza Segura Concluída", resultado, "OK");
    }

    private static bool EmPlayMode(string acao)
    {
        if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Ação Bloqueada em Play Mode",
                $"Saia do Play Mode antes de executar '{acao}'.",
                "OK");
            return true;
        }

        return false;
    }

    private static int AuditarBuildSettings(StringBuilder relatorio)
    {
        relatorio.AppendLine("## 1. Build Settings (Ordem Oficial `0..3`)");
        relatorio.AppendLine();

        EditorBuildSettingsScene[] cenasBuild = EditorBuildSettings.scenes;
        int problemas = 0;

        relatorio.AppendLine("| Índice Esperado | Caminho Esperado | Status no Build Settings |");
        relatorio.AppendLine("| :---: | :--- | :--- |");

        for (int i = 0; i < CenasOficiais.Length; i++)
        {
            string esperada = CenasOficiais[i];
            string status;

            if (!File.Exists(esperada))
            {
                status = "ERRO — Arquivo `.unity` ausente no disco";
                problemas++;
            }
            else if (i < cenasBuild.Length &&
                     string.Equals(NormalizarCaminho(cenasBuild[i].path), esperada, StringComparison.OrdinalIgnoreCase))
            {
                if (cenasBuild[i].enabled)
                {
                    status = "OK (Habilitada na posição correta)";
                }
                else
                {
                    status = "ERRO — Registrada na posição correta, mas DESABILITADA";
                    problemas++;
                }
            }
            else
            {
                status = "ERRO — Ausente ou fora da ordem esperada";
                problemas++;
            }

            relatorio.AppendLine($"| `{i}` | `{esperada}` | {status} |");
        }

        if (cenasBuild.Length != CenasOficiais.Length)
        {
            relatorio.AppendLine();
            relatorio.AppendLine($"> **Aviso:** Total de entradas em `EditorBuildSettings.scenes`: `{cenasBuild.Length}` (esperado: `{CenasOficiais.Length}`).");
        }

        relatorio.AppendLine();
        return problemas;
    }

    private static ResultadoCena AuditarCena(string caminhoCena, HashSet<string> prefabsDistintosJogaveis)
    {
        ResultadoCena res = new ResultadoCena
        {
            Caminho = caminhoCena,
            Existe = File.Exists(caminhoCena),
            EhMenu = caminhoCena.EndsWith("Cena_MenuPrincipal.unity", StringComparison.OrdinalIgnoreCase)
        };

        if (!res.Existe)
            return res;

        Scene cena = EditorSceneManager.OpenScene(caminhoCena, OpenSceneMode.Single);
        GameObject[] raizes = cena.GetRootGameObjects();

        for (int i = 0; i < raizes.Length; i++)
            InspecionarHierarquiaRecursiva(raizes[i], string.Empty, res, prefabsDistintosJogaveis);

        if (!res.EhMenu)
        {
            res.TemPlayer = GameObject.FindWithTag("Player") != null;
            res.TemCameraPrincipal = Camera.main != null;
            res.TemControlesMobile = UnityEngine.Object.FindFirstObjectByType<ControladorControlesMobile>(FindObjectsInactive.Include) != null;
            res.TemPortalOuVitoria =
                UnityEngine.Object.FindFirstObjectByType<PortalProximaFase>(FindObjectsInactive.Include) != null ||
                UnityEngine.Object.FindFirstObjectByType<TelaVitoriaUI>(FindObjectsInactive.Include) != null;
            res.TotalColetaveis = UnityEngine.Object.FindObjectsByType<ItemColetavel>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            res.TotalInimigos = UnityEngine.Object.FindObjectsByType<InimigoPerseguidor>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

            AudioSource[] fontesAudio = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < fontesAudio.Length; i++)
            {
                AudioSource src = fontesAudio[i];
                if (src != null && src.loop && src.clip != null)
                {
                    res.TemMusicaLoop = true;
                    break;
                }
            }
        }
        else
        {
            AudioSource[] fontesAudio = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < fontesAudio.Length; i++)
            {
                AudioSource src = fontesAudio[i];
                if (src != null && src.loop && src.clip != null)
                {
                    res.TemMusicaLoop = true;
                    break;
                }
            }
        }

        return res;
    }

    private static void InspecionarHierarquiaRecursiva(
        GameObject go,
        string caminhoPai,
        ResultadoCena res,
        HashSet<string> prefabsDistintosJogaveis)
    {
        if (go == null)
            return;

        res.ObjetosAnalisados++;
        string caminhoObj = string.IsNullOrEmpty(caminhoPai) ? go.name : $"{caminhoPai}/{go.name}";

        int missingScripts = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
        if (missingScripts > 0)
            res.MissingScripts.Add($"{caminhoObj} ({missingScripts}x)");

        if (PrefabUtility.IsPrefabAssetMissing(go))
            res.MissingPrefabs.Add(caminhoObj);

        if (!res.EhMenu && PrefabUtility.IsAnyPrefabInstanceRoot(go))
        {
            GameObject fonte = PrefabUtility.GetCorrespondingObjectFromOriginalSource(go);
            if (fonte != null)
            {
                string pathAsset = AssetDatabase.GetAssetPath(fonte);
                if (!string.IsNullOrEmpty(pathAsset))
                    prefabsDistintosJogaveis.Add(pathAsset);
            }
        }

        MeshFilter meshFilter = go.GetComponent<MeshFilter>();
        if (meshFilter != null && meshFilter.sharedMesh == null)
            res.MissingMeshes.Add($"{caminhoObj} (MeshFilter)");

        SkinnedMeshRenderer skinned = go.GetComponent<SkinnedMeshRenderer>();
        if (skinned != null && skinned.sharedMesh == null)
            res.MissingMeshes.Add($"{caminhoObj} (SkinnedMeshRenderer)");

        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null)
        {
            Material[] materiais = renderer.sharedMaterials;
            if (materiais == null || materiais.Length == 0)
            {
                res.MissingMaterials.Add($"{caminhoObj} (sem array de materiais)");
            }
            else
            {
                for (int i = 0; i < materiais.Length; i++)
                {
                    if (materiais[i] == null)
                    {
                        res.MissingMaterials.Add($"{caminhoObj} (slot {i})");
                        break;
                    }
                }
            }
        }

        Animator anim = go.GetComponent<Animator>();
        if (anim != null && go.activeInHierarchy)
        {
            if (anim.runtimeAnimatorController == null)
                res.MissingControllers.Add(caminhoObj);

            bool ehUI = go.GetComponent<RectTransform>() != null || go.layer == 5;
            if (!ehUI && anim.avatar == null)
                res.MissingAvatars.Add(caminhoObj);
        }

        Transform t = go.transform;
        for (int i = 0; i < t.childCount; i++)
            InspecionarHierarquiaRecursiva(t.GetChild(i).gameObject, caminhoObj, res, prefabsDistintosJogaveis);
    }

    private static void EscreverSecaoCenas(
        StringBuilder relatorio,
        List<ResultadoCena> resultados,
        HashSet<string> prefabsDistintosJogaveis)
    {
        relatorio.AppendLine("## 2. Integridade das Cenas e Contratos P1/P2");
        relatorio.AppendLine();
        relatorio.AppendLine($"- **Prefabs/Assets distintos instanciados nas cenas jogáveis (Requisito P1 >= 20):** `{prefabsDistintosJogaveis.Count}`");
        relatorio.AppendLine();

        for (int i = 0; i < resultados.Count; i++)
        {
            ResultadoCena res = resultados[i];
            relatorio.AppendLine($"### `{res.Caminho}`");
            if (!res.Existe)
            {
                relatorio.AppendLine("- **Status:** Arquivo não encontrado no disco.");
                relatorio.AppendLine();
                continue;
            }

            relatorio.AppendLine($"- **Objetos analisados:** `{res.ObjetosAnalisados}`");
            relatorio.AppendLine($"- **Missing Scripts:** `{res.MissingScripts.Count}` | **Missing Prefabs:** `{res.MissingPrefabs.Count}` | **Missing Meshes:** `{res.MissingMeshes.Count}` | **Missing Materials:** `{res.MissingMaterials.Count}` | **Missing Animator Controllers:** `{res.MissingControllers.Count}` | **Animators não-UI sem Avatar:** `{res.MissingAvatars.Count}`");

            if (!res.EhMenu)
            {
                relatorio.AppendLine(
                    $"- **Contratos da Fase:** Player (`Tag: Player`)={SimNao(res.TemPlayer)}, Camera.main={SimNao(res.TemCameraPrincipal)}, Música Loop={SimNao(res.TemMusicaLoop)}, Controles Mobile={SimNao(res.TemControlesMobile)}, Portal/Vitória={SimNao(res.TemPortalOuVitoria)}, Coletáveis=`{res.TotalColetaveis}`, Inimigos=`{res.TotalInimigos}`");
            }
            else
            {
                relatorio.AppendLine($"- **Música de Fundo em Loop:** {SimNao(res.TemMusicaLoop)}");
            }

            AcrescentarDetalhesLista(relatorio, "Missing Scripts", res.MissingScripts);
            AcrescentarDetalhesLista(relatorio, "Missing Prefabs", res.MissingPrefabs);
            AcrescentarDetalhesLista(relatorio, "Missing Meshes", res.MissingMeshes);
            AcrescentarDetalhesLista(relatorio, "Missing Materials", res.MissingMaterials);
            AcrescentarDetalhesLista(relatorio, "Missing Animator Controllers", res.MissingControllers);
            AcrescentarDetalhesLista(relatorio, "Animators não-UI sem Avatar", res.MissingAvatars);
            relatorio.AppendLine();
        }
    }

    private static void AcrescentarDetalhesLista(StringBuilder sb, string titulo, List<string> itens)
    {
        if (itens == null || itens.Count == 0)
            return;

        sb.AppendLine($"  - *{titulo}:*");
        int limite = Mathf.Min(itens.Count, 25);
        for (int i = 0; i < limite; i++)
            sb.AppendLine($"    - `{itens[i]}`");

        if (itens.Count > limite)
            sb.AppendLine($"    - *... e mais {itens.Count - limite} ocorrência(s).*");
    }

    private static void AuditarPastasExternas(StringBuilder relatorio, HashSet<string> dependencias)
    {
        relatorio.AppendLine("## 3. Auditoria de Pastas Externas (`Assets/*` exceto `_Project`)");
        relatorio.AppendLine();
        relatorio.AppendLine("| Pasta | Arquivos Totais | Arquivos Usados nas Cenas | Tamanho Total (MB) | Tamanho Usado (MB) |");
        relatorio.AppendLine("| :--- | :---: | :---: | :---: | :---: |");

        if (!Directory.Exists("Assets"))
            return;

        string[] subpastas = Directory.GetDirectories("Assets");
        Array.Sort(subpastas, StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < subpastas.Length; i++)
        {
            string nomePasta = Path.GetFileName(subpastas[i]);
            if (string.Equals(nomePasta, "_Project", StringComparison.OrdinalIgnoreCase))
                continue;

            EstatisticaPasta stats = new EstatisticaPasta { Pasta = $"Assets/{nomePasta}" };
            string[] arquivos = Directory.GetFiles(subpastas[i], "*", SearchOption.AllDirectories);

            for (int j = 0; j < arquivos.Length; j++)
            {
                string arq = arquivos[j];
                if (arq.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    continue;

                string caminhoUnity = NormalizarCaminho(arq);
                long tamanho = new FileInfo(arq).Length;

                stats.TotalArquivos++;
                stats.BytesTotais += tamanho;

                if (dependencias.Contains(caminhoUnity))
                {
                    stats.ArquivosUsados++;
                    stats.BytesUsados += tamanho;
                }
            }

            relatorio.AppendLine(
                string.Format(
                    CultureInfo.InvariantCulture,
                    "| `{0}` | {1} | {2} | {3:F2} | {4:F2} |",
                    stats.Pasta,
                    stats.TotalArquivos,
                    stats.ArquivosUsados,
                    stats.BytesTotais / (1024.0 * 1024.0),
                    stats.BytesUsados / (1024.0 * 1024.0)));
        }

        relatorio.AppendLine();
    }

    private static void AuditarItensSoltos(StringBuilder relatorio, HashSet<string> dependencias)
    {
        relatorio.AppendLine("## 4. Arquivos Soltos e Legados Conhecidos");
        relatorio.AppendLine();
        relatorio.AppendLine("| Caminho | Status |");
        relatorio.AppendLine("| :--- | :--- |");

        for (int i = 0; i < ItensSoltosParaAvaliacao.Length; i++)
        {
            string caminho = ItensSoltosParaAvaliacao[i];
            string status;

            if (!CaminhoExiste(caminho))
                status = "INEXISTENTE";
            else if (EstaReferenciado(caminho, dependencias))
                status = "USADO";
            else
                status = "SEM REFERÊNCIA";

            relatorio.AppendLine($"| `{caminho}` | **{status}** |");
        }

        relatorio.AppendLine();
    }

    private static List<string> ColetarCenasExistentes()
    {
        List<string> existentes = new List<string>();
        for (int i = 0; i < CenasAuditadas.Length; i++)
        {
            if (File.Exists(CenasAuditadas[i]))
                existentes.Add(CenasAuditadas[i]);
        }

        return existentes;
    }

    private static HashSet<string> ColetarDependenciasCenas(List<string> cenasExistentes)
    {
        HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (cenasExistentes == null || cenasExistentes.Count == 0)
            return set;

        string[] deps = AssetDatabase.GetDependencies(cenasExistentes.ToArray(), true);
        for (int i = 0; i < deps.Length; i++)
        {
            if (!string.IsNullOrEmpty(deps[i]))
                set.Add(NormalizarCaminho(deps[i]));
        }

        return set;
    }

    private static bool CaminhoExiste(string caminho)
    {
        return File.Exists(caminho) || Directory.Exists(caminho);
    }

    private static bool EstaReferenciado(string caminho, HashSet<string> dependencias)
    {
        string normalizado = NormalizarCaminho(caminho);
        if (File.Exists(caminho))
            return dependencias.Contains(normalizado);

        if (Directory.Exists(caminho))
        {
            string[] arquivos = Directory.GetFiles(caminho, "*", SearchOption.AllDirectories);
            for (int i = 0; i < arquivos.Length; i++)
            {
                if (arquivos[i].EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (dependencias.Contains(NormalizarCaminho(arquivos[i])))
                    return true;
            }
        }

        return false;
    }

    private static void RestaurarCenaOriginal(string cenaOriginal)
    {
        if (!string.IsNullOrEmpty(cenaOriginal) && File.Exists(cenaOriginal))
        {
            if (!string.Equals(NormalizarCaminho(SceneManager.GetActiveScene().path), NormalizarCaminho(cenaOriginal), StringComparison.OrdinalIgnoreCase))
                EditorSceneManager.OpenScene(cenaOriginal, OpenSceneMode.Single);
        }
    }

    private static void GarantirPastaLogs()
    {
        string dir = Path.GetDirectoryName(PathRelatorio);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);
    }

    private static string NormalizarCaminho(string caminho)
    {
        return string.IsNullOrEmpty(caminho) ? string.Empty : caminho.Replace('\\', '/');
    }

    private static string SimNao(bool valor)
    {
        return valor ? "Sim" : "**NÃO**";
    }
}
