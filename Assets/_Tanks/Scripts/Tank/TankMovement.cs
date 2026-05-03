using UnityEngine;
using UnityEngine.InputSystem;

namespace Tanks.Complete
{
    [DefaultExecutionOrder(-10)]
    public class TankMovement : MonoBehaviour
    {
        public int m_PlayerNumber = 1;
        public float m_Speed = 12f;
        public float m_TurnSpeed = 180f;
        public bool m_IsDirectControl;
        public AudioSource m_MovementAudio;
        public AudioClip m_EngineIdling;
        public AudioClip m_EngineDriving;
        public float m_PitchRange = 0.2f;
        public bool m_IsComputerControlled = false;

        [Header("Jump Settings")]
        public float m_JumpForce = 10f;
        public LayerMask m_GroundLayer;

        [HideInInspector]
        public TankInputUser m_InputUser;

        public Rigidbody Rigidbody => m_Rigidbody;
        public int ControlIndex { get; set; } = -1;

        private Rigidbody m_Rigidbody;
        private float m_MovementInputValue;
        private float m_TurnInputValue;
        private float m_OriginalPitch;
        private ParticleSystem[] m_particleSystems;

        private InputAction m_MoveAction;
        private InputAction m_TurnAction;
        private InputAction m_JumpAction;

        private bool m_IsGrounded;
        private int m_GroundContacts = 0;

        private Vector3 m_ExplosionForceValue;

        private void Awake()
        {
            m_Rigidbody = GetComponent<Rigidbody>();

            m_InputUser = GetComponent<TankInputUser>();
            if (m_InputUser == null)
                m_InputUser = gameObject.AddComponent<TankInputUser>();
        }

        private void OnEnable()
        {
            m_Rigidbody.isKinematic = false;

            m_particleSystems = GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in m_particleSystems)
                ps.Play();
        }

        private void OnDisable()
        {
            m_Rigidbody.isKinematic = true;

            foreach (var ps in m_particleSystems)
                ps.Stop();
        }

        private void Start()
        {
            if (ControlIndex == -1 && !m_IsComputerControlled)
                ControlIndex = m_PlayerNumber;

            m_InputUser.ActivateScheme(ControlIndex == 1 ? "KeyboardLeft" : "KeyboardRight");

            m_MoveAction = m_InputUser.ActionAsset.FindAction("Vertical");
            m_TurnAction = m_InputUser.ActionAsset.FindAction("Horizontal");
            m_JumpAction = m_InputUser.ActionAsset.FindAction("Jump");

            m_MoveAction?.Enable();
            m_TurnAction?.Enable();
            m_JumpAction?.Enable();

            if (m_MovementAudio)
                m_OriginalPitch = m_MovementAudio.pitch;
        }

        private void Update()
        {
            m_IsGrounded = m_GroundContacts > 0;

            if (!m_IsComputerControlled)
            {
                m_MovementInputValue = m_MoveAction?.ReadValue<float>() ?? 0f;
                m_TurnInputValue = m_TurnAction?.ReadValue<float>() ?? 0f;

                if (m_JumpAction != null && m_JumpAction.WasPressedThisFrame() && m_IsGrounded)
                {
                    Debug.Log("JUMP!");

                    Vector3 velocity = m_Rigidbody.linearVelocity;
                    velocity.y = 7f;
                    m_Rigidbody.linearVelocity = velocity;
                }
            }

            if (m_MovementAudio)
                EngineAudio();
        }

        private void FixedUpdate()
        {
            m_Rigidbody.angularVelocity = Vector3.zero;

            Move();
            Turn();
        }

        private void Move()
        {
            Vector3 move = transform.forward * m_MovementInputValue * m_Speed;

            float yVelocity = m_Rigidbody.linearVelocity.y;

            Vector3 finalVelocity = move + m_ExplosionForceValue;
            finalVelocity.y = yVelocity;

            m_Rigidbody.linearVelocity = finalVelocity;

            m_ExplosionForceValue = Vector3.Lerp(m_ExplosionForceValue, Vector3.zero, Time.fixedDeltaTime * 3f);
        }

        private void Turn()
        {
            float turn = m_TurnInputValue * m_TurnSpeed * Time.fixedDeltaTime;
            Quaternion turnRotation = Quaternion.Euler(0f, turn, 0f);

            m_Rigidbody.MoveRotation(m_Rigidbody.rotation * turnRotation);
        }

        private void EngineAudio()
        {
            if (Mathf.Abs(m_MovementInputValue) < 0.1f && Mathf.Abs(m_TurnInputValue) < 0.1f)
            {
                if (m_MovementAudio.clip == m_EngineDriving)
                {
                    m_MovementAudio.clip = m_EngineIdling;
                    m_MovementAudio.Play();
                }
            }
            else
            {
                if (m_MovementAudio.clip == m_EngineIdling)
                {
                    m_MovementAudio.clip = m_EngineDriving;
                    m_MovementAudio.Play();
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (((1 << collision.gameObject.layer) & m_GroundLayer) != 0)
            {
                m_GroundContacts++;
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            if (((1 << collision.gameObject.layer) & m_GroundLayer) != 0)
            {
                m_GroundContacts--;
            }
        }

        public void AddExplosionForce(float explosionForce, Vector3 explosionPosition, float explosionRadius, float upwardsModifier = 0f)
        {
            Vector3 direction = transform.position - explosionPosition;
            float distance = direction.magnitude;

            if (distance > explosionRadius) return;

            float wearOff = 1 - (distance / explosionRadius);

            Vector3 force = direction.normalized * explosionForce * wearOff;

            force.y += upwardsModifier;

            m_ExplosionForceValue = force;
        }
    }
}