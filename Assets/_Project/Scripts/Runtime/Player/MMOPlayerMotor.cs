using RPGClone.Buffs;
using RPGClone.Water;
using RPGClone.Characters;
using RPGClone.Services;
using System;
using UnityEngine;

namespace RPGClone.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(MMOInputReader))]
    public sealed class MMOPlayerMotor : MonoBehaviour, IMMOPlayerLocomotionSource
    {
        [SerializeField] private MMOPlayerMovementConfig movementConfig;
        [SerializeField] private MMOThirdPersonCamera cameraController;

        private CharacterController characterController;
        private MMOInputReader inputReader;
        private MMOCharacterIdentity identity;
        private MMOCharacterBuffController buffController;
        private readonly RaycastHit[] groundProbeHits = new RaycastHit[8];
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private WaterTrail trail;
        public bool IsSwimming { get; private set; }
        private bool isGrounded;
        private bool hasGroundContact;
        private bool wasGrounded;
        private float lastGroundedTime = float.NegativeInfinity;
        private float jumpBufferedUntil = float.NegativeInfinity;
        private float ignoreGroundingUntil = float.NegativeInfinity;
        private float groundContactGap = float.PositiveInfinity;

        public MMOPlayerMovementConfig MovementConfig => movementConfig;
        public float CurrentPlanarSpeed => new Vector2(horizontalVelocity.x, horizontalVelocity.z).magnitude;
        public Vector3 CurrentPlanarVelocity => horizontalVelocity;
        public float VerticalVelocity => verticalVelocity;
        public bool IsGrounded => isGrounded;
        public bool IsAirborne => !isGrounded && !IsSwimming;
        public bool HasGroundContact => hasGroundContact;
        public event Action Jumped;
        public event Action BecameAirborne;
        public event Action Landed;
        public Vector2 CurrentLocalPlanarVelocity
        {
            get
            {
                Vector3 localVelocity = transform.InverseTransformDirection(horizontalVelocity);
                return new Vector2(localVelocity.x, localVelocity.z);
            }
        }

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            inputReader = GetComponent<MMOInputReader>();
            identity = GetComponent<MMOCharacterIdentity>();
            buffController = GetComponent<MMOCharacterBuffController>();
            isGrounded = characterController.isGrounded;
            hasGroundContact = isGrounded;
            wasGrounded = isGrounded;
        }

        private void Start()
        {
            Camera localCamera = MMOGameplaySessionService.LocalPlayer.MainCamera;
            if (cameraController == null && localCamera != null)
            {
                cameraController = localCamera.GetComponent<MMOThirdPersonCamera>();
            }
        }

        private readonly MMOMovementReconciliation reconciliation = new();

        private MMOChargePlayback charge = new();
        private Multiplayer.MMODeathWalk life;
        public Multiplayer.MMODeathWalk Life => life;

        internal void SetLife(Multiplayer.MMODeathWalk state, Vector3 position, Quaternion facing)
        {
            if (state.revision == life.revision) return;
            life = state;
            charge = new MMOChargePlayback();
            ResetForCharge();
            IsSwimming = false;
            ignoreGroundingUntil = lastGroundedTime = float.NegativeInfinity;
            bool active = characterController && characterController.enabled;
            if (active) characterController.enabled = false;
            transform.SetPositionAndRotation(position, facing);
            if (active) characterController.enabled = true;
            if (cameraController && !Multiplayer.MMORealmConfiguration.IsServerProcess)
                cameraController.SnapOnNextFrame();
        }
        private uint lastPose;

        internal bool PlayingCharge => charge.Active;

        internal void ResetForCharge()
        {
            reconciliation.ResetPrediction();
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0;
            jumpBufferedUntil = float.NegativeInfinity;
        }

        internal void ReceivePose(Multiplayer.MMOSessionParticipantRuntimeSnapshot pose)
        {
            if (pose.lifeRevision != life.revision || pose.poseSequence <= lastPose) return;
            lastPose = pose.poseSequence;
            if (pose.chargeElapsed >= 0f || charge.Active)
            {
                if (!charge.Active) ResetForCharge();
                charge.Receive(transform.position, transform.rotation, pose.position.ToVector3(),
                    Quaternion.Euler(pose.rotationEuler.ToVector3()), pose.chargeElapsed);
                return;
            }

            AcknowledgeMovement(pose.acknowledgedInput, pose.inputOrigin);
        }

        public void AcknowledgeMovement(uint sequence, Vector3 origin)
        {
            if (!reconciliation.Acknowledge(sequence, origin, transform.position, out Vector3 warp)) return;
            bool active = characterController.enabled;
            if (active) characterController.enabled = false;
            transform.position = warp;
            if (active) characterController.enabled = true;
        }

        private void Update()
        {
            RPGClone.Multiplayer.MMORealmActor realmActor = GetComponent<RPGClone.Multiplayer.MMORealmActor>();
            if (!RPGClone.Multiplayer.MMORealmConfiguration.IsServerProcess && !RPGClone.Multiplayer.MMONetcodeSessionService.IsConnected) return;
            if (life.phase == Multiplayer.MMOLifePhase.Fallen) return;
            MMOInputState input = realmActor != null ? realmActor.MovementInput : inputReader.Current;
            if (realmActor == null)
            {
                if (charge.Active)
                {
                    // Do not record walking inputs against server positions mid-dash.
                    charge.Advance(Time.unscaledDeltaTime, out Vector3 position, out Quaternion rotation);
                    transform.SetPositionAndRotation(position, rotation);
                    return;
                }

                uint sent = RPGClone.Multiplayer.MMORealmMessages.SendInput(input,
                    input.RightMouseHeld && cameraController != null ? cameraController.PlanarYaw : transform.eulerAngles.y,
                    cameraController != null ? cameraController.Pitch : 0, life.revision);
                reconciliation.Record(sent, transform.position);
            }
            MMOPlayerMovementConfig config = movementConfig;
            if (config == null)
            {
                Debug.LogWarning($"{nameof(MMOPlayerMotor)} on {name} has no movement config.", this);
                return;
            }

            bool movementPrevented = IsMovementPrevented();
            if (input.JumpPressed && !movementPrevented)
            {
                jumpBufferedUntil = Time.time + config.jumpInputBufferSeconds;
            }
            else if (movementPrevented)
            {
                jumpBufferedUntil = float.NegativeInfinity;
            }

            if (!movementPrevented || !buffController.IsPetrified) UpdateFacing(input, config);
            var water = MMOWaterBody.At(transform.position, MMOWaterBody.FloatDepth - .035f);
            if (realmActor == null) trail.Update(transform.position, CurrentPlanarSpeed);
            if (water && (IsSwimming || verticalVelocity <= 0))
            {
                float pitch = realmActor != null ? realmActor.AimPitch : cameraController != null ? cameraController.Pitch : 0;
                Swim(water.Level, input, pitch, movementPrevented, config);
                return;
            }

            IsSwimming = false;
            bool canUseContactForMovement = Time.time >= ignoreGroundingUntil && verticalVelocity <= 0f;
            bool groundedForMovement = isGrounded
                || (canUseContactForMovement && (hasGroundContact || characterController.isGrounded));
            if (groundedForMovement)
            {
                lastGroundedTime = Time.time;
            }

            UpdateHorizontalVelocity(input, config, groundedForMovement, movementPrevented);
            bool jumpedThisFrame = UpdateVerticalVelocity(config, groundedForMovement, movementPrevented);

            Vector3 motion = horizontalVelocity;
            motion.y = verticalVelocity;
            CollisionFlags collisionFlags = characterController.Move(motion * Time.deltaTime + reconciliation.Step(Time.deltaTime));
            UpdateGrounding(collisionFlags, config, jumpedThisFrame);
        }

        public static Vector3 SwimDirection(MMOInputState input, float pitch)
        {
            float angle = input.RightMouseHeld ? Mathf.Clamp(pitch, -89, 89) * Mathf.Deg2Rad : 0;
            float vertical = input.Descend ? -1 : input.Ascend ? 1 : -Mathf.Sin(angle) * input.Forward;
            float forward = input.Descend || input.Ascend ? input.Forward : Mathf.Cos(angle) * input.Forward;
            return Vector3.ClampMagnitude(new Vector3(input.Strafe, vertical, forward), 1);
        }

        public static bool CanSurfaceJump(float room, bool prevented, bool descending, bool pressed) =>
            room <= .085f && !prevented && !descending && pressed;

        private void Swim(float level, MMOInputState input, float pitch, bool prevented, MMOPlayerMovementConfig config)
        {
            lastGroundedTime = float.NegativeInfinity;
            wasGrounded = hasGroundContact = isGrounded = false;
            float room = level - MMOWaterBody.FloatDepth - transform.position.y;
            bool landing = !IsSwimming && verticalVelocity < 0 && room < 1.2f;
            bool breach = CanSurfaceJump(room, prevented, input.Descend, Time.time <= jumpBufferedUntil);
            jumpBufferedUntil = float.NegativeInfinity;
            IsSwimming = !breach;
            Vector3 local = SwimDirection(input, pitch);
            // At the waterline Space launches a jump. Don't spend planar speed on a clamped ascent.
            if (breach || (room <= .001f && input.Ascend && !input.Descend))
                local = Vector3.ClampMagnitude(new Vector3(input.Strafe, 0f, input.Forward), 1f);
            Vector3 direction = prevented ? Vector3.zero : transform.TransformDirection(local);
            float speed = (input.Forward < 0 ? config.backwardSpeed : config.forwardSpeed) * GetMovementSpeedMultiplier();
            Vector3 velocity = direction * (speed * .6746f);
            verticalVelocity = velocity.y;
            velocity.y = 0;
            horizontalVelocity = velocity;
            if (breach)
            {
                horizontalVelocity *= 1.15f;
                verticalVelocity = Mathf.Sqrt(2 * config.gravity * config.jumpHeight);
                ignoreGroundingUntil = Time.time + config.jumpGroundingLockSeconds;
                Jumped?.Invoke();
            }
            Vector3 move = horizontalVelocity * Time.deltaTime;
            move.y = breach ? verticalVelocity * Time.deltaTime : Mathf.Min(room, verticalVelocity * Time.deltaTime);
            if (landing && !breach && verticalVelocity >= 0) move.y = room;
            Vector3 correction = reconciliation.Step(Time.deltaTime);
            if (!breach) correction.y = Mathf.Min(room - move.y, correction.y);
            var flags = characterController.Move(move + correction);
            if (!breach && (flags != CollisionFlags.None || move.y == 0))
                verticalVelocity = characterController.velocity.y;
        }

        private void UpdateFacing(MMOInputState input, MMOPlayerMovementConfig config)
        {
            RPGClone.Multiplayer.MMORealmActor realmActor = GetComponent<RPGClone.Multiplayer.MMORealmActor>();
            // Rebase keyboard steering on the same pre-input heading as the owner.
            // A missed turn packet must not leave the two motors walking in different directions.
            if (realmActor && realmActor.ConsumeFacing() && !input.RightMouseHeld)
                transform.rotation = Quaternion.Euler(0, realmActor.AimYaw, 0);
            if (input.RightMouseHeld && (realmActor != null || cameraController != null))
            {
                Quaternion targetRotation = Quaternion.Euler(0f, realmActor != null ? realmActor.AimYaw : cameraController.PlanarYaw, 0f);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    1f - Mathf.Exp(-config.mouseFacingSharpness * Time.deltaTime));
                return;
            }

            if (!Mathf.Approximately(input.Turn, 0f))
            {
                transform.Rotate(0f, input.Turn * config.keyboardTurnDegreesPerSecond * Time.deltaTime, 0f);
            }
        }

        private void UpdateHorizontalVelocity(
            MMOInputState input,
            MMOPlayerMovementConfig config,
            bool groundedForMovement,
            bool movementPrevented)
        {
            if (movementPrevented)
            {
                horizontalVelocity = Vector3.zero;
                return;
            }

            Vector3 desiredVelocity = Vector3.zero;

            if (!Mathf.Approximately(input.Forward, 0f))
            {
                float speed = (input.Forward > 0f ? config.forwardSpeed : config.backwardSpeed) * GetMovementSpeedMultiplier();
                desiredVelocity += transform.forward * (input.Forward * speed);
            }

            if (!Mathf.Approximately(input.Strafe, 0f))
            {
                desiredVelocity += transform.right * (input.Strafe * config.strafeSpeed * GetMovementSpeedMultiplier());
            }

            float moveRate = desiredVelocity.sqrMagnitude > horizontalVelocity.sqrMagnitude
                ? (groundedForMovement ? config.acceleration : config.airAcceleration)
                : (groundedForMovement ? config.deceleration : config.airDeceleration);

            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity,
                desiredVelocity,
                moveRate * Time.deltaTime);
        }

        private bool UpdateVerticalVelocity(
            MMOPlayerMovementConfig config,
            bool groundedForMovement,
            bool movementPrevented)
        {
            if (groundedForMovement && verticalVelocity < 0f)
            {
                bool hasImmediateSupport = characterController.isGrounded
                    || (hasGroundContact && groundContactGap <= characterController.skinWidth + 0.01f);
                verticalVelocity = hasImmediateSupport
                    ? config.groundedStickVelocity
                    : -Mathf.Max(Mathf.Abs(config.groundedStickVelocity), config.groundSnapSpeed);
            }

            bool jumpedThisFrame = false;
            if (!movementPrevented
                && Time.time <= jumpBufferedUntil
                && Time.time <= lastGroundedTime + config.jumpCoyoteSeconds)
            {
                verticalVelocity = Mathf.Sqrt(2f * config.gravity * config.jumpHeight);
                jumpBufferedUntil = float.NegativeInfinity;
                isGrounded = false;
                hasGroundContact = false;
                ignoreGroundingUntil = Time.time + config.jumpGroundingLockSeconds;
                jumpedThisFrame = true;
                Jumped?.Invoke();
            }

            verticalVelocity -= config.gravity * Time.deltaTime;
            verticalVelocity = Mathf.Max(verticalVelocity, -config.maxFallSpeed);
            return jumpedThisFrame;
        }

        private void UpdateGrounding(CollisionFlags collisionFlags, MMOPlayerMovementConfig config, bool jumpedThisFrame)
        {
            wasGrounded = isGrounded;
            hasGroundContact = !jumpedThisFrame && HasSupportedGround(collisionFlags, config);
            bool acceptsGrounding = hasGroundContact
                && Time.time >= ignoreGroundingUntil
                && verticalVelocity <= 0f;

            if ((collisionFlags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
            }

            if (acceptsGrounding)
            {
                isGrounded = true;
                lastGroundedTime = Time.time;
                if (verticalVelocity < 0f)
                {
                    verticalVelocity = movementConfig != null
                        ? movementConfig.groundedStickVelocity
                        : -2f;
                }

                if (!wasGrounded)
                {
                    Landed?.Invoke();
                }

                return;
            }

            if (CanKeepGroundedDuringGrace(config))
            {
                isGrounded = true;
                return;
            }

            isGrounded = false;
            if (wasGrounded)
            {
                BecameAirborne?.Invoke();
            }
        }

        private bool HasSupportedGround(CollisionFlags collisionFlags, MMOPlayerMovementConfig config)
        {
            if ((collisionFlags & CollisionFlags.Below) != 0 || characterController.isGrounded)
            {
                groundContactGap = 0f;
                return true;
            }

            if (ProbeGround(config, out MMOPlayerGroundingHit hit))
            {
                groundContactGap = Mathf.Max(0f, hit.BottomGap);
                return true;
            }

            groundContactGap = float.PositiveInfinity;
            return false;
        }

        private bool ProbeGround(MMOPlayerMovementConfig config, out MMOPlayerGroundingHit hit)
        {
            return MMOPlayerGroundingProbe.TryFindSupportedGround(
                characterController,
                transform,
                config,
                groundProbeHits,
                out hit);
        }

        private bool CanKeepGroundedDuringGrace(MMOPlayerMovementConfig config)
        {
            return wasGrounded
                && Time.time >= ignoreGroundingUntil
                && verticalVelocity <= 0f
                && Time.time <= lastGroundedTime + config.groundedGraceSeconds;
        }

        private float GetMovementSpeedMultiplier()
        {
            if (life.phase == Multiplayer.MMOLifePhase.Spirit) return Multiplayer.MMODeathWalk.SpiritSpeed;
            return identity != null && identity.Stats != null ? identity.Stats.MovementSpeedMultiplier : 1f;
        }

        private bool IsMovementPrevented()
        {
            if (buffController == null)
            {
                buffController = GetComponent<MMOCharacterBuffController>();
            }

            return life.phase != Multiplayer.MMOLifePhase.Spirit && buffController != null && buffController.IsMovementPrevented;
        }
    }
}
