using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;
using SpaceDorr.Spaceship;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Ally Intercept Enemy",
    story: "[Self] intercepts hostile ships for [CycleDuration] s",
    description: "Pursues and fires cyan plasma lasers at invading enemy ships, interrupting immediately if shields drop low or sector clears.",
    category: "Action/Space Dorr/Ally",
    id: "b2c3d4e5f6a74890b12345678901cd03")]
public partial class AllyInterceptEnemyAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<float> CycleDuration = new BlackboardVariable<float>(2.0f);
    [SerializeReference] public BlackboardVariable<bool> HasHostiles;
    [SerializeReference] public BlackboardVariable<bool> NeedsShieldRegen;

    private SpaceshipNPC m_cachedAlly;
    private float m_elapsed;

    protected override Status OnStart()
    {
        GameObject owner = (Self != null && Self.Value != null) ? Self.Value : GameObject;
        m_cachedAlly = owner != null ? owner.GetComponent<SpaceshipNPC>() : null;
        m_elapsed = 0f;

        if (m_cachedAlly == null)
        {
            return Status.Failure;
        }

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (m_cachedAlly == null)
        {
            return Status.Failure;
        }

        if (m_cachedAlly.IsCombatPaused)
        {
            return Status.Running;
        }

        if (m_cachedAlly.NeedsShieldRegen)
        {
            if (NeedsShieldRegen != null) NeedsShieldRegen.Value = true;
            return Status.Failure;
        }

        if (!m_cachedAlly.HasActiveHostiles)
        {
            if (HasHostiles != null) HasHostiles.Value = false;
            return Status.Failure;
        }

        float dt = Time.deltaTime;
        m_cachedAlly.StepCombatIntercept(dt);
        m_elapsed += dt;

        float duration = Mathf.Max(0.4f, CycleDuration != null ? CycleDuration.Value : 2.0f);
        if (m_elapsed >= duration)
        {
            return Status.Success;
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
        m_elapsed = 0f;
        m_cachedAlly = null;
    }
}
