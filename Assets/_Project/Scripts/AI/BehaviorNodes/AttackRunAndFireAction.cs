using System;
using SpaceDorr.Spaceship;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Attack Run And Fire",
    story: "[Self] executes attack run for [CycleDuration] s",
    description: "Flies an attack run toward the active target and fires laser bolts while checking for evade interruptions.",
    category: "Action/Space Dorr",
    id: "a1b2c3d4e5f64789a01234567890ab05")]
public partial class AttackRunAndFireAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<float> CycleDuration = new BlackboardVariable<float>(2.2f);
    [SerializeReference] public BlackboardVariable<bool> NeedsEvade;

    private EnemySpaceship m_cachedEnemy;
    private float m_elapsed;

    protected override Status OnStart()
    {
        GameObject owner = (Self != null && Self.Value != null) ? Self.Value : GameObject;
        m_cachedEnemy = owner != null ? owner.GetComponent<EnemySpaceship>() : null;
        m_elapsed = 0f;

        if (m_cachedEnemy == null)
        {
            return Status.Failure;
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

        if (m_cachedEnemy.IsArrivingFromJumpspace)
        {
            return Status.Failure;
        }

        if (m_cachedEnemy.ShouldTriggerEvade)
        {
            if (NeedsEvade != null) NeedsEvade.Value = true;
            return Status.Failure;
        }

        float dt = Time.deltaTime;
        m_cachedEnemy.StepAttackRunAndFire(dt);
        m_elapsed += dt;

        float duration = Mathf.Max(0.4f, CycleDuration != null ? CycleDuration.Value : 2.2f);
        if (m_elapsed >= duration)
        {
            return Status.Success;
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
        m_elapsed = 0f;
        m_cachedEnemy = null;
    }
}
