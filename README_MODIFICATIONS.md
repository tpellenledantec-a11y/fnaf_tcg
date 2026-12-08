# FazMarket Central – corrections de structure

## Catalogue

- Suppression de l'ancienne page `CatalogueMarchePage` et de son code-behind, qui n'était référencée nulle part dans la navigation.
- La page de marché conservée est `CatalogueVisiteurPage`, déjà déclarée dans `AppShell.xaml`.
- La collection reste portée par `CartesPage`.

## Cadeaux, réservations et ordres

Les pages de l'archive précédente ne contiennent pas les contrats HTTP des routes serveur (méthodes, chemins, corps JSON et réponses). `ServiceApi` ne déclare actuellement que les routes `auth/login`, `portfolio`, `cards`, `cards/{id}/offers`, `cards/{id}/quotes`, `offers` et `offers/{id}`. Les noms et formats des routes cadeaux/réservations/ordres ne sont donc pas déductibles du client fourni.

Pour raccorder ces opérations sans inventer d'URL ou de payload, il faut intégrer le contrat OpenAPI/Swagger du serveur ou les signatures des routes correspondantes. Aucun achat, transfert ou ordre n'est simulé.

## Vérification

- Recherche des références à `CatalogueMarchePage` après suppression : aucune référence restante.
- Compilation MAUI non exécutée : le SDK `dotnet` n'est pas installé dans l'environnement de travail.
