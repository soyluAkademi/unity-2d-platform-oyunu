using UnityEngine;

namespace PayeGames.Platformer
{
    // Animator parametre isimleri tek yerde; script içinde string yazılmaz
    public static class AnimatorParams
    {
        public static readonly int XVelocity = Animator.StringToHash("xVelocity");
        public static readonly int YVelocity = Animator.StringToHash("yVelocity");
        public static readonly int IsGrounded = Animator.StringToHash("IsGrounded");
        public static readonly int IsWallSliding = Animator.StringToHash("IsWallSliding");
        public static readonly int Hit = Animator.StringToHash("Hit");

        // Trampoline
        public static readonly int Jumping = Animator.StringToHash("Jumping");

        // Falling Platform
        public static readonly int FallingOff = Animator.StringToHash("Off");

        // Patrol Enemy
        public static readonly int IsWalking = Animator.StringToHash("IsWalking");
    }
}
