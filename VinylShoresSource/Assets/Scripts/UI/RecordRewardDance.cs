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
            // The rhythm Jump sprite has a foot pivot. Match the exploration sprite's origin.
            Vector2 pivotOffset = pose.pivot / pose.pixelsPerUnit -
                playerArt.sprite.pivot / playerArt.sprite.pixelsPerUnit;
            var offset = new Vector2((right - left) * .10f, left * .32f + right * .26f);
            dancer.transform.SetLocalPositionAndRotation(pivotOffset + offset,
                Quaternion.Euler(0, 0, (left - right) * 9f));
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
