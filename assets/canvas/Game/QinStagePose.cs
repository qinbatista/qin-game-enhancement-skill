using System;
using UnityEngine;

namespace QinCanvasKit
{
    // Four independent channels authored in Animation. Units: canvas px, degrees, relative size, light.
    public sealed class QinStagePose : MonoBehaviour
    {
        public float Lift, Angle, Pulse, Flash;
        private Animator animator;
        private int state;
        private float duration;

        public void Bind(RuntimeAnimatorController _controller, AnimationClip _clip)
        {
            duration = _clip.length;
            animator = gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = _controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            animator.speed = 0;
            state = Animator.StringToHash("Base Layer." + _clip.name);
            animator.Rebind();
            if (!animator.HasState(0, state) || duration <= 0)
                throw new InvalidOperationException("Invalid animation state " + _clip.name);
            Sample(0);
        }

        // One stage clock survives pause, captures and replay. The animator never writes to a hit target.
        public void Sample(float _seconds)
        {
            animator.Play(state, 0, Mathf.Repeat(_seconds / duration, 1));
            animator.Update(0);
        }
    }
}
