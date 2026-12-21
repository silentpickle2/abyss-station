using Content.Shared.Movement.Systems;

namespace Content.Shared._Abyss.Fauna;

/// <summary>
/// Applies the out-of-water speed penalty of <see cref="AquaticComponent"/> on server and client.
/// </summary>
public sealed class AquaticSystem : EntitySystem
{
    [Dependency] private MovementSpeedModifierSystem _speed = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<AquaticComponent, RefreshMovementSpeedModifiersEvent>(OnRefresh);
    }

    private void OnRefresh(Entity<AquaticComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        if (ent.Comp.Dry)
            args.ModifySpeed(ent.Comp.DrySpeedMultiplier);
    }

    /// <summary>Sets the dry state and refreshes speed if it changed.</summary>
    public void SetDry(Entity<AquaticComponent> ent, bool dry)
    {
        if (ent.Comp.Dry == dry)
            return;

        ent.Comp.Dry = dry;
        Dirty(ent);
        _speed.RefreshMovementSpeedModifiers(ent);
    }
}
