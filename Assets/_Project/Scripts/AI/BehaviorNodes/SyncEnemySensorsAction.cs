using System;
using SpaceDorr.Spaceship;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Sync Enemy Sensors",
    story: "Sync sensors for [Self] into [IsArriving], [NeedsEvade], [HealthPercent], [DistToTarget], [TargetType]",
    description: "Reads cached sensor facts from EnemySpaceship and writes them onto the Behavior Graph Blackboard.",
    category: "Action/Space Dorr",
    id: "a1b2c3d4e5f64789a01234567890ab01")]
public partial class SyncEnemySensorsAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<bool> IsArriving;
    [SerializeReference] public BlackboardVariable<bool> NeedsEvade;
    [SerializeReference] public BlackboardVariable<float> HealthPercent;
    [SerializeReference] public BlackboardVariable<float> DistToTarget;
    [SerializeReference] public BlackboardVariable<EnemyAITargetType> TargetType;

    protected override Status OnStart()
    {
        GameObject owner = (Self != null && Self.Value != null) ? Self.Value : GameObject;
        if (owner == null)
        {
            return Status.Failure;
        }

        EnemySpaceship enemy = owner.GetComponent<EnemySpaceship>();
        if (enemy == null)
        {
            return Status.Failure;
        }

        if (IsArriving != null) IsArriving.Value = enemy.IsArrivingFromJumpspace;
        if (NeedsEvade != null) NeedsEvade.Value = enemy.ShouldTriggerEvade;
        if (HealthPercent != null) HealthPercent.Value = enemy.HealthPercent;
        if (DistToTarget != null) DistToTarget.Value = enemy.DistanceToCurrentTarget;
        if (TargetType != null) TargetType.Value = (EnemyAITargetType)enemy.CurrentTargetType;

        return Status.Success;
    }
}
