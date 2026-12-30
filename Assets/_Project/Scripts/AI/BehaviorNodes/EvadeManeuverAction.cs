using System;
using SpaceDorr.Spaceship;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Evade Maneuver",
    story: "[Self] executes 3D evade maneuver",
    description: "Peels off away from the target using the 3D orbital flight motor and cancels cleanly if aborted.",
    category: "Action/Space Dorr",
    id: "a1b2c3d4e5f64789a01234567890ab04")]
public partial class EvadeManeuverAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<bool> NeedsEvade;

    private EnemySpaceship m_cachedEnemy;

    protected override Status OnStart()
    {
        GameObject owner = (Self != null && Self.Value != null) ? Self.Value : GameObject;
        m_cachedEnemy = owner != null ? owner.GetComponent<EnemySpaceship>() : null;

        if (m_cachedEnemy == null)
        {
            return Status.Failure;
        }

        m_cachedEnemy.BeginEvadeManeuver();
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

        bool stillEvading = m_cachedEnemy.StepEvadeManeuver(Time.deltaTime);
        if (!stillEvading)
        {
            if (NeedsEvade != null) NeedsEvade.Value = false;
            return Status.Success;
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
        if (m_cachedEnemy != null)
        {
            m_cachedEnemy.CancelEvadeManeuver();
            m_cachedEnemy = null;
        }
    }
}
