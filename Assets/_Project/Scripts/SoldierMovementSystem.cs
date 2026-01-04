using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

[BurstCompile]
public partial struct SoldierMovementSystem : ISystem
{
    [BurstCompile]
    public void OnCreate(ref SystemState state)
    {
        // 只有场景里存在 SoldierComponent 时才更新（减少空跑）
        state.RequireForUpdate<SoldierComponent>();
    }

    [BurstCompile]
    public void OnUpdate(ref SystemState state)
    {
        // 只做“热循环”更新：禁止结构性变更（Add/Remove/Instantiate/Destroy）
        // 只更新 LocalTransform.Position + 动画时间（VAT）
        float deltaTime = SystemAPI.Time.DeltaTime;

        var job = new SoldierMovementJob
        {
            DeltaTime = deltaTime
        };

        // 并行跑：适合 3000+ 实体压力测试
        state.Dependency = job.ScheduleParallel(state.Dependency);
    }

    [BurstCompile]
    public partial struct SoldierMovementJob : IJobEntity
    {
        public float DeltaTime;

        // 注意：这里直接操作 LocalTransform，符合要求
        // RefRW 用于写入，RefRO 用于只读
        private void Execute(ref LocalTransform localTransform, ref SoldierComponent soldier)
        {
            // 移动：Position += Velocity * dt
            localTransform.Position += soldier.Velocity * DeltaTime;

            // VAT 动画：只累加时间（秒）
            soldier.AnimationTime += DeltaTime;

            // 可选：避免时间无限增长导致精度变差（不涉及结构变化，安全）
            // 例如循环到 0~1000 秒范围内
            if (soldier.AnimationTime > 1000f)
                soldier.AnimationTime -= 1000f;
        }
    }
}