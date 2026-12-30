using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;
using SpaceDorr.Spaceship;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Ally Patrol Station",
    story: "[Self] patrols station orbit for [CycleDuration] s",
    description: "Flies smooth 3D guard patrol around the station and breaks off immediately when hostiles arrive.",
    category: "Action/Space Dorr/Ally",
    id: "b2c3d4e5f6a74890b12345678901cd04")]
public partial class AllyPatrolStationAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<float> CycleDuration = new BlackboardVariable<float>(1.5f);
    [SerializeReference] public BlackboardVariable<bool> HasHostiles;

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

        if (m_cachedAlly.HasActiveHostiles)
        {
            if (HasHostiles != null) HasHostiles.Value = true;
            return Status.Failure;
        }

        float dt = Time.deltaTime;
        m_cachedAlly.StepStationPatrol(dt);
        m_elapsed += dt;

        float duration = Mathf.Max(0.4f, CycleDuration != null ? CycleDuration.Value : 1.5f);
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
