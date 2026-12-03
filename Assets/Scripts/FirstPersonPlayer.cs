using UnityEngine;
using UnityEngine.InputSystem;

namespace Hellgate
{
    [RequireComponent(typeof(PlayerMotor), typeof(CharacterController))]
    public sealed class FirstPersonPlayer : MonoBehaviour
    {
        [SerializeField] InputActionAsset inputActions;
        [SerializeField] Transform view;
        [SerializeField] HitscanWeapon weapon;
        [SerializeField, Range(0.01f, 1f)] float mouseSensitivity = 0.1f;
        [SerializeField, Range(30, 89)] float pitchLimit = 85;
        PlayerMotor motor;
        CharacterController controller;
        InputActionAsset ownedActions;
        InputAction move, look, jump, sprint, attack;
        bool attackArmed;
        Vector3 spawnPosition;
        Quaternion spawnRotation;
        float pitch;
        bool focused = true;
        float shotKick;
        bool reducedMotion;
        Camera worldCamera;
        Vector3 viewRest;
        float baseFov;
        float landingDip;
        public bool ReducedMotion => reducedMotion;

        public void SetReducedMotion(bool value)
        {
            reducedMotion = value;
            shotKick = 0;
            landingDip = 0;
            if (worldCamera != null)
            {
                worldCamera.fieldOfView = baseFov;
                view.localPosition = viewRest;
                view.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
        }

        public void AddShotKick()
        {
            if (!reducedMotion && enabled) shotKick = Mathf.Min(1.5f, shotKick + 0.55f);
        }

        void Awake()
        {
            motor = GetComponent<PlayerMotor>();
            controller = GetComponent<CharacterController>();
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            if (inputActions == null || view == null)
            {
                Debug.LogError("FirstPersonPlayer requires Input Actions and a camera transform.", this);
                enabled = false;
                return;
            }
            // Own the enabled actions; do not change the shared project input asset.
            ownedActions = Instantiate(inputActions);
            worldCamera = view.GetComponent<Camera>();
            viewRest = view.localPosition;
            baseFov = worldCamera.fieldOfView;
            ownedActions.bindingMask = InputBinding.MaskByGroup("Keyboard&Mouse");
            var map = ownedActions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            jump = map.FindAction("Jump", true);
            sprint = map.FindAction("Sprint", true);
            attack = map.FindAction("Attack", true);
        }

        void OnEnable()
        {
            if (ownedActions == null) return;
            move.Enable(); look.Enable(); jump.Enable(); sprint.Enable(); attack.Enable();
            attackArmed = false;
            motor.ResetMotion();
            shotKick = 0;
            SetCursorCaptured(true);
        }

        void OnDisable()
        {
            if (ownedActions != null) ownedActions.Disable();
            if (worldCamera != null)
            {
                worldCamera.fieldOfView = baseFov;
                view.localPosition = viewRest;
            }
            SetCursorCaptured(false);
        }

        void OnDestroy()
        {
            if (ownedActions != null) Destroy(ownedActions);
        }

        void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;
            if (!hasFocus) { attackArmed = false; SetCursorCaptured(false); }
        }

        void Update()
        {
            if (!focused || Time.timeScale == 0) return;
            if (Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame)
            {
                SetReducedMotion(!reducedMotion);
            }
            if (CampaignFlow.Current == null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                attackArmed = false;
                SetCursorCaptured(false);
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                attackArmed = false;
                // Keep gravity active while the cursor is free, but suppress player input.
                motor.Move(Vector2.zero, false, false, Time.deltaTime);
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                    SetCursorCaptured(true);
            }
            else
            {
                var delta = look.ReadValue<Vector2>() * mouseSensitivity;
                // Mouse delta is already accumulated per frame; do not multiply by deltaTime.
                transform.Rotate(0, delta.x, 0);
                pitch = Mathf.Clamp(pitch - delta.y, -pitchLimit, pitchLimit);
                view.localRotation = Quaternion.Euler(pitch - shotKick, 0, 0);
                motor.Move(move.ReadValue<Vector2>(), sprint.IsPressed(), jump.WasPressedThisFrame(), Time.deltaTime);
                // A click used to recapture the cursor must be released before firing.
                if (!attack.IsPressed()) attackArmed = true;
                if (attackArmed && attack.IsPressed() && weapon != null) weapon.TryFire(Time.time);
            }
            if (transform.position.y < -15) Respawn();
        }

        void LateUpdate()
        {
            // Bounded, returning impulse: never accumulate permanent aim drift.
            shotKick *= Mathf.Exp(-14 * Time.deltaTime);
            view.localRotation = Quaternion.Euler(pitch - shotKick, 0, 0);
            float blend = 1 - Mathf.Exp(-10 * Time.deltaTime);
            float desiredFov = baseFov + (reducedMotion ? 0 : Mathf.Clamp01((motor.Speed - 7) / 3) * 3);
            worldCamera.fieldOfView = Mathf.Lerp(worldCamera.fieldOfView, desiredFov, blend);
            float landingSpeed = motor.ConsumeLandingSpeed();
            if (landingSpeed > 7 && !reducedMotion) landingDip = Mathf.Min(0.035f, landingSpeed * 0.002f);
            landingDip *= Mathf.Exp(-16 * Time.deltaTime);
            view.localPosition = viewRest + Vector3.down * (reducedMotion ? 0 : landingDip);
        }

        void Respawn()
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            controller.enabled = true;
            pitch = 0;
            view.localRotation = Quaternion.identity;
            motor.ResetMotion();
            shotKick = 0;
            landingDip = 0;
        }

        static void SetCursorCaptured(bool captured)
        {
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }
    }
}
