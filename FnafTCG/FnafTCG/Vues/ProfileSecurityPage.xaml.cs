namespace FnafTCG.Vues;

public partial class ProfileSecurityPage : ContentPage
{
    public ProfileSecurityPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            string? nomCompte = await SecureStorage.GetAsync("NomCompteConnecte");
            if (string.IsNullOrWhiteSpace(nomCompte))
                nomCompte = "Compte connecté";

            AccountNameLabel.Text = nomCompte;
            AccountInitialsLabel.Text = ObtenirInitiales(nomCompte);
        }
        catch
        {
            AccountNameLabel.Text = "Compte connecté";
            AccountInitialsLabel.Text = "?";
        }
    }

    private static string ObtenirInitiales(string nom)
    {
        string valeur = nom.Trim();
        if (string.IsNullOrEmpty(valeur))
            return "?";

        // Pour un identifiant de type email, utiliser la partie avant @.
        int arobase = valeur.IndexOf('@');
        if (arobase > 0)
            valeur = valeur[..arobase];

        string[] morceaux = valeur.Split(new[] { '.', '_', '-', ' ' },
            StringSplitOptions.RemoveEmptyEntries);

        if (morceaux.Length >= 2)
            return string.Concat(char.ToUpperInvariant(morceaux[0][0]),
                                 char.ToUpperInvariant(morceaux[1][0]));

        return valeur.Length >= 2
            ? valeur[..2].ToUpperInvariant()
            : valeur.ToUpperInvariant();
    }

    private async void OnCreateOrderClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CreateConditionalOrderPage));
    }
}
