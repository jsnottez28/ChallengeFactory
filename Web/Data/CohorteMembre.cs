using Domain.Entities;

namespace Web.Data;

public class CohorteMembre
{
    public int Id { get; set; }

    public int CohorteId { get; set; }
    public Cohorte Cohorte { get; set; } = null!;

    public string UtilisateurId { get; set; } = string.Empty;
    public ApplicationUser Utilisateur { get; set; } = null!;

    public DateTime DateAjout { get; set; } = DateTime.UtcNow;
    public MethodeAjoutMembre MethodeAjout { get; set; }

    // Retrait "doux" : la ligne n'est jamais supprimee (reste liee aux cartes
    // supplementaires/personnalisations deja attribuees, pour tracabilite), seul
    // DateRetrait != null marque le membre comme non-actif. N'affecte que cette
    // Cohorte - le compte ApplicationUser lui-meme n'est jamais touche (cf. CLAUDE.md,
    // le retrait d'une Cohorte ne doit pas se confondre avec une suspension de compte).
    public DateTime? DateRetrait { get; set; }
    public string? CommentaireRetrait { get; set; }
    public string? RetireParId { get; set; }
    public ApplicationUser? RetirePar { get; set; }
}
