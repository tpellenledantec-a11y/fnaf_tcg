namespace FnafTCG.Vues;

public partial class CreateConditionalOrderPage : ContentPage
{
    public CreateConditionalOrderPage()
    {
        InitializeComponent();
    }

    private async void OnCreateOrderClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateConditionalOrderPage));
    }
    private async void OnActivateOrderClicked(object sender, EventArgs e)
    {
        await DisplayAlert("Ordre non activé", "L’interface est prête, mais le projet fourni ne contient pas encore d’API pour enregistrer les ordres conditionnels.", "OK");
    }

}
