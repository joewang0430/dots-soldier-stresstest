// 伪代码（详细计划）
// 1) 读取单例 Spawner 数据：SystemAPI.GetSingleton<Spawner>() -> 得到组件值（不是 Entity）
// 2) 读取持有该单例组件的实体：SystemAPI.GetSingletonEntity<Spawner>() -> 得到 Entity
// 3) 用 ECB 批量 Instantiate + SetComponent(LocalTransform)
// 4) 生成完成后，用 ECB.RemoveComponent<Spawner>(spawnerEntity) 移除组件，确保系统只跑一次
// 5) Playback + Dispose ECB

using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

public struct Spawner : IComponentData
{
    // 要实例化的士兵 Prefab（必须是烘焙出来的 Entity Prefab）
    public Entity SoldierPrefab;

    // 生成数量（默认 3000）
    public int Count;

    // 网格每行数量（用于排布）
    public int GridWidth;

    // 单位间距
    public float Spacing;
}

[BurstCompile]
public partial struct SpawnerSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        // 只有当场景里存在 Spawner 组件时才更新（否则系统不跑）
        state.RequireForUpdate<Spawner>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // 说明：SpawnerSystem 只允许做结构性变更（创建实体）
        // 并且必须只运行一次：生成完后移除 Spawner 组件

        // “把那个唯一的、带着 Spawner 组件的实体的 ID 给我。” —— 我们需要它，以便稍后删除它身上的组件。
        var spawnerEntity = SystemAPI.GetSingletonEntity<Spawner>();

        // “把那份 数据（Count, Prefab...）拷贝一份给我。” —— 我们需要读里面的配置。
        var spawner = SystemAPI.GetSingleton<Spawner>();

        // 防御：Prefab 为空就不生成（避免报错）
        if (spawner.SoldierPrefab == Entity.Null)
            return;

        var total = spawner.Count <= 0 ? 3000 : spawner.Count;
        var gridWidth = spawner.GridWidth <= 0 ? 60 : spawner.GridWidth; // 60*50=3000
        var spacing = spawner.Spacing <= 0f ? 1.5f : spawner.Spacing;

        // 使用 ECB 做批量实例化，避免直接结构变更引发同步点
        var ecb = new EntityCommandBuffer(Allocator.Temp);

        for (int i = 0; i < total; i++)
        {
            var instance = ecb.Instantiate(spawner.SoldierPrefab);  // 克隆 ID

            int x = i % gridWidth;
            int z = i / gridWidth;

            float3 position = new float3(x * spacing, 0f, z * spacing); // 计算二维阵列坐标

            // 只写 LocalTransform（符合要求：移动逻辑基于 LocalTransform）
            ecb.SetComponent(instance, LocalTransform.FromPosition(position));  // 写入初始位置
        }

        // 关键：生成完毕后移除 Spawner 组件，保证系统只运行一次
        ecb.RemoveComponent<Spawner>(spawnerEntity);

        ecb.Playback(state.EntityManager);
        ecb.Dispose();
    }
}