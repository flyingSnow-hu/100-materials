## Plan: Toe-Driven Foot IK Orientation Fix

将脚踝旋转从“仅地面法线对齐”升级为“Toe朝向 + 地面法线 + 左右脚独立偏移”，并保持当前已可用的脚部位置IK、身体高度补偿、调试链路不回退。实现采用Inspector友好的欧拉角偏移，并在无Toe骨骼时自动回退到现有旋转逻辑。

**Steps**
1. Phase A: 旋转数据与骨骼来源接入
2. 在 [Assets/Walk/Scripts/PlayerIK.cs](Assets/Walk/Scripts/PlayerIK.cs) 中新增旋转配置：`useToeDirection` 开关、`leftFootRotationOffsetEuler`、`rightFootRotationOffsetEuler`（欧拉角），并新增 `leftToeTransform`、`rightToeTransform` 运行时缓存。*无依赖*
3. 在 `Start()` 与 `OnAnimatorIK()` 的骨骼兜底逻辑里补齐 Toe 骨骼获取（`HumanBodyBones.LeftToes/RightToes`），遵循现有 `TryGetBoneTransform` 防护模式。*depends on 2*
4. Phase B: 旋转求解重构
5. 在 [Assets/Walk/Scripts/PlayerIK.cs](Assets/Walk/Scripts/PlayerIK.cs) 新增独立方法 `BuildFootTargetRotation(...)`，职责为：先计算地面法线对齐，再融合 toe 前向（可用时），最后叠加左右脚偏移欧拉角。*depends on 2,3*
6. 改造 `SetFootIK(...)` 签名与调用链：传入 toe transform 与 per-foot offset；将当前 `Quaternion.FromToRotation(Vector3.up, groundNormal) * foot.rotation` 替换为 `BuildFootTargetRotation(...)` 结果；保留原有 `Slerp` 平滑。*depends on 5*
7. 明确回退策略：当 `useToeDirection` 关闭或 toe 缺失/方向退化时，自动回退到当前 groundNormal 路径（不影响位置IK）。*depends on 5*
8. Phase C: 可调试性与配置落地
9. 在 [Assets/Walk/Scripts/PlayerIK.cs](Assets/Walk/Scripts/PlayerIK.cs) 的调试日志中增加旋转来源标记（toe模式或fallback模式），便于快速判断是否命中 toe 分支。*depends on 6,7*
10. 让新序列化字段在 [Assets/Walk/Kachujin_Full.prefab](Assets/Walk/Kachujin_Full.prefab) 暴露并写入默认值（先保持 0,0,0），后续在Inspector按左右脚逐步微调（常见先尝试Y轴180）。*parallel with 9, depends on 2*
11. Phase D: 验证与回归
12. 保持 [Assets/Walk/Art/AC_Kachujin.controller](Assets/Walk/Art/AC_Kachujin.controller) 的 `m_IKPass: 1` 不变，确认 `OnAnimatorIK` 回调链路未受影响。*depends on 6*
13. 对现有场景 [Assets/Walk/Walk.unity](Assets/Walk/Walk.unity) 做坡面与台阶回归：检查左右脚贴地高度差、脚尖朝向、走停切换平滑、膝盖Hint稳定性。*depends on 6,10,12*

**Relevant files**
- [Assets/Walk/Scripts/PlayerIK.cs](Assets/Walk/Scripts/PlayerIK.cs) — 核心改造文件，涉及 `Start()`、`OnAnimatorIK()`、`SetFootIK(...)`、`TryGetBoneTransform(...)` 与新增 `BuildFootTargetRotation(...)`。
- [Assets/Walk/Kachujin_Full.prefab](Assets/Walk/Kachujin_Full.prefab) — 挂载参数默认值来源，确保新序列化字段可在当前角色预制上调参。
- [Assets/Walk/Art/AC_Kachujin.controller](Assets/Walk/Art/AC_Kachujin.controller) — 仅验证 IK Pass 配置，不做结构变更。
- [Assets/Walk/Walk.unity](Assets/Walk/Walk.unity) — 场景级回归验证入口（坡面/台阶/行走）。

**Verification**
1. 静态验证：确认 [Assets/Walk/Scripts/PlayerIK.cs](Assets/Walk/Scripts/PlayerIK.cs) 中已出现 `leftToeTransform/rightToeTransform`、`leftFootRotationOffsetEuler/rightFootRotationOffsetEuler`、`BuildFootTargetRotation(...)`，且 `SetFootIK(...)` 调用链已改为新签名。
2. 编译验证：Unity 无脚本编译错误，且不新增 Avatar null 相关异常。
3. 运行验证A（功能）：角色在斜坡和台阶上左右脚高度有差异，脚掌朝向与地形一致，脚踝不再反向。
4. 运行验证B（回退）：临时禁用 toe 模式或模拟 toe 缺失时，旋转自动回退且脚部位置IK仍正常。
5. 运行验证C（调参）：仅调左右脚偏移欧拉角即可修正镜像骨骼差异，不需要改算法主体。

**Decisions**
- 偏移格式采用欧拉角 Vector3（Inspector调参友好）。
- Toe 不可用时自动回退到现有 groundNormal 旋转路径。
- Included: 脚旋转算法与参数可调性、日志可观察性、当前预制体验证。
- Excluded: 新增动画状态机参数、改动 Player 移动逻辑、重构膝盖Hint系统。

**Further Considerations**
1. 若左右脚都需要较大固定修正（如常态接近180度），可后续增加一键“自动探测初始偏移”的编辑器工具，但不放入本次范围。
2. 若后续接入更多角色模型，建议把“Toe缺失回退命中率”纳入统一运行日志统计。