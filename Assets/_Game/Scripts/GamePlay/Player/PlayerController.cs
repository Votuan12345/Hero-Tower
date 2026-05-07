using Cysharp.Threading.Tasks;
using Game.Input;
using Sirenix.OdinInspector;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour, ICharacterActor
    {
        #region Fields
        [Header("References")]
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform checkGround;
        [SerializeField] private CharacterEvents events;
        [SerializeField] private GameObject smokeEffect;
        
        [Header("Movement")]
        public float baseSpeed = 6f;
        public float rotationSmoothTime = 0.12f;
        public float speedChangeRate = 10f;

        [Header("Jump & Gravity")]
        public float JumpHeight = 1.8f;
        public float Gravity = -13f;
        public float JumpTimeout = 0.1f;
        public float FallTimeout = 0.15f;
        
        [Header("Grounded")]
        public bool Grounded;
        public float GroundedRadius = 0.28f;
        public LayerMask GroundLayers;
        public float castDistance = 0.15f;

        #endregion

        #region private + public ref
        private CharacterController _controller;
        
        [ShowInInspector, ReadOnly]
        private float _speed;
        private float _rotationVelocity;
        
        [ShowInInspector, ReadOnly]
        private float _verticalVelocity;

        private const float TerminalVelocity = -53f;

        private float _jumpTimeoutDelta;
        private float _fallTimeoutDelta;

        public PlayerStateMachine PlayerFsm { get; private set; }
        public PlayerInputHandler Input => input;
        public float VerticalVelocity => _verticalVelocity;
        public bool IsPlayer { get; set; }
        public Transform Transform => transform;
        public StateMachine Fsm { get; }
        public CharacterController CharacterController => _controller;
        public GameObject SmokeEffect => smokeEffect;
        #endregion
        
        #region Init
        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
        }
        
        private void Start()
        {
            _jumpTimeoutDelta = JumpTimeout;
            _fallTimeoutDelta = FallTimeout;
            
            PlayerFsm = new PlayerStateMachine(this, animator);

            events.Init(this);

            // if (skinManagers != null)
            // {
            //     foreach (var skinManager in skinManagers)
            //     {
            //         skinManager.Init();
            //     }
            // }

            IsPlayer = true;
            PlayerFsm.ChangeState(PlayerFsm.IdleState);
        }

        #endregion
        private void Update()
        {
            PlayerFsm.OnUpdate();
            UpdateGrounded();
        }

        #region ===== PUBLIC API (State sẽ gọi) =====

        public void TickMove(Vector2 moveInput, bool analogMovement)
        {
            MoveInternal(moveInput, analogMovement);
        }

        public void TickJump(bool jumpPressed)
        {
            HandleJump(jumpPressed);
        }

        public void TickGravity()
        {
            ApplyGravity();
        }
        
        #endregion

        #region ===== INTERNAL LOGIC =====

        private void UpdateGrounded()
        {
            Grounded = Physics.SphereCast(
                checkGround.position,
                GroundedRadius,
                Vector3.down,
                out var hit,
                castDistance,
                GroundLayers,
                QueryTriggerInteraction.Ignore
            );
        }
        
        private void MoveInternal(Vector2 moveInput, bool analogMovement)
        {
            MoveNormal(moveInput, analogMovement);
        }

        private void MoveNormal(Vector2 moveInput, bool analogMovement)
        {
            var speed = baseSpeed;
            var targetSpeed = speed;
    
            if (moveInput == Vector2.zero)
                targetSpeed = 0f;

            var currentSpeed = new Vector3(
                _controller.velocity.x,
                0,
                _controller.velocity.z
            ).magnitude;

            var inputMagnitude = analogMovement ? moveInput.magnitude : 1f;

            _speed = Mathf.Lerp(
                currentSpeed,
                targetSpeed * inputMagnitude,
                Time.deltaTime * speedChangeRate
            );
            _speed = Mathf.Round(_speed * 1000f) / 1000f;

            var inputDir = new Vector3(moveInput.x, 0, moveInput.y).normalized;

            if (moveInput != Vector2.zero)
            {
                // Bỏ cameraController.CurrentYaw, xoay thẳng theo joystick
                var targetRotation = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg;

                var rotation = Mathf.SmoothDampAngle(
                    transform.eulerAngles.y,
                    targetRotation,
                    ref _rotationVelocity,
                    rotationSmoothTime
                );

                transform.rotation = Quaternion.Euler(0, rotation, 0);
            }

            var moveDir = transform.forward;

            _controller.Move(
                moveDir * (_speed * Time.deltaTime) +
                Vector3.up * (_verticalVelocity * Time.deltaTime)
            );
        }
        
        private void HandleJump(bool jumpPressed)
        {
            if (!Grounded)
            {
                return;
            }

            _fallTimeoutDelta = FallTimeout;

            if (_verticalVelocity < 0f)
                _verticalVelocity = -2f;

            if (jumpPressed && _jumpTimeoutDelta <= 0f)
            {
                _verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                _jumpTimeoutDelta = JumpTimeout;
            }

            if (_jumpTimeoutDelta >= 0f)
                _jumpTimeoutDelta -= Time.deltaTime;
        }

        private void ApplyGravity()
        {
            if (!Grounded)
            {
                if (_fallTimeoutDelta >= 0f)
                    _fallTimeoutDelta -= Time.deltaTime;
            }

            if (_verticalVelocity > TerminalVelocity)
            {
                _verticalVelocity += Gravity * Time.deltaTime;
            }
        }

        #endregion
        
        private void OnDisable()
        {
            PlayerFsm.ChangeState(PlayerFsm.IdleState);
        }
        
#if UNITY_EDITOR
        [Button("GetState")]
        private void GetState()
        {
            GameLogger.Log(PlayerFsm.CurrentState.ToString());
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Grounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(checkGround.position, GroundedRadius);
        }
#endif
    }
}
