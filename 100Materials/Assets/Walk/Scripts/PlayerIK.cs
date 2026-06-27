using UnityEngine;

namespace Kachujin
{
    [RequireComponent(typeof(Animator))]
    public class PlayerIK : MonoBehaviour
    {
        // ─────────────────────────────────────────
        // 脚部 IK 基础参数
        // ─────────────────────────────────────────
        [Header("Foot IK")]
        [SerializeField] private bool enableFootIK = true;
        [SerializeField] private float ikWeight = 1f;
        /// <summary>地面所在的层，避免射线打到角色自身</summary>
        [SerializeField] private LayerMask groundLayer;
        /// <summary>射线起点相对脚踝向上的偏移，需大于脚陷入地面的最大深度</summary>
        [SerializeField] private float raycastOriginHeight = 0.5f;
        /// <summary>射线向下的最大检测距离（从起点算起）</summary>
        [SerializeField] private float raycastDistance = 1.0f;
        /// <summary>脚踝距地面的最小高度，防止脚完全贴地穿模</summary>
        [SerializeField] private float footOffset = 0.08f;

        // ─────────────────────────────────────────
        // 身体高度自适应参数
        // ─────────────────────────────────────────
        [Header("Body Adjustment")]
        /// <summary>身体 Y 轴跟随速度，过大会抖动，过小会滞后</summary>
        [SerializeField] private float bodyPositionSpeed = 3f;

        // ─────────────────────────────────────────
        // 平滑过渡参数
        // ─────────────────────────────────────────
        [Header("Smoothing")]
        /// <summary>IK 权重淡入淡出速度</summary>
        [SerializeField] private float ikWeightSpeed = 5f;
        /// <summary>脚部 IK 位置插值速度</summary>
        [SerializeField] private float footMoveSpeed = 12f;

        // ─────────────────────────────────────────
        // 调试参数
        // ─────────────────────────────────────────
        [Header("Debug")]
        [SerializeField] private bool debugIK = false;
        [SerializeField] private bool debugDrawHitPoint = true;
        [SerializeField] private float debugLogInterval = 0.5f;

        // ─────────────────────────────────────────
        // 膝盖方向提示（可选，防止膝盖内扣）
        // ─────────────────────────────────────────
        [Header("Knee Hints (Optional)")]
        [SerializeField] private Transform leftKneeHint;
        [SerializeField] private Transform rightKneeHint;

        // ─────────────────────────────────────────
        // 脚踝旋转高级参数（Toe朝向 + 左右脚独立偏移）
        // ─────────────────────────────────────────
        [Header("Foot Rotation Advanced")]
        [SerializeField] private bool useToeDirection = true;
        [SerializeField] private Vector3 leftFootRotationOffsetEuler = Vector3.zero;
        [SerializeField] private Vector3 rightFootRotationOffsetEuler = Vector3.zero;

        [SerializeField] [Range(0f, 1f)] private float footRotationWeight = 0.5f;

        // 滞回状态：避免 180° 翻转在临界点来回跳
        private bool leftFootFlipped = false;
        private bool rightFootFlipped = false;

        // ─────────────────────────────────────────
        // 骨骼来源：自动检测 或 手动指定
        // ─────────────────────────────────────────
        [Header("Bone Assignment")]
        [SerializeField] private bool autoDetectBones = true;
        [SerializeField] private Transform leftFootBone;
        [SerializeField] private Transform rightFootBone;
        [SerializeField] private Transform leftToeBone;
        [SerializeField] private Transform rightToeBone;

        // ─────────────────────────────────────────
        // 私有运行时变量
        // ─────────────────────────────────────────
        private Animator animator;
        private Transform leftFootTransform;
        private Transform rightFootTransform;
        private Transform leftToeTransform;
        private Transform rightToeTransform;

        // 平滑后的 IK 实际权重
        private float currentIKWeight = 0f;

        // 平滑后的脚部目标位置
        private Vector3 leftFootTargetPos;
        private Vector3 rightFootTargetPos;

        // 平滑后的脚部目标旋转
        private Quaternion leftFootTargetRot  = Quaternion.identity;
        private Quaternion rightFootTargetRot = Quaternion.identity;

        // 身体 Y 轴偏移量（相对于角色根节点）
        private float bodyYOffset = 0f;

        // 调试缓存（用于日志与 Gizmos）
        private bool leftFootGrounded;
        private bool rightFootGrounded;
        private Vector3 leftFootHitPoint;
        private Vector3 rightFootHitPoint;
        private bool leftFootUsedToe;
        private bool rightFootUsedToe;
        private float nextDebugLogTime;
        private int lastIkFrame = -1;
        private float nextWatchdogLogTime;

        // ─────────────────────────────────────────
        // 初始化
        // ─────────────────────────────────────────
        private void Awake()
        {
            animator = GetComponent<Animator>();
        }

        private void Start()
        {
            // 通过安全包装获取骨骼，避免编辑器初始化时机导致的异常
            if (autoDetectBones)
            {
                leftFootTransform  = TryGetBoneTransform(animator, HumanBodyBones.LeftFoot);
                rightFootTransform = TryGetBoneTransform(animator, HumanBodyBones.RightFoot);
                leftToeTransform   = TryGetBoneTransform(animator, HumanBodyBones.LeftToes);
                rightToeTransform  = TryGetBoneTransform(animator, HumanBodyBones.RightToes);
            }
            else
            {
                leftFootTransform  = leftFootBone;
                rightFootTransform = rightFootBone;
                leftToeTransform   = leftToeBone;
                rightToeTransform  = rightToeBone;
            }

            // 用当前脚部位置/旋转初始化平滑目标，防止第一帧出现大幅跳变
            if (leftFootTransform  != null) leftFootTargetPos  = leftFootTransform.position;
            if (rightFootTransform != null) rightFootTargetPos = rightFootTransform.position;
            if (leftFootTransform  != null) leftFootTargetRot  = leftFootTransform.rotation;
            if (rightFootTransform != null) rightFootTargetRot = rightFootTransform.rotation;
        }

        private void OnEnable()
        {
            lastIkFrame = -1;
            nextWatchdogLogTime = 0f;
        }

        private void Update()
        {
            if (!debugIK) return;
            if (Time.time < nextWatchdogLogTime) return;
            nextWatchdogLogTime = Time.time + Mathf.Max(0.2f, debugLogInterval);

            if (animator == null)
            {
                Debug.LogWarning("[PlayerIK] Animator 为空，脚本不会执行 IK。", this);
                return;
            }

            if (!enableFootIK)
            {
                Debug.LogWarning("[PlayerIK] enableFootIK 为 false，已跳过脚部 IK。", this);
                return;
            }

            if (lastIkFrame < 0 || Time.frameCount - lastIkFrame > 5)
            {
                Debug.LogWarning(
                    "[PlayerIK] OnAnimatorIK 未被回调。请检查 Animator Controller 的 Layer 是否启用 IK Pass，以及 Animator 是否处于可更新状态。",
                    this);
                return;
            }

            if (leftFootTransform == null || rightFootTransform == null)
            {
                Debug.LogWarning("[PlayerIK] 脚骨骼为空，无法进行脚部 IK。", this);
            }
        }

        // ─────────────────────────────────────────
        // Animator IK 回调（每帧在动画计算完成后调用）
        // ─────────────────────────────────────────
        private void OnAnimatorIK(int layerIndex)
        {
            if (animator == null) return;
            lastIkFrame = Time.frameCount;

            // 某些运行时重载场景下 Start 时机可能早于 Avatar 就绪，IK 阶段再兜底重取一次
            if (autoDetectBones)
            {
                if (leftFootTransform == null)
                    leftFootTransform = TryGetBoneTransform(animator, HumanBodyBones.LeftFoot);
                if (rightFootTransform == null)
                    rightFootTransform = TryGetBoneTransform(animator, HumanBodyBones.RightFoot);
                if (leftToeTransform == null)
                    leftToeTransform = TryGetBoneTransform(animator, HumanBodyBones.LeftToes);
                if (rightToeTransform == null)
                    rightToeTransform = TryGetBoneTransform(animator, HumanBodyBones.RightToes);
            }
            // Step 6：平滑 IK 权重，使 IK 开启/关闭时有淡入淡出效果
            SmoothIKWeight();

            // ── 脚部 IK ──────────────────────────
            if (!enableFootIK) return;

            // Step 5：先调整身体高度，再做脚部 IK，顺序不能颠倒
            UpdateBodyPosition();

            // Step 4：对左右脚分别设置 IK
            leftFootGrounded = SetFootIK(AvatarIKGoal.LeftFoot, leftFootTransform,
                                         leftToeTransform, leftFootRotationOffsetEuler,
                                         ref leftFootTargetPos, ref leftFootTargetRot,
                                         out leftFootHitPoint, out leftFootUsedToe);

            rightFootGrounded = SetFootIK(AvatarIKGoal.RightFoot, rightFootTransform,
                                          rightToeTransform, rightFootRotationOffsetEuler,
                                          ref rightFootTargetPos, ref rightFootTargetRot,
                                          out rightFootHitPoint, out rightFootUsedToe);

            // Step 8：膝盖方向提示
            SetKneeHint(AvatarIKHint.LeftKnee,  leftKneeHint);
            SetKneeHint(AvatarIKHint.RightKnee, rightKneeHint);

            if (debugIK)
            {
                DebugRuntimeState(layerIndex);
            }
        }

        // ─────────────────────────────────────────
        // Step 3：向下发射射线，获取地面命中点和法线
        // ─────────────────────────────────────────
        /// <returns>是否命中地面</returns>
        private bool GetFootGroundInfo(Transform foot,
                                       out Vector3 hitPoint,
                                       out Vector3 hitNormal)
        {
            // 从脚踝上方发射，确保射线能穿过微小的地面凸起
            Vector3 origin = foot.position + Vector3.up * raycastOriginHeight;

            if (Physics.Raycast(origin, Vector3.down,
                                out RaycastHit hit,
                                raycastOriginHeight + raycastDistance,
                                groundLayer,
                                QueryTriggerInteraction.Ignore))
            {
                // 加上 footOffset，让脚踝悬浮在地面上方一点
                hitPoint  = hit.point + Vector3.up * footOffset;
                hitNormal = hit.normal;
                return true;
            }

            // 未命中地面时，保持当前位置不变
            hitPoint  = foot.position;
            hitNormal = Vector3.up;
            return false;
        }

        // ─────────────────────────────────────────
        // Step 4 + 7：设置单只脚的 IK（含平滑插值）
        // ─────────────────────────────────────────
        private bool SetFootIK(AvatarIKGoal goal,
                               Transform foot,
                               Transform toe,
                               Vector3 rotationOffsetEuler,
                               ref Vector3 smoothPos,
                               ref Quaternion smoothRot,
                               out Vector3 hitPoint,
                               out bool usedToeDirection)
        {
            usedToeDirection = false;

            if (foot == null)
            {
                hitPoint = Vector3.zero;
                return false;
            }

            bool grounded = GetFootGroundInfo(foot, out Vector3 targetPos, out Vector3 groundNormal);
            hitPoint = targetPos;

            // Step 7：对目标位置和旋转做平滑插值，避免脚部抖动
            smoothPos = Vector3.Lerp(smoothPos, targetPos,
                                     Time.deltaTime * footMoveSpeed);

            // 根据地面法线 + toe 朝向 + 左右脚偏移计算脚踝旋转
            bool isFlipped = (goal == AvatarIKGoal.LeftFoot) ? leftFootFlipped : rightFootFlipped;
            Quaternion targetRot = BuildFootTargetRotation(foot, toe, groundNormal,
                                                           rotationOffsetEuler,
                                                           out usedToeDirection,
                                                           ref isFlipped);

            if (goal == AvatarIKGoal.LeftFoot) leftFootFlipped = isFlipped;
            else rightFootFlipped = isFlipped;
            
            smoothRot = Quaternion.Slerp(smoothRot, targetRot,
                                          Time.deltaTime * footMoveSpeed);

            // 应用 IK 位置和旋转
            animator.SetIKPositionWeight(goal, currentIKWeight);
            animator.SetIKPosition(goal, smoothPos);
            animator.SetIKRotationWeight(goal, currentIKWeight * footRotationWeight);
            animator.SetIKRotation(goal, smoothRot);

            return grounded;
        }

        // ─────────────────────────────────────────
        // 构建脚部目标旋转：地面法线对齐 + Toe 朝向消歧义 + 左右脚偏移
        // ─────────────────────────────────────────
        private Quaternion BuildFootTargetRotation(Transform foot,
                                                    Transform toe,
                                                    Vector3 groundNormal,
                                                    Vector3 rotationOffsetEuler,
                                                    out bool usedToeDirection,
                                                    ref bool isFlipped)
        {
            usedToeDirection = false;

            // 基础旋转：让脚底贴合地面法线
            Quaternion baseRot = Quaternion.FromToRotation(Vector3.up, groundNormal)
                                 * foot.rotation;

            // 用 toe 方向解决 180 度二义性（脚是否反了），不做逐帧精确对齐
            if (useToeDirection && toe != null)
            {
                Vector3 toeForward = toe.forward;

                // 将 toe 前向投影到地面切平面
                Vector3 projectedToeForward = Vector3.ProjectOnPlane(toeForward, groundNormal);

                if (projectedToeForward.sqrMagnitude > 0.0001f)
                {
                    // 用角色自身前向（稳定）代替动画脚前向（振荡），投影到切平面
                    Vector3 characterForwardOnPlane = Vector3.ProjectOnPlane(transform.forward, groundNormal);

                    if (characterForwardOnPlane.sqrMagnitude > 0.0001f)
                    {
                        // 滞回判断：死区 [-0.3, 0.3]，避免 toe 前向振荡导致反复翻转
                        float dot = Vector3.Dot(characterForwardOnPlane, projectedToeForward);
                        const float hysteresisThreshold = 0.3f;

                        if (!isFlipped && dot < -hysteresisThreshold)
                        {
                            isFlipped = true;
                        }
                        else if (isFlipped && dot > hysteresisThreshold)
                        {
                            isFlipped = false;
                        }

                        if (isFlipped)
                        {
                            baseRot = Quaternion.AngleAxis(180f, groundNormal) * baseRot;
                        }
                        usedToeDirection = true;
                    }
                }
            }

            // 叠加 Inspector 可调的左右脚独立欧拉角偏移
            if (rotationOffsetEuler != Vector3.zero)
            {
                baseRot *= Quaternion.Euler(rotationOffsetEuler);
            }

            return baseRot;
        }

        // ─────────────────────────────────────────
        // Step 5：根据两脚高度调整身体整体高度
        // 取两脚中较低的一侧作为基准，让身体下沉而非腿部拉伸
        // ─────────────────────────────────────────
        private void UpdateBodyPosition()
        {
            float leftY  = GetFootGroundY(leftFootTransform);
            float rightY = GetFootGroundY(rightFootTransform);

            // 取较低脚的高度作为身体下沉的参考
            float lowestFootY = Mathf.Min(leftY, rightY);

            // 目标偏移 = 地面高度 - 角色根节点高度
            float targetOffset = lowestFootY - transform.position.y;

            // 平滑过渡，避免身体突然跳变
            bodyYOffset = Mathf.Lerp(bodyYOffset, targetOffset,
                                     Time.deltaTime * bodyPositionSpeed);

            Vector3 bodyPos = animator.bodyPosition;
            bodyPos.y += bodyYOffset;
            animator.bodyPosition = bodyPos;
        }

        /// <summary>获取脚部对应地面的 Y 坐标，未命中则返回当前脚的 Y</summary>
        private float GetFootGroundY(Transform foot)
        {
            if (foot == null) return transform.position.y;

            Vector3 origin = foot.position + Vector3.up * raycastOriginHeight;
            if (Physics.Raycast(origin, Vector3.down,
                                out RaycastHit hit,
                                raycastOriginHeight + raycastDistance,
                                groundLayer,
                                QueryTriggerInteraction.Ignore))
            {
                return hit.point.y + footOffset;
            }
            return foot.position.y;
        }

        // ─────────────────────────────────────────
        // Step 6：平滑 IK 权重
        // ─────────────────────────────────────────
        private void SmoothIKWeight()
        {
            // 根据开关状态确定目标权重
            float target = enableFootIK ? ikWeight : 0f;
            currentIKWeight = Mathf.Lerp(currentIKWeight, target,
                                          Time.deltaTime * ikWeightSpeed);
        }

        // ─────────────────────────────────────────
        // Step 8：膝盖方向提示
        // ─────────────────────────────────────────
        private void SetKneeHint(AvatarIKHint hint, Transform kneeHint)
        {
            if (kneeHint == null) return;
            animator.SetIKHintPositionWeight(hint, currentIKWeight);
            animator.SetIKHintPosition(hint, kneeHint.position);
        }

        // ─────────────────────────────────────────
        // Step 9：Scene 视图可视化调试
        // 绿线 = 射线路径，红球 = 射线起点
        // ─────────────────────────────────────────
        private void OnDrawGizmos()
        {
            if (!enableFootIK && !debugIK) return;
            // Awake 之前 animator 可能为空，直接用 GetComponent
            var anim = GetComponent<Animator>();
            if (anim == null) return;

            Transform leftFoot = TryGetBoneTransform(anim, HumanBodyBones.LeftFoot);
            Transform rightFoot = TryGetBoneTransform(anim, HumanBodyBones.RightFoot);

            DrawFootGizmo(leftFoot);
            DrawFootGizmo(rightFoot);

            // 当脚骨暂时取不到时，仍绘制角色位置标记，确认 Gizmo 逻辑在运行
            if (debugIK && leftFoot == null && rightFoot == null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.2f);
            }

            if (debugIK && debugDrawHitPoint)
            {
                if (leftFootGrounded)
                {
                    Gizmos.color = Color.cyan;
                    Gizmos.DrawSphere(leftFootHitPoint, 0.035f);
                }

                if (rightFootGrounded)
                {
                    Gizmos.color = Color.magenta;
                    Gizmos.DrawSphere(rightFootHitPoint, 0.035f);
                }
            }
        }

        // 在编辑器某些时机（如重载、Prefab 预览）GetBoneTransform 可能抛 InvalidOperationException
        // 这里统一兜底，保证 Gizmos 与初始化流程不因临时状态中断
        private static Transform TryGetBoneTransform(Animator anim, HumanBodyBones bone)
        {
            if (anim == null || !anim.isHuman) return null;

            var avatar = anim.avatar;
            if (avatar == null || !avatar.isValid || !avatar.isHuman) return null;

            try
            {
                return anim.GetBoneTransform(bone);
            }
            catch (System.InvalidOperationException)
            {
                return null;
            }
        }

        private void DrawFootGizmo(Transform foot)
        {
            if (foot == null) return;

            Vector3 origin = foot.position + Vector3.up * raycastOriginHeight;
            Vector3 end    = origin + Vector3.down * (raycastOriginHeight + raycastDistance);

            // 射线
            Gizmos.color = Color.green;
            Gizmos.DrawLine(origin, end);

            // 射线起点标记
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(origin, 0.03f);
        }

        private void DebugRuntimeState(int layerIndex)
        {
            if (Time.time < nextDebugLogTime) return;
            nextDebugLogTime = Time.time + Mathf.Max(0.1f, debugLogInterval);

            float deltaY = leftFootHitPoint.y - rightFootHitPoint.y;
            string leftMode  = leftFootUsedToe  ? "toe" : "fallback";
            string rightMode = rightFootUsedToe ? "toe" : "fallback";
            Debug.Log(
                $"[PlayerIK] layer={layerIndex} weight={currentIKWeight:F2} " +
                $"L(hit={leftFootGrounded}, y={leftFootHitPoint.y:F3}, rot={leftMode}) " +
                $"R(hit={rightFootGrounded}, y={rightFootHitPoint.y:F3}, rot={rightMode}) " +
                $"dY={deltaY:F3} mask={groundLayer.value}",
                this);
        }
    }
}