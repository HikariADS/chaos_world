using UnityEngine;

namespace ChaosWorld.Bootstrap
{
    /// <summary>
    /// Composition root.
    ///
    /// This is the ONLY type in the project allowed to know about concrete
    /// implementations across module boundaries. All other modules depend on
    /// abstractions from ChaosWorld.Core; Bootstrap binds the concretes.
    ///
    /// This is also the ONLY permitted singleton in the project. No other
    /// module may use the singleton pattern, and no module may define
    /// `public static class XManager`.
    ///
    /// No gameplay logic lives here. No state lives here. No tick loop lives
    /// here. Wiring only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Bootstrap : MonoBehaviour
    {
        // -----------------------------------------------------------------
        // Singleton handle.
        // The one exception to the "no singletons" rule. Bootstrap is the
        // composition root; everything else receives its dependencies from
        // here via constructor / method injection.
        // -----------------------------------------------------------------
        public static Bootstrap Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureBootstrap()
        {
            // Reserved entry point. A future commit will instantiate a
            // persistent Bootstrap GameObject here if one does not already
            // exist in the boot scene. No work happens during the
            // architecture phase.
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // -------------------------------------------------------------
            // Composition phases (intentionally empty — architecture only).
            //
            // Phase 1  Data        : build runtime state containers.
            // Phase 2  Save        : construct ISaveService (Save module).
            // Phase 3  Content     : load + index ScriptableObject catalogs.
            // Phase 4  Gameplay    : instantiate gameplay services that
            //                        implement Core interfaces
            //                        (World / Weapon / Boss subassemblies).
            // Phase 5  Systems     : construct orchestrators, inject the
            //                        Core-interface impls produced above.
            // Phase 6  UI          : construct presentation, bind read-only
            //                        Data views + Core command interfaces
            //                        to Systems handlers.
            // Phase 7  Start       : hand control to the run controller.
            //
            // Event bus, DI container, and service locator are deliberately
            // unspecified at this stage — see ARCHITECTURE.md.
            // -------------------------------------------------------------
        }

        private void OnDestroy()
        {
            // Reverse-order shutdown will live here:
            // 7 -> 6 -> 5 -> 4 -> 3 -> 2 -> 1.
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
