using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace HeroTower.Player
{
    public abstract class PlayerBaseState : IState
    {
        protected readonly PlayerStateMachine sm;
        protected readonly PlayerController player;
        protected readonly PlayerSpineAnimator spineAnimator;
        
        protected PlayerBaseState(PlayerStateMachine sm)
        {
            this.sm = sm;
            player = sm.Player;
            spineAnimator = sm.Player.SpineAnimator;
        }

        // Tới node đích của phase (Rương / Công chúa / Boss): khoá camera, zoom vào giữa player và đích.
        // Camera được mở lại bởi flow sau đó (PhaseExitReveal / Revive / load level).
        protected void PlayGoalCameraZoom(Vector3 goalWorldPosition, CancellationToken ct)
        {
            var camera = player.CameraController;
            if (camera == null) return;

            camera.SetInputEnabled(false);
            var focus = (player.transform.position + goalWorldPosition) * 0.5f;
            camera.PlayGoalNodeZoomAsync(focus, ct).SuppressCancellationThrow().Forget();
        }

        public virtual void OnEnter() { }
        public virtual void OnUpdate() { }
        public virtual void OnFixedUpdate() { }
        public virtual void OnExit() { }
    }
}
