using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Utilitário Editor para otimizar texturas, áudios e PlayerSettings exclusivamente
/// para a plataforma Android (mantendo a qualidade original no build Windows .exe).
/// </summary>
public static class OtimizadorBuildAndroid
{
    private const string PlataformaAndroid = "Android";
    private const string PackageNamePadrao = "com.mrdev.aventurainca";

    private static readonly string[] CenasOficiais =
    {
        "Assets/_Project/Scenes/Cena_MenuPrincipal.unity",
        "Assets/_Project/Scenes/Cena_principal.unity",
        "Assets/_Project/Scenes/Cena_Fase2_Ruinas.unity",
        "Assets/_Project/Scenes/Cena_Fase3_Nave.unity"
    };

    [MenuItem("Aventura Inca/19. Otimizar Projeto para Android (.apk Leve)", false, 190)]
    public static void OtimizarParaAndroid()
    {
        if (EmPlayMode("Otimizar Projeto para Android"))
            return;

        bool confirmar = EditorUtility.DisplayDialog(
            "Otimizar Projeto para Android (.apk Leve)",
            "Esta ação aplicará overrides EXCLUSIVOS da plataforma Android apenas nos assets usados pelas 4 cenas oficiais (sem alterar o build Windows .exe):\n\n" +
            "• Texturas 3D: Max 512px + ASTC 8x8 (Normal Maps: ASTC 6x6; Terreno/Skybox: 1024px ASTC 6x6)\n" +
            "• Sprites/UI/TextMesh Pro: preservados sem redução\n" +
            "• Áudios: Vorbis 35% (músicas > 10s em Streaming; SFX curtos em 22050 Hz)\n" +
            "• PlayerSettings Android: Package Name, orientação Landscape, IL2CPP + ARM64 + Strip Engine Code\n\n" +
            "Deseja continuar? (Reversível pelo menu 20.)",
            "Otimizar",
            "Cancelar");

        if (!confirmar)
            return;

        string[] dependencias = ColetarDependenciasCenasOficiais();
        if (dependencias.Length == 0)
        {
            EditorUtility.DisplayDialog("Aviso", "Nenhuma cena oficial encontrada para otimização.", "OK");
            return;
        }

        int texturasOtimizadas = 0;
        int audiosOtimizados = 0;
        List<string> caminhosParaReimportar = new List<string>();

        try
        {
            EditorUtility.DisplayProgressBar("Aventura Inca", "Aplicando PlayerSettings Android...", 0.05f);
            AplicarPlayerSettingsAndroid();

            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < dependencias.Length; i++)
                {
                    string path = dependencias[i];
                    if (i % 15 == 0)
                    {
                        float p = 0.10f + 0.70f * ((float)i / dependencias.Length);
                        EditorUtility.DisplayProgressBar("Aventura Inca", $"Configurando overrides Android ({i + 1}/{dependencias.Length})...", p);
                    }

                    AssetImporter importer = AssetImporter.GetAtPath(path);
                    if (importer == null)
                        continue;

                    if (importer is TextureImporter texImporter)
                    {
                        if (AplicarOverrideTexturaAndroid(path, texImporter))
                        {
                            caminhosParaReimportar.Add(path);
                            texturasOtimizadas++;
                        }
                    }
                    else if (importer is AudioImporter audioImporter)
                    {
                        if (AplicarOverrideAudioAndroid(path, audioImporter))
                        {
                            caminhosParaReimportar.Add(path);
                            audiosOtimizados++;
                        }
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            EditorUtility.DisplayProgressBar("Aventura Inca", "Salvando configurações e reimportando assets...", 0.90f);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        string resumo =
            "Otimização Android concluída com sucesso!\n\n" +
            $"• Texturas 3D otimizadas (override Android): {texturasOtimizadas}\n" +
            $"• Áudios otimizados (override Android): {audiosOtimizados}\n" +
            $"• Package Name Android: {PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)}\n" +
            "• Orientação: Landscape Left / Landscape Right\n" +
            "• Stripping: Strip Engine Code + Managed Stripping Low (ARM64)\n\n" +
            "Dica ao gerar o .apk: em File > Build Profiles, selecione Compression Method = LZ4HC para o menor arquivo possível.";

        Debug.Log($"[OtimizadorBuildAndroid] {resumo}");
        EditorUtility.DisplayDialog("Otimização Android Concluída", resumo, "OK");
    }

    [MenuItem("Aventura Inca/20. Reverter Overrides Android (Restaurar Padrão)", false, 200)]
    public static void ReverterOverridesAndroid()
    {
        if (EmPlayMode("Reverter Overrides Android"))
            return;

        if (!EditorUtility.DisplayDialog(
            "Reverter Overrides Android",
            "Isso removerá os overrides da plataforma Android nas texturas e áudios das 4 cenas oficiais, restaurando o padrão original.\n\nDeseja continuar?",
            "Reverter",
            "Cancelar"))
        {
            return;
        }

        string[] dependencias = ColetarDependenciasCenasOficiais();
        int texturasRevertidas = 0;
        int audiosRevertidos = 0;

        try
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                for (int i = 0; i < dependencias.Length; i++)
                {
                    string path = dependencias[i];
                    if (i % 15 == 0)
                    {
                        float p = (float)i / Mathf.Max(1, dependencias.Length);
                        EditorUtility.DisplayProgressBar("Aventura Inca", $"Revertendo overrides Android ({i + 1}/{dependencias.Length})...", p);
                    }

                    AssetImporter importer = AssetImporter.GetAtPath(path);
                    if (importer is TextureImporter texImporter)
                    {
                        TextureImporterPlatformSettings settings = texImporter.GetPlatformTextureSettings(PlataformaAndroid);
                        if (settings != null && settings.overridden)
                        {
                            settings.overridden = false;
                            texImporter.SetPlatformTextureSettings(settings);
                            texImporter.SaveAndReimport();
                            texturasRevertidas++;
                        }
                    }
                    else if (importer is AudioImporter audioImporter)
                    {
                        if (audioImporter.ContainsSampleSettingsOverride(PlataformaAndroid))
                        {
                            audioImporter.ClearSampleSettingOverride(PlataformaAndroid);
                            audioImporter.SaveAndReimport();
                            audiosRevertidos++;
                        }
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        string resumo = $"Overrides Android revertidos.\n\n• Texturas: {texturasRevertidas}\n• Áudios: {audiosRevertidos}";
        Debug.Log($"[OtimizadorBuildAndroid] {resumo}");
        EditorUtility.DisplayDialog("Reversão Concluída", resumo, "OK");
    }

    private static bool AplicarOverrideTexturaAndroid(string path, TextureImporter importer)
    {
        if (importer.textureType == TextureImporterType.Sprite ||
            importer.textureType == TextureImporterType.GUI ||
            importer.textureType == TextureImporterType.Cursor)
        {
            return false;
        }

        string pathLower = path.Replace('\\', '/').ToLowerInvariant();
        if (pathLower.Contains("/textmesh pro/") || pathLower.Contains("/fonts/"))
            return false;

        int maxSize = 512;
        TextureImporterFormat formato = TextureImporterFormat.ASTC_8x8;

        if (importer.textureType == TextureImporterType.NormalMap)
        {
            maxSize = 512;
            formato = TextureImporterFormat.ASTC_6x6;
        }
        else if (importer.textureShape == TextureImporterShape.TextureCube ||
                 pathLower.Contains("terrain") ||
                 pathLower.Contains("skybox") ||
                 pathLower.Contains("lightmap"))
        {
            maxSize = 1024;
            formato = TextureImporterFormat.ASTC_6x6;
        }

        TextureImporterPlatformSettings atual = importer.GetPlatformTextureSettings(PlataformaAndroid);
        if (atual != null &&
            atual.overridden &&
            atual.maxTextureSize == maxSize &&
            atual.format == formato &&
            atual.compressionQuality == 50 &&
            !atual.crunchedCompression)
        {
            return false;
        }

        TextureImporterPlatformSettings novo = new TextureImporterPlatformSettings
        {
            name = PlataformaAndroid,
            overridden = true,
            maxTextureSize = maxSize,
            format = formato,
            compressionQuality = 50,
            crunchedCompression = false
        };

        importer.SetPlatformTextureSettings(novo);
        importer.SaveAndReimport();
        return true;
    }

    private static bool AplicarOverrideAudioAndroid(string path, AudioImporter importer)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        bool ehMusicaLonga = clip != null && clip.length > 10f;

        AudioImporterSampleSettings desejado = new AudioImporterSampleSettings
        {
            loadType = ehMusicaLonga ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad,
            compressionFormat = AudioCompressionFormat.Vorbis,
            quality = 0.35f,
            sampleRateSetting = ehMusicaLonga
                ? AudioSampleRateSetting.PreserveSampleRate
                : AudioSampleRateSetting.OverrideSampleRate,
            sampleRateOverride = ehMusicaLonga ? 44100u : 22050u
        };

        if (importer.ContainsSampleSettingsOverride(PlataformaAndroid))
        {
            AudioImporterSampleSettings atual = importer.GetOverrideSampleSettings(PlataformaAndroid);
            if (atual.loadType == desejado.loadType &&
                atual.compressionFormat == desejado.compressionFormat &&
                Mathf.Approximately(atual.quality, desejado.quality) &&
                atual.sampleRateSetting == desejado.sampleRateSetting)
            {
                return false;
            }
        }

        importer.SetOverrideSampleSettings(PlataformaAndroid, desejado);
        importer.SaveAndReimport();
        return true;
    }

    private static void AplicarPlayerSettingsAndroid()
    {
        string idAtual = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
        if (string.IsNullOrWhiteSpace(idAtual) ||
            idAtual.StartsWith("com.UnityTechnologies.", StringComparison.OrdinalIgnoreCase))
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageNamePadrao);
        }

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        PlayerSettings.stripEngineCode = true;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
    }

    private static string[] ColetarDependenciasCenasOficiais()
    {
        List<string> cenasExistentes = new List<string>();
        for (int i = 0; i < CenasOficiais.Length; i++)
        {
            if (File.Exists(CenasOficiais[i]))
                cenasExistentes.Add(CenasOficiais[i]);
        }

        if (cenasExistentes.Count == 0)
            return Array.Empty<string>();

        return AssetDatabase.GetDependencies(cenasExistentes.ToArray(), true);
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
}
