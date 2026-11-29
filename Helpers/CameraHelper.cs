using UnityEngine;

namespace DebugMod.Helpers;

public static class CameraHelper
{
    // Everything from CameraController.DoPositionToHero necessary to instantly position the camera
    public static void PositionToHeroInstant(CameraController cc)
    {
        HeroController hero = cc.hero_ctrl;

        cc.GetTilemapInfo();
        cc.camTarget.PositionToStart();
        cc.UpdateTargetDestinationDelta();

        Vector3 newPosition = cc.KeepWithinSceneBounds(cc.camTarget.transform.position);
        bool atHorizontalBounds = cc.IsAtHorizontalSceneBounds(newPosition, out bool leftSide);

        if (cc.currentLockArea)
        {
            cc.PositionToHeroFacing(newPosition, useXOffset: true);
            cc.transform.SetPosition2D(cc.KeepWithinLockBounds(cc.transform.position));
        }
        else
        {
            cc.PositionToHeroFacing(newPosition, useXOffset: false);
        }

        if (atHorizontalBounds)
        {
            if (leftSide && !hero.cState.facingRight || !leftSide && hero.cState.facingRight)
            {
                cc.transform.SetPosition2D(newPosition);
            }
            else if (cc.IsTouchingSides(cc.targetDeltaX))
            {
                cc.transform.SetPosition2D(newPosition);
            }
            else if (hero.cState.facingRight)
            {
                cc.transform.SetPosition2D(hero.transform.position.x + 1f, newPosition.y);
            }
            else
            {
                cc.transform.SetPosition2D(hero.transform.position.x - 1f, newPosition.y);
            }
        }
    }

    public static void EnterOverlappingLockAreas()
    {
        Collider2D heroCollider = HeroController.instance.col2d;

        Bounds bounds = heroCollider.bounds;
        // ReSharper disable once Unity.PreferNonAllocApi
        foreach (Collider2D overlap in Physics2D.OverlapBoxAll(bounds.center, bounds.size, 0f))
        {
            if (overlap.TryGetComponent(out CameraLockArea lockArea))
            {
                lockArea.OnTriggerEnter2D(heroCollider);
            }
        }
    }
}
