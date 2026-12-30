using System;
using SpaceDorr.Spaceship;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Wait Jumpspace Arrival",
    story: "[Self] completes Jumpspace arrival",
    description: "Drives EnemySpaceship hyperspace deceleration and warp portal sequence until arrival completes.",
    category: "Action/Space Dorr",
    id: "a1b2c3d4e5f64789a01234567890ab02")]
public partial class WaitJumpspaceArrivalAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<bool> IsArriving;

    private EnemySpaceship m_cachedEnemy;

    protected override Status OnStart()
    {
        GameObject owner = (Self != null && Self.Value != null) ? Self.Value : GameObject;
        m_cachedEnemy = owner != null ? owner.GetComponent<EnemySpaceship>() : null;

        if (m_cachedEnemy == null || !m_cachedEnemy.IsArrivingFromJumpspace)
        {
            if (IsArriving != null) IsArriving.Value = false;
            return Status.Success;
        }

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (m_cachedEnemy == null)
        {
            return Status.Failure;
        }

        if (m_cachedEnemy.IsCombatPaused)
        {
            return Status.Running;
        }

        bool stillArriving = m_cachedEnemy.StepJumpspaceArrival(Time.deltaTime);
        if (!stillArriving)
        {
            if (IsArriving != null) IsArriving.Value = false;
            return Status.Success;
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
        m_cachedEnemy = null;
    }
}
