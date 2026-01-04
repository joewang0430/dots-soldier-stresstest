using Unity.Entities;
using Unity.Mathematics;

public struct SoldierComponent : IComponentData
{
    // soldier moving speed (world space) use instead of Vector3
    public float3 Velocity;

    // VAT animation time in sec.
    // The logic layer only maintains time and does not perform skeletal /Animator logic
    public float AnimationTime;
}