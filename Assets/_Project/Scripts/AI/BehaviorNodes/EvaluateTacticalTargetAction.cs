using System;
using SpaceDorr.Spaceship;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Evaluate Tactical Target",
    story: "[Self] evaluates best tactical [TargetType]",
    description: "Scores Station, Player, and AllyNPC using normalized tactical utility and writes the winning target to Blackboard.",
    category: "Action/Space Dorr",
    id: "a1b2c3d4e5f64789a01234567890ab03")]
public partial class EvaluateTacticalTargetAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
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

        enemy.EvaluateTacticalTargetWithUtility();
        if (TargetType != null)
        {
            TargetType.Value = (EnemyAITargetType)enemy.CurrentTargetType;
        }

        return Status.Success;
    }
}
