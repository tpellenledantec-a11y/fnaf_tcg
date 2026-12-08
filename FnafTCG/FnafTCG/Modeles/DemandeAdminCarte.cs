using Newtonsoft.Json;

namespace FnafTCG.Modeles;

public sealed class DemandeAdminCarte
{
    [JsonProperty("brand")] public string Marque { get; set; } = "";
    [JsonProperty("model")] public string Modele { get; set; } = "";
    [JsonProperty("variant")] public string Variante { get; set; } = "";
    [JsonProperty("year")] public int Annee { get; set; }
    [JsonProperty("rarity")] public string Rarete { get; set; } = "";
    [JsonProperty("circulation")] public int Circulation { get; set; }
    [JsonProperty("imageUrl")] public string ImageUrl { get; set; } = "";
    [JsonProperty("price")] public decimal Prix { get; set; }
    [JsonProperty("currency")] public string Devise { get; set; } = "CRD";
}
