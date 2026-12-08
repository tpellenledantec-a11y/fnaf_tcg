# FnafTCG — catalogue de personnages, 8 décembre 2026

Cette adaptation reprend la demande transmise par Timothé Pellen : 27 personnages, jeu/épisode, apparence, image et cinq raretés. Elle concerne uniquement le groupe pédagogique 4, dont le serveur est **G3** : https://api-cartes-g3.fldsio.com.

## Contrat API

`GET /cards?pageSize=50` renvoie les 27 références. `GET /cards/{id}` conserve la même structure, avec `quote` pour le cours. Les champs sont `id`, `name`, `model`, `variant`, `rarity`, `circulation`, `imageUrl`, `quote`. `year` est supprimé du contrat public. `brand` reste un alias de lecture temporaire pour les applications précédentes ; les nouvelles applications utilisent `name`.

Filtres : `GET /cards?name=Freddy%20Fazbear`, `?model=FNAF%201`, `?rarity=Secret`, ou `?search=Bonnie`. Pagination : `page` et `pageSize` (maximum 50). Les tris existants sont conservés.

Raretés canoniques : **Commune, Rare, Épique, Légendaire, Secret**. L'administration accepte également les anciens codes anglais et les normalise. `Secret` est la rareté la plus élevée pour le tri.

`POST /admin/cards` et `PUT /admin/cards/{id}` exigent toujours le jeton administrateur dans `X-Admin-Token`. Corps sans année :

```json
{"name":"Lolbit","model":"Sister Location","variant":"Funtime","rarity":"Secret","circulation":100,"imageUrl":"https://exemple.fr/lolbit.png","price":12500,"currency":"CRD"}
```

Les schémas à jour sont également consultables dans `/openapi/v1.json` et `/swagger`. Les résumés du portefeuille et des transactions incluent `name`. Inscription, authentification, dotation initiale et opérations de marché conservent leurs routes.

## Conservation des données

La migration est exécutée une seule fois (version de schéma 2), sous verrou avant la première persistance. Elle refuse un catalogue initial inattendu. Correspondance explicite des identifiants historiques, indépendante de l'ordre du JSON :

| Ancienne référence | Nouveau personnage |
|---|---|
| Ferrari F40 | Freddy Fazbear |
| Ferrari Testarossa | Bonnie |
| Porsche 911 | Chica |
| Porsche 959 | Foxy |
| Lamborghini Countach | Toy Freddy |
| Lamborghini Huracan | Toy Bonnie |
| Bugatti Veyron | Toy Chica |
| Alpine A110 | Mangle |

Les huit identifiants, cours, versions de cotation et circulations existants sont conservés. Les comptes, exemplaires, offres, réservations, transactions, ordres et notifications sont conservés. Aucune nouvelle dotation n'est versée aux comptes existants. Les noms internes `Brand` et `Year` du stockage historique restent des détails de compatibilité ; l'année n'est plus utilisée ni exposée par l'application ou les formulaires administrateurs.

Les 19 nouvelles références reçoivent des identifiants nouveaux, conservés après redémarrage. Faute de tarifs fournis, leurs prix initiaux sont : Commune 1 750 CRD, Rare 2 800, Épique 4 600, Légendaire 8 500, Secret 12 500. Leur circulation initiale est 100 ; la migration n'attribue pas automatiquement de nouveaux exemplaires aux joueurs. Les prix peuvent être corrigés par l'administration. Les cours évoluent ensuite selon le moteur existant.

## Images

26 images fournies ont été téléchargées et vérifiées comme images, puis hébergées sur G3 sous `/images/cards/` pour éviter la dépendance aux jetons et pages externes. Le lien DeviantArt de Shadow Freddy a été résolu via son image publique ; les liens Reddit ont été convertis en URL directe. Les fichiers ne sont pas retouchés.

**À compléter : Lolbit.** Le lien fourni renvoie HTTP 403, y compris sans le suffixe de révision. La référence est intégrée mais conserve ce lien ; fournir un fichier accessible ou une autre URL permettra de corriger cette seule image depuis l'administration. Aucune image d'un autre personnage n'a été substituée.

## Validation et exploitation

Sources reproductibles : `dotnet publish serveur-fnaf/src/CartesAutomobiles.Api.csproj -c Release -o serveur-fnaf/publish`. Le dossier `serveur-fnaf` contient alors `src`, `publish`, `verify_candidate.py` et `deploy.sh`, soit l'arborescence attendue par le déploiement. Ce dernier s'exécute sur OVH avec les droits d'exploitation déjà configurés ; aucune configuration secrète n'est versionnée.

`verify_candidate.py` démarre une copie isolée des données réelles sur le port local 16133. Il vérifie les identifiants et données financières conservés, possessions et offres, absence d'année, filtres, cinq raretés, 26 images, redémarrage sans doublons, inscription/portefeuille et création administrateur pour les cinq raretés. Aucun compte de test n'est créé en production.

`deploy.sh` cible exclusivement `cartes-api@g3.service`, sauvegarde les données avant bascule et restaure données/binaire en cas d'échec. Ne pas l'utiliser pour les autres groupes. Les sauvegardes contenant des données privées restent sur OVH, avec accès root uniquement.

L'application MAUI utilise `Nom` associé à `name`, retire l'année des formulaires et requêtes administrateurs, affiche les cinq raretés et compteurs, et conserve un lecteur de secours pour les anciens JSON `brand`. La page XAML dupliquée a été retirée. Le paramètre de cotation `limite` a été corrigé en `limit`, conformément à l'API.

Vérifications du 8 décembre : 31 assertions client réussies ; compilation Windows et Android sans erreur (avertissements existants ; Android Debug sans AOT). Cela ne remplace pas un essai visuel sur un téléphone.

Travail réalisé avec assistance : cette évolution ne démontre pas à elle seule la maîtrise individuelle des élèves et ne vaut pas réévaluation à 100 % du cahier des charges.
