namespace Application.Common.Interfaces;

// Un item du questionnaire (affirmation a evaluer sur une echelle de 0 a 4) - toujours un
// des 50 items reels du test (cf. DriversService), jamais de texte invente. La categorie a
// laquelle appartient l'item reste cote serveur, jamais exposee au client (meme principe que
// Schein/BigFive/RIASEC).
public sealed class DriversQuestionInfo
{
    public int NumeroQuestion { get; set; } // 1 a 50
    public string Texte { get; set; } = string.Empty;
}

public sealed class DriversCategorieInfo
{
    public string Code { get; set; } = string.Empty; // "VITE", "EFFORT", "FORT", "PARFAIT", "PLAISIR"
    public string Nom { get; set; } = string.Empty; // "Fais vite"
    public int Score { get; set; } // 0 a 40 (10 items x 0-4 points)
    public int ScoreMin { get; set; } // 0
    public int ScoreMax { get; set; } // 40 (10 items x 4 points maximum)
    // Position du score dans l'intervalle [ScoreMin, ScoreMax], en pourcentage (0-100).
    public int PourcentagePosition { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool EstDominante { get; set; } // true si Score == le score le plus eleve des 5 categories (egalites possibles)
}

public sealed class DriversResultatInfo
{
    // Les 5 categories, triees par score decroissant (egalites departagees par l'ordre VITE,
    // EFFORT, FORT, PARFAIT, PLAISIR - l'ordre de la grille source).
    public List<DriversCategorieInfo> Categories { get; set; } = [];
    // Resume interpretatif construit a partir de la ou des categorie(s) dominante(s) -
    // jamais un texte invariant, toujours derive du resultat reel (cf.
    // DriversService.ConstruireResume).
    public string Resume { get; set; } = string.Empty;
    public DateTime CompleteLe { get; set; }
}

// Test des Drivers (Kahler, T. &amp; Capers, H. (1974), "The Miniscript", Transactional
// Analysis Journal - instrument popularise en francais par la grille transmise par
// Jean-Sebastien Nottez) : 50 affirmations sur une echelle de 0 a 4 ("pas du tout" a "tout a
// fait"), jamais une question a bonne/mauvaise reponse (test de personnalite, pas une
// validation de competence, hors du champ du principe Manifeste sur le QCM). Chaque
// categorie est notee sur 10 affirmations (0 a 40 points), pas de points bonus ni de choix
// prioritaires (contrairement a Schein).
//
// Le score est toujours recalcule cote serveur a partir des reponses brutes, jamais fait
// confiance a un score calcule cote client.
public interface IDriversService
{
    // Contenu statique (50 items) - pas d'acces base de donnees.
    List<DriversQuestionInfo> GetQuestions();

    // Calcule le resultat a partir des reponses brutes, sans aucun acces base de donnees ni
    // envoi d'email - utilise en interne par RepondreAsync (utilisateur connecte : persiste
    // et envoie un email) et directement par le parcours anonyme (resultat affiche a la
    // volee, jamais enregistre tant qu'aucun compte n'existe).
    (bool Success, string? ErrorMessage, DriversResultatInfo? Resultat) Calculer(Dictionary<int, int> reponses);

    // Dernier resultat en date pour cet utilisateur, ou null s'il n'a jamais passe le test.
    Task<DriversResultatInfo?> GetDernierResultatAsync(string utilisateurId);

    // reponses : cle = NumeroQuestion (1 a 50), valeur = note brute (0 a 4, "pas du tout" a
    // "tout a fait"). Doit couvrir l'integralite des 50 items. Enregistre le resultat, le
    // lie a l'utilisateur et lui envoie un email avec son profil.
    Task<(bool Success, string? ErrorMessage, DriversResultatInfo? Resultat)> RepondreAsync(
        string utilisateurId, Dictionary<int, int> reponses);
}
