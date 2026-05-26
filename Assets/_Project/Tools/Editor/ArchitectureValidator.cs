using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace ChaosWorld.Tools.Editor
{
    /// <summary>
    /// Architecture validator.
    ///
    /// Verifies the project still obeys the rules in ARCHITECTURE.md:
    ///   - no asmdef cycles
    ///   - asmdef name == rootNamespace == ChaosWorld.&lt;folder path&gt;
    ///   - per-editor-asmdef allow-list:
    ///       * ChaosWorld.Tools.Editor       ⊆ { Core, Data, Bootstrap }
    ///       * ChaosWorld.Tools.Editor.Save  ⊆ { Core, Data, Infrastructure.Save }
    ///       * ChaosWorld.Tools.Editor.Event ⊆ { Core, Infrastructure.Event }
    ///   - *.Tests asmdefs may reference only:
    ///       module under test, Core, Data, UnityEngine.TestRunner,
    ///       UnityEditor.TestRunner
    ///     and must NOT reference Bootstrap, Presentation.*, or other
    ///     gameplay siblings.
    ///   - no Gameplay  -> Presentation.UI    edge
    ///   - no Presentation.UI -> Gameplay     edge
    ///   - no Content   -> Gameplay           edge
    ///   - no Content   -> Bootstrap          edge
    ///   - no Content   -> Infrastructure     edge (Save / Event)
    ///   - no static manager / singleton outside Bootstrap
    ///   - Bootstrap is the ONLY non-test, non-editor assembly that
    ///     references the leaf modules
    ///     (Infrastructure.Save, Presentation.UI, Gameplay.*).
    ///
    /// This file is intentionally pure Editor code; it does not run at
    /// runtime, does not affect builds, and does not introduce any new
    /// runtime references.
    /// </summary>
    public static class ArchitectureValidator
    {
        // -----------------------------------------------------------------
        // Asmdef rules (declarative).
        // -----------------------------------------------------------------

        private const string AsmCore                = "ChaosWorld.Core";
        private const string AsmData                = "ChaosWorld.Data";
        private const string AsmSave                = "ChaosWorld.Infrastructure.Save";
        private const string AsmEvent               = "ChaosWorld.Infrastructure.Event";
        private const string AsmContent             = "ChaosWorld.Content";
        private const string AsmGameplay            = "ChaosWorld.Gameplay";
        private const string AsmGameplayWorld       = "ChaosWorld.Gameplay.World";
        private const string AsmGameplayCombat      = "ChaosWorld.Gameplay.Combat";
        private const string AsmGameplayWeapon      = "ChaosWorld.Gameplay.Weapon";
        private const string AsmGameplayBoss        = "ChaosWorld.Gameplay.Boss";
        private const string AsmGameplayEcology     = "ChaosWorld.Gameplay.Ecology";
        private const string AsmGameplayNPC         = "ChaosWorld.Gameplay.NPC";
        private const string AsmGameplayEnding      = "ChaosWorld.Gameplay.Ending";
        private const string AsmUI                  = "ChaosWorld.Presentation.UI";
        private const string AsmBootstrap           = "ChaosWorld.Bootstrap";
        private const string AsmToolsEditor         = "ChaosWorld.Tools.Editor";
        private const string AsmToolsEditorSave     = "ChaosWorld.Tools.Editor.Save";
        private const string AsmToolsEditorEvent    = "ChaosWorld.Tools.Editor.Event";

        private const string TestSuffix            = ".Tests";
        private const string PresentationPrefix    = "ChaosWorld.Presentation";
        private const string GameplayPrefix        = "ChaosWorld.Gameplay";

        private static readonly string[] GameplayFamily =
        {
            AsmGameplay, AsmGameplayWorld, AsmGameplayCombat, AsmGameplayWeapon, AsmGameplayBoss, AsmGameplayEcology, AsmGameplayNPC, AsmGameplayEnding
        };

        private static readonly string[] InfrastructureFamily =
        {
            AsmSave, AsmEvent
        };

        // Leaf modules that ONLY Bootstrap is allowed to reference.
        // Test asmdefs are exempted (they may reference their own module).
        // Editor sub-asmdefs are exempted (their per-asmdef allow-list
        // governs which leaves they may touch).
        private static readonly string[] BootstrapOnlyLeaves =
        {
            AsmSave, AsmEvent, AsmUI,
            AsmGameplayWorld, AsmGameplayCombat, AsmGameplayWeapon, AsmGameplayBoss, AsmGameplayEcology, AsmGameplayNPC, AsmGameplayEnding
        };

        // Assemblies allowed to reference the leaves above.
        private static readonly HashSet<string> LeafReferrerWhitelist =
            new HashSet<string> { AsmBootstrap };

        // Per-editor-asmdef allow-list. Each editor asmdef has a specific,
        // minimal set of references it is permitted to declare.
        private static readonly Dictionary<string, HashSet<string>> EditorAllowedRefs =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
            {
                [AsmToolsEditor]      = new HashSet<string> { AsmCore, AsmData, AsmBootstrap },
                [AsmToolsEditorSave]  = new HashSet<string> { AsmCore, AsmData, AsmSave  },
                [AsmToolsEditorEvent] = new HashSet<string> { AsmCore,           AsmEvent },
            };

        // References that *.Tests asmdefs may declare in addition to their
        // module-under-test (Core and Data are also allowed; computed below).
        private static readonly HashSet<string> TestExtraAllowedRefs =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "UnityEngine.TestRunner",
                "UnityEditor.TestRunner",
            };

        // -----------------------------------------------------------------
        // Entry points.
        // -----------------------------------------------------------------

        [MenuItem("Tools/Architecture/Validate")]
        public static void ValidateFromMenu()
        {
            var report = Run();
            EditorUtility.DisplayDialog(
                "Architecture validation",
                report.Summary(),
                "OK");
        }

        /// <summary>Callable from CI / -batchmode. Returns process exit code (0 ok, 1 fail).</summary>
        public static int ValidateForCI()
        {
            var report = Run();
            Debug.Log(report.Summary());
            return report.HasFailures ? 1 : 0;
        }

        // -----------------------------------------------------------------
        // Core validation.
        // -----------------------------------------------------------------

        public static Report Run()
        {
            var report = new Report();

            var projectRoot = GetProjectRoot();
            var asmRoot     = Path.Combine(projectRoot, "Assets", "_Project");

            if (!Directory.Exists(asmRoot))
            {
                report.Fail("layout", $"Assets/_Project not found at {asmRoot}");
                return report;
            }

            // 1. Discover asmdefs.
            var asmdefs = LoadAsmdefs(asmRoot, report);
            if (report.HasFailures) return report;

            // 2. Verify expected set + folder placement.
            VerifyExpectedLayout(asmRoot, asmdefs, report);

            // 3. asmdef name + rootNamespace == ChaosWorld.<folder path>
            VerifyNamespaceMatchesFolder(asmRoot, asmdefs, report);

            // 4. Cycle check.
            VerifyNoCycles(asmdefs, report);

            // 5. Forbidden edges.
            VerifyForbiddenEdges(asmdefs, report);

            // 6. Bootstrap-only leaf references.
            VerifyLeafReferences(asmdefs, report);

            // 7. Per-editor-asmdef reference allow-lists.
            VerifyEditorAllowedReferences(asmdefs, report);

            // 8. Test asmdef rules (*.Tests).
            VerifyTestAsmdefs(asmdefs, report);

            // 9. Static manager / singleton scan.
            VerifyNoStaticManagers(asmRoot, report);

            return report;
        }

        // -----------------------------------------------------------------
        // Asmdef discovery & parsing.
        // -----------------------------------------------------------------

        public sealed class Asmdef
        {
            public string Name;
            public string RootNamespace;
            public string FilePath;
            public string FolderPath;
            public readonly List<string> References = new List<string>();
        }

        private static Dictionary<string, Asmdef> LoadAsmdefs(string root, Report report)
        {
            var result = new Dictionary<string, Asmdef>(StringComparer.Ordinal);
            var files  = Directory.GetFiles(root, "*.asmdef", SearchOption.AllDirectories);

            foreach (var file in files)
            {
                try
                {
                    var json = File.ReadAllText(file);
                    var name = ExtractStringField(json, "name");
                    if (string.IsNullOrEmpty(name))
                    {
                        report.Fail("asmdef", $"missing name in {Rel(root, file)}");
                        continue;
                    }
                    var entry = new Asmdef
                    {
                        Name          = name,
                        RootNamespace = ExtractStringField(json, "rootNamespace") ?? string.Empty,
                        FilePath      = file,
                        FolderPath    = Path.GetDirectoryName(file),
                    };
                    entry.References.AddRange(ExtractStringArrayField(json, "references"));
                    if (result.ContainsKey(name))
                    {
                        report.Fail("asmdef", $"duplicate asmdef name '{name}'");
                        continue;
                    }
                    result.Add(name, entry);
                }
                catch (Exception e)
                {
                    report.Fail("asmdef", $"failed to parse {Rel(root, file)}: {e.Message}");
                }
            }
            return result;
        }

        // -----------------------------------------------------------------
        // Layout expectations.
        // -----------------------------------------------------------------

        private static void VerifyExpectedLayout(
            string asmRoot,
            Dictionary<string, Asmdef> asmdefs,
            Report report)
        {
            var expected = new (string name, string relFolder)[]
            {
                (AsmCore,             "Core"),
                (AsmData,             "Data"),
                (AsmSave,             Path.Combine("Infrastructure", "Save")),
                (AsmEvent,            Path.Combine("Infrastructure", "Event")),
                (AsmContent,          "Content"),
                (AsmGameplay,         "Gameplay"),
                (AsmGameplayWorld,    Path.Combine("Gameplay", "World")),
                (AsmGameplayCombat,   Path.Combine("Gameplay", "Combat")),
                (AsmGameplayWeapon,   Path.Combine("Gameplay", "Weapon")),
                (AsmGameplayBoss,     Path.Combine("Gameplay", "Boss")),
                (AsmGameplayEcology,  Path.Combine("Gameplay", "Ecology")),
                (AsmGameplayNPC,      Path.Combine("Gameplay", "NPC")),
                (AsmGameplayEnding,   Path.Combine("Gameplay", "Ending")),
                (AsmUI,               Path.Combine("Presentation", "UI")),
                (AsmBootstrap,        "Bootstrap"),
                (AsmToolsEditor,      Path.Combine("Tools", "Editor")),
                (AsmToolsEditorSave,  Path.Combine("Tools", "Editor", "Save")),
                (AsmToolsEditorEvent, Path.Combine("Tools", "Editor", "Event")),
            };

            // Disallowed legacy asmdef names. If they still appear, the rename
            // did not propagate.
            var renamed = new[] { "ChaosWorld.UI", "ChaosWorld.Save", "ChaosWorld.Systems" };
            foreach (var stale in renamed)
            {
                if (asmdefs.ContainsKey(stale))
                {
                    report.Fail("layout",
                        $"legacy asmdef name '{stale}' still exists; rename to its new name");
                }
            }

            foreach (var (name, relFolder) in expected)
            {
                if (!asmdefs.TryGetValue(name, out var def))
                {
                    report.Fail("layout", $"missing asmdef '{name}'");
                    continue;
                }
                var expectedFolder = Path.Combine(asmRoot, relFolder);
                if (!PathsEqual(def.FolderPath, expectedFolder))
                {
                    report.Fail("layout",
                        $"'{name}' should live in '{Rel(asmRoot, expectedFolder)}' " +
                        $"but is in '{Rel(asmRoot, def.FolderPath)}'");
                }
            }

            // Disallowed stale folders.
            var stale = new[] { "Systems", "Save", "UI" };
            foreach (var s in stale)
            {
                var p = Path.Combine(asmRoot, s);
                if (Directory.Exists(p))
                {
                    report.Fail("layout",
                        $"stale top-level folder '{s}' must be removed (see ARCHITECTURE.md §1)");
                }
            }
        }

        // -----------------------------------------------------------------
        // Namespace == folder path.
        // -----------------------------------------------------------------

        private static void VerifyNamespaceMatchesFolder(
            string asmRoot,
            Dictionary<string, Asmdef> asmdefs,
            Report report)
        {
            foreach (var def in asmdefs.Values)
            {
                var rel = Rel(asmRoot, def.FolderPath);
                var expected = "ChaosWorld." + rel
                    .Replace(Path.DirectorySeparatorChar, '.')
                    .Replace(Path.AltDirectorySeparatorChar, '.');

                if (!string.Equals(def.Name, expected, StringComparison.Ordinal))
                {
                    report.Fail("namespace",
                        $"asmdef name '{def.Name}' in '{rel}' should be '{expected}'");
                }
                if (!string.Equals(def.RootNamespace, expected, StringComparison.Ordinal))
                {
                    report.Fail("namespace",
                        $"rootNamespace '{def.RootNamespace}' in '{rel}' should be '{expected}'");
                }
            }
        }

        // -----------------------------------------------------------------
        // Per-editor-asmdef reference allow-lists.
        // -----------------------------------------------------------------

        private static void VerifyEditorAllowedReferences(
            Dictionary<string, Asmdef> asmdefs,
            Report report)
        {
            foreach (var entry in EditorAllowedRefs)
            {
                if (!asmdefs.TryGetValue(entry.Key, out var def)) continue;
                var allowed = entry.Value;
                foreach (var dep in def.References)
                {
                    if (!allowed.Contains(dep))
                    {
                        report.Fail("editor-refs",
                            $"'{entry.Key}' must not reference '{dep}'. " +
                            $"Allowed: {string.Join(", ", SortedRefs(allowed))}.");
                    }
                }
            }
        }

        private static IEnumerable<string> SortedRefs(HashSet<string> refs)
        {
            var list = new List<string>(refs);
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        // -----------------------------------------------------------------
        // *.Tests asmdef rules.
        //
        // For a test asmdef named "<X>.Tests":
        //   - It must reference the module under test (asmdef "<X>").
        //   - It may reference Core and Data.
        //   - It may reference UnityEngine.TestRunner / UnityEditor.TestRunner.
        //   - It must NOT reference Bootstrap, Presentation.*, or any
        //     ChaosWorld.Gameplay.* other than its own stem.
        // -----------------------------------------------------------------

        private static void VerifyTestAsmdefs(
            Dictionary<string, Asmdef> asmdefs,
            Report report)
        {
            foreach (var def in asmdefs.Values)
            {
                if (!def.Name.EndsWith(TestSuffix, StringComparison.Ordinal)) continue;

                var stem = def.Name.Substring(0, def.Name.Length - TestSuffix.Length);

                if (!asmdefs.ContainsKey(stem))
                {
                    report.Fail("test-refs",
                        $"test asmdef '{def.Name}' has no matching module '{stem}'");
                }
                else if (!def.References.Contains(stem))
                {
                    report.Fail("test-refs",
                        $"test asmdef '{def.Name}' must reference its module '{stem}'");
                }

                foreach (var dep in def.References)
                {
                    if (string.Equals(dep, AsmBootstrap, StringComparison.Ordinal))
                    {
                        report.Fail("test-refs",
                            $"test asmdef '{def.Name}' must not reference Bootstrap");
                        continue;
                    }
                    if (dep.StartsWith(PresentationPrefix, StringComparison.Ordinal))
                    {
                        report.Fail("test-refs",
                            $"test asmdef '{def.Name}' must not reference Presentation '{dep}'");
                        continue;
                    }
                    if (dep.StartsWith(GameplayPrefix + ".", StringComparison.Ordinal) &&
                        !string.Equals(dep, stem, StringComparison.Ordinal))
                    {
                        report.Fail("test-refs",
                            $"test asmdef '{def.Name}' must not reference gameplay sibling '{dep}'");
                        continue;
                    }

                    if (string.Equals(dep, stem,    StringComparison.Ordinal)) continue;
                    if (string.Equals(dep, AsmCore, StringComparison.Ordinal)) continue;
                    if (string.Equals(dep, AsmData, StringComparison.Ordinal)) continue;
                    if (TestExtraAllowedRefs.Contains(dep))                    continue;

                    report.Fail("test-refs",
                        $"test asmdef '{def.Name}' references '{dep}' which is outside the " +
                        "test allow-list (module under test, Core, Data, " +
                        "UnityEngine.TestRunner, UnityEditor.TestRunner).");
                }
            }
        }

        // -----------------------------------------------------------------
        // Cycle detection.
        // -----------------------------------------------------------------

        private static void VerifyNoCycles(Dictionary<string, Asmdef> asmdefs, Report report)
        {
            // 0 = unvisited, 1 = on stack, 2 = done
            var color = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var name in asmdefs.Keys) color[name] = 0;

            var stack = new List<string>();
            foreach (var name in asmdefs.Keys)
            {
                if (color[name] == 0) Dfs(name);
            }

            void Dfs(string node)
            {
                color[node] = 1;
                stack.Add(node);
                if (asmdefs.TryGetValue(node, out var def))
                {
                    foreach (var dep in def.References)
                    {
                        if (!color.ContainsKey(dep)) continue; // external assembly
                        if (color[dep] == 1)
                        {
                            var idx   = stack.IndexOf(dep);
                            var cycle = string.Join(" -> ", stack.GetRange(idx, stack.Count - idx))
                                        + " -> " + dep;
                            report.Fail("cycle", $"asmdef cycle: {cycle}");
                        }
                        else if (color[dep] == 0)
                        {
                            Dfs(dep);
                        }
                    }
                }
                stack.RemoveAt(stack.Count - 1);
                color[node] = 2;
            }
        }

        // -----------------------------------------------------------------
        // Forbidden edges.
        // -----------------------------------------------------------------

        private static void VerifyForbiddenEdges(Dictionary<string, Asmdef> asmdefs, Report report)
        {
            void Forbid(string from, IEnumerable<string> tos, string reasonKey)
            {
                if (!asmdefs.TryGetValue(from, out var def)) return;
                foreach (var to in tos)
                {
                    if (def.References.Contains(to))
                        report.Fail(reasonKey, $"'{from}' must not reference '{to}'");
                }
            }

            // Gameplay (root + subdomains) must not reference UI.
            foreach (var g in GameplayFamily)
                Forbid(g, new[] { AsmUI }, "edge:gameplay->ui");

            // UI must not reference Gameplay (root or subdomains).
            Forbid(AsmUI, GameplayFamily, "edge:ui->gameplay");

            // Content must not reference Gameplay (root or subdomains).
            Forbid(AsmContent, GameplayFamily, "edge:content->gameplay");

            // Content must not reference Bootstrap.
            Forbid(AsmContent, new[] { AsmBootstrap }, "edge:content->bootstrap");

            // Content must not reference Infrastructure (Save / Event).
            Forbid(AsmContent, InfrastructureFamily, "edge:content->infrastructure");

            // Sibling gameplay subdomains must not see each other.
            var subs = new[] { AsmGameplayWorld, AsmGameplayCombat, AsmGameplayWeapon, AsmGameplayBoss, AsmGameplayEcology, AsmGameplayNPC, AsmGameplayEnding };
            for (int i = 0; i < subs.Length; i++)
            {
                var others = subs.Where((_, idx) => idx != i).ToArray();
                Forbid(subs[i], others, "edge:gameplay-sibling");
            }
        }

        // -----------------------------------------------------------------
        // Bootstrap-only leaf references.
        // -----------------------------------------------------------------

        private static void VerifyLeafReferences(Dictionary<string, Asmdef> asmdefs, Report report)
        {
            foreach (var def in asmdefs.Values)
            {
                // *.Tests asmdefs are exempt: they're allowed to reference the
                // module under test (their stem), which may itself be a leaf.
                // The .Tests allow-list (see VerifyTestAsmdefs) keeps them
                // honest.
                if (def.Name.EndsWith(TestSuffix, StringComparison.Ordinal)) continue;

                foreach (var dep in def.References)
                {
                    if (Array.IndexOf(BootstrapOnlyLeaves, dep) < 0) continue;
                    if (LeafReferrerWhitelist.Contains(def.Name))    continue;
                    if (EditorAllowedRefs.ContainsKey(def.Name))     continue; // editor allow-list governs this
                    report.Fail("bootstrap-only",
                        $"'{def.Name}' references leaf module '{dep}'. " +
                        "Only Bootstrap may reference leaves.");
                }
            }
        }

        // -----------------------------------------------------------------
        // Static manager scan.
        // -----------------------------------------------------------------

        // Match: static class NameManager   (any modifier order before "static class")
        private static readonly Regex StaticManagerRx =
            new Regex(@"\bstatic\s+(partial\s+)?class\s+(\w*Manager)\b",
                      RegexOptions.Compiled);

        // Match: public static <Type> Instance   (public static singleton holder).
        // Bootstrap.cs is exempt by file path.
        private static readonly Regex SingletonInstanceRx =
            new Regex(@"\bpublic\s+static\s+\w[\w\.<>,\s]*\s+Instance\b",
                      RegexOptions.Compiled);

        private static void VerifyNoStaticManagers(string asmRoot, Report report)
        {
            var files = Directory.GetFiles(asmRoot, "*.cs", SearchOption.AllDirectories);
            foreach (var file in files)
            {
                var rel  = Rel(asmRoot, file);
                var text = StripComments(File.ReadAllText(file));

                var manager = StaticManagerRx.Match(text);
                if (manager.Success)
                {
                    report.Fail("static-manager",
                        $"static manager class '{manager.Groups[2].Value}' in {rel}");
                }

                // Singleton instances are forbidden everywhere except Bootstrap.cs.
                if (!rel.EndsWith(Path.Combine("Bootstrap", "Bootstrap.cs"),
                                  StringComparison.Ordinal))
                {
                    var singleton = SingletonInstanceRx.Match(text);
                    if (singleton.Success)
                    {
                        report.Fail("singleton",
                            $"static Instance singleton in {rel} (only Bootstrap may expose one)");
                    }
                }
            }
        }

        // -----------------------------------------------------------------
        // Utilities.
        // -----------------------------------------------------------------

        private static string GetProjectRoot()
        {
            // Application.dataPath = <project>/Assets
            var data = Application.dataPath;
            return Path.GetFullPath(Path.Combine(data, ".."));
        }

        private static string Rel(string root, string path)
        {
            var full = Path.GetFullPath(path);
            var r    = Path.GetFullPath(root);
            return full.StartsWith(r, StringComparison.Ordinal)
                ? full.Substring(r.Length).TrimStart(Path.DirectorySeparatorChar,
                                                      Path.AltDirectorySeparatorChar)
                : full;
        }

        private static bool PathsEqual(string a, string b) =>
            string.Equals(
                Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase);

        private static string StripComments(string src)
        {
            // Cheap strip; sufficient for detector heuristics.
            src = Regex.Replace(src, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
            src = Regex.Replace(src, @"//[^\n]*", string.Empty);
            return src;
        }

        private static string ExtractStringField(string json, string field)
        {
            var rx = new Regex("\"" + Regex.Escape(field) + "\"\\s*:\\s*\"([^\"]*)\"");
            var m  = rx.Match(json);
            return m.Success ? m.Groups[1].Value : null;
        }

        private static IEnumerable<string> ExtractStringArrayField(string json, string field)
        {
            var rx = new Regex(
                "\"" + Regex.Escape(field) + "\"\\s*:\\s*\\[(.*?)\\]",
                RegexOptions.Singleline);
            var m = rx.Match(json);
            if (!m.Success) yield break;
            foreach (Match item in Regex.Matches(m.Groups[1].Value, "\"([^\"]*)\""))
                yield return item.Groups[1].Value;
        }

        // -----------------------------------------------------------------
        // Report.
        // -----------------------------------------------------------------

        public sealed class Report
        {
            private readonly List<(string Code, string Message)> _failures =
                new List<(string, string)>();

            public bool HasFailures => _failures.Count > 0;

            public void Fail(string code, string message) =>
                _failures.Add((code, message));

            public string Summary()
            {
                if (_failures.Count == 0)
                    return "Architecture validation: PASS\n" +
                           "  - no asmdef cycles\n" +
                           "  - asmdef name + rootNamespace match folder path\n" +
                           "  - per-editor allow-lists honored\n" +
                           "  - *.Tests references are within the test allow-list\n" +
                           "  - no Gameplay <-> Presentation.UI edges\n" +
                           "  - no Content -> Gameplay / Bootstrap / Infrastructure\n" +
                           "  - no static manager / singleton outside Bootstrap\n" +
                           "  - Bootstrap is the only composition referrer";

                var sb = new System.Text.StringBuilder();
                sb.AppendLine("Architecture validation: FAIL");
                foreach (var (code, message) in _failures)
                    sb.AppendLine($"  [{code}] {message}");
                return sb.ToString();
            }
        }
    }
}
