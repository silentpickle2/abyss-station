using Content.Shared._Abyss.Flood;
using Robust.Shared.Map.Components;

namespace Content.Server._Abyss.Diving;

/// <summary>
/// Gives ocean maps a dark blue-green ambient light.
/// </summary>
public sealed class OceanVisualsSystem : EntitySystem
{
    /// <summary>Ambient light of open water, sRGB.</summary>
    public static readonly Color OceanAmbient = new(0.02f, 0.09f, 0.12f);

    [Dependency] private SharedMapSystem _map = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<OceanWaterComponent, ComponentInit>(OnOceanStartup);
    }

    private void OnOceanStartup(Entity<OceanWaterComponent> ent, ref ComponentInit args)
    {
        if (!TryComp(ent, out MapComponent? map))
            return;

        _map.SetAmbientLight(map.MapId, Color.FromSrgb(OceanAmbient));
    }
}
