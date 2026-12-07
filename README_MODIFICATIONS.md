# FazMarket Central – version orientée cartes API

Cette version reprend l’archive MAUI et les écrans déjà intégrés, en supprimant les cartes/animatroniques fictifs des interfaces. Les données de cartes affichées proviennent du modèle `Carte` et des méthodes existantes de `ServiceApi`.

## Navigation

La barre Shell conserve quatre onglets : **Marché**, **Collection**, **Alertes** et **Terminales**.

## Écrans utilisant les cartes de l’API

- `CatalogueVisiteurPage` : charge `GET cards`, recherche, filtres de rareté, tri par prix et nom ; les fiches ouvrent `CardDetailPage`.
- `CardDetailPage` : affiche la carte sélectionnée et son historique via `GET cards/{id}/quotes`.
- `CartesPage` : charge automatiquement le portefeuille à la première ouverture via `GET portfolio`, sans bouton manuel. La synthèse et les cartes possédées sont conservées ; le graphique de portefeuille est absent.
- `CreateSaleOfferPage` : liste les exemplaires possédés depuis `GET portfolio` et crée une offre via `POST offers`.
- `ManageSaleOfferPage` : recherche les offres de chaque exemplaire possédé, puis utilise les routes existantes de modification et suppression.
- `CreateConditionalOrderPage` et `OfferReservationPage` : permettent de sélectionner une carte du catalogue API, mais les actions restent non exécutables car les routes correspondantes ne sont pas présentes.
- `GiftCardPage` : sélectionne une carte possédée réelle ; le transfert reste indisponible faute de route API.

## Écrans sans données API correspondantes

`AutomaticOrdersPage` et `ActivityCenterPage` n’affichent plus de transactions ni d’ordres fictifs : le `ServiceApi` fourni ne contient pas de routes pour les consulter. Les pages profil et réseau restent des écrans de paramètres/diagnostic locaux.

## Limites

Les routes présentes dans le projet couvrent l’authentification, le catalogue, le portefeuille, les cotations et les offres liées aux exemplaires possédés. Il n’existe pas de route pour la réservation/achat, les ordres conditionnels/automatiques, les cadeaux ou l’historique d’activité. Ces fonctions ne sont donc pas simulées.

Les fichiers XAML ont été analysés syntaxiquement et les gestionnaires d’événements XAML vérifiés. La compilation MAUI n’a pas pu être lancée dans cet environnement faute de SDK .NET MAUI.
