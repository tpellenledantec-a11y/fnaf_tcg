using System.Text.Json;

namespace CartesAutomobiles.Api;

public sealed partial class MarketStore
{
    private static string NormalizeRarity(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "common" or "commune" => "Commune",
        "rare" => "Rare",
        "epic" or "épique" => "Épique",
        "legendary" or "légendaire" => "Légendaire",
        "secret" => "Secret",
        _ => throw Validation("Rareté inconnue : Commune, Rare, Épique, Légendaire ou Secret attendue.")
    };

    private void MigrateFnaf()
    {
        if (_state.SchemaVersion >= 2) return;
        if (_group != "g3" && _group != "local")
            throw new InvalidOperationException("Cette version est réservée à FnafTCG (g3).");
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "catalogue.json")));
        var catalogue = document.RootElement.EnumerateArray().ToArray();
        if (catalogue.Length != 27 || _state.Cards.Count != 8)
            throw new InvalidOperationException("Migration interrompue : catalogue initial inattendu. Aucun enregistrement supprimé.");
        // Explicit legacy mapping: do not rely on the order in the persisted JSON.
        string[] legacyModels = ["F40", "Testarossa", "911", "959", "Countach", "Huracan", "Veyron", "A110"];
        var originals = legacyModels.Select(model => _state.Cards.Single(c => c.Model == model)).ToArray();
        for (int i = 0; i < catalogue.Length; i++)
        {
            var item = catalogue[i];
            string Get(string key) => item.GetProperty(key).GetString()!;
            var rarity = NormalizeRarity(Get("rarity"));
            if (i < originals.Length)
            {
                var previous = originals[i];
                _state.Cards[_state.Cards.IndexOf(previous)] = previous with
                { Brand = Get("name"), Model = Get("model"), Variant = Get("variant"), Year = 0,
                  Rarity = rarity, ImageUrl = Get("imageUrl") };
            }
            else
            {
                decimal price = rarity switch { "Secret" => 12500m, "Légendaire" => 8500m, "Épique" => 4600m, "Rare" => 2800m, _ => 1750m };
                _state.Cards.Add(BuildCard(Guid.NewGuid(), Get("name"), Get("model"), Get("variant"), 0,
                    rarity, 100, Get("imageUrl"), price, "CRD", 1));
            }
        }
        _state.SchemaVersion = 2;
    }
}
