using UnityEngine;

namespace VinylShores.UI
{
    /// <summary>A visual-only hop and lift. Movement keeps ownership of the player and its animator.</summary>
    internal sealed class RecordRewardDance
    {
        private readonly SpriteRenderer playerArt;
        private readonly Rigidbody2D playerBody;
        private readonly SpriteRenderer dancer;
        private readonly Sprite jump;
        private readonly Sprite lift;

        private RecordRewardDance(SpriteRenderer playerArt, Rigidbody2D playerBody, Sprite jump, Sprite lift)
        {
            this.playerArt = playerArt;
            this.playerBody = playerBody;
            this.jump = jump;
            this.lift = lift;

            var visual = new GameObject("Reward Dance") { layer = playerArt.gameObject.layer };
            visual.transform.SetParent(playerArt.transform, false);
            dancer = visual.AddComponent<SpriteRenderer>();
            dancer.sharedMaterial = playerArt.sharedMaterial;
            dancer.color = playerArt.color;
            dancer.sortingLayerID = playerArt.sortingLayerID;
            dancer.sortingOrder = playerArt.sortingOrder;
            dancer.renderingLayerMask = playerArt.renderingLayerMask;
            dancer.sprite = lift;
            playerArt.forceRenderingOff = true;
            Pose(0);
        }

        public static RecordRewardDance TryCreate(Transform player, SpriteRenderer playerArt, Sprite jump, Sprite lift)
        {
            if (playerArt == null || !playerArt.enabled || playerArt.forceRenderingOff ||
                playerArt.sprite == null || jump == null || lift == null) return null;
            return new RecordRewardDance(playerArt, player.GetComponent<Rigidbody2D>(), jump, lift);
        }

        public bool Pose(float time)
        {
            if (dancer == null || playerArt == null || playerArt.sprite == null ||
                playerBody != null && playerBody.linearVelocity.sqrMagnitude > .025f) return false;

            float left = Hop(time, .13f, .52f);
            float right = Hop(time, .76f, .46f);
            float air = left + right;
            Sprite pose = air > .08f ? jump : lift;
            dancer.sprite = pose;

            // The exploration sprite can be scaled by its parent (Mountain uses a
            // 5.88x Visual for the 100 PPU Boy sheet). Keep the celebration sprite
            // at normal world size and compute its offset in world units.
            Vector3 parentScale = playerArt.transform.lossyScale;
            dancer.transform.localScale = new Vector3(
                Mathf.Approximately(parentScale.x, 0f) ? 1f : 1f / parentScale.x,
                Mathf.Approximately(parentScale.y, 0f) ? 1f : 1f / parentScale.y,
                Mathf.Approximately(parentScale.z, 0f) ? 1f : 1f / parentScale.z);

            // The rhythm Jump sprite has a foot pivot. Match the exploration sprite's origin.
            Vector2 playerPivot = playerArt.sprite.pivot / playerArt.sprite.pixelsPerUnit;
            Vector2 posePivot = pose.pivot / pose.pixelsPerUnit;
            Vector2 playerPivotWorld = Vector2.Scale(playerPivot,
                new Vector2(playerArt.transform.lossyScale.x, playerArt.transform.lossyScale.y));
            Vector2 pivotOffset = posePivot - playerPivotWorld;
            var offset = new Vector2((right - left) * .10f, left * .32f + right * .26f);
            dancer.transform.position = playerArt.transform.position +
                (Vector3)(pivotOffset + offset);
            dancer.transform.rotation = Quaternion.Euler(0, 0, (left - right) * 9f);
            return true;
        }

        public void Close()
        {
            if (playerArt != null) playerArt.forceRenderingOff = false;
            if (dancer == null) return;
            dancer.enabled = false;
            Object.Destroy(dancer.gameObject);
        }

        private static float Hop(float time, float start, float length) =>
            Mathf.Sin(Mathf.PI * Mathf.Clamp01((time - start) / length));
    }
}
