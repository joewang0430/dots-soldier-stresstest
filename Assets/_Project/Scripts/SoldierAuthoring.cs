using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public class SoldierAuthoring : MonoBehaviour
{
    [Header("逻辑数据（Baking 进 ECS）")]
    [Tooltip("初始速度（世界空间）。请使用 float3，禁止 Vector3")]
    public float3 InitialVelocity = new float3(0f, 0f, 1f);

    [Tooltip("VAT 动画起始时间（秒）。逻辑层只维护时间")]
    public float InitialAnimationTime = 0f;

    // Baker：bake the data on GameObject into Entity（Entities 1.2+）
    private class Baker : Baker<SoldierAuthoring>
    {
        public override void Bake(SoldierAuthoring authoring)
        {
            // Dynamic：Because LocalTransform (move) will be updated in the hot loop later
            var entity = GetEntity(TransformUsageFlags.Dynamic);

            // 只添加纯数据组件（IComponentData），保证 Burst/Job 友好
            AddComponent(entity, new SoldierComponent
            {
                Velocity = authoring.InitialVelocity,
                AnimationTime = authoring.InitialAnimationTime
            });

            // 注意：渲染相关组件由 Entities Graphics 根据 MeshRenderer/MeshFilter 自动 Baking
            // 这里不要手动创建 RenderMeshArray 或任何渲染元数据
        }
    }
}