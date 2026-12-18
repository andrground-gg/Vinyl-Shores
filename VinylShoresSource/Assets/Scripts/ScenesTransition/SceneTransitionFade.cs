using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VinylShores.Core;

internal sealed class SceneTransitionFade : MonoBehaviour
{
    private static SceneTransitionFade current;
    private CanvasGroup curtain;

    public static bool IsRunning => current != null;

    public static void Load(string scene, string spawnId, float seconds, IPlayerMovementLock movement)
    {
        var root = new GameObject("Scene Transition", typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        root.GetComponent<Canvas>().sortingOrder = short.MaxValue;
        DontDestroyOnLoad(root);

        var cover = new GameObject("Curtain", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)cover.transform;
        rect.SetParent(root.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        cover.GetComponent<Image>().color = Color.black;

        current = root.AddComponent<SceneTransitionFade>();
        current.curtain = root.GetComponent<CanvasGroup>();
        current.curtain.alpha = 0;
        current.StartCoroutine(current.Transition(scene, spawnId, seconds, movement));
    }

    private IEnumerator Transition(string scene, string spawnId, float seconds, IPlayerMovementLock movement)
    {
        movement?.SetMovementEnabled(false);
        yield return Fade(0, 1, seconds);
        // Keep a fully black frame on screen before Unity starts loading.
        yield return null;
        SpawnPoint.NextSpawnId = spawnId;
        yield return SceneManager.LoadSceneAsync(scene);

        var player = GameObject.FindWithTag("Player");
        var destinationMovement = player != null ? player.GetComponent<IPlayerMovementLock>() : null;
        destinationMovement?.SetMovementEnabled(false);
        // Give the spawn point and camera one frame to settle.
        yield return null;
        yield return Fade(1, 0, seconds);
        destinationMovement?.SetMovementEnabled(true);
        Destroy(gameObject);
    }

    private IEnumerator Fade(float from, float to, float seconds)
    {
        float elapsed = 0;
        while (elapsed < seconds)
        {
            curtain.alpha = Mathf.SmoothStep(from, to, elapsed / seconds);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        curtain.alpha = to;
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
    }
}
