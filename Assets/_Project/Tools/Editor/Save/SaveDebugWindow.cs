using System.IO;
using ChaosWorld.Core.Save;
using ChaosWorld.Infrastructure.Save;
using ChaosWorld.Infrastructure.Save.Json;
using ChaosWorld.Infrastructure.Save.Storage;
using UnityEditor;
using UnityEngine;

namespace ChaosWorld.Tools.Editor.Save
{
    /// <summary>
    /// Editor-only inspector for save slots.
    ///
    /// Lives in its own asmdef (ChaosWorld.Tools.Editor.Save, Editor platform
    /// only) so runtime code never has to use #if UNITY_EDITOR.
    ///
    /// Open with `Tools → Save → Debug Window`. Reads slots from
    /// `Application.persistentDataPath`/saves; loads metadata via the
    /// regular ISaveReader contract — no shortcuts.
    /// </summary>
    public sealed class SaveDebugWindow : EditorWindow
    {
        private string         _rootOverride;
        private Vector2        _scroll;
        private SaveService    _service;
        private string         _status;

        [MenuItem("Tools/Save/Debug Window")]
        public static void Open()
        {
            var window = GetWindow<SaveDebugWindow>("Save Debug");
            window.minSize = new Vector2(420f, 320f);
        }

        private void OnEnable()
        {
            _rootOverride = DefaultRoot();
            RebuildService();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Save root", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                _rootOverride = EditorGUILayout.TextField(_rootOverride);
                if (GUILayout.Button("Apply", GUILayout.Width(60f))) RebuildService();
                if (GUILayout.Button("Refresh", GUILayout.Width(70f))) Repaint();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Slots", EditorStyles.boldLabel);

            if (_service == null)
            {
                EditorGUILayout.HelpBox("Service not ready.", MessageType.Info);
                return;
            }

            var slots = _service.ListSlots();
            if (slots.Count == 0)
            {
                EditorGUILayout.HelpBox("No saves found under " + _rootOverride, MessageType.Info);
            }
            else
            {
                _scroll = EditorGUILayout.BeginScrollView(_scroll);
                foreach (var meta in slots) DrawSlotRow(meta);
                EditorGUILayout.EndScrollView();
            }

            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, MessageType.None);
        }

        private void DrawSlotRow(SaveMetadata meta)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(
                    $"Slot {meta.slot:D2}   v{meta.schemaVersion}   {meta.trigger}",
                    EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Label",       meta.label ?? "(none)");
                EditorGUILayout.LabelField("Created",     meta.CreatedAtUtc.ToString("u"));
                EditorGUILayout.LabelField("Modified",    meta.ModifiedAtUtc.ToString("u"));
                EditorGUILayout.LabelField("Play time",   meta.PlayTime.ToString());

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Reveal", GUILayout.Width(80f)))
                        EditorUtility.RevealInFinder(SlotFile(meta.slot));
                    if (GUILayout.Button("Load (log)", GUILayout.Width(110f)))
                        LogSlot(meta.slot);
                    GUI.backgroundColor = new Color(0.9f, 0.6f, 0.6f);
                    if (GUILayout.Button("Delete", GUILayout.Width(80f)) &&
                        EditorUtility.DisplayDialog("Delete save",
                            "Delete slot " + meta.slot + "? This removes the backup too.",
                            "Delete", "Cancel"))
                    {
                        var ok = _service.DeleteSlot(meta.slot);
                        _status = ok ? $"Deleted slot {meta.slot}" : $"Failed to delete slot {meta.slot}";
                    }
                    GUI.backgroundColor = Color.white;
                }
            }
        }

        private void LogSlot(int slot)
        {
            var outcome = _service.Load(slot);
            if (!outcome.Success)
            {
                _status = "Load failed: " + outcome.Message;
                return;
            }
            _status = $"Loaded slot {slot} (label='{outcome.Metadata.label}', v{outcome.Metadata.schemaVersion}).";
            Debug.Log(_status);
        }

        private string SlotFile(int slot)
        {
            return Path.Combine(_rootOverride, "slot" + slot.ToString("D2"), "save.json");
        }

        private void RebuildService()
        {
            if (string.IsNullOrEmpty(_rootOverride))
            {
                _service = null;
                return;
            }
            if (!Directory.Exists(_rootOverride))
                Directory.CreateDirectory(_rootOverride);

            _service = new SaveService(
                serializer: new SaveSerializer(
                    new JsonSaveWriter(prettyPrint: true),
                    new JsonSaveReader(),
                    new SaveMigration(SaveVersion.Current)),
                store: new AtomicFileStore(),
                paths: new SlotPaths(_rootOverride, ".json"));
        }

        private static string DefaultRoot()
        {
            var root = Application.persistentDataPath;
            return string.IsNullOrEmpty(root)
                ? Path.Combine(Application.dataPath, "..", "Saves")
                : Path.Combine(root, "saves");
        }
    }
}
