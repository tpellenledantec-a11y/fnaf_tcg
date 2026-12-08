using System.Collections.ObjectModel;
using FnafTCG.Modeles;
using Newtonsoft.Json;
using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json.Linq;

namespace FnafTCG.Services;

public class ServiceApi
{
    #region Attributs & Singleton

    private static readonly ServiceApi _instance = new ServiceApi();
    private readonly HttpClient _client;

    public static ServiceApi Instance => _instance;

    private ServiceApi() : this(new HttpClient())
    {
    }

    internal ServiceApi(HttpClient client)
    {
        _client = client;
        _client.BaseAddress ??= new Uri("https://api-cartes-g3.fldsio.com/");
        _client.Timeout = TimeSpan.FromSeconds(15);
    }

    #endregion

    #region Configuration

    public void SetAuthToken(string token)
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    #endregion

    #region Méthodes HTTP Générales (Génériques)

    // GET Générique
    protected async Task<T?> GetAsync<T>(string endpoint)
    {
        using HttpResponseMessage response = await _client.GetAsync(endpoint);
        string json = await ReadResponseOrThrowAsync(response);
        return JsonConvert.DeserializeObject<T>(json);
    }

    // POST Générique
    protected async Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest data)
    {
        string jsonBody = JsonConvert.SerializeObject(data);
        using StringContent content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await _client.PostAsync(endpoint, content);
        string json = await ReadResponseOrThrowAsync(response);
        return string.IsNullOrWhiteSpace(json) ? default : JsonConvert.DeserializeObject<TResponse>(json);
    }

    // PATCH Générique
    protected async Task<TResponse?> PatchAsync<TRequest, TResponse>(string endpoint, TRequest data)
    {
        string jsonBody = JsonConvert.SerializeObject(data);
        using StringContent content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Patch, endpoint)
        {
            Content = content
        };

        using HttpResponseMessage response = await _client.SendAsync(request);
        string json = await ReadResponseOrThrowAsync(response);
        return string.IsNullOrWhiteSpace(json) ? default : JsonConvert.DeserializeObject<TResponse>(json);
    }

    // DELETE Générique
    protected async Task DeleteAsync(string endpoint)
    {
        using HttpResponseMessage response = await _client.DeleteAsync(endpoint);
        await ReadResponseOrThrowAsync(response);
    }

    #endregion

    #region Gestion centralisée des erreurs

    private async Task<string> ReadResponseOrThrowAsync(HttpResponseMessage reponse)
    {
        string json = await reponse.Content.ReadAsStringAsync();

        if (!reponse.IsSuccessStatusCode)
        {
            ErreurApi? erreur = null;
            try
            {
                erreur = JsonConvert.DeserializeObject<ErreurApi>(json);
            }
            catch (JsonException)
            {
                // Le serveur peut renvoyer une réponse non JSON
            }

            if (reponse.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                throw new Exception("Connexion refusée ou expirée. Reconnectez-vous.");

            throw new Exception(erreur?.Message ?? "Le serveur ne peut pas traiter la demande.");
        }

        return json;
    }

    #endregion

    #region Méthodes Métiers (Utilisent les méthodes génériques)

    public async Task<ReponseConnexion?> SeConnecterAsync(string identifiant, string motDePasse)
    {
        var demande = new DemandeConnexion
        {
            Identifiant = identifiant,
            MotDePasse = motDePasse
        };

        var resultat = await PostAsync<DemandeConnexion, ReponseConnexion>("auth/login", demande);

        if (resultat == null || string.IsNullOrWhiteSpace(resultat.JetonAcces))
            throw new Exception("Le jeton est absent.");

        SetAuthToken(resultat.JetonAcces);
        return resultat;
    }

    public async Task<Portefeuille?> RecupererPortefeuilleAsync()
    {
        return await GetAsync<Portefeuille>("portfolio");
    }

    public async Task<ObservableCollection<CartePossedee>> RecupererCartesPossedeesAsync()
    {
        Portefeuille? portefeuille = await RecupererPortefeuilleAsync();
        return portefeuille?.CartesPossedees ??
            throw new Exception("Le portefeuille est absent.");
    }

    public async Task<Offre?> RecupererOffreAsync(CartePossedee cartePossedee)
    {
        var offres = await RecupererOffresCarteAsync(cartePossedee.Carte.Identifiant);
        return offres.FirstOrDefault(offre => offre.IdentifiantExemplaire == cartePossedee.Identifiant);
    }

    public async Task<IReadOnlyList<Quote>> RecupererQuotesAsync(string identifiantCarte)
    {
        // Le portefeuille ne contient pas de quote : charger l'historique de la carte.
        ReponseQuotes? reponse = await GetAsync<ReponseQuotes>(
            $"cards/{identifiantCarte}/quotes?limite=120");
        return reponse?.Items ?? throw new Exception("Les cotations sont absentes.");
    }

    public async Task<Offre?> CreerOffreAsync(string identifiantExemplaire, decimal prix)
    {
        var demande = new DemandeCreationOffre
        {
            IdentifiantExemplaire = identifiantExemplaire,
            Prix = prix
        };

        // La documentation de l'API expose précisément POST /offres.
        var offre = await PostAsync<DemandeCreationOffre, Offre>("offres", demande);
        return offre ?? new Offre
        {
            IdentifiantExemplaire = identifiantExemplaire,
            Prix = prix,
            Statut = "ACTIVE"
        };
    }

    public async Task<Offre?> ModifierOffreAsync(string identifiantOffre, decimal prix)
    {
        var demande = new DemandeModificationOffre { Prix = prix };
        var offre = await PatchAsync<DemandeModificationOffre, Offre>($"offers/{identifiantOffre}", demande);
        return offre ?? new Offre { Identifiant = identifiantOffre, Prix = prix, Statut = "ACTIVE" };
    }

    public async Task SupprimerOffreAsync(string identifiantOffre)
    {
        await DeleteAsync($"offers/{identifiantOffre}");
    }


    public async Task<IReadOnlyList<Offre>> RecupererOffresCarteAsync(string identifiantCarte)
    {
        JToken? resultat = await GetTokenAsync($"cards/{identifiantCarte}/offers");
        return ExtraireListe<Offre>(resultat, "items", "offers", "offres");
    }

    public async Task AcheterOffreAsync(string identifiantOffre)
    {
        if (string.IsNullOrWhiteSpace(identifiantOffre))
            throw new Exception("Aucune offre n’a été sélectionnée.");
        await PostActionAsync("orders/buy", new DemandeAchat { IdentifiantOffre = identifiantOffre });
    }

    public async Task<Reservation?> ReserverOffreAsync(string identifiantOffre, int dureeMinutes = 5)
    {
        if (string.IsNullOrWhiteSpace(identifiantOffre))
            throw new Exception("Aucune offre n’a été sélectionnée.");
        return await PostAsync<DemandeReservation, Reservation>(
            $"offers/{identifiantOffre}/reservations", new DemandeReservation { DureeMinutes = dureeMinutes });
    }

    public async Task EnvoyerCadeauAsync(string identifiantExemplaire, string destinataire)
    {
        if (string.IsNullOrWhiteSpace(identifiantExemplaire) || string.IsNullOrWhiteSpace(destinataire))
            throw new Exception("Sélectionne une carte et indique le destinataire.");
        await PostActionAsync("gifts", new DemandeCadeau
        {
            IdentifiantExemplaire = identifiantExemplaire,
            NomUtilisateurDestinataire = destinataire.Trim()
        });
    }

    public async Task<IReadOnlyList<OrdreConditionnel>> RecupererOrdresConditionnelsAsync()
    {
        JToken? resultat = await GetTokenAsync("conditional-orders");
        return ExtraireListe<OrdreConditionnel>(resultat, "items", "orders", "conditionalOrders");
    }

    public async Task CreerOrdreConditionnelAsync(DemandeCreationOrdreConditionnel demande)
    {
        await PostActionAsync("conditional-orders", demande);
    }

    public async Task ModifierOrdreConditionnelAsync(string identifiant, DemandeModificationOrdreConditionnel demande)
    {
        string jsonBody = JsonConvert.SerializeObject(demande);
        using StringContent content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Patch, $"conditional-orders/{identifiant}")
        { Content = content };
        using HttpResponseMessage response = await _client.SendAsync(request);
        await ReadResponseOrThrowAsync(response);
    }

    public async Task SupprimerOrdreConditionnelAsync(string identifiant)
    {
        await DeleteAsync($"conditional-orders/{identifiant}");
    }

    private async Task PostActionAsync<TRequest>(string endpoint, TRequest data)
    {
        string jsonBody = JsonConvert.SerializeObject(data);
        using StringContent content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await _client.PostAsync(endpoint, content);
        await ReadResponseOrThrowAsync(response);
    }

    private async Task<JToken?> GetTokenAsync(string endpoint)
    {
        using HttpResponseMessage response = await _client.GetAsync(endpoint);
        string json = await ReadResponseOrThrowAsync(response);
        if (string.IsNullOrWhiteSpace(json)) return null;
        return JToken.Parse(json);
    }

    private static IReadOnlyList<T> ExtraireListe<T>(JToken? token, params string[] proprietes)
    {
        if (token == null || token.Type == JTokenType.Null) return Array.Empty<T>();
        if (token is JArray tableau) return tableau.ToObject<List<T>>() ?? new List<T>();
        if (token is JObject objet)
        {
            foreach (string propriete in proprietes)
            {
                JToken? valeur = objet.GetValue(propriete, StringComparison.OrdinalIgnoreCase);
                if (valeur is JArray elements) return elements.ToObject<List<T>>() ?? new List<T>();
            }
        }
        return Array.Empty<T>();
    }

    // Vérifie les droits à partir de la route protégée du tableau d’administration.
    public async Task<bool> VerifierAccesAdminAsync()
    {
        try
        {
            await GetTokenAsync("admin");
            return true;
        }
        catch
        {
            return false;
        }
    }

    // Administration du catalogue : ces routes nécessitent un compte autorisé.
    public async Task<List<Carte>> RecupererToutesLesCartesAdminAsync()
    {
        JToken? resultat = await GetTokenAsync("admin/cards");
        return ExtraireListe<Carte>(resultat, "items", "cards").ToList();
    }

    public async Task CreerCarteAdminAsync(DemandeAdminCarte demande)
    {
        await PostActionAsync("admin/cards", demande);
    }

    public async Task ModifierCarteAdminAsync(string identifiant, DemandeAdminCarte demande)
    {
        string jsonBody = JsonConvert.SerializeObject(demande);
        using StringContent content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Put, $"admin/cards/{identifiant}")
        { Content = content };
        using HttpResponseMessage response = await _client.SendAsync(request);
        await ReadResponseOrThrowAsync(response);
    }

    public async Task SupprimerCarteAdminAsync(string identifiant)
    {
        await DeleteAsync($"admin/cards/{identifiant}");
    }

    public async Task<List<Carte>> ObtenirCartesAsync()
    {
        ReponseCatalogue? resultat = await GetAsync<ReponseCatalogue>("cards");

        if (resultat == null)
            throw new Exception("Le catalogue est absent.");

        return resultat.Cartes;
    }
    #endregion
}
