using Microsoft.Maui.Networking;
namespace FnafTCG.Vues;

public partial class NetworkRealtimeStatesPage : ContentPage
{
    public NetworkRealtimeStatesPage()
    {
        InitializeComponent();
    }

    private async void OnCreateOrderClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateConditionalOrderPage));
    }
    private async void OnOpenProfileClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(ProfileSecurityPage));
    }

    private async void OnTestConnectionClicked(object sender, EventArgs e)
    {
        var access = Connectivity.Current.NetworkAccess;
        string message = access == NetworkAccess.Internet
            ? "L’appareil dispose d’un accès Internet. L’API FazMarket n’a pas été testée."
            : "Aucun accès Internet n’est actuellement détecté sur l’appareil.";
        await DisplayAlert("Test de connectivité", message, "OK");
    }

}
