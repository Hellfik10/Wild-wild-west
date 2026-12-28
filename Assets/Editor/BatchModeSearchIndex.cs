using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Search;
using UnityEngine;

internal sealed class BatchModeSearchIndex : AssetPostprocessor
{
    private const string DEFAULT_INDEX_PATH = "UserSettings/Search.index";

    private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
        string[] movedAssets, string[] movedFromAssetPaths, bool didDomainReload)
    {
        if (!didDomainReload || !Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess())
        {
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(DEFAULT_INDEX_PATH))
        {
            return;
        }

        // Unity 6.3 skips first-time index creation once a batch command starts Play Mode.
        _ = SearchService.EnumerateDatabases().FirstOrDefault();
    }
}
