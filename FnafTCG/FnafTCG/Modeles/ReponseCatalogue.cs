using FnafTCG.Modeles;
using Newtonsoft.Json;

namespace FnafTCG.Modeles;

public class ReponseCatalogue
{
    [JsonProperty("items")]
    public List<Carte> Cartes { get; set; } = new();

    [JsonProperty("cards")]
    private List<Carte>? CartesAncienFormat
    {
        set { if (value != null) Cartes = value; }
    }
}
