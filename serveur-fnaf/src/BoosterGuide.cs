namespace CartesAutomobiles.Api;

public static class BoosterGuide
{
    public const string Html = """
<!doctype html><html lang="fr"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Boosters AutoMasters — guide API</title>
<style>body{font:18px system-ui;max-width:950px;margin:3rem auto;padding:0 1rem;line-height:1.6}pre{padding:1rem;background:#eee;overflow:auto}code{background:#eee}a{color:#1454ad}</style>
<h1>Boosters AutoMasters : contrat serveur</h1>
<p>Extension pédagogique disponible sur l'API G2. Chaque compte, y compris Alice, Bob et Charlie,
dispose de son propre stock initial de 3 boosters. Chaque ouverture gratuite attribue 3 exemplaires
au portefeuille du compte authentifié. La dotation d'inscription de 25 000 unités et d'une carte
est conservée séparément. Aucun crédit n'est débité pour ouvrir un booster.</p>
<h2>Règles</h2><ul><li>Maximum : 3 boosters. Recharge : 1 booster toutes les 30 minutes.
Le délai commence à la première ouverture depuis un stock plein ; ouvrir un autre booster
ne repousse pas l'échéance en cours.</li><li>Le serveur calcule la recharge même hors connexion.
Une fois le stock plein, aucun booster supplémentaire n'est accumulé.</li>
<li>Pour chacune des 3 cartes, tirage indépendant : common 62 %, rare 25 %, epic 10 %, legendary 3 %.
Le modèle est ensuite choisi uniformément dans la rareté et la devise du groupe.
Deux cartes identiques sont possibles, mais leurs copyId sont distincts.</li>
<li>Le tirage est effectué sur le serveur avec un générateur cryptographique.
Le coût d'acquisition des exemplaires gratuits est nul. Le champ circulation historique
du catalogue ne constitue pas un quota d'émission appliqué.</li></ul>
<h2>Consulter le stock</h2><pre>GET /boosters
Authorization: Bearer &lt;accessToken&gt;</pre>
<pre>{
  "available": 2,
  "maximum": 3,
  "cardsPerBooster": 3,
  "rechargeIntervalSeconds": 1800,
  "serverTime": "2026-12-01T10:00:00+00:00",
  "nextRechargeAt": "2026-12-01T10:30:00+00:00",
  "rechargeInSeconds": 1800,
  "currency": "EUR"
}</pre>
<p>Quand le stock est plein, nextRechargeAt vaut null et rechargeInSeconds vaut 0.
Le compte est identifié par le JWT : ne transmettre ni username ni userId.</p>
<h2>Ouvrir un booster</h2><pre>POST /boosters/open
Authorization: Bearer &lt;accessToken&gt;
Idempotency-Key: &lt;UUID créé pour cette ouverture&gt;

Aucun corps de requête nécessaire.</pre>
<p>Réponse 200 : transactionId, status="succeeded", openedAt UTC, available,
nextRechargeAt, currency et cards contenant exactement 3 objets.
Chaque objet contient copyId, cardId, rarity, acquisitionCost=0 et card.
La carte contient id, brand, model, variant, year, rarity, circulation, imageUrl et
quote (price, change, currency, timestamp, version).</p>
<p>Le stock, les exemplaires et le reçu sont enregistrés ensemble avant la réponse.
Une nouvelle tentative avec la même clé et le même compte renvoie le reçu d'origine,
même après redémarrage, sans nouveau tirage. Le stock du reçu est celui de l'ouverture ;
utiliser GET /boosters pour connaître le stock actuel.</p>
<h2>Implémentation MAUI</h2><ol>
<li>À l'arrivée sur l'écran ou au retour de l'application, appeler GET /boosters une fois.
Afficher le compteur à partir de serverTime et rechargeInSeconds, sans appeler l'API chaque seconde.</li>
<li>Désactiver le bouton pendant l'ouverture. Créer une clé une seule fois par intention et
conserver cette clé avec l'identité du compte jusqu'à la confirmation serveur.
Une perte de réponse ne doit pas produire une nouvelle clé.</li>
<li>Appeler POST /boosters/open. Jouer l'animation avec les trois cartes reçues du serveur.
Ne pas générer les cartes localement.</li>
<li>Après succès, actualiser GET /portfolio et GET /boosters une fois. Les nouveaux copyId
sont ceux à utiliser pour POST /offers. L'événement SignalR privé booster.opened peut aussi
déclencher l'actualisation d'une autre session du même compte ; il n'est pas diffusé aux autres joueurs.</li>
<li>À la déconnexion, vider l'affichage et les caches privés. Ne jamais réutiliser le stock,
les cartes ou une demande en attente d'Alice pendant la session de Bob.</li></ol>
<h2>Erreurs</h2><ul><li>401 : JWT absent ou invalide.</li>
<li>422 INVALID_IDEMPOTENCY_KEY : clé absente, vide ou supérieure à 128 caractères.</li>
<li>409 NO_BOOSTERS_AVAILABLE : attendre la recharge affichée par GET /boosters.</li>
<li>409 BOOSTER_CATALOG_INCOMPLETE : une rareté manque dans la devise du groupe ;
aucun booster consommé, prévenir l'enseignant.</li>
<li>429 : limitation de débit ; éviter les rafales, respecter Retry-After s'il est présent et
appliquer une attente croissante. La même ouverture conserve sa clé.</li>
<li>500 ou perte réseau : retenter la même ouverture avec la même clé après une attente.</li></ul>
<p>Les reçus sont conservés sans expiration de clé dans le stockage de ce compte.
Les boosters ne permettent pas de transférer de solde ou de cartes entre les quatre API.</p>
<p><a href="/swagger">Swagger</a> · <a href="/getting-started">Démarrage et vente de cartes</a></p></html>
""";
}
