using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;
using SpaceDorr.Spaceship;

[Serializable, GeneratePropertyBag]
[NodeDescription(
    name: "Sync Ally Sensors",
    story: "Sync ally sensors for [Self] into [HasHostiles], [NeedsShieldRegen], [ShieldPercent]",
    description: "Reads cached sensor facts from SpaceshipNPC and writes them onto the Behavior Graph Blackboard.",
    category: "Action/Space Dorr/Ally",
    id: "b2c3d4e5f6a74890b12345678901cd01")]
public partial class SyncAllySensorsAction : Action
{
    [SerializeReference] public BlackboardVariable<GameObject> Self;
    [SerializeReference] public BlackboardVariable<bool> HasHostiles;
    [SerializeReference] public BlackboardVariable<bool> NeedsShieldRegen;
    [SerializeReference] public BlackboardVariable<float> ShieldPercent;

    protected override Status OnStart()
    {
        GameObject owner = (Self != null && Self.Value != null) ? Self.Value : GameObject;
        if (owner == null)
        {
            return Status.Failure;
        }

        SpaceshipNPC ally = owner.GetComponent<SpaceshipNPC>();
        if (ally == null)
        {
            return Status.Failure;
        }

        if (HasHostiles != null) HasHostiles.Value = ally.HasActiveHostiles;
        if (NeedsShieldRegen != null) NeedsShieldRegen.Value = ally.NeedsShieldRegen;
        if (ShieldPercent != null) ShieldPercent.Value = ally.ShieldPercent;

        return Status.Success;
    }
}
