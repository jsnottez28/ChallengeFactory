using Application.Common.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Web.Data;

namespace Web.Pages.Dashboard;

// Test des Drivers (Analyse Transactionnelle) - accessible a tout le monde, y compris sans
// compte, via un lien fixe (meme principe que TestDisc/TestRiasec/TestBigFive/TestSchein/
// TestKilmann), pas rattache a une Cohorte/etape particuliere - cf. IDriversService. Un
// visiteur anonyme voit son resultat calcule a la volee (IDriversService.Calculer) mais
// jamais enregistre ni envoye par email ; un utilisateur connecte beneficie du parcours
// complet (persistance + email), via IDriversService.RepondreAsync.
//
// Flux a une seule etape (contrairement a Schein) : 50 affirmations sur une echelle de 0 a
// 4, pas de 2e etape de choix prioritaires.
//
// Les reponses sont lues directement depuis Request.Form (prefixe "dr_") plutot que via
// [BindProperty] sur un Dictionary<int,int> - meme principe que TestSchein.cshtml.cs : le
// binder de dictionnaire d'ASP.NET Core s'est avere instable ailleurs sur la plateforme.
public class TestDriversModel(IDriversService driversService, UserManager<ApplicationUser> userManager) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public bool Repasser { get; set; }

    public List<DriversQuestionInfo> Questions { get; private set; } = [];

    public DriversResultatInfo? DernierResultat { get; private set; }

    public string? StatusMessage { get; private set; }

    public bool DernierEnvoiReussi { get; private set; }

    public bool EstConnecte { get; private set; }

    private bool echecSoumission;

    public bool AfficherQuestionnaire => DernierResultat is null || Repasser || echecSoumission;

    public async Task OnGetAsync()
    {
        Questions = driversService.GetQuestions();
        EstConnecte = User.Identity?.IsAuthenticated == true;

        if (EstConnecte)
        {
            var utilisateurId = userManager.GetUserId(User)!;
            DernierResultat = await driversService.GetDernierResultatAsync(utilisateurId);
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Repasser est lue depuis la query string (SupportsGet=true) MEME sur ce POST - meme
        // raison que TestSchein.cshtml.cs (le <form> soumet vers l'URL courante, qui peut
        // porter "?Repasser=true" si l'utilisateur est arrive via le bouton "Repasser le
        // test") - on la neutralise ici, au point de finalisation.
        Repasser = false;

        Questions = driversService.GetQuestions();
        EstConnecte = User.Identity?.IsAuthenticated == true;
        var reponses = LireReponses();

        if (reponses.Count != Questions.Count)
        {
            StatusMessage = "Merci de répondre à toutes les affirmations avant de continuer.";
            DernierEnvoiReussi = false;
            echecSoumission = true;
            return Page();
        }

        if (EstConnecte)
        {
            var utilisateurId = userManager.GetUserId(User)!;
            var (success, errorMessage, resultat) = await driversService.RepondreAsync(utilisateurId, reponses);

            DernierEnvoiReussi = success;
            echecSoumission = !success;
            StatusMessage = success ? "Merci, votre test est terminé. Votre profil est ci-dessous et vous a été envoyé par email." : errorMessage;
            DernierResultat = success ? resultat : await driversService.GetDernierResultatAsync(utilisateurId);
        }
        else
        {
            var (success, errorMessage, resultat) = driversService.Calculer(reponses);

            DernierEnvoiReussi = success;
            echecSoumission = !success;
            StatusMessage = success ? "Voici votre profil. Créez un compte pour le conserver dans votre historique." : errorMessage;
            DernierResultat = success ? resultat : null;
        }

        return Page();
    }

    private Dictionary<int, int> LireReponses()
    {
        var reponses = new Dictionary<int, int>();
        foreach (var question in driversService.GetQuestions())
        {
            var valeur = Request.Form["dr_" + question.NumeroQuestion];
            if (valeur.Count > 0 && int.TryParse(valeur[0], out var note))
            {
                reponses[question.NumeroQuestion] = note;
            }
        }
        return reponses;
    }
}
