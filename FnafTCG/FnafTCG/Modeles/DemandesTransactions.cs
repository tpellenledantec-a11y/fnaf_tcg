using Newtonsoft.Json;

namespace FnafTCG.Modeles;

public sealed class DemandeAchat
{
    [JsonProperty("offerId")] public string IdentifiantOffre { get; set; } = "";
}

public sealed class DemandeCadeau
{
    [JsonProperty("copyId")] public string IdentifiantExemplaire { get; set; } = "";
    [JsonProperty("recipientUsername")] public string NomUtilisateurDestinataire { get; set; } = "";
}

public sealed class DemandeReservation
{
    [JsonProperty("durationMinutes")] public int DureeMinutes { get; set; } = 5;
}

public sealed class Reservation
{
    [JsonProperty("id")] public string Identifiant { get; set; } = "";
    [JsonProperty("offerId")] public string IdentifiantOffre { get; set; } = "";
    [JsonProperty("expiresAt")] public DateTimeOffset? ExpireLe { get; set; }
}

public sealed class DemandeCreationOrdreConditionnel
{
    [JsonProperty("type")] public string Type { get; set; } = "BUY";
    [JsonProperty("cardId")] public string IdentifiantCarte { get; set; } = "";
    [JsonProperty("copyId")] public string? IdentifiantExemplaire { get; set; }
    [JsonProperty("threshold")] public decimal Seuil { get; set; }
    [JsonProperty("quantity")] public int Quantite { get; set; } = 1;
    [JsonProperty("expiresAt")] public DateTimeOffset? ExpireLe { get; set; }
}

public sealed class DemandeModificationOrdreConditionnel
{
    [JsonProperty("threshold")] public decimal? Seuil { get; set; }
    [JsonProperty("expiresAt")] public DateTimeOffset? ExpireLe { get; set; }
}

public sealed class OrdreConditionnel
{
    [JsonProperty("id")] public string Identifiant { get; set; } = "";
    [JsonProperty("type")] public string Type { get; set; } = "";
    [JsonProperty("cardId")] public string IdentifiantCarte { get; set; } = "";
    [JsonProperty("copyId")] public string? IdentifiantExemplaire { get; set; }
    [JsonProperty("threshold")] public decimal Seuil { get; set; }
    [JsonProperty("quantity")] public int Quantite { get; set; } = 1;
    [JsonProperty("expiresAt")] public DateTimeOffset? ExpireLe { get; set; }
    [JsonProperty("status")] public string Statut { get; set; } = "";
    [JsonProperty("card")] public Carte? Carte { get; set; }

    [JsonIgnore]
    public string Libelle => $"{(Type.Equals("SELL", StringComparison.OrdinalIgnoreCase) ? "Vente" : "Achat")} · {Carte?.Libelle ?? IdentifiantCarte} · {Seuil:N2} CRD";

    [JsonIgnore]
    public string Detail => $"Quantité : {Quantite} · {(string.IsNullOrWhiteSpace(Statut) ? "Actif" : Statut)}" + (ExpireLe.HasValue ? $" · Expire le {ExpireLe.Value.ToLocalTime():dd/MM/yyyy HH:mm}" : "");
}

public sealed class ReponseOrdresConditionnels
{
    [JsonProperty("items")] public List<OrdreConditionnel> Items { get; set; } = new();
    [JsonProperty("orders")] private List<OrdreConditionnel>? AncienFormat { set { if (value != null) Items = value; } }
}
