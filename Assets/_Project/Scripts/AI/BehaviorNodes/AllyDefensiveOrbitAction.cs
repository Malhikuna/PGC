using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;
using SpaceDorr.Spaceship;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Ally Defensive Orbit",
    story: "[Self] performs defensive shield-regen orbit",
    description: "Peels off into a faster orbital sweep around the station with boosted shield regeneration until recovered.",
    category: "Action/Space Dorr/Ally",
    id: "b2c3d4e5f6a74890b12345678901cd02")]
public partial class AllyDefensiveOrbitAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<bool> NeedsShieldRegen;

    private SpaceshipNPC m_cachedAlly;

    protected override Status OnStart()
    {
        GameObject owner = (Self != null && Self.Value != null) ? Self.Value : GameObject;
        m_cachedAlly = owner != null ? owner.GetComponent<SpaceshipNPC>() : null;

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

        bool stillRecharging = m_cachedAlly.StepDefensiveRegenOrbit(Time.deltaTime);
        if (!stillRecharging)
        {
            if (NeedsShieldRegen != null) NeedsShieldRegen.Value = false;
            return Status.Success;
        }

        return Status.Running;
    }

    protected override void OnEnd()
    {
        if (m_cachedAlly != null)
        {
            m_cachedAlly.CancelDefensiveRegen();
            m_cachedAlly = null;
        }
    }
}
