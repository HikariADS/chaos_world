using System;
using ChaosWorld.Core.Events;
using ChaosWorld.Core.Events.Domain;
using ChaosWorld.Infrastructure.Event;
using UnityEditor;
using UnityEngine;

namespace ChaosWorld.Tools.Editor.Event
{
    /// <summary>
    /// Editor-only debug window for the typed event bus.
    ///
    /// Owns its own EventBus + EventRecorder + EventReplay instance so it
    /// can be exercised without any runtime composition. Runtime modules
    /// remain free of <c>#if UNITY_EDITOR</c> — the window lives entirely
    /// inside its own editor asmdef (ChaosWorld.Tools.Editor.Event).
    /// </summary>
    public sealed class EventDebugWindow : EditorWindow
    {
        private EventBus      _bus;
        private EventRecorder _recorder;
        private EventReplay   _replay;

        private Vector2 _scroll;
        private string  _status;

        [MenuItem("Tools/Event/Debug Window")]
        public static void Open()
        {
            var window = GetWindow<EventDebugWindow>("Event Debug");
            window.minSize = new Vector2(460f, 360f);
        }

        private void OnEnable()
        {
            _bus      = new EventBus();
            _recorder = new EventRecorder(_bus);
            _replay   = new EventReplay(_bus);

            _recorder.Watch<EnemyKilled>();
            _recorder.Watch<OreMined>();
            _recorder.Watch<BlockPlaced>();
            _recorder.Watch<DamageTaken>();
            _recorder.Watch<DamageDealt>();
            _recorder.Watch<DashUsed>();
            _recorder.Watch<ParrySucceeded>();
            _recorder.Watch<BossDefeated>();
            _recorder.Watch<SkillUnlocked>();
        }

        private void OnDisable()
        {
            if (_recorder != null) _recorder.StopAll();
            _bus      = null;
            _recorder = null;
            _replay   = null;
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Event Bus", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "This window hosts an isolated bus for editor-time experiments. " +
                "It does NOT inspect the running game's bus.",
                MessageType.Info);

            DrawRecorderControls();
            EditorGUILayout.Space();
            DrawPublishers();
            EditorGUILayout.Space();
            DrawHistory();

            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, MessageType.None);
        }

        private void DrawRecorderControls()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginDisabledGroup(_recorder.IsRecording);
                if (GUILayout.Button("Start recording")) _recorder.Start();
                EditorGUI.EndDisabledGroup();

                EditorGUI.BeginDisabledGroup(!_recorder.IsRecording);
                if (GUILayout.Button("Stop recording")) _recorder.Stop();
                EditorGUI.EndDisabledGroup();

                if (GUILayout.Button("Clear")) _recorder.Clear();

                if (GUILayout.Button("Replay all"))
                {
                    var n = _replay.ReplayAll(_recorder);
                    _status = "Replayed " + n + " event(s).";
                }
            }
            EditorGUILayout.LabelField(
                "Recording: " + (_recorder.IsRecording ? "ON" : "off") +
                "    History: " + _recorder.History.Count + "/" + _recorder.Capacity);
        }

        private void DrawPublishers()
        {
            EditorGUILayout.LabelField("Publish a sample event", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("EnemyKilled"))
                    _bus.Publish(new EnemyKilled("slime", 5, 0f, 0f, DateTime.UtcNow));
                if (GUILayout.Button("OreMined"))
                    _bus.Publish(new OreMined("copper", 1, 0f, 0f));
                if (GUILayout.Button("BlockPlaced"))
                    _bus.Publish(new BlockPlaced("stone", 0, 0, "hero"));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("DamageTaken"))
                    _bus.Publish(new DamageTaken("hero", "spike", 10, 90));
                if (GUILayout.Button("DamageDealt"))
                    _bus.Publish(new DamageDealt("hero", "slime", 5, false));
                if (GUILayout.Button("DashUsed"))
                    _bus.Publish(new DashUsed("hero", 1f, 0f, 4f));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("ParrySucceeded"))
                    _bus.Publish(new ParrySucceeded("hero", "boss", 10));
                if (GUILayout.Button("BossDefeated"))
                    _bus.Publish(new BossDefeated("warden", TimeSpan.FromMinutes(3), 250, 1));
                if (GUILayout.Button("SkillUnlocked"))
                    _bus.Publish(new SkillUnlocked("double_jump", 1, "hero"));
            }
        }

        private void DrawHistory()
        {
            EditorGUILayout.LabelField("History", EditorStyles.boldLabel);
            using (var sv = new EditorGUILayout.ScrollViewScope(_scroll))
            {
                _scroll = sv.scrollPosition;
                var history = _recorder.History;
                for (int i = 0; i < history.Count; i++)
                    EditorGUILayout.SelectableLabel(
                        history[i].ToString(),
                        GUILayout.Height(EditorGUIUtility.singleLineHeight));
            }
        }
    }
}
