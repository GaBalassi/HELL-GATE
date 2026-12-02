using System;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hellgate.Editor
{
    public static class MovementPolishValidation
    {
        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
            EditorSceneManager.OpenScene("Assets/Scenes/Graybox.unity");
            try
            {
                var motor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>();
                var controller = motor.GetComponent<CharacterController>();
                void Reset(Vector3 position)
                {
                    controller.enabled = false;
                    motor.transform.SetPositionAndRotation(position, Quaternion.identity);
                    controller.enabled = true;
                    motor.ResetMotion();
                    Physics.SyncTransforms();
                }
                foreach (int fps in new[] { 30, 60, 120 })
                {
                    float dt = 1f / fps;
                    Reset(new Vector3(0, 0.05f, 24));
                    for (int i = 0; i < fps / 2; i++) motor.Move(Vector2.up, false, false, dt);
                    float stopStart = motor.transform.position.z;
                    for (int i = 0; i < fps / 4; i++) motor.Move(Vector2.zero, false, false, dt);
                    Require(motor.Speed < 0.01f && motor.transform.position.z - stopStart < 0.4f, "Braking slides too far at " + fps);
                    for (int i = 0; i < fps / 4; i++) motor.Move(Vector2.up, false, false, dt);
                    for (int i = 0; i < Mathf.CeilToInt(fps * 0.2f); i++) motor.Move(Vector2.down, false, false, dt);
                    float before = motor.transform.position.z;
                    motor.Move(Vector2.down, false, false, dt);
                    Require((before - motor.transform.position.z) / dt > 6.5f, "Direction reversal too slow");

                    Reset(new Vector3(0, 0.05f, 24));
                    for (int i = 0; i < fps / 2; i++) motor.Move(Vector2.up, false, false, dt);
                    motor.Move(Vector2.up, false, true, dt);
                    for (int i = 0; i < fps / 5; i++) motor.Move(Vector2.zero, false, false, dt);
                    Require(motor.Speed > 6.5f, "Airborne release erased momentum");
                    for (int i = 0; i < fps / 10; i++) motor.Move(Vector2.down, false, false, dt);
                    Require(motor.Speed > 4.5f, "Air control reverses momentum too quickly");

                    // Press just before landing: the request should survive until grounded.
                    Reset(new Vector3(0, 0.3f, 24));
                    bool requested = false, landed = false, bounced = false;
                    for (int i = 0; i < fps; i++)
                    {
                        bool request = !requested && motor.transform.position.y < 0.18f;
                        requested |= request;
                        motor.Move(Vector2.zero, false, request, dt);
                        landed |= controller.isGrounded;
                        if (landed && motor.transform.position.y > 0.3f) bounced = true;
                    }
                    Require(bounced, "Buffered landing jump failed at " + fps);
                }

                var ledge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ledge.transform.position = new Vector3(40, 20, 0);
                ledge.transform.localScale = new Vector3(4, 1, 4);
                Physics.SyncTransforms();
                try
                {
                    Reset(new Vector3(40, 20.55f, 0));
                    for (int i = 0; i < 30; i++) motor.Move(Vector2.zero, false, false, 1f / 60);
                    int frames = 0;
                    while (controller.isGrounded && frames++ < 90) motor.Move(Vector2.up, false, false, 1f / 60);
                    Require(frames < 90, "Failed to leave test ledge");
                    motor.Move(Vector2.zero, false, false, 1f / 60);
                    float y = motor.transform.position.y;
                    motor.Move(Vector2.zero, false, true, 1f / 60);
                    Require(motor.transform.position.y > y, "Coyote jump failed");
                    float apex = y;
                    for (int i = 0; i < 60; i++)
                    {
                        motor.Move(Vector2.zero, false, i < 15, 1f / 60);
                        apex = Mathf.Max(apex, motor.transform.position.y);
                    }
                    Require(apex - y < 1.3f, "Repeated airborne input allowed a double jump");
                }
                finally { UnityEngine.Object.DestroyImmediate(ledge); }
                Debug.Log("HELLGATE Movement polish PASS: braking, reversal, air momentum/control at 30/60/120 fps, buffered landing and coyote jump without double jump.");
            }
            finally { EditorSceneManager.OpenScene("Assets/Scenes/Graybox.unity"); }
            CombatFeelValidation.RunBatch();
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
