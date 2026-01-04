using Unity.Entities;
using UnityEngine;

public class SpawnerAuthoring : MonoBehaviour
{
    [Header("生成配置（Baking 进 ECS）")]
    [Tooltip("要实例化的士兵 GameObject 预制体（需要带 SoldierAuthoring + MeshRenderer + MeshFilter）")]
    public GameObject SoldierPrefab;

    [Tooltip("生成数量（默认 3000）")]
    public int Count = 3000;

    [Tooltip("网格每行数量（默认 60，60*50=3000）")]
    public int GridWidth = 60;

    [Tooltip("单位间距（默认 1.5）")]
    public float Spacing = 1.5f;

    private class Baker : Baker<SpawnerAuthoring>
    {
        public override void Bake(SpawnerAuthoring authoring)
        {
            // 生成 Spawner 自身的实体：作为配置单例，不需要 Transform
            var spawnerEntity = GetEntity(TransformUsageFlags.None);

            // 把士兵 GameObject Prefab 转换为 Entity Prefab 引用（供 SpawnerSystem.Instantiate 使用）
            var soldierPrefabEntity = authoring.SoldierPrefab != null
                ? GetEntity(authoring.SoldierPrefab, TransformUsageFlags.Dynamic)
                : Entity.Null;

            // 写入 Spawner 组件数据（SpawnerSystem 会读取它并生成一次）
            AddComponent(spawnerEntity, new Spawner
            {
                SoldierPrefab = soldierPrefabEntity,
                Count = authoring.Count,
                GridWidth = authoring.GridWidth,
                Spacing = authoring.Spacing
            });
        }
    }
}