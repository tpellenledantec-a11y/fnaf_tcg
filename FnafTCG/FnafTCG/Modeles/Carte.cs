using Newtonsoft.Json;

namespace FnafTCG.Modeles;

public class Carte
{
    #region Attributs

    private string identifiant = "";
    private string nom = "";
    private string modele = "";
    private string variante = "";
    private string rarete = "";

    #endregion

    #region Constructeurs

    #endregion

    #region Getter/Setter

    [JsonProperty("id")]
    public string Identifiant
    {
        get { return identifiant; }
        set { identifiant = value; }
    }

    [JsonProperty("name")]
    public string Nom
    {
        get { return nom; }
        set { nom = value; }
    }

    [JsonProperty("brand")]
    private string? AncienNom { set { if (string.IsNullOrEmpty(nom)) nom = value ?? ""; } }

    [JsonProperty("model")]
    public string Modele
    {
        get { return modele; }
        set { modele = value; }
    }

    [JsonProperty("variant")]
    public string Variante
    {
        get { return variante; }
        set { variante = value; }
    }
    [JsonProperty("rarity")]
    public string Rarete
    {
        get { return rarete; }
        set { rarete = value; }
    }

    [JsonProperty("imageUrl")]
    public string ImageUrl { get; set; } = "";

    [JsonProperty("circulation")]
    public int Circulation { get; set; }

    [JsonProperty("price")]
    public decimal Prix { get; set; }

    [JsonProperty("currency")]
    public string Devise { get; set; } = "CRD";

    [JsonProperty("quote")]
    public Quote? Quote { get; set; }

    [JsonIgnore]
    public string Libelle => string.Join(" · ", new[] { Nom, Modele, Variante }
        .Where(part => !string.IsNullOrWhiteSpace(part)));

    #endregion

    #region Methodes

    #endregion
}
