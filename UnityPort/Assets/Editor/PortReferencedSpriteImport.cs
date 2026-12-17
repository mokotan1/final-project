using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace CushionChallenge.Editor
{
    /// <summary>Imports GMS sprites into Resources/GameArt with GMS origins, point filtering, and no compression.</summary>
    public static class PortReferencedSpriteImport
    {
        static readonly Regex SpriteToken = new(@"\bspr_[a-z0-9_]+\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex GameArtPath = new(@"GameArt/([A-Za-z0-9_/]+)", RegexOptions.Compiled);

        [MenuItem("CushionChallenge/Import Referenced GMS Sprites")]
        public static void ImportReferenced()
        {
            var repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            var referenced = CollectReferencedSprites(repoRoot);
            var spritesDir = Path.Combine(repoRoot, "sprites");
            var destRoot = Path.Combine(Application.dataPath, "Resources", "GameArt");
            var imported = 0;
            var missing = new List<string>();

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var spr in referenced.OrderBy(s => s))
                {
                    var folder = Path.Combine(spritesDir, spr);
                    if (!Directory.Exists(folder))
                    {
                        missing.Add(spr);
                        continue;
                    }

                    if (!TryImportSprite(folder, spr, destRoot))
                    {
                        missing.Add(spr);
                        continue;
                    }

                    imported++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh();
            Debug.Log($"Imported {imported} GMS sprites into Resources/GameArt. Missing: {missing.Count}");
            if (missing.Count > 0)
                Debug.Log(string.Join(", ", missing.Take(30)) + (missing.Count > 30 ? "..." : ""));
        }

        static HashSet<string> CollectReferencedSprites(string repoRoot)
        {
            var referenced = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var scanRoots = new[]
            {
                Path.Combine(repoRoot, "scripts"),
                Path.Combine(repoRoot, "objects"),
                Path.Combine(repoRoot, "rooms"),
                Path.Combine(Application.dataPath, "Scripts")
            };

            foreach (var root in scanRoots)
            {
                if (!Directory.Exists(root))
                    continue;
                foreach (var file in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories))
                {
                    if (!file.EndsWith(".gml", StringComparison.OrdinalIgnoreCase)
                        && !file.EndsWith(".yy", StringComparison.OrdinalIgnoreCase)
                        && !file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var text = File.ReadAllText(file);
                    foreach (Match match in SpriteToken.Matches(text))
                        referenced.Add(match.Value);
                    foreach (Match match in GameArtPath.Matches(text))
                    {
                        var tail = match.Groups[1].Value;
                        var name = Path.GetFileName(tail.Replace('/', Path.DirectorySeparatorChar));
                        if (name.StartsWith("spr_", StringComparison.OrdinalIgnoreCase))
                            referenced.Add(name);
                    }
                }
            }

            return referenced;
        }

        static bool TryImportSprite(string gmsFolder, string spriteName, string destRoot)
        {
            var yyPath = Path.Combine(gmsFolder, spriteName + ".yy");
            if (!File.Exists(yyPath))
                return false;

            var yyText = File.ReadAllText(yyPath);
            var width = ParseInt(yyText, "width");
            var height = ParseInt(yyText, "height");
            var xOrigin = ParseInt(yyText, "xorigin");
            var yOrigin = ParseInt(yyText, "yorigin");

            var category = Categorize(spriteName);
            var destDir = Path.Combine(destRoot, category);
            Directory.CreateDirectory(destDir);
            var destFile = Path.Combine(destDir, spriteName + ".png");
            var framesJson = Path.Combine(gmsFolder, "frames.json");

            string sourcePath;
            SpriteMetaData[] slices;
            if (File.Exists(framesJson))
            {
                if (!TryResolveSheetSource(gmsFolder, spriteName, framesJson, out sourcePath, out slices, xOrigin, yOrigin))
                    return false;
            }
            else
            {
                sourcePath = ResolveSingleFramePng(gmsFolder);
                if (sourcePath == null)
                    return false;
                if (width <= 0) width = 1;
                if (height <= 0) height = 1;
                slices = new[]
                {
                    BuildSlice(spriteName + "_0", 0, 0, width, height, width, height, xOrigin, yOrigin)
                };
            }

            File.Copy(sourcePath, destFile, overwrite: true);
            var assetPath = ToAssetPath(destFile);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            ApplyImporter(assetPath, slices.Length > 1 ? SpriteImportMode.Multiple : SpriteImportMode.Single, slices);
            return true;
        }

        static bool TryResolveSheetSource(string gmsFolder, string spriteName, string framesJsonPath,
            out string sourcePath, out SpriteMetaData[] slices, int xOrigin, int yOrigin)
        {
            sourcePath = null;
            slices = Array.Empty<SpriteMetaData>();
            var json = File.ReadAllText(framesJsonPath);
            var cellW = ParseNestedInt(json, "cell_size", 0);
            var cellH = ParseNestedInt(json, "cell_size", 1);
            if (cellW <= 0)
                cellW = 342;
            if (cellH <= 0)
                cellH = 768;

            var gridMatch = Regex.Match(json, "\"grid\"\\s*:\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*\\]");
            var gridCols = gridMatch.Success ? int.Parse(gridMatch.Groups[1].Value) : 1;
            var gridRows = gridMatch.Success ? int.Parse(gridMatch.Groups[2].Value) : 1;

            var sheetName = spriteName + "_sheet.png";
            sourcePath = Path.Combine(gmsFolder, sheetName);
            if (!File.Exists(sourcePath))
                sourcePath = Directory.GetFiles(gmsFolder, "*_sheet.png").FirstOrDefault();
            if (sourcePath == null || !File.Exists(sourcePath))
                return false;

            var sheetW = gridCols * cellW;
            var sheetH = gridRows * cellH;

            var frameCountMatch = Regex.Matches(json, "\"index\"\\s*:");
            var frameCount = Math.Max(1, frameCountMatch.Count);
            var metas = new List<SpriteMetaData>(frameCount);
            for (var index = 0; index < frameCount; index++)
            {
                var col = index % gridCols;
                var row = index / gridCols;
                var x = col * cellW;
                var y = sheetH - (row + 1) * cellH;
                metas.Add(BuildSlice($"{spriteName}_{index}", x, y, cellW, cellH, cellW, cellH, xOrigin, yOrigin));
            }

            slices = metas.ToArray();
            return true;
        }

        static string ResolveSingleFramePng(string gmsFolder)
        {
            var sheet = Directory.GetFiles(gmsFolder, "*_sheet.png").FirstOrDefault();
            if (sheet != null)
                return sheet;
            var rootPng = Directory.GetFiles(gmsFolder, "*.png")
                .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}layers{Path.DirectorySeparatorChar}")
                            && !p.Contains($"{Path.DirectorySeparatorChar}frames{Path.DirectorySeparatorChar}"))
                .FirstOrDefault();
            if (rootPng != null)
                return rootPng;
            var framesDir = Path.Combine(gmsFolder, "frames");
            if (Directory.Exists(framesDir))
                return Directory.GetFiles(framesDir, "*.png").FirstOrDefault();
            return null;
        }

        static SpriteMetaData BuildSlice(string name, int x, int y, int w, int h, int frameW, int frameH, int xOrigin,
            int yOrigin)
        {
            var pivotX = frameW > 0 ? xOrigin / (float)frameW : 0.5f;
            var pivotY = frameH > 0 ? (frameH - yOrigin) / (float)frameH : 0.5f;
            return new SpriteMetaData
            {
                name = name,
                rect = new Rect(x, y, w, h),
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(pivotX, pivotY)
            };
        }

        static void ApplyImporter(string assetPath, SpriteImportMode mode, SpriteMetaData[] slices)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return;

            var existingMode = importer.spriteImportMode;
            var existingSheet = importer.spritesheet;
            var preserveSheet = existingSheet != null && existingSheet.Length > 0
                                && slices.Length > 1
                                && SheetsCompatible(existingSheet, slices);

            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsToUnits = 1f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;

            var platform = importer.GetDefaultPlatformTextureSettings();
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(platform);

            if (preserveSheet)
            {
                importer.spriteImportMode = existingMode;
                if (slices.Length == 1 && existingSheet.Length == 1)
                {
                    var merged = existingSheet[0];
                    merged.pivot = slices[0].pivot;
                    merged.alignment = slices[0].alignment;
                    importer.spritesheet = new[] { merged };
                    importer.spritePivot = slices[0].pivot;
                }
                else
                {
                    importer.spritesheet = existingSheet;
                }
            }
            else if (slices.Length == 1)
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritesheet = slices;
                importer.spritePivot = slices[0].pivot;
            }
            else
            {
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritesheet = slices;
            }

            importer.SaveAndReimport();
        }

        static bool SheetsCompatible(SpriteMetaData[] existing, SpriteMetaData[] incoming)
        {
            if (existing.Length != incoming.Length)
                return false;
            for (var i = 0; i < existing.Length; i++)
            {
                if (existing[i].name != incoming[i].name)
                    return false;
                if (Mathf.Abs(existing[i].rect.width - incoming[i].rect.width) > 0.5f
                    || Mathf.Abs(existing[i].rect.height - incoming[i].rect.height) > 0.5f)
                    return false;
            }

            return true;
        }

        static int ParseInt(string json, string key)
        {
            var match = Regex.Match(json, $"\"{key}\"\\s*:\\s*(\\d+)");
            return match.Success ? int.Parse(match.Groups[1].Value) : 0;
        }

        static int ParseNestedInt(string json, string arrayKey, int index)
        {
            var match = Regex.Match(json, $"\"{arrayKey}\"\\s*:\\s*\\[\\s*(\\d+)\\s*,\\s*(\\d+)\\s*\\]");
            if (!match.Success)
                return 0;
            return index == 0 ? int.Parse(match.Groups[1].Value) : int.Parse(match.Groups[2].Value);
        }

        static string ToAssetPath(string fullPath) =>
            "Assets" + fullPath.Replace(Application.dataPath, "").Replace('\\', '/');

        static string Categorize(string spr)
        {
            if (spr.Contains("ball"))
                return "Balls";
            if (spr.StartsWith("spr_item_", StringComparison.OrdinalIgnoreCase))
                return "Items";
            if (spr.Contains("table") || spr.Contains("cue") || spr.Contains("cushion"))
                return "Table";
            if (spr.Contains("mode") || spr.Contains("menu") || spr.Contains("button") || spr.Contains("result")
                || spr.Contains("inventory"))
                return "Menu";
            if (spr.Contains("story") || spr.Contains("opening") || spr.Contains("assistant") || spr.Contains("bartender"))
                return "Opening";
            return "Misc";
        }
    }
}
