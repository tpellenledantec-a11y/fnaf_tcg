using FnafTCG.Vues;

namespace FnafTCG;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(OfferReservationPage), typeof(OfferReservationPage));
        Routing.RegisterRoute(nameof(CreateSaleOfferPage), typeof(CreateSaleOfferPage));
        Routing.RegisterRoute(nameof(ManageSaleOfferPage), typeof(ManageSaleOfferPage));
        Routing.RegisterRoute(nameof(CreateConditionalOrderPage), typeof(CreateConditionalOrderPage));
        Routing.RegisterRoute(nameof(AutomaticOrdersPage), typeof(AutomaticOrdersPage));
        Routing.RegisterRoute(nameof(GiftCardPage), typeof(GiftCardPage));
        Routing.RegisterRoute(nameof(ProfileSecurityPage), typeof(ProfileSecurityPage));
    }
}
