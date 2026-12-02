namespace Web.Data;

// Resultat d'un test des Drivers (Analyse Transactionnelle, Eric Berne - cf. DriversService
// pour le detail de l'instrument, fourni par Jean-Sebastien Nottez sous forme de PDF).
//
// 50 items notes de 0 a 4 chacun, repartis en 5 categories de 10 items (une categorie sur 0
// a 40 points) - pas de points bonus, pas de choix prioritaires, contrairement a Schein :
// simple somme par categorie.
//
// Une ligne par passage : les retests sont autorises, GetDernierResultatAsync renvoie le
// plus recent.
public class DriversResultat
{
    public int Id { get; set; }

    public string UtilisateurId { get; set; } = string.Empty;
    public ApplicationUser Utilisateur { get; set; } = null!;

    public int ScoreFaisVite { get; set; }
    public int ScoreFaisUnEffort { get; set; }
    public int ScoreSoisFort { get; set; }
    public int ScoreSoisParfait { get; set; }
    public int ScoreFaisPlaisir { get; set; }

    public DateTime CompleteLe { get; set; } = DateTime.UtcNow;
}
