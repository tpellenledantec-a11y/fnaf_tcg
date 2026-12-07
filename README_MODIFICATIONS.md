# FazMarket Central – intégration des écrans

Cette version reprend le projet MAUI fourni et conserve les modèles, les vues-modèles et le `ServiceApi` existants.

## Navigation principale

La barre Shell contient quatre onglets : **Marché**, **Collection**, **Alertes** et **Terminales**.

## Écrans regroupés

- `CatalogueVisiteurPage` : catalogue visiteur + recherche + filtres de rareté, tri par prix et tri par nom.
- `CardDetailPage` : fiche animatronique + historique des cotations en temps réel (ancien écran `QuotePage`, réutilisant `QuotesVueModele` et `QuoteChartDrawable`).
- `OfferReservationPage` : réservation + récapitulatif/confirmation d'achat.
- `CartesPage` : portefeuille + synthèse de performance.

## Écrans ajoutés

- `CreateSaleOfferPage`
- `ManageSaleOfferPage`
- `CreateConditionalOrderPage`
- `AutomaticOrdersPage`
- `GiftCardPage`
- `ActivityCenterPage`
- `ProfileSecurityPage`
- `NetworkRealtimeStatesPage`

Les pages secondaires conservent la barre d'onglets Shell visible et sont accessibles depuis les écrans de leur section.

## Design

Palette sombre FazMarket : noir profond, surfaces charbon, orange doré pour les actions principales et vert pour les états positifs. L'icône et l'écran de démarrage ont également été adaptés à cette identité visuelle.

## Limites fonctionnelles connues

Le `ServiceApi` fourni expose l'authentification, le catalogue, le portefeuille, les cotations et les opérations d'offres existantes. Il ne contient pas de routes pour les réservations/achats, les ordres conditionnels, les cadeaux, les notifications, les réglages de sécurité ou la supervision réseau. Les écrans correspondants sont donc des interfaces préparées ; ils indiquent explicitement qu'aucune transaction n'est exécutée tant que ces routes ne sont pas définies. Les données d'exemple dans les aperçus ne représentent pas des données serveur.

La compilation MAUI doit être lancée dans Visual Studio avec le SDK .NET MAUI du projet ; elle n'a pas pu être exécutée dans l'environnement de modification.
