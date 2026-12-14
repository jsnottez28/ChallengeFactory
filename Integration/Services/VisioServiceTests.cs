using Application.Common.Interfaces;
using Domain.Entities;
using Integration.TestSupport;
using Web.Data;
using Web.Services;

namespace Integration.Services;

public class VisioServiceTests
{
    private static async Task<(VisioService VisioService, int CohorteId, ApplicationUser Gestionnaire)> PreparerCohorteActiveAsync(ApplicationDbContext dbContext)
    {
        var userManager = TestUserManagerFactory.Create(dbContext);
        var emailService = new FakeEmailService();
        var cohorteService = new CohorteService(dbContext, userManager, emailService, new PreuveService(dbContext, userManager, new FakePreuveFichierStockageService(), new NotificationService(dbContext), new FakeEmailService()), new NotificationService(dbContext));
        var visioService = new VisioService(dbContext, emailService);
        var challengeService = new ChallengeService(dbContext);

        var (_, _, challenge) = await challengeService.CreateAsync(new ChallengeInput
        {
            Titre = "Challenge Test",
            NombreEtapes = 1,
            Mode = ModePlateforme.BtoC,
        });
        await challengeService.CreerEtapeAsync(challenge!.Id, new ChallengeEtapeInput { TitreEtape = "Étape 1" });
        await challengeService.PublierAsync(challenge.Id);

        var gestionnaire = new ApplicationUser { UserName = "coach@test.local", Email = "coach@test.local" };
        dbContext.Users.Add(gestionnaire);
        await dbContext.SaveChangesAsync();

        var (_, _, cohorteId) = await cohorteService.CreateAsync(new CohorteInput { ChallengeId = challenge.Id, Nom = "Cohorte Test" });
        await cohorteService.LancerAsync(cohorteId!.Value, gestionnaire.Id, "https://test.local/parcours", "https://test.local/mi-parcours");

        return (visioService, cohorteId.Value, gestionnaire);
    }

    [Fact]
    public async Task PlanifierAsync_Echoue_SiAucuneDateFournie()
    {
        await using var dbContext = InMemoryDbContextFactory.Create();
        var (visioService, cohorteId, gestionnaire) = await PreparerCohorteActiveAsync(dbContext);

        var (success, errorMessage) = await visioService.PlanifierAsync(cohorteId, gestionnaire.Id, dateVisio: null, "https://meet.test.local/seance");

        Assert.False(success);
        Assert.Contains("obligatoires", errorMessage);
    }

    [Fact]
    public async Task PlanifierAsync_Echoue_SiDateTropAncienne()
    {
        await using var dbContext = InMemoryDbContextFactory.Create();
        var (visioService, cohorteId, gestionnaire) = await PreparerCohorteActiveAsync(dbContext);

        var dateTropAncienne = DateTime.UtcNow.AddDays(-5);
        var (success, errorMessage) = await visioService.PlanifierAsync(cohorteId, gestionnaire.Id, dateTropAncienne, "https://meet.test.local/seance");

        Assert.False(success);
        Assert.Contains("passé", errorMessage);
    }

    [Fact]
    public async Task PlanifierAsync_Echoue_SiDateTropEloigneeDansLeFutur()
    {
        await using var dbContext = InMemoryDbContextFactory.Create();
        var (visioService, cohorteId, gestionnaire) = await PreparerCohorteActiveAsync(dbContext);

        var dateAberrante = DateTime.UtcNow.AddYears(5);
        var (success, errorMessage) = await visioService.PlanifierAsync(cohorteId, gestionnaire.Id, dateAberrante, "https://meet.test.local/seance");

        Assert.False(success);
        Assert.Contains("éloignée", errorMessage);
    }

    [Fact]
    public async Task PlanifierAsync_Reussit_AvecUneDateValide()
    {
        await using var dbContext = InMemoryDbContextFactory.Create();
        var (visioService, cohorteId, gestionnaire) = await PreparerCohorteActiveAsync(dbContext);

        var dateValide = DateTime.UtcNow.AddDays(7);
        var (success, errorMessage) = await visioService.PlanifierAsync(cohorteId, gestionnaire.Id, dateValide, "https://meet.test.local/seance");

        Assert.True(success, errorMessage);
    }

    // Non-regression sur un bug reel signale par l'utilisateur (19h30 saisi -> 20h30
    // affiche) : reproduit le pipeline CohortesController.PlanifierVisio ->
    // VisioService.PlanifierAsync -> affichage, pour confirmer que l'heure murale saisie
    // (France) ressort identique a l'affichage. Necessite TZ=Europe/Paris au lancement
    // (dotnet test) pour etre discriminant, sinon Local == Utc dans l'environnement CI.
    [Fact]
    public async Task PlanifierAsync_RoundTrip_HeureMuraleIdentiqueAAffichage()
    {
        await using var dbContext = InMemoryDbContextFactory.Create();
        var (visioService, cohorteId, gestionnaire) = await PreparerCohorteActiveAsync(dbContext);

        // Simule exactement ce que le model binder ASP.NET Core produit pour un input
        // datetime-local "2026-12-20T19:30" : un DateTime Kind=Unspecified portant les
        // chiffres litteraux saisis par le Gestionnaire (heure murale France).
        var heureSaisieParLeGestionnaire = new DateTime(2026, 12, 20, 19, 30, 0, DateTimeKind.Unspecified);

        // Meme conversion que CohortesController.PlanifierVisio (le correctif).
        var dateVisioUtc = DateTime.SpecifyKind(heureSaisieParLeGestionnaire, DateTimeKind.Local).ToUniversalTime();

        var (success, errorMessage) = await visioService.PlanifierAsync(cohorteId, gestionnaire.Id, dateVisioUtc, "https://meet.test.local/seance");
        Assert.True(success, errorMessage);

        var etape = await visioService.GetEtapeCouranteAsync(cohorteId);
        Assert.NotNull(etape?.DateVisio);

        // Meme affichage que Cohortes/Details.cshtml et MesTests/Utilisateurs/Tests.
        var heureAffichee = etape!.DateVisio!.Value.ToLocalTime();

        Assert.Equal(heureSaisieParLeGestionnaire.Hour, heureAffichee.Hour);
        Assert.Equal(heureSaisieParLeGestionnaire.Minute, heureAffichee.Minute);
    }
}
