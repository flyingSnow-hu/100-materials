using System;
using UnityEngine;

namespace Kachujin
{
    [RequireComponent(typeof(CharacterController))]
    public class Player : MonoBehaviour
    {
        [Header("Move")]
        [SerializeField] private float moveSpeed = 3.5f;
        [SerializeField] private float rotateSpeed = 12f;
        [SerializeField] private float gravity = 9.81f;
        [SerializeField] private float stepOffset = 0.3f;

        [Header("Camera")]
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private float cameraDistance = 4f;
        [SerializeField] private float cameraHeight = 1.8f;
        [SerializeField] private float mouseSensitivity = 2f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 70f;

        [Header("Animator")]
        [SerializeField] private Animator animator;
        [SerializeField] private string idleStateName = "idle";
        [SerializeField] private string walkStateName = "walk";
        [SerializeField] private string walkBoolParam = "IsWalking";
        [SerializeField] private string speedParam = "Speed";

        private Transform mainCamera;
        private CharacterController characterController;
        private float yaw;
        private float pitch;
        private bool isWalking;
        private float verticalSpeed;
        private int walkBoolParamHash;
        private int speedParamHash;
        private bool hasWalkBoolParam;
        private bool hasSpeedParam;

        private void Awake()
        {
            if (cameraTarget == null)
            {
                cameraTarget = transform;
            }

            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            if (animator != null)
            {
                walkBoolParamHash = Animator.StringToHash(walkBoolParam);
                speedParamHash = Animator.StringToHash(speedParam);
                hasWalkBoolParam = HasAnimatorParameter(animator, walkBoolParamHash, AnimatorControllerParameterType.Bool);
                hasSpeedParam = HasAnimatorParameter(animator, speedParamHash, AnimatorControllerParameterType.Float);
            }

            characterController = GetComponent<CharacterController>();
            if (characterController != null)
            {
                characterController.stepOffset = stepOffset;
            }

            if (Camera.main != null)
            {
                mainCamera = Camera.main.transform;
                yaw = 0f;
                pitch = 30f;

                // Avoid feedback loop: camera target must not be the camera itself.
                if (cameraTarget == mainCamera || cameraTarget.IsChildOf(mainCamera))
                {
                    cameraTarget = transform;
                    Debug.LogWarning("Player: cameraTarget was set to MainCamera (or its child). Auto-reset to player transform.");
                }
            }
        }

        private void Update()
        {
            UpdateCamera();
            UpdateMove();
            UpdateAnimator();
        }

        private void UpdateCamera()
        {
            if (mainCamera == null)
            {
                return;
            }

            if (Input.GetMouseButton(1))
            {
                yaw -= Input.GetAxis("Mouse X") * mouseSensitivity;
                pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            // 以球面坐标计算相机位置，确保始终指向目标
            float horizontalDistance = cameraDistance * Mathf.Cos(pitch * Mathf.Deg2Rad);
            float verticalOffset = cameraDistance * Mathf.Sin(pitch * Mathf.Deg2Rad);

            float xOffset = Mathf.Sin(yaw * Mathf.Deg2Rad) * horizontalDistance;
            float zOffset = -Mathf.Cos(yaw * Mathf.Deg2Rad) * horizontalDistance;

            Vector3 targetPos = cameraTarget.position + Vector3.up * cameraHeight;
            mainCamera.position = targetPos + new Vector3(xOffset, verticalOffset, zOffset);
            mainCamera.LookAt(targetPos);
        }

        private void UpdateMove()
        {
            if (characterController == null)
            {
                return;
            }

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            Vector3 moveDirection;

            if (mainCamera != null)
            {
                Vector3 camForward = mainCamera.forward;
                camForward.y = 0f;
                camForward.Normalize();

                Vector3 camRight = mainCamera.right;
                camRight.y = 0f;
                camRight.Normalize();

                moveDirection = camForward * v + camRight * h;
            }
            else
            {
                moveDirection = new Vector3(h, 0f, v);
            }

            if (moveDirection.sqrMagnitude > 1f)
            {
                moveDirection.Normalize();
            }

            isWalking = moveDirection.sqrMagnitude > 0.0001f;

            Vector3 moveVelocity = moveDirection * moveSpeed;

            if (characterController.isGrounded)
            {
                verticalSpeed = 0f;
            }
            else
            {
                verticalSpeed -= gravity * Time.deltaTime;
            }

            moveVelocity.y = verticalSpeed;
            characterController.Move(moveVelocity * Time.deltaTime);

            // 旋转角色面向移动方向
            if (isWalking)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotateSpeed * Time.deltaTime);
            }
        }

        private void UpdateAnimator()
        {
            if (animator == null)
            {
                return;
            }

            if (hasWalkBoolParam)
            {
                animator.SetBool(walkBoolParamHash, isWalking);
            }

            if (hasSpeedParam)
            {
                animator.SetFloat(speedParamHash, isWalking ? 1f : 0f);
            }

            // If parameters are configured in Animator Controller, let transitions handle states.
            if (hasWalkBoolParam || hasSpeedParam)
            {
                return;
            }

            string stateName = isWalking ? walkStateName : idleStateName;
            if (!animator.GetCurrentAnimatorStateInfo(0).IsName(stateName))
            {
                animator.Play(stateName, 0, float.NegativeInfinity);
            }
        }

        private static bool HasAnimatorParameter(Animator targetAnimator, int nameHash, AnimatorControllerParameterType parameterType)
        {
            foreach (AnimatorControllerParameter parameter in targetAnimator.parameters)
            {
                if (parameter.nameHash == nameHash && parameter.type == parameterType)
                {
                    return true;
                }
            }

            return false;
        }
    }
}