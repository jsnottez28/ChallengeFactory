using Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Web.Data;
using Web.Data.Entities;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, string>(options)
{
    public DbSet<Civilite> Civilites { get; set; }
    public DbSet<Organisation> Organisations { get; set; }
    public DbSet<Rattachement> Rattachements { get; set; }
    public DbSet<Fonction> Fonctions { get; set; }
    public DbSet<Scope> Scopes { get; set; }
    public DbSet<Ressource> Ressources { get; set; }
    public DbSet<TypeAction> TypesAction { get; set; }
    public DbSet<GroupeDroit> GroupesDroit { get; set; }
    public DbSet<Droit> Droits { get; set; }
    public DbSet<RoleDroit> RoleDroits { get; set; }
    public DbSet<RoleGroupeDroit> RoleGroupesDroit { get; set; }
    public DbSet<DocumentLegal> DocumentsLegaux { get; set; }
    public DbSet<AcceptationDocumentLegal> AcceptationsDocumentsLegaux { get; set; }
    public DbSet<Badge> Badges { get; set; }
    public DbSet<CarteCompetence> CartesCompetences { get; set; }
    public DbSet<CarteRessource> CarteRessources { get; set; }
    public DbSet<Article> Articles { get; set; }
    public DbSet<ArticleSource> ArticleSources { get; set; }
    public DbSet<Rapport> Rapports { get; set; }
    public DbSet<CarteAttribution> CarteAttributions { get; set; }
    public DbSet<Challenge> Challenges { get; set; }
    public DbSet<ChallengeEtape> ChallengeEtapes { get; set; }
    public DbSet<ChallengeEtapeCarte> ChallengeEtapeCartes { get; set; }
    public DbSet<Cohorte> Cohortes { get; set; }
    public DbSet<CohorteMembre> CohorteMembres { get; set; }
    public DbSet<CohorteMembreCarteSupplementaire> CohorteMembreCartesSupplementaires { get; set; }
    public DbSet<CohorteMembreEtapePersonnalisation> CohorteMembreEtapePersonnalisations { get; set; }
    public DbSet<CohorteEtapeValidation> CohorteEtapeValidations { get; set; }
    public DbSet<InvitationCompte> InvitationsComptes { get; set; }
    public DbSet<Preuve> Preuves { get; set; }
    public DbSet<PreuveFichier> PreuveFichiers { get; set; }
    public DbSet<PreuveValidationPair> PreuveValidationsPairs { get; set; }
    public DbSet<PreuveValidationGestionnaire> PreuveValidationsGestionnaire { get; set; }
    public DbSet<ForumMessage> ForumMessages { get; set; }
    public DbSet<ForumMessageUtile> ForumMessagesUtiles { get; set; }
    public DbSet<PointsEvenement> PointsEvenements { get; set; }
    public DbSet<BadgeSocialAttribution> BadgeSocialAttributions { get; set; }
    public DbSet<NotificationInApp> NotificationsInApp { get; set; }
    public DbSet<SatisfactionReponse> SatisfactionReponses { get; set; }
    public DbSet<EtapeVisio> EtapesVisio { get; set; }
    public DbSet<Emargement> Emargements { get; set; }
    public DbSet<QuestionnaireMiParcoursReponse> QuestionnairesMiParcoursReponses { get; set; }
    public DbSet<Reclamation> Reclamations { get; set; }
    public DbSet<TestPositionnement> TestsPositionnement { get; set; }
    public DbSet<TestPositionnementReponse> TestsPositionnementReponses { get; set; }
    public DbSet<DiscResultat> DiscResultats { get; set; }
    public DbSet<RiasecResultat> RiasecResultats { get; set; }
    public DbSet<BigFiveResultat> BigFiveResultats { get; set; }
    public DbSet<BigFiveResultatFacette> BigFiveResultatFacettes { get; set; }
    public DbSet<ScheinResultat> ScheinResultats { get; set; }
    public DbSet<DriversResultat> DriversResultats { get; set; }
    public DbSet<KilmannResultat> KilmannResultats { get; set; }
    public DbSet<FacteurEmission> FacteursEmission { get; set; }
    public DbSet<PreBilanCarbone> PreBilansCarbone { get; set; }
    public DbSet<PreBilanLigne> PreBilanLignes { get; set; }
    public DbSet<DossierCarbone> DossiersCarbone { get; set; }
    public DbSet<QuestionnaireCollecte> QuestionnairesCollecte { get; set; }
    public DbSet<DossierCarboneCollaborateur> DossierCarboneCollaborateurs { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Civilite>().HasData(
            new Civilite
            {
                Id = 1,
                Code = "M",
                LibelleCourt = "M.",
                LibelleLong = "Monsieur",
                LibelleArticle = "à Monsieur",
                Ordre = 1,
                EstActif = true
            },
            new Civilite
            {
                Id = 2,
                Code = "MME",
                LibelleCourt = "Mme",
                LibelleLong = "Madame",
                LibelleArticle = "à Madame",
                Ordre = 2,
                EstActif = true
            }
        );

        builder.Entity<Rattachement>()
            .HasOne(r => r.ApplicationUser)
            .WithMany(u => u.Rattachements)
            .HasForeignKey(r => r.ApplicationUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Rattachement>()
            .HasOne(r => r.Organisation)
            .WithMany(o => o.Rattachements)
            .HasForeignKey(r => r.OrganisationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Scope>()
            .HasOne(s => s.ApplicationUser)
            .WithMany() // ou .WithMany(u => u.Scopes) si tu ajoutes la navigation inverse
            .HasForeignKey(s => s.ApplicationUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Scope>()
            .HasOne(s => s.Organisation)
            .WithMany()
            .HasForeignKey(s => s.OrganisationId)
            .OnDelete(DeleteBehavior.Restrict); // évite le cascade delete en chaîne

        ConfigureDroitsEtPermissions(builder);
        ConfigureDocumentsLegaux(builder);
        ConfigureCartesCompetences(builder);
        ConfigureChallenges(builder);
        ConfigurePreuvesPointsEtForum(builder);
        ConfigureNotifications(builder);
        ConfigurePreBilanCarbone(builder);
    }

    private static void ConfigureDroitsEtPermissions(ModelBuilder builder)
    {
        builder.Entity<Droit>()
            .HasIndex(d => new { d.RessourceId, d.TypeActionId })
            .IsUnique();

        builder.Entity<Droit>()
            .HasOne(d => d.Ressource)
            .WithMany(r => r.Droits)
            .HasForeignKey(d => d.RessourceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Droit>()
            .HasOne(d => d.TypeAction)
            .WithMany(t => t.Droits)
            .HasForeignKey(d => d.TypeActionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Droit>()
            .HasOne(d => d.GroupeDroit)
            .WithMany(g => g.Droits)
            .HasForeignKey(d => d.GroupeDroitId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<RoleDroit>()
            .HasKey(rd => new { rd.RoleId, rd.DroitId });

        builder.Entity<RoleDroit>()
            .HasOne(rd => rd.Role)
            .WithMany()
            .HasForeignKey(rd => rd.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RoleDroit>()
            .HasOne(rd => rd.Droit)
            .WithMany()
            .HasForeignKey(rd => rd.DroitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RoleGroupeDroit>()
            .HasKey(rg => new { rg.RoleId, rg.GroupeDroitId });

        builder.Entity<RoleGroupeDroit>()
            .HasOne(rg => rg.Role)
            .WithMany()
            .HasForeignKey(rg => rg.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RoleGroupeDroit>()
            .HasOne(rg => rg.GroupeDroit)
            .WithMany()
            .HasForeignKey(rg => rg.GroupeDroitId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Ressource>().HasData(
            new Ressource { Id = 1, Code = "CONGRES", Libelle = "Congrès" },
            new Ressource { Id = 2, Code = "COMMANDE", Libelle = "Commande" },
            new Ressource { Id = 3, Code = "UTILISATEUR", Libelle = "Utilisateur" },
            new Ressource { Id = 4, Code = "ORGANISATION", Libelle = "Organisation" }
        );

        builder.Entity<TypeAction>().HasData(
            new TypeAction { Id = 1, Code = "CONSULTER", Libelle = "Consulter" },
            new TypeAction { Id = 2, Code = "CREER", Libelle = "Créer" },
            new TypeAction { Id = 3, Code = "MODIFIER", Libelle = "Modifier" },
            new TypeAction { Id = 4, Code = "SUPPRIMER", Libelle = "Supprimer" },
            new TypeAction { Id = 5, Code = "VALIDER", Libelle = "Valider" }
        );

        // Les droits ORGANISATION.* ne sont pas seedes ici via HasData : contrairement a
        // Ressource/TypeAction (seedees dans la meme migration que la creation de leur
        // table, donc garanties vides), la table Droits recoit aussi des ecritures live
        // depuis l'ecran /Administration/Droits. Un HasData a Id fixe entrerait en
        // collision avec l'auto-incrementation IDENTITY des qu'un droit est cree
        // manuellement avant l'application du seed. Voir la migration
        // SeedDroitsOrganisation, qui insere ces droits via SQL idempotent (par Code).
    }

    private static void ConfigureDocumentsLegaux(ModelBuilder builder)
    {
        builder.Entity<DocumentLegal>()
            .HasIndex(d => new { d.Type, d.Version })
            .IsUnique();

        builder.Entity<AcceptationDocumentLegal>()
            .HasOne(a => a.ApplicationUser)
            .WithMany()
            .HasForeignKey(a => a.ApplicationUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AcceptationDocumentLegal>()
            .HasOne(a => a.DocumentLegal)
            .WithMany()
            .HasForeignKey(a => a.DocumentLegalId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureCartesCompetences(ModelBuilder builder)
    {
        builder.Entity<Badge>()
            .HasIndex(b => b.BadgeCode)
            .IsUnique();

        builder.Entity<CarteCompetence>()
            .HasIndex(c => c.Code)
            .IsUnique();

        builder.Entity<CarteCompetence>()
            .HasOne(c => c.Badge)
            .WithMany()
            .HasForeignKey(c => c.BadgeId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<CarteRessource>()
            .HasOne(r => r.CarteCompetence)
            .WithMany(c => c.Ressources)
            .HasForeignKey(r => r.CarteCompetenceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Article>()
            .HasIndex(a => a.Slug)
            .IsUnique();

        builder.Entity<ArticleSource>()
            .HasOne(s => s.Article)
            .WithMany(a => a.Sources)
            .HasForeignKey(s => s.ArticleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Rapport>()
            .HasIndex(r => r.Slug)
            .IsUnique();

        // Pas d'unicite globale sur (CarteCompetenceId, UtilisateurId) seuls : une meme
        // carte peut desormais etre attribuee plusieurs fois au meme utilisateur si elle
        // provient d'origines differentes (Libre, ou plusieurs etapes/cohortes distinctes
        // du moteur de Challenges). L'unicite est scopee par origine : au plus une ligne
        // Libre par (carte, utilisateur), et au plus une ligne par (carte, utilisateur,
        // cohorte, etape) pour une origine Challenge - SQL Server traite les NULL comme
        // egaux dans un index unique, donc (Libre, null, null) reste bien unique par
        // (carte, utilisateur) comme avant cette extension.
        builder.Entity<CarteAttribution>()
            .HasIndex(a => new { a.CarteCompetenceId, a.UtilisateurId, a.OrigineType, a.CohorteId, a.ChallengeEtapeId })
            .IsUnique();

        builder.Entity<CarteAttribution>()
            .HasOne(a => a.Cohorte)
            .WithMany()
            .HasForeignKey(a => a.CohorteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CarteAttribution>()
            .HasOne(a => a.ChallengeEtape)
            .WithMany()
            .HasForeignKey(a => a.ChallengeEtapeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CarteAttribution>()
            .HasOne(a => a.CarteCompetence)
            .WithMany()
            .HasForeignKey(a => a.CarteCompetenceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CarteAttribution>()
            .HasOne(a => a.Utilisateur)
            .WithMany()
            .HasForeignKey(a => a.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict (et non Cascade) : evite le conflit "multiple cascade paths" sur SQL
        // Server puisque CarteAttribution a deja un chemin de cascade vers ApplicationUser
        // via UtilisateurId. Supprimer le compte de l'attributeur ne doit de toute facon
        // pas effacer l'historique d'attribution.
        builder.Entity<CarteAttribution>()
            .HasOne(a => a.AttribuePar)
            .WithMany()
            .HasForeignKey(a => a.AttribueParId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureChallenges(ModelBuilder builder)
    {
        builder.Entity<Challenge>()
            .HasIndex(c => c.Code)
            .IsUnique();

        builder.Entity<ChallengeEtape>()
            .HasIndex(e => new { e.ChallengeId, e.NumeroEtape })
            .IsUnique();

        builder.Entity<ChallengeEtape>()
            .HasOne(e => e.Challenge)
            .WithMany(c => c.Etapes)
            .HasForeignKey(e => e.ChallengeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ChallengeEtapeCarte>()
            .HasIndex(ec => new { ec.ChallengeEtapeId, ec.CarteCompetenceId })
            .IsUnique();

        builder.Entity<ChallengeEtapeCarte>()
            .HasOne(ec => ec.ChallengeEtape)
            .WithMany(e => e.Cartes)
            .HasForeignKey(ec => ec.ChallengeEtapeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ChallengeEtapeCarte>()
            .HasOne(ec => ec.CarteCompetence)
            .WithMany()
            .HasForeignKey(ec => ec.CarteCompetenceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Cohorte>()
            .HasOne(c => c.Challenge)
            .WithMany()
            .HasForeignKey(c => c.ChallengeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Cohorte>()
            .HasOne(c => c.Organisation)
            .WithMany()
            .HasForeignKey(c => c.OrganisationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CohorteMembre>()
            .HasIndex(m => new { m.CohorteId, m.UtilisateurId })
            .IsUnique();

        builder.Entity<CohorteMembre>()
            .HasOne(m => m.Cohorte)
            .WithMany(c => c.Membres)
            .HasForeignKey(m => m.CohorteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CohorteMembre>()
            .HasOne(m => m.Utilisateur)
            .WithMany()
            .HasForeignKey(m => m.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CohorteMembreCarteSupplementaire>()
            .HasIndex(cs => new { cs.CohorteMembreId, cs.ChallengeEtapeId, cs.CarteCompetenceId })
            .IsUnique();

        builder.Entity<CohorteMembreCarteSupplementaire>()
            .HasOne(cs => cs.CohorteMembre)
            .WithMany()
            .HasForeignKey(cs => cs.CohorteMembreId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CohorteMembreCarteSupplementaire>()
            .HasOne(cs => cs.ChallengeEtape)
            .WithMany()
            .HasForeignKey(cs => cs.ChallengeEtapeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CohorteMembreCarteSupplementaire>()
            .HasOne(cs => cs.CarteCompetence)
            .WithMany()
            .HasForeignKey(cs => cs.CarteCompetenceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CohorteMembreCarteSupplementaire>()
            .HasOne(cs => cs.AjouteePar)
            .WithMany()
            .HasForeignKey(cs => cs.AjouteeParId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CohorteMembreEtapePersonnalisation>()
            .HasIndex(p => new { p.CohorteMembreId, p.ChallengeEtapeId })
            .IsUnique();

        builder.Entity<CohorteMembreEtapePersonnalisation>()
            .HasOne(p => p.CohorteMembre)
            .WithMany()
            .HasForeignKey(p => p.CohorteMembreId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CohorteMembreEtapePersonnalisation>()
            .HasOne(p => p.ChallengeEtape)
            .WithMany()
            .HasForeignKey(p => p.ChallengeEtapeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CohorteMembreEtapePersonnalisation>()
            .HasOne(p => p.ModifiePar)
            .WithMany()
            .HasForeignKey(p => p.ModifieParId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CohorteEtapeValidation>()
            .HasIndex(v => new { v.CohorteId, v.NumeroEtape })
            .IsUnique();

        builder.Entity<CohorteEtapeValidation>()
            .HasOne(v => v.Cohorte)
            .WithMany()
            .HasForeignKey(v => v.CohorteId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict : l'historique de validation d'une Cohorte doit survivre a la
        // suppression du compte du Gestionnaire qui a valide (meme principe que
        // CarteAttribution.AttribuePar).
        builder.Entity<CohorteEtapeValidation>()
            .HasOne(v => v.ValidePar)
            .WithMany()
            .HasForeignKey(v => v.ValideParId)
            .OnDelete(DeleteBehavior.Restrict);

        // Une seule reponse par membre et par Cohorte (l'enquete est envoyee une fois, a
        // la cloture - meme principe d'unicite que CohorteMembre/CohorteEtapeValidation).
        builder.Entity<SatisfactionReponse>()
            .HasIndex(s => new { s.CohorteId, s.UtilisateurId })
            .IsUnique();

        builder.Entity<SatisfactionReponse>()
            .HasOne(s => s.Cohorte)
            .WithMany()
            .HasForeignKey(s => s.CohorteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SatisfactionReponse>()
            .HasOne(s => s.Utilisateur)
            .WithMany()
            .HasForeignKey(s => s.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        // Une seule fiche visio par etape de Cohorte : replanifier ecrase date/lien, ne cree
        // jamais de doublon (meme principe que SatisfactionReponse pour l'unicite).
        builder.Entity<EtapeVisio>()
            .HasIndex(v => new { v.CohorteId, v.NumeroEtape })
            .IsUnique();

        builder.Entity<EtapeVisio>()
            .HasOne(v => v.Cohorte)
            .WithMany()
            .HasForeignKey(v => v.CohorteId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict, meme raisonnement que CohorteEtapeValidation.ValidePar : supprimer le
        // compte du Gestionnaire qui a planifie la visio ne doit pas effacer la fiche.
        builder.Entity<EtapeVisio>()
            .HasOne(v => v.PlanifiePar)
            .WithMany()
            .HasForeignKey(v => v.PlanifieParId)
            .OnDelete(DeleteBehavior.Restrict);

        // Une seule ligne d'emargement par carte attribuee (le bouton "Envoyer les
        // emargements" est idempotent : il met a jour EnvoyeLe s'il en existe deja une).
        builder.Entity<Emargement>()
            .HasIndex(e => e.CarteAttributionId)
            .IsUnique();

        builder.Entity<Emargement>()
            .HasOne(e => e.CarteAttribution)
            .WithMany()
            .HasForeignKey(e => e.CarteAttributionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Emargement>().Property(e => e.HeuresPresence).HasPrecision(5, 2);
        builder.Entity<Emargement>().Property(e => e.HeuresTravailPersonnel).HasPrecision(5, 2);

        // Une seule reponse par membre et par Cohorte, meme principe d'unicite que
        // SatisfactionReponse (un seul point d'etape par parcours, envoye automatiquement a
        // l'etape mediane).
        builder.Entity<QuestionnaireMiParcoursReponse>()
            .HasIndex(r => new { r.CohorteId, r.UtilisateurId })
            .IsUnique();

        builder.Entity<QuestionnaireMiParcoursReponse>()
            .HasOne(r => r.Cohorte)
            .WithMany()
            .HasForeignKey(r => r.CohorteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<QuestionnaireMiParcoursReponse>()
            .HasOne(r => r.Utilisateur)
            .WithMany()
            .HasForeignKey(r => r.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        // SetNull : une reclamation reste consultable meme apres suppression du compte de
        // son auteur (contrairement a AttribuePar/TraitePar, qui restent en Restrict car
        // ils portent une responsabilite d'audit interne).
        builder.Entity<Reclamation>()
            .HasOne(r => r.Utilisateur)
            .WithMany()
            .HasForeignKey(r => r.UtilisateurId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Reclamation>()
            .HasOne(r => r.TraitePar)
            .WithMany()
            .HasForeignKey(r => r.TraiteParId)
            .OnDelete(DeleteBehavior.Restrict);

        // Une seule campagne par (Cohorte, Type) - cf. TestPositionnementService.EnvoyerAsync
        // (idempotent, relance la meme plutot que d'en creer une nouvelle).
        builder.Entity<TestPositionnement>()
            .HasIndex(t => new { t.CohorteId, t.Type })
            .IsUnique();

        builder.Entity<TestPositionnement>()
            .HasOne(t => t.Cohorte)
            .WithMany()
            .HasForeignKey(t => t.CohorteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<TestPositionnement>()
            .HasOne(t => t.EnvoyePar)
            .WithMany()
            .HasForeignKey(t => t.EnvoyeParId)
            .OnDelete(DeleteBehavior.Restrict);

        // Une seule reponse par (TestPositionnement, Utilisateur, ChallengeEtape) - la
        // soumission est atomique (cf. TestPositionnementService.RepondreAsync).
        builder.Entity<TestPositionnementReponse>()
            .HasIndex(r => new { r.TestPositionnementId, r.UtilisateurId, r.ChallengeEtapeId })
            .IsUnique();

        builder.Entity<TestPositionnementReponse>()
            .HasOne(r => r.TestPositionnement)
            .WithMany()
            .HasForeignKey(r => r.TestPositionnementId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<TestPositionnementReponse>()
            .HasOne(r => r.Utilisateur)
            .WithMany()
            .HasForeignKey(r => r.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<TestPositionnementReponse>()
            .HasOne(r => r.ChallengeEtape)
            .WithMany()
            .HasForeignKey(r => r.ChallengeEtapeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<DiscResultat>()
            .HasOne(r => r.Utilisateur)
            .WithMany()
            .HasForeignKey(r => r.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RiasecResultat>()
            .HasOne(r => r.Utilisateur)
            .WithMany()
            .HasForeignKey(r => r.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<BigFiveResultat>()
            .HasOne(r => r.Utilisateur)
            .WithMany()
            .HasForeignKey(r => r.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<BigFiveResultat>().Property(r => r.ScoreNevrosisme).HasPrecision(6, 2);
        builder.Entity<BigFiveResultat>().Property(r => r.ScoreExtraversion).HasPrecision(6, 2);
        builder.Entity<BigFiveResultat>().Property(r => r.ScoreOuverture).HasPrecision(6, 2);
        builder.Entity<BigFiveResultat>().Property(r => r.ScoreAgreabilite).HasPrecision(6, 2);
        builder.Entity<BigFiveResultat>().Property(r => r.ScoreConsciencieusite).HasPrecision(6, 2);
        builder.Entity<BigFiveResultat>().Property(r => r.IndiceAcquiescement).HasPrecision(6, 4);
        builder.Entity<BigFiveResultatFacette>().Property(f => f.Score).HasPrecision(6, 4);

        builder.Entity<BigFiveResultatFacette>()
            .HasOne(f => f.BigFiveResultat)
            .WithMany(r => r.Facettes)
            .HasForeignKey(f => f.BigFiveResultatId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ScheinResultat>()
            .HasOne(r => r.Utilisateur)
            .WithMany()
            .HasForeignKey(r => r.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<DriversResultat>()
            .HasOne(r => r.Utilisateur)
            .WithMany()
            .HasForeignKey(r => r.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<KilmannResultat>()
            .HasOne(r => r.Utilisateur)
            .WithMany()
            .HasForeignKey(r => r.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<InvitationCompte>()
            .HasIndex(i => i.Token)
            .IsUnique();

        builder.Entity<InvitationCompte>()
            .HasOne(i => i.Utilisateur)
            .WithMany()
            .HasForeignKey(i => i.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigurePreuvesPointsEtForum(ModelBuilder builder)
    {
        // Une seule Preuve par (Utilisateur, ChallengeEtape) : modifiee en place, jamais
        // recreee (cf. IPreuveService).
        builder.Entity<Preuve>()
            .HasIndex(p => new { p.UtilisateurId, p.ChallengeEtapeId })
            .IsUnique();

        builder.Entity<Preuve>()
            .HasOne(p => p.Utilisateur)
            .WithMany()
            .HasForeignKey(p => p.UtilisateurId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Preuve>()
            .HasOne(p => p.Cohorte)
            .WithMany()
            .HasForeignKey(p => p.CohorteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Preuve>()
            .HasOne(p => p.ChallengeEtape)
            .WithMany()
            .HasForeignKey(p => p.ChallengeEtapeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PreuveFichier>()
            .HasOne(f => f.Preuve)
            .WithMany(p => p.Fichiers)
            .HasForeignKey(f => f.PreuveId)
            .OnDelete(DeleteBehavior.Cascade);

        // Un meme pair ne peut voter qu'une fois par Preuve (modifier son avis met a jour
        // la ligne existante, cf. IPreuveService).
        builder.Entity<PreuveValidationPair>()
            .HasIndex(v => new { v.PreuveId, v.ValideurId })
            .IsUnique();

        builder.Entity<PreuveValidationPair>()
            .HasOne(v => v.Preuve)
            .WithMany(p => p.ValidationsPairs)
            .HasForeignKey(v => v.PreuveId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict : le fil de retours recu par un auteur doit survivre a la suppression
        // du compte du pair qui a valide (meme principe que CohorteEtapeValidation.ValidePar).
        builder.Entity<PreuveValidationPair>()
            .HasOne(v => v.Valideur)
            .WithMany()
            .HasForeignKey(v => v.ValideurId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PreuveValidationGestionnaire>()
            .HasOne(v => v.Preuve)
            .WithMany(p => p.ValidationsGestionnaire)
            .HasForeignKey(v => v.PreuveId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PreuveValidationGestionnaire>()
            .HasOne(v => v.Valideur)
            .WithMany()
            .HasForeignKey(v => v.ValideurId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ForumMessage>()
            .HasOne(m => m.Cohorte)
            .WithMany()
            .HasForeignKey(m => m.CohorteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ForumMessage>()
            .HasOne(m => m.ChallengeEtape)
            .WithMany()
            .HasForeignKey(m => m.ChallengeEtapeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ForumMessage>()
            .HasOne(m => m.Auteur)
            .WithMany()
            .HasForeignKey(m => m.AuteurId)
            .OnDelete(DeleteBehavior.Restrict);

        // Restrict (pas Cascade) : SQL Server refuse un cascade sur une FK
        // auto-referencee ("may cause cycles or multiple cascade paths"). La suppression
        // en cascade des reponses en fil lors d'une moderation est donc geree cote
        // application (cf. ForumService.SupprimerMessageAsync), pas par la base.
        builder.Entity<ForumMessage>()
            .HasOne(m => m.MessageParent)
            .WithMany(m => m.Reponses)
            .HasForeignKey(m => m.MessageParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ForumMessageUtile>()
            .HasIndex(u => new { u.MessageId, u.MarqueParId })
            .IsUnique();

        builder.Entity<ForumMessageUtile>()
            .HasOne(u => u.Message)
            .WithMany(m => m.MarquagesUtile)
            .HasForeignKey(u => u.MessageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ForumMessageUtile>()
            .HasOne(u => u.MarquePar)
            .WithMany()
            .HasForeignKey(u => u.MarqueParId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PointsEvenement>()
            .HasOne(e => e.Utilisateur)
            .WithMany()
            .HasForeignKey(e => e.UtilisateurId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PointsEvenement>()
            .HasOne(e => e.Cohorte)
            .WithMany()
            .HasForeignKey(e => e.CohorteId)
            .OnDelete(DeleteBehavior.Restrict);

        // Idempotence : au plus un badge d'un type donne par (Utilisateur, Cohorte,
        // ChallengeEtape) - protege le calcul a la cloture d'etape contre un double appel.
        builder.Entity<BadgeSocialAttribution>()
            .HasIndex(b => new { b.UtilisateurId, b.CohorteId, b.ChallengeEtapeId, b.TypeBadge })
            .IsUnique();

        builder.Entity<BadgeSocialAttribution>()
            .HasOne(b => b.Utilisateur)
            .WithMany()
            .HasForeignKey(b => b.UtilisateurId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<BadgeSocialAttribution>()
            .HasOne(b => b.Cohorte)
            .WithMany()
            .HasForeignKey(b => b.CohorteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<BadgeSocialAttribution>()
            .HasOne(b => b.ChallengeEtape)
            .WithMany()
            .HasForeignKey(b => b.ChallengeEtapeId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureNotifications(ModelBuilder builder)
    {
        builder.Entity<NotificationInApp>()
            .HasIndex(n => new { n.UtilisateurId, n.Lu, n.DateCreation });

        builder.Entity<NotificationInApp>()
            .HasOne(n => n.Utilisateur)
            .WithMany()
            .HasForeignKey(n => n.UtilisateurId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigurePreBilanCarbone(ModelBuilder builder)
    {
        builder.Entity<FacteurEmission>()
            .HasIndex(f => f.Code)
            .IsUnique();
        // 8 decimales : certains facteurs sources (ex. avion moyen courrier) sont donnes
        // avec cette precision dans le fichier Bilan Carbone(R) - a preserver telle quelle.
        builder.Entity<FacteurEmission>().Property(f => f.ValeurKgCO2eParUnite).HasPrecision(14, 8);

        builder.Entity<PreBilanCarbone>().Property(p => p.ChiffreAffairesKEuros).HasPrecision(14, 2);
        builder.Entity<PreBilanCarbone>().Property(p => p.TotalEmissionsKgCO2e).HasPrecision(14, 2);

        builder.Entity<PreBilanLigne>().Property(l => l.ValeurSaisie).HasPrecision(14, 2);
        builder.Entity<PreBilanLigne>().Property(l => l.EmissionsKgCO2e).HasPrecision(14, 2);

        builder.Entity<PreBilanLigne>()
            .HasOne(l => l.PreBilanCarbone)
            .WithMany(p => p.Lignes)
            .HasForeignKey(l => l.PreBilanCarboneId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PreBilanLigne>()
            .HasOne(l => l.FacteurEmission)
            .WithMany()
            .HasForeignKey(l => l.FacteurEmissionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Un seul dossier client par Pre-diagnostic.
        builder.Entity<DossierCarbone>()
            .HasIndex(d => d.PreBilanCarboneId)
            .IsUnique();

        builder.Entity<DossierCarbone>()
            .HasOne(d => d.PreBilanCarbone)
            .WithMany()
            .HasForeignKey(d => d.PreBilanCarboneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<DossierCarbone>()
            .HasOne(d => d.ClientUtilisateur)
            .WithMany()
            .HasForeignKey(d => d.ClientUtilisateurId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<DossierCarbone>().Property(d => d.RaisonSociale).HasMaxLength(200);

        // Un collaborateur ne peut etre invite qu'une seule fois sur un meme dossier.
        builder.Entity<DossierCarboneCollaborateur>()
            .HasIndex(c => new { c.DossierCarboneId, c.UtilisateurId })
            .IsUnique();

        builder.Entity<DossierCarboneCollaborateur>()
            .HasOne(c => c.DossierCarbone)
            .WithMany(d => d.Collaborateurs)
            .HasForeignKey(c => c.DossierCarboneId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<DossierCarboneCollaborateur>()
            .HasOne(c => c.Utilisateur)
            .WithMany()
            .HasForeignKey(c => c.UtilisateurId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<QuestionnaireCollecte>()
            .HasOne(q => q.DossierCarbone)
            .WithOne(d => d.Questionnaire)
            .HasForeignKey<QuestionnaireCollecte>(q => q.DossierCarboneId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
