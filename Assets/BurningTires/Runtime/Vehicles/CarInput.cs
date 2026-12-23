using UnityEngine;
using UnityEngine.InputSystem;

namespace BurningTires.Vehicles
{
    // Player input: keyboard (WASD drives, Space handbrake, Left Shift nitro, H horn; the arrow
    // keys belong to the camera), gamepad and the on-screen touch controls, merged into CarControls.
    // Keyboard steering ramps in and out like the three.js game; analog sticks pass straight through.
    [RequireComponent(typeof(VehicleController))]
    public class CarInput : MonoBehaviour
    {
        // written by UI.TouchControls (phones)
        public static float TouchSteer, TouchThrottle, TouchBrake;
        public static bool TouchNitro, TouchHandbrake;
        // the game's smarter reset (onto the nearest road or back onto the race line)
        public static System.Action<VehicleController> RecoverOverride;
        // menus and cutscenes lock the controls
        public static bool Locked;

        public float steerRampUp = 4.5f, steerRampDown = 6f;
        VehicleController car;
        float keySteer;

        void Awake() => car = GetComponent<VehicleController>();

        void Recover() { if (Locked) return; if (RecoverOverride != null) RecoverOverride(car); else car.Recover(); }

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            float dt = Time.deltaTime;

            float kSteer = 0f, kThrottle = 0f, kBrake = 0f;
            bool hand = false, nitro = false, horn = false;
            if (kb != null)
            {
                if (kb.aKey.isPressed) kSteer -= 1f;
                if (kb.dKey.isPressed) kSteer += 1f;
                if (kb.wKey.isPressed) kThrottle = 1f;
                if (kb.sKey.isPressed) kBrake = 1f;
                hand |= kb.spaceKey.isPressed;
                nitro |= kb.leftShiftKey.isPressed;
                horn |= kb.hKey.isPressed;
                if (kb.rKey.wasPressedThisFrame) Recover();
            }
            // ramp keyboard steering
            if (kSteer != 0f) keySteer = Mathf.MoveTowards(keySteer, kSteer, (Mathf.Sign(kSteer) != Mathf.Sign(keySteer) ? steerRampDown : steerRampUp) * dt);
            else keySteer = Mathf.MoveTowards(keySteer, 0f, steerRampDown * dt);

            float steer = keySteer, throttle = kThrottle, brake = kBrake;
            if (pad != null)
            {
                float s = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(s) > 0.08f) steer = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 1.4f);
                throttle = Mathf.Max(throttle, pad.rightTrigger.ReadValue());
                brake = Mathf.Max(brake, pad.leftTrigger.ReadValue());
                hand |= pad.buttonSouth.isPressed;
                nitro |= pad.buttonEast.isPressed || pad.rightShoulder.isPressed;
                horn |= pad.leftStickButton.isPressed;
                if (pad.selectButton.wasPressedThisFrame) Recover();
            }
            if (Mathf.Abs(TouchSteer) > 0.01f) steer = TouchSteer;
            throttle = Mathf.Max(throttle, TouchThrottle);
            brake = Mathf.Max(brake, TouchBrake);
            hand |= TouchHandbrake;
            nitro |= TouchNitro;

            // paused: leave the controls as they were (the lamps keep their state); in a menu: hold still
            if (Locked) { if (Time.timeScale > 0f) car.controls = new CarControls { hold = true }; return; }
            car.controls = new CarControls { steer = Mathf.Clamp(steer, -1f, 1f), throttle = throttle, brake = brake, handbrake = hand, nitro = nitro, horn = horn };
        }
    }
}
