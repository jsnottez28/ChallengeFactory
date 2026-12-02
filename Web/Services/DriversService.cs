using Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Web.Data;

namespace Web.Services;

public sealed class DriversService(ApplicationDbContext dbContext, IEmailService emailService) : IDriversService
{
    // 50 items, dans l'ordre et le libelle du questionnaire transmis par Jean-Sebastien
    // Nottez (quelques coquilles evidentes de l'original corrigees sans changer le sens :
    // "la peu d'exploser" -> "la peur d'exploser" (item 17), "cde" -> "ce" (item 20),
    // "a tout pris" -> "a tout prix" (item 24), "J'ai jouer" -> "J'ai joue" (item 45).
    // L'item n est affecte a la categorie OrdreCategories[(n-1) % 5], soit les items
    // 1,6,11,16,21,26,31,36,41,46 pour la 1re categorie (VITE), 2,7,12,...,47 pour la 2e
    // (EFFORT), etc. - conforme a la grille de decodage du questionnaire source.
    private static readonly string[] Items =
    [
        "J'ai toujours l'impression de me battre contre la montre",
        "Je pense que l'effort est plus important que le résultat",
        "Je dois me débrouiller seul(e) dans la vie",
        "Pour commencer une tâche, il me faut \"toutes\" les informations",
        "Il est important pour moi que les autres soient bien disposés à mon égard",
        "Le stress me dope",
        "J'ai souvent peur de ne pas être à la hauteur",
        "Je suis très exigeant(e) envers moi-même et envers les autres",
        "Pour être satisfait(e) de moi, je dois exceller",
        "Pour être aimé(e) je rends service plus que la moyenne",
        "Je ne peux pas déléguer car les autres sont trop lents",
        "Je dois dépenser beaucoup d'énergie pour faire les choses",
        "Je ne suis pas proche de mes émotions et de leur expression",
        "Pour être efficace, ma tâche doit être parfaite",
        "Je suis disponible pour mon patron, même chez moi",
        "Je parle vite",
        "J'ai un sentiment d'oppression et la peur d'exploser si je me laissais aller",
        "J'aime accomplir des tâches nobles",
        "Les faits, les chiffres, la logique, voilà les vraies valeurs",
        "Il faut dire aux gens ce qu'ils ont envie d'entendre",
        "J'ai envie d'interrompre les gens pour finir leurs phrases à leur place",
        "J'ai le sentiment d'être responsable de ce qui arrive aux autres",
        "L'échange intellectuel est le domaine où je suis le plus à l'aise",
        "L'exactitude à tout prix, voilà le prix de mon image",
        "J'aime savoir qu'un collègue a besoin de moi",
        "Je dis souvent \"pressons… oui… oui… et alors ?\"",
        "On dit de moi que je me plains souvent",
        "J'aime ce qui fait appel à la logique",
        "Je dois donner à penser à mon client que je sais tout",
        "Il faut savoir se mettre en quatre",
        "J'ai coutume de faire les cents pas lorsque j'attends",
        "Les gens viennent à moi sans que je leur demande : on me trouve gentil(le)",
        "J'ai du mal à faire confiance et à m'abandonner",
        "Je dois tout faire pour ne pas être critiqué(e)",
        "J'aime aider les autres",
        "Je tapote souvent avec mes doigts ou avec mes pieds",
        "Je crée des situations confuses où je suis stupide et impuissant(e)",
        "Le jugement des autres sur mes actes m'importe beaucoup",
        "Je suis convaincu(e) que je suis le ou la meilleur(e)",
        "Je ne sais pas dire \"non\"",
        "Je vais trop vite, ce qui me fait faire des fautes d'inattention",
        "Que d'efforts pour répondre à toutes ces questions",
        "Je ne me sens pas en sécurité si je ne m'implique pas émotionnellement",
        "Tant qu'une tâche n'est pas réalisée comme je le souhaite, je recommence",
        "J'ai joué le rôle de confident",
        "Je ne peux rester inactif, quitte à faire plusieurs choses en même temps",
        "Mes parents me disaient souvent : \"avec un peu plus d'efforts…\"",
        "En groupe j'aime qu'on respecte le timing et l'objectif : pas de digression",
        "Mes collaborateurs doivent faire exactement ce que je leur dis",
        "En répondant à ces questions, je me demande si ces réponses correspondent bien à ce qu'on attend de moi",
    ];

    private static readonly string[] OrdreCategories = ["VITE", "EFFORT", "FORT", "PARFAIT", "PLAISIR"];

    // Noms et descriptions vulgarises a partir de la litterature publiee en Analyse
    // Transactionnelle (Kahler &amp; Capers, 1974, "The Miniscript") - theorie publique, pas
    // un contenu proprietaire (contrairement au questionnaire precis des 50 affirmations,
    // transmis par Jean-Sebastien Nottez).
    private static readonly Dictionary<string, (string Nom, string Description)> Categories = new()
    {
        ["VITE"] = ("Fais vite",
            "Vous vivez avec un sentiment d'urgence permanent : vous parlez vite, vous êtes impatient(e), vous avez du mal à rester inactif. Ce driver pousse à l'efficacité dans l'instant, mais peut faire perdre en qualité ou en attention ce qui est gagné en vitesse."),
        ["EFFORT"] = ("Fais un effort",
            "Vous valorisez l'effort fourni autant, voire plus, que le résultat obtenu. Ce driver nourrit la persévérance et l'engagement, mais peut aussi empêcher d'aboutir pleinement ou de se satisfaire d'un travail terminé."),
        ["FORT"] = ("Sois fort",
            "Vous maîtrisez vos émotions et évitez de montrer vos difficultés. Ce driver donne une grande capacité à tenir dans l'adversité et à rester autonome, mais peut rendre difficile de demander de l'aide ou d'exprimer ce que vous ressentez."),
        ["PARFAIT"] = ("Sois parfait",
            "Vous êtes exigeant(e) envers vous-même et envers les autres, attentif(ve) aux détails. Ce driver pousse vers la rigueur et la qualité, mais peut aussi générer un sentiment de ne jamais être totalement satisfait(e) du résultat."),
        ["PLAISIR"] = ("Fais plaisir",
            "Vous êtes attentif(ve) aux besoins des autres et cherchez leur approbation. Ce driver facilite la coopération et la relation, mais peut rendre difficile de dire non ou de défendre ses propres priorités."),
    };

    private const int ScoreMinCategorie = 0; // 10 items x 0 point minimum
    private const int ScoreMaxCategorie = 40; // 10 items x 4 points maximum

    public List<DriversQuestionInfo> GetQuestions() =>
        Items.Select((texte, i) => new DriversQuestionInfo { NumeroQuestion = i + 1, Texte = texte }).ToList();

    public (bool Success, string? ErrorMessage, DriversResultatInfo? Resultat) Calculer(Dictionary<int, int> reponses)
    {
        for (var numero = 1; numero <= Items.Length; numero++)
        {
            if (!reponses.TryGetValue(numero, out var note) || note is < 0 or > 4)
            {
                return (false, "Merci de répondre à toutes les affirmations du test.", null);
            }
        }

        var scoresCategories = OrdreCategories.ToDictionary(code => code, _ => 0);
        for (var i = 0; i < Items.Length; i++)
        {
            var code = OrdreCategories[i % OrdreCategories.Length];
            scoresCategories[code] += reponses[i + 1];
        }

        // Entite transitoire, jamais ajoutee au DbContext : reutilise VersInfo (pure, ne lit
        // jamais UtilisateurId) pour eviter de dupliquer la transformation vers
        // DriversResultatInfo entre le parcours connecte (RepondreAsync) et anonyme.
        var resultat = new DriversResultat
        {
            ScoreFaisVite = scoresCategories["VITE"],
            ScoreFaisUnEffort = scoresCategories["EFFORT"],
            ScoreSoisFort = scoresCategories["FORT"],
            ScoreSoisParfait = scoresCategories["PARFAIT"],
            ScoreFaisPlaisir = scoresCategories["PLAISIR"],
            CompleteLe = DateTime.UtcNow,
        };

        return (true, null, VersInfo(resultat));
    }

    public async Task<(bool Success, string? ErrorMessage, DriversResultatInfo? Resultat)> RepondreAsync(
        string utilisateurId, Dictionary<int, int> reponses)
    {
        var utilisateur = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == utilisateurId);
        if (utilisateur is null)
        {
            return (false, "Utilisateur introuvable.", null);
        }

        var (success, errorMessage, resultatCalcule) = Calculer(reponses);
        if (!success || resultatCalcule is null)
        {
            return (false, errorMessage, null);
        }

        var scoresParCode = resultatCalcule.Categories.ToDictionary(c => c.Code, c => c.Score);

        var resultat = new DriversResultat
        {
            UtilisateurId = utilisateurId,
            ScoreFaisVite = scoresParCode["VITE"],
            ScoreFaisUnEffort = scoresParCode["EFFORT"],
            ScoreSoisFort = scoresParCode["FORT"],
            ScoreSoisParfait = scoresParCode["PARFAIT"],
            ScoreFaisPlaisir = scoresParCode["PLAISIR"],
            CompleteLe = DateTime.UtcNow,
        };
        dbContext.DriversResultats.Add(resultat);
        await dbContext.SaveChangesAsync();

        var info = VersInfo(resultat);

        if (!string.IsNullOrWhiteSpace(utilisateur.Email))
        {
            var (sujet, corps) = ChallengeEmailTemplates.ResultatDrivers(info);
            await emailService.EnvoyerAsync(utilisateur.Email, sujet, corps);
        }

        return (true, null, info);
    }

    public async Task<DriversResultatInfo?> GetDernierResultatAsync(string utilisateurId)
    {
        var resultat = await dbContext.DriversResultats
            .Where(r => r.UtilisateurId == utilisateurId)
            .OrderByDescending(r => r.CompleteLe)
            .FirstOrDefaultAsync();

        return resultat is null ? null : VersInfo(resultat);
    }

    // Construit le resume a partir de la ou des categorie(s) dominante(s) reelles (egalites
    // possibles, cf. EstDominante) - jamais un texte invariant.
    private static string ConstruireResume(List<DriversCategorieInfo> categoriesTriees)
    {
        var dominantes = categoriesTriees.Where(c => c.EstDominante).ToList();
        if (dominantes.Count == 1)
        {
            return $"Votre score le plus élevé est « {dominantes[0].Nom} » ({dominantes[0].Score} points) : " +
                "c'est le driver qui semble le plus vous guider aujourd'hui. Un driver n'est pas figé : en prendre " +
                "conscience permet d'en faire un choix plutôt qu'un réflexe.";
        }

        var noms = string.Join(", ", dominantes.Select(c => $"« {c.Nom} »"));
        return $"Plusieurs drivers ressortent à égalité en tête de votre profil ({noms}, {dominantes[0].Score} points chacun) : " +
            "ce sont eux qui semblent le plus vous guider aujourd'hui. Un driver n'est pas figé : en prendre " +
            "conscience permet d'en faire un choix plutôt qu'un réflexe.";
    }

    private static DriversResultatInfo VersInfo(DriversResultat resultat)
    {
        var scores = new Dictionary<string, int>
        {
            ["VITE"] = resultat.ScoreFaisVite,
            ["EFFORT"] = resultat.ScoreFaisUnEffort,
            ["FORT"] = resultat.ScoreSoisFort,
            ["PARFAIT"] = resultat.ScoreSoisParfait,
            ["PLAISIR"] = resultat.ScoreFaisPlaisir,
        };
        var scoreMax = scores.Values.Max();

        var categoriesTriees = OrdreCategories
            .Select(code => (code, score: scores[code]))
            .OrderByDescending(x => x.score)
            .Select(x => new DriversCategorieInfo
            {
                Code = x.code,
                Nom = Categories[x.code].Nom,
                Score = x.score,
                ScoreMin = ScoreMinCategorie,
                ScoreMax = ScoreMaxCategorie,
                PourcentagePosition = (int)Math.Round((double)(x.score - ScoreMinCategorie) / (ScoreMaxCategorie - ScoreMinCategorie) * 100),
                Description = Categories[x.code].Description,
                EstDominante = x.score == scoreMax,
            })
            .ToList();

        return new DriversResultatInfo
        {
            Categories = categoriesTriees,
            Resume = ConstruireResume(categoriesTriees),
            CompleteLe = resultat.CompleteLe,
        };
    }
}
