using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using VinylShores.Core;

namespace VinylShores.Dialogue
{
    public interface IDialogueSource
    {
        DialogueLine[] GetLines(out bool notifyFinished);
    }

    /// <summary>
    /// Repeatable, distance-based NPC interaction. Pressing Interact opens the
    /// dialogue when the player is close enough, advances it while open, and
    /// closes it after the last line.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DialogueInteractable : MonoBehaviour
    {
        private const string InteractActionPath = "Player/Interact";

        [Header("Dialogue")]
        [SerializeField] private DialogueLine[] lines = new DialogueLine[0];

        [Header("Interaction")]
        [SerializeField, Min(0f)] private float interactionRadius = 1.5f;
        [SerializeField] private Transform player;
        [SerializeField] private DialogueUI ui;

        [Header("Events")]
        [Tooltip("Invoked every time this NPC's dialogue closes after its last line.")]
        public UnityEvent onDialogueFinished = new UnityEvent();

        private static int lastHandledFrame = -1;

        private InputAction interactAction;
        private IPlayerMovementLock movementLock;
        private DialogueUI subscribedUI;
        private int nextReferenceResolveFrame;
        private bool dialogueOwner;
        private bool notifyWhenClosed;
        private IDialogueSource source;

        private void Awake()
        {
            source = GetComponent<IDialogueSource>();
            ResolveSceneReferences();
            CacheMovementLock();
        }

        private void OnEnable()
        {
            ResolveSceneReferences();
            CacheMovementLock();

            if (ui != null)
            {
                SubscribeToUI();
            }
            else
            {
                Debug.LogWarning("DialogueInteractable has no DialogueUI assigned.", this);
            }

            InputActionAsset actions = InputSystem.actions;
            if (actions == null)
            {
                Debug.LogError(
                    "Project-wide Input Actions are not assigned. " +
                    "Assign InputSystem_Actions in Project Settings > Input System Package.",
                    this);
                return;
            }

            interactAction = actions.FindAction(InteractActionPath, false);
            if (interactAction == null)
            {
                Debug.LogError("Input action '" + InteractActionPath + "' was not found.", this);
                return;
            }

            if (interactAction.actionMap != null)
            {
                interactAction.actionMap.Enable();
            }

            // Started fires on the key press, even though Interact is configured
            // as a Hold interaction. This keeps quick taps working without
            // changing InputSystem_Actions.inputactions.
            interactAction.started += HandleInteractStarted;
        }

        private void OnDisable()
        {
            if (interactAction != null)
            {
                interactAction.started -= HandleInteractStarted;
                interactAction = null;
            }

            UnsubscribeFromUI();

            bool wasDialogueOwner = dialogueOwner;
            dialogueOwner = false;
            notifyWhenClosed = false;

            if (wasDialogueOwner && ui != null && ui.IsOpen)
            {
                ui.Close();
            }

            if (wasDialogueOwner)
            {
                SetMovementLocked(false);
            }

            if (ui != null)
            {
                ui.SetPromptRequest(this, false);
            }
        }

        private void Update()
        {
            if ((ui == null || player == null) && Time.frameCount >= nextReferenceResolveFrame)
            {
                ResolveSceneReferences();
                SubscribeToUI();
                nextReferenceResolveFrame = Time.frameCount + 30;
            }

            if (ui == null || player == null)
            {
                return;
            }

            ui.SetPromptRequest(this, IsPlayerInRange());
        }

        private void HandleInteractStarted(InputAction.CallbackContext context)
        {
            // Several interactables can subscribe to the same action. Consume a
            // press only once per frame so nearby NPCs cannot advance or reopen
            // the dialogue with the same key event.
            if (Time.frameCount == lastHandledFrame)
            {
                return;
            }

            if (ui == null || player == null)
            {
                ResolveSceneReferences();
                SubscribeToUI();
            }

            if (ui == null || player == null)
            {
                return;
            }

            if (ui.IsOpen)
            {
                if (!dialogueOwner)
                {
                    return;
                }

                lastHandledFrame = Time.frameCount;
                if (!ui.OpenedThisFrame)
                {
                    ui.Advance();
                }

                return;
            }

            if (!IsPlayerInRange() || !IsNearestInRange())
            {
                return;
            }

            bool notifyFinished = true;
            DialogueLine[] selectedLines = source != null ? source.GetLines(out notifyFinished) : lines;
            if (TryOpen(selectedLines, notifyFinished))
                lastHandledFrame = Time.frameCount;
        }

        public bool TryOpen(DialogueLine[] selectedLines, bool notifyFinished)
        {
            if (!isActiveAndEnabled || ui == null || player == null || ui.IsOpen) return false;
            if (selectedLines == null || selectedLines.Length == 0)
            {
                Debug.LogWarning("DialogueInteractable has no dialogue lines.", this);
                return false;
            }

            CacheMovementLock();
            if (movementLock == null)
            {
                Debug.LogWarning(
                    "Player does not implement IPlayerMovementLock; dialogue will not block movement.",
                    player);
            }

            SetMovementLocked(true);

            dialogueOwner = true;
            notifyWhenClosed = notifyFinished;
            ui.SetPromptRequest(this, false);
            ui.SetAppearance(GetComponent<DialogueAppearance>());
            ui.Open(selectedLines);

            if (!ui.IsOpen)
            {
                // Open failed (for example, an empty array supplied at runtime).
                dialogueOwner = false;
                notifyWhenClosed = false;
                SetMovementLocked(false);
            }

            return ui.IsOpen;
        }

        private void HandleDialogueClosed()
        {
            if (!dialogueOwner)
            {
                return;
            }

            dialogueOwner = false;
            bool notify = notifyWhenClosed;
            notifyWhenClosed = false;
            SetMovementLocked(false);

            if (notify && onDialogueFinished != null)
            {
                onDialogueFinished.Invoke();
            }
        }

        private bool IsPlayerInRange()
        {
            if (player == null)
            {
                return false;
            }

            float radius = Mathf.Max(0f, interactionRadius);
            return DistanceSquaredToPlayer() <= radius * radius;
        }

        private float DistanceSquaredToPlayer()
        {
            if (player == null)
            {
                return float.PositiveInfinity;
            }

            Vector2 delta = (Vector2)player.position - (Vector2)transform.position;
            return delta.sqrMagnitude;
        }

        /// <summary>
        /// True when no other active NPC sharing the same player is closer to
        /// it. Exact ties are broken by instance ID so only one NPC handles the
        /// press.
        /// </summary>
        private bool IsNearestInRange()
        {
            float myDistance = DistanceSquaredToPlayer();
            DialogueInteractable[] all = FindObjectsByType<DialogueInteractable>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            for (int i = 0; i < all.Length; i++)
            {
                DialogueInteractable other = all[i];
                if (other == this ||
                    !other.isActiveAndEnabled ||
                    other.player != player ||
                    !other.IsPlayerInRange())
                {
                    continue;
                }

                float otherDistance = other.DistanceSquaredToPlayer();
                if (otherDistance < myDistance ||
                    (Mathf.Approximately(otherDistance, myDistance) &&
                     other.GetInstanceID() < GetInstanceID()))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Fills the player and UI references when a prefab instance was left
        /// unwired. References assigned in the inspector always win.
        /// </summary>
        private void ResolveSceneReferences()
        {
            if (player == null)
            {
                player = FindPlayerTransform();
            }

            if (ui == null)
            {
                ui = FindFirstObjectByType<DialogueUI>(FindObjectsInactive.Include);
            }
        }

        private static Transform FindPlayerTransform()
        {
            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IPlayerMovementLock)
                {
                    return behaviours[i].transform;
                }
            }

            GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
            return taggedPlayer != null ? taggedPlayer.transform : null;
        }

        private void SubscribeToUI()
        {
            if (ui == null || subscribedUI == ui)
            {
                return;
            }

            UnsubscribeFromUI();
            subscribedUI = ui;
            ui.Closed += HandleDialogueClosed;
        }

        private void UnsubscribeFromUI()
        {
            if (subscribedUI == null)
            {
                return;
            }

            subscribedUI.Closed -= HandleDialogueClosed;
            subscribedUI = null;
        }

        private void CacheMovementLock()
        {
            if (player == null)
            {
                movementLock = null;
                return;
            }

            movementLock = player.GetComponentInParent<IPlayerMovementLock>();
            if (movementLock == null)
            {
                movementLock = player.GetComponentInChildren<IPlayerMovementLock>(true);
            }
        }

        private void SetMovementLocked(bool locked)
        {
            if (movementLock == null)
            {
                CacheMovementLock();
            }

            if (movementLock != null)
            {
                movementLock.SetMovementEnabled(!locked);
            }
        }
    }
}
