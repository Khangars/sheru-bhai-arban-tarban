using UnityEditor;
using UnityEngine;

namespace SheruBhai.EditorTools
{
    /// <summary>
    /// Character FBX files (Resources/Models/*_anim.fbx) are auto-rigged on the Quaternius CC0 skeleton
    /// with baked clips. Import them as Legacy so the runtime can play clips by name without a controller.
    /// </summary>
    public class ModelImport : AssetPostprocessor
    {
        static bool IsCharacter(string p) =>
            p.Replace('\\', '/').Contains("SheruBhai/Resources/Models/") && p.EndsWith("_anim.fbx");

        void OnPreprocessModel()
        {
            if (!IsCharacter(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Legacy;
            mi.importAnimation = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.importCameras = false;
            mi.importLights = false;
            mi.meshCompression = ModelImporterMeshCompression.Medium;
        }

        void OnPreprocessAnimation()
        {
            if (!IsCharacter(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                bool loop = c.name.Contains("Loop");
                c.loopTime = loop;
                c.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            }
            mi.clipAnimations = clips;
        }
    }
}
