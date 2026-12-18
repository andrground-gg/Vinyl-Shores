using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using VinylShores.Rhythm;

namespace VinylShores.UI
{
    /// <summary>
    /// Reusable exploration pause menu. Escape toggles a full-screen panel with a
    /// Resume button and a short controls hint. While paused it disables the
    /// shared player controller, freezes the player body and disables the
    /// "Player" action map so NPC interaction and dialogue advancement cannot
    /// run behind the menu.
    ///
    /// Resume restores the exact state that was captured when pausing. In
    /// particular, if a dialogue had already locked movement, movement stays
    /// locked until the dialogue closes. The component never changes
    /// <see cref="Time.timeScale"/> and never touches audio or the rhythm
    /// challenge, which owns its own Escape/pause path.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ExplorationPauseMenu : MonoBehaviour
    {
        public const string PrefabResourcePath = "UI/PauseCanvas";

        private static ExplorationPauseMenu instance;

        [Header("Scene references (auto-resolved when empty)")]
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private Rigidbody2D body;

        [Header("UI references")]
        [SerializeField] private GameObject panel;
        [SerializeField] private UnityEngine.UI.Button resumeButton;

        private InputActionMap playerMap;
        private bool isPaused;
        private bool movementWasEnabled;
        private bool bodyWasSimulated;
        private bool playerMapWasEnabled;

        public bool IsPaused => isPaused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterForExplorationScenes()
        {
            SubscribeToSceneLoads();
            InstallForScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void SubscribeToSceneLoads()
        {
            SceneManager.sceneLoaded -= InstallForScene;
            SceneManager.sceneLoaded += InstallForScene;
        }

        private static void InstallForScene(Scene scene, LoadSceneMode mode)
        {
            // The rhythm challenge is loaded additively and uses its own pause menu.
            if (mode != LoadSceneMode.Single || !scene.isLoaded ||
                (instance != null && instance.gameObject.scene == scene)) return;

            PlayerMovement player = FindPlayer(scene);
            if (player == null) return;

            GameObject prefab = Resources.Load<GameObject>(PrefabResourcePath);
            if (prefab == null)
            {
                Debug.LogError("The shared exploration pause prefab is missing from Resources.");
                return;
            }

            GameObject menu = Instantiate(prefab);
            menu.name = prefab.name;
            if (menu.scene != scene) SceneManager.MoveGameObjectToScene(menu, scene);
            var pauseMenu = menu.GetComponent<ExplorationPauseMenu>();
            pauseMenu.movement = player;
            pauseMenu.body = player.GetComponent<Rigidbody2D>();
        }

        private static PlayerMovement FindPlayer(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                var player = root.GetComponentInChildren<PlayerMovement>(true);
                if (player != null) return player;
            }

            return null;
        }

        private void Awake()
        {
            if (instance != null && instance != this && instance.gameObject.scene == gameObject.scene)
            {
                // A second copy would create a duplicate panel and fight over the
                // same input map. Keep the first one only.
                Destroy(gameObject);
                return;
            }

            if (panel == null || resumeButton == null)
            {
                Debug.LogError("The exploration pause menu is missing its panel or Resume button.", this);
                enabled = false;
                return;
            }

            instance = this;
            SetPanelVisible(false);
        }

        private void OnEnable()
        {
            if (instance != null && instance != this && instance.gameObject.scene == gameObject.scene) return;
            if (resumeButton == null) return;

            instance = this;
            // Reconnect after an Editor domain reload while a level is still open.
            SubscribeToSceneLoads();
            resumeButton.onClick.AddListener(Resume);
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void OnDisable()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(Resume);

            // Leaving Play mode, unloading the scene or deactivating the beach
            // for a rhythm challenge must not leave the project-wide input map
            // disabled or the player frozen.
            if (isPaused)
            {
                Resume();
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Toggle();
            }
        }

        private void LateUpdate()
        {
            if (!isPaused)
            {
                return;
            }

            // Re-assert the freeze in case another system re-enables the
            // controller or the body while the menu is open.
            if (movement != null && movement.enabled)
            {
                movement.enabled = false;
            }

            if (body != null && body.simulated)
            {
                body.simulated = false;
            }

            if (playerMap != null && playerMap.enabled)
            {
                playerMap.Disable();
            }
        }

        /// <summary>Opens or closes the menu.</summary>
        public void Toggle()
        {
            if (isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }

        /// <summary>Freezes exploration input and shows the menu.</summary>
        public void Pause()
        {
            if (isPaused || BeachRhythmSession.IsActive || SceneTransitionFade.IsRunning)
            {
                return;
            }

            ResolveReferences();
            if (movement == null || !movement.gameObject.activeInHierarchy) return;

            EnsureEventSystem();

            movementWasEnabled = movement != null && movement.enabled;
            bodyWasSimulated = body != null && body.simulated;
            playerMapWasEnabled = playerMap != null && playerMap.enabled;

            if (movement != null)
            {
                movement.enabled = false;
            }

            if (body != null)
            {
                body.simulated = false;
            }

            if (playerMap != null)
            {
                playerMap.Disable();
            }

            isPaused = true;
            SetPanelVisible(true);
            SelectResumeButton();
        }

        /// <summary>Restores the state captured by <see cref="Pause"/>.</summary>
        public void Resume()
        {
            if (!isPaused)
            {
                return;
            }

            isPaused = false;
            SetPanelVisible(false);

            if (playerMap != null && playerMapWasEnabled)
            {
                playerMap.Enable();
            }

            // Restore exactly what was captured: if the dialogue had already
            // disabled movement, this keeps it disabled.
            if (movement != null)
            {
                movement.enabled = movementWasEnabled;
            }

            if (body != null)
            {
                body.simulated = bodyWasSimulated;
            }
        }

        private void ResolveReferences()
        {
            if (movement == null)
            {
                movement = FindPlayer(gameObject.scene);
            }

            if (body == null && movement != null)
            {
                body = movement.GetComponent<Rigidbody2D>();
            }

            if (playerMap == null)
            {
                InputActionAsset actions = InputSystem.actions;
                if (actions != null)
                {
                    playerMap = actions.FindActionMap("Player", false);
                }
            }
        }

        private void SelectResumeButton()
        {
            if (resumeButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
            }
        }

        private void SetPanelVisible(bool visible)
        {
            if (panel != null)
            {
                panel.SetActive(visible);
            }
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                InputSystemUIInputModule existingModule = existing.GetComponent<InputSystemUIInputModule>();
                if (existingModule != null && existingModule.actionsAsset == null)
                {
                    existingModule.AssignDefaultActions();
                }

                return;
            }

            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            InputSystemUIInputModule module = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            // Uses the Input System package's default UI actions (Point/Click),
            // so the Resume button works without touching the project actions.
            module.AssignDefaultActions();
        }
    }
}
