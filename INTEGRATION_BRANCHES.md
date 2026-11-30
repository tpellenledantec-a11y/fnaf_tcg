# Intégration des branches — 30 novembre 2026

## Historique conservé

La fusion part de `main` au commit `ca3202fbcc84d4fbf9ccda25b7b3b0def1910c1a`.
Ce point est conservé dans `codex/sauvegarde-main-20261130`.

- `hic` (`3c2096e`) et `LA-PAIN` (`c4b7f9a`) étaient déjà des ancêtres de main.
- `Tim's-part` (`a000871`) est intégré par un commit de fusion : cotations, graphique et tests.
- `Titouan_la_Bichette` (`67913a3`) est intégré par un commit de fusion : catalogue et collection.
- Les branches originales ne sont pas supprimées et leur historique n'est pas réécrit.

## Résolution des conflits

Le client HTTP générique et les cotations de Tim sont conservés ; le catalogue de Titouan utilise ce même client.
Le modèle du catalogue reconnaît `items` et l'ancien champ `cards`.
Les bindings des images et cours ont été raccordés aux propriétés publiques du modèle.

La page de gestion des offres conserve les commandes de création, modification, suppression et l'accès au graphique.
Le catalogue visiteur reste dans sa page dédiée. La variante visuelle `CatalogueMarchéPage.xaml` est conservée avec une classe distincte pour éviter deux définitions XAML de `CartesPage`.

Les différences de fichiers générés (`bin`, `obj`, paramètres personnels Visual Studio) ne sont pas fusionnées : les versions déjà présentes sur main sont conservées. Les nouvelles sorties sont ignorées par Git. Les binaires versionnés préexistants ne constituent donc pas une livraison reconstruite ; compiler les sources.

## Vérifications

- Compilation Windows de la version intégrée : réussie, zéro erreur ; 24 avertissements MVVMTK0045 liés aux propriétés observables et à WinRT/AOT restent à traiter séparément.
- Compilation Android : réussie, zéro erreur et zéro avertissement dans le résultat de la commande finale.
- Programme de tests : **27 assertions réussies**, couvrant cotations et raccordement du catalogue.
- Aucune transaction réelle ni connexion avec un compte étudiant n'a été effectuée pour cette fusion.
- Les parcours utilisateur sur appareil et les fonctionnalités manquantes du cahier des charges restent à recetter.

Commandes depuis la racine :

```powershell
dotnet run --project tests/FnafTCG.Quotes.Tests
dotnet build FnafTCG/FnafTCG/FnafTCG.csproj -f net10.0-windows10.0.19041.0 -p:TargetFrameworks=net10.0-windows10.0.19041.0
dotnet build FnafTCG/FnafTCG/FnafTCG.csproj -f net10.0-android -p:TargetFrameworks=net10.0-android
```
