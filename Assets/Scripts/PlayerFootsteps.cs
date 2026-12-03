using UnityEngine;

namespace Hellgate
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class PlayerFootsteps : MonoBehaviour
    {
        [SerializeField] AudioClip stepSound;
        PlayerMotor motor;
        CharacterController controller;
        AudioSource voice;
        float distance;
        void Awake() { motor = GetComponent<PlayerMotor>(); controller = GetComponent<CharacterController>(); voice = GetComponent<AudioSource>(); }
        void Update()
        {
            if (Time.timeScale == 0 || !controller.isGrounded || motor.Speed < 0.5f) return;
            distance += motor.Speed * Time.deltaTime;
            if (distance < 2.5f) return;
            distance = 0;
            voice.pitch = Random.Range(0.9f, 1.1f);
            voice.PlayOneShot(stepSound, 0.24f);
        }
    }
}
