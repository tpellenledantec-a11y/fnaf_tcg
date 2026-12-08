using System.Security.Claims;
namespace CartesAutomobiles.Api;

public sealed record StarterGrantRecord(Guid Id, DateTimeOffset GrantedAt, decimal Credits, string Currency,
    Guid CardId, Guid CopyId);

public sealed partial class MarketStore
{
    private readonly string _starterCurrency;
    // Called only during account creation, inside CreateUser's lock. A retry of
    // registration hits the existing username check, never this allocation.
    private void SaveNewUser(UserRecord user, bool starterPack)
    {
        CopyRecord? copy = null;
        if (starterPack)
        {
            var card = _state.Cards.Where(x => x.Currency == _starterCurrency)
                .OrderBy(x => x.Price).ThenBy(x => x.Id).FirstOrDefault()
                ?? throw new ApiException(409, "STARTER_CARD_UNAVAILABLE",
                    "Aucune carte de départ disponible. Contactez l'enseignant.");
            copy = new CopyRecord { Id = Guid.NewGuid(), CardId = card.Id,
                OwnerId = user.Id, State = "owned", AcquisitionCost = 0m };
            user.StarterGrant = new StarterGrantRecord(Guid.NewGuid(), DateTimeOffset.UtcNow,
                user.Balance, _starterCurrency, card.Id, copy.Id);
        }
        _state.Users.Add(user);
        if (copy is not null) _state.Copies.Add(copy);
        try { Persist(); }
        catch
        {
            _state.Users.Remove(user);
            if (copy is not null) _state.Copies.Remove(copy);
            throw;
        }
    }

    public object GetOnboardingRules() => new
    {
        version = 1, group = Group, initialCredits = _registrationBalance,
        currency = _starterCurrency, initialCardCount = 1,
        cardSelection = "lowest_price_in_group_currency_at_registration",
        automaticAtRegistration = true, repeatable = false,
        saleSettlement = "credits_received_only_after_another_player_buys",
        documentation = "/getting-started"
    };

    public object GetOnboarding(Guid userId)
    {
        lock (_gate)
        {
            var user = GetUser(userId);
            return new { group = Group, status = user.StarterGrant is null ? "legacy_account" : "granted",
                grant = user.StarterGrant, balance = user.Balance, currency = _starterCurrency,
                canClaimAgain = false, portfolio = "/portfolio", documentation = "/getting-started" };
        }
    }
}

public static class StarterOnboardingEndpoints
{
    public static void MapStarterOnboarding(this WebApplication app)
    {
        app.MapGet("/onboarding/rules", (MarketStore store) => Results.Ok(store.GetOnboardingRules()))
            .AllowAnonymous().WithName("GetOnboardingRules")
            .WithSummary("Dotation automatique unique des nouveaux comptes : crédits et carte gratuite.");
        app.MapGet("/onboarding", (ClaimsPrincipal principal, MarketStore store) =>
                Results.Ok(store.GetOnboarding(principal.UserId())))
            .RequireAuthorization().WithName("GetOnboarding")
            .WithSummary("Consulter le reçu de dotation et le solde, sans nouvelle attribution.");
        app.MapGet("/getting-started", () => Results.Content(Guide, "text/html; charset=utf-8"))
            .AllowAnonymous().ExcludeFromDescription();
    }

    private const string Guide = """
<!doctype html><html lang="fr"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Commencer à jouer — API Cartes</title>
<style>body{font:18px system-ui;max-width:900px;margin:3rem auto;padding:0 1rem;line-height:1.6}code,pre{background:#eee}pre{padding:1rem;overflow:auto}a{color:#1454ad}</style>
<h1>Commencer à jouer</h1>
<p>Chaque nouveau compte inscrit reçoit une seule fois les crédits configurés par l'enseignant
(25 000 unités par défaut) et un exemplaire gratuit de la carte la moins chère du catalogue
dans la devise du groupe. Consulter <code>GET /onboarding/rules</code> : G1 utilise MIC,
G2 EUR, G3 et G4 CRD. Ce sont les unités du jeu sur chaque API.
La valeur de la carte et les crédits disponibles sont deux choses distinctes.</p>
<ol><li>Créer un compte avec <code>POST /auth/register</code> : username, displayName, password.
Le mot de passe contient 10 à 128 caractères, une majuscule, une minuscule et un chiffre.</li>
<li>Conserver les jetons dans SecureStorage. Utiliser <code>Authorization: Bearer &lt;accessToken&gt;</code>.
Consulter <code>GET /onboarding</code> puis <code>GET /portfolio</code> pour voir le reçu, le solde et l'exemplaire.</li>
<li>Pour acheter : consulter <code>GET /cards</code> puis <code>GET /cards/{cardId}/offers</code>.
Choisir l'offre d'un autre joueur et appeler <code>POST /orders/buy</code> avec offerId et un en-tête
<code>Idempotency-Key</code> unique, réutilisé à l'identique si la même demande doit être retentée.
Attendre le reçu positif du serveur et son identifiant de transaction avant d'annoncer l'achat.</li>
<li>Pour vendre : choisir l'identifiant de son exemplaire (copyId), puis appeler
<code>POST /offers</code> avec copyId et price. Une annonce à 25 000 unités ne donne pas immédiatement
25 000 unités. Le compte est crédité quand un autre joueur achète l'offre.</li>
<li>Modifier le prix avec <code>PATCH /offers/{offerId}</code> ou retirer l'annonce avec
<code>DELETE /offers/{offerId}</code>. Vérifier ensuite portefeuille et transactions.</li></ol>
<h2>Contrat de démarrage</h2><pre>GET /onboarding/rules         # public : règles de dotation du groupe
POST /auth/register          # public : compte + crédits + carte, enregistrés ensemble
GET /onboarding              # JWT : reçu stable, aucune nouvelle dotation
GET /portfolio               # JWT : exemplaires et solde actualisés</pre>
<p>Un identifiant déjà utilisé renvoie 409 USERNAME_TAKEN. Une reconnexion, une lecture du reçu ou
un redémarrage du serveur n'accorde aucune nouvelle dotation. Les comptes existants sont conservés
avec le statut legacy_account et ne reçoivent pas de dotation rétroactive. L'administration reste
à la disposition de l'enseignant. La garantie porte sur le compte, pas sur l'identité d'une personne
créant plusieurs comptes.</p>
<p>Les quatre groupes ont des comptes et des données séparés. Utiliser toutes les routes sur
la même API : les numéros des API ne correspondent pas forcément aux numéros des groupes en classe.
Les champs des cartes de chanteurs et de voitures conservent leurs contrats respectifs.</p>
<p>Si l'application mobile n'offre pas encore d'inscription, l'équipe doit ajouter un écran appelant
POST /auth/register ; l'API seule n'ajoute pas un bouton dans MAUI. Tester avec deux comptes :
le premier publie son exemplaire, le second l'achète ; contrôler transfert de propriété et soldes.</p>
<p>Sur HTTP 429, respecter Retry-After, conserver les données affichées et éviter les rafales
d'appels. Ne jamais relancer en boucle une inscription ou un achat.</p>
<p><a href="/swagger">Consulter Swagger</a> · <a href="/onboarding/rules">Voir les règles effectives</a></p></html>
""";
}
