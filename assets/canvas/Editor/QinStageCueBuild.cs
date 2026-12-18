using System;
using System.IO;
using System.Linq;
using QinCanvasKit;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build;
using UnityEngine;

// Runs before the Addressables package's player processor (order 1).
public sealed class QinStageCueBuild : BuildPlayerProcessor
{
    private const string INPUT = "Assets/Resources/QinStageMotion.json";
    private const string STAGED = "qin-cue-source.json";
    private const string ROOT = "Assets/QinStageCues";
    public override int callbackOrder => -10;

    [InitializeOnLoadMethod]
    private static void Preview()
    {
        // Set up Fast Mode before the package's own ExitingEditMode hook runs.
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !File.Exists(STAGED) && File.Exists(INPUT))
                Prepare(EditorUserBuildSettings.activeBuildTarget);
        };
    }

    public override void PrepareForBuild(BuildPlayerContext _context)
    {
        Prepare(EditorUserBuildSettings.activeBuildTarget);
    }

    public static string Compile(QinStageMotion _plan, string _key)
    {
        var strokes = _plan.direction.strokes.Where(s => s.cue != "Idle").ToArray();
        QinStageCueBank.Content content = new QinStageCueBank.Content { schema = 1, key = _key, source = _plan.sourceSha, strokes = strokes };
        string json = JsonUtility.ToJson(content);
        if (QinStageCueBank.Decode(json, _plan.sourceSha, _key) == null)
            throw new BuildFailedException("Invalid event bank for " + _key);
        return json;
    }

    private static void Prepare(BuildTarget _target)
    {
        var plan = JsonUtility.FromJson<QinStageMotion>(File.ReadAllText(File.Exists(STAGED) ? STAGED : INPUT));
        if (plan?.direction?.strokes == null || !plan.direction.strokes.Any(s => s.cue != "Idle")) return;
        var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
        if (settings == null) throw new BuildFailedException("Missing local Addressables settings");
        settings.CatalogRequestsTimeout = 4;
        settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
        bool web = _target == BuildTarget.WebGL;
        if (!AssetDatabase.IsValidFolder(ROOT)) AssetDatabase.CreateFolder("Assets", "QinStageCues");
        Configure(settings, QinStageCueBank.WEB, plan, web);
        Configure(settings, QinStageCueBank.NATIVE, plan, !web);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }

    private static void Configure(AddressableAssetSettings _settings, string _key, QinStageMotion _plan, bool _active)
    {
        string path = ROOT + "/" + _key + ".json";
        string json = Compile(_plan, _key);
        if (!File.Exists(path) || File.ReadAllText(path) != json)
        {
            File.WriteAllText(path, json);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
        var group = _settings.FindGroup(_key) ?? _settings.CreateGroup(_key, false, false, false, null,
            typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
        var schema = group.GetSchema<BundledAssetGroupSchema>();
        schema.BuildPath.SetVariableByName(_settings, AddressableAssetSettings.kLocalBuildPath);
        schema.LoadPath.SetVariableByName(_settings, AddressableAssetSettings.kLocalLoadPath);
        schema.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
        schema.IncludeInBuild = _active;
        schema.IncludeGUIDInCatalog = false;
        schema.IncludeLabelsInCatalog = false;
        schema.UseAssetBundleCrc = true;
        schema.Timeout = 4;
        schema.RetryCount = 0;
        var entry = _settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), group);
        entry.address = _key;
        EditorUtility.SetDirty(group);
        EditorUtility.SetDirty(schema);
        Debug.Log($"[QinStageFx] local={_key} active={_active} bytes={json.Length}");
    }
}
