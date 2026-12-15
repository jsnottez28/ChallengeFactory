using System.ComponentModel.DataAnnotations;
using Application.Common.Interfaces;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Web.Data;
using Web.Services;

namespace Web.Controllers;

[Route("Administration/[controller]")]
public class CohortesController(
    ICohorteService cohorteService,
    IChallengeService challengeService,
    IOrganisationService organisationService,
    ISatisfactionService satisfactionService,
    IVisioService visioService,
    IEmargementService emargementService,
    IQuestionnaireMiParcoursService questionnaireMiParcoursService,
    ITestPositionnementService testPositionnementService,
    ICarteCompetenceService carteCompetenceService,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet("")]
    [Authorize(Policy = "Droit:COHORTE.CONSULTER")]
    public async Task<IActionResult> Index()
    {
        var cohortes = await cohorteService.GetAllAsync();
        return View(cohortes);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "Droit:COHORTE.CREER")]
    public async Task<IActionResult> Create()
    {
        return View("Save", new CohorteFormModel
        {
            Challenges = await ListeChallengesPublies(),
            Organisations = await ListeOrganisations(),
        });
    }

    [HttpPost("Create")]
    [Authorize(Policy = "Droit:COHORTE.CREER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CohorteFormModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Challenges = await ListeChallengesPublies();
            model.Organisations = await ListeOrganisations();
            return View("Save", model);
        }

        var (success, errorMessage, cohorteId) = await cohorteService.CreateAsync(new CohorteInput
        {
            ChallengeId = model.ChallengeId,
            Nom = model.Nom,
            DateLancement = model.DateLancement,
            OrganisationId = model.OrganisationId,
        });

        if (!success)
        {
            ModelState.AddModelError(nameof(model.Nom), errorMessage ?? "Impossible de créer cette Cohorte.");
            model.Challenges = await ListeChallengesPublies();
            model.Organisations = await ListeOrganisations();
            return View("Save", model);
        }

        TempData["StatusMessage"] = "Cohorte créée.";
        return RedirectToAction(nameof(Details), new { id = cohorteId });
    }

    [HttpGet("Details/{id:int}")]
    [Authorize(Policy = "Droit:COHORTE.CONSULTER")]
    public async Task<IActionResult> Details(int id)
    {
        var cohorte = await cohorteService.GetResumeAsync(id);
        if (cohorte is null)
        {
            return NotFound();
        }

        ViewData["Membres"] = await cohorteService.GetMembresAsync(id);
        ViewData["Historique"] = await cohorteService.GetHistoriqueValidationsAsync(id);
        ViewData["Satisfaction"] = await satisfactionService.GetStatsAsync(id);
        ViewData["Visio"] = await visioService.GetEtapeCouranteAsync(id);
        ViewData["Emargements"] = await emargementService.GetSuiviEtapeCouranteAsync(id);
        ViewData["QuestionnaireMiParcours"] = await questionnaireMiParcoursService.GetStatsAsync(id);
        ViewData["TestAmont"] = await testPositionnementService.GetStatsAsync(id, TypeTestPositionnement.Amont);
        ViewData["TestAval"] = await testPositionnementService.GetStatsAsync(id, TypeTestPositionnement.Aval);

        return View(cohorte);
    }

    [HttpGet("{id:int}/RecapEmargements")]
    [Authorize(Policy = "Droit:COHORTE.CONSULTER")]
    public async Task<IActionResult> RecapEmargements(int id)
    {
        var cohorte = await cohorteService.GetResumeAsync(id);
        if (cohorte is null)
        {
            return NotFound();
        }

        ViewData["Recap"] = await emargementService.GetRecapCohorteAsync(id);
        return View(cohorte);
    }

    [HttpPost("{id:int}/Lancer")]
    [Authorize(Policy = "Droit:COHORTE.VALIDER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Lancer(int id)
    {
        var lienMonParcours = Url.Page("/Dashboard/MonParcours", null, null, Request.Scheme) ?? "/Dashboard/MonParcours";
        var lienQuestionnaireMiParcours = Url.Page("/Dashboard/QuestionnaireMiParcours", null, null, Request.Scheme) ?? "/Dashboard/QuestionnaireMiParcours";
        var (success, errorMessage) = await cohorteService.LancerAsync(id, userManager.GetUserId(User)!, lienMonParcours, lienQuestionnaireMiParcours);
        TempData["StatusMessage"] = success ? "Cohorte lancée : étape 1 attribuée et membres notifiés." : errorMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/ValiderEtape")]
    [Authorize(Policy = "Droit:COHORTE.VALIDER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ValiderEtape(int id)
    {
        var lienMonParcours = Url.Page("/Dashboard/MonParcours", null, null, Request.Scheme) ?? "/Dashboard/MonParcours";
        var lienBibliotheque = Url.Page("/Dashboard/Cartes", null, null, Request.Scheme) ?? "/Dashboard/Cartes";
        var lienSatisfaction = Url.Page("/Dashboard/Satisfaction", null, null, Request.Scheme) ?? "/Dashboard/Satisfaction";
        var lienQuestionnaireMiParcours = Url.Page("/Dashboard/QuestionnaireMiParcours", null, null, Request.Scheme) ?? "/Dashboard/QuestionnaireMiParcours";
        var lienAttestation = Url.Page("/Dashboard/Attestation", null, null, Request.Scheme) ?? "/Dashboard/Attestation";

        var (success, errorMessage) = await cohorteService.ValiderEtapeAsync(id, userManager.GetUserId(User)!, lienMonParcours, lienBibliotheque, lienSatisfaction, lienQuestionnaireMiParcours, lienAttestation);
        TempData["StatusMessage"] = success ? "Étape validée." : errorMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/Visio/Planifier")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlanifierVisio(int id, DateTime? dateVisio, string? lienVisio)
    {
        // Le champ datetime-local du formulaire ne porte aucune information de fuseau : la
        // valeur saisie est l'heure murale du Gestionnaire (France). On la marque explicitement
        // Local puis on convertit en UTC ici, avant d'appeler le service - IVisioService.
        // PlanifierAsync attend une date deja en UTC (cf. ses comparaisons a DateTime.UtcNow et
        // ses tests d'integration, qui lui passent directement des DateTime.UtcNow...). Sans
        // cette conversion, la date etait stockee telle quelle (heure locale non convertie),
        // puis affichee via .ToLocalTime() (qui traite un DateTime non converti comme deja UTC)
        // - d'ou le decalage d'une heure constate en hiver (CET, UTC+1) entre la saisie et
        // l'affichage. Meme principe que ArticlesAdminController.VersInput/RapportsAdminController.
        var dateVisioUtc = dateVisio.HasValue
            ? DateTime.SpecifyKind(dateVisio.Value, DateTimeKind.Local).ToUniversalTime()
            : (DateTime?)null;

        var (success, errorMessage) = await visioService.PlanifierAsync(id, userManager.GetUserId(User)!, dateVisioUtc, lienVisio);
        TempData["StatusMessage"] = success ? "Visio enregistrée." : errorMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/Visio/EnvoyerLien")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnvoyerLienVisio(int id)
    {
        var (success, errorMessage) = await visioService.EnvoyerLienAsync(id);
        TempData["StatusMessage"] = success ? "Lien de connexion envoyé aux membres." : errorMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/Emargements/Envoyer")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnvoyerEmargements(int id)
    {
        var (success, errorMessage) = await emargementService.EnvoyerEmargementsEtapeCouranteAsync(id, cohorteId =>
            Url.Page("/Dashboard/Emargement", null, new { cohorteId }, Request.Scheme) ?? $"/Dashboard/Emargement?cohorteId={cohorteId}");

        TempData["StatusMessage"] = success ? "Émargements envoyés aux membres." : errorMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/TestPositionnement/{type}/Envoyer")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnvoyerTestPositionnement(int id, TypeTestPositionnement type)
    {
        var (success, errorMessage) = await testPositionnementService.EnvoyerAsync(id, type, userManager.GetUserId(User)!, cohorteId =>
            Url.Page("/Dashboard/TestPositionnement", null, new { cohorteId, type }, Request.Scheme) ?? $"/Dashboard/TestPositionnement?cohorteId={cohorteId}&type={type}");

        var libelle = type == TypeTestPositionnement.Amont ? "amont" : "aval";
        TempData["StatusMessage"] = success ? $"Test de connaissances ({libelle}) envoyé aux membres." : errorMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/Delete")]
    [Authorize(Policy = "Droit:COHORTE.SUPPRIMER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, errorMessage) = await cohorteService.SupprimerAsync(id);
        TempData["StatusMessage"] = success ? "Cohorte supprimée." : errorMessage;
        return success ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/Membres/AjouterManuel")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AjouterMembreManuel(int id, string email)
    {
        var utilisateur = await userManager.FindByEmailAsync(email.Trim());
        if (utilisateur is null)
        {
            TempData["StatusMessage"] = $"Aucun compte existant pour {email}. Utilisez l'import pour créer un compte.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var (success, errorMessage) = await cohorteService.AjouterMembreManuelAsync(id, utilisateur.Id);
        TempData["StatusMessage"] = success ? "Membre ajouté." : errorMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost("{id:int}/Membres/{cohorteMembreId:int}/Retirer")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RetirerMembre(int id, int cohorteMembreId, string commentaire)
    {
        var gestionnaireId = userManager.GetUserId(User);
        if (gestionnaireId is null)
        {
            return Forbid();
        }

        var (success, errorMessage) = await cohorteService.RetirerMembreAsync(cohorteMembreId, commentaire, gestionnaireId);
        TempData["StatusMessage"] = success ? "Membre retiré de la Cohorte." : errorMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("{id:int}/Membres/Importer")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    public async Task<IActionResult> ImporterMembres(int id)
    {
        var cohorte = await cohorteService.GetResumeAsync(id);
        if (cohorte is null)
        {
            return NotFound();
        }

        return View(new ImporterMembresFormModel { CohorteId = id, CohorteNom = cohorte.Nom });
    }

    [HttpPost("{id:int}/Membres/Importer")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImporterMembres(int id, ImporterMembresFormModel model)
    {
        var lignes = (model.Lignes ?? string.Empty)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var membres = new List<MembreImportInput>();
        foreach (var ligne in lignes)
        {
            var champs = ligne.Split(',', StringSplitOptions.TrimEntries);
            membres.Add(new MembreImportInput
            {
                Email = champs[0],
                Prenom = champs.Length > 1 ? champs[1] : null,
                Nom = champs.Length > 2 ? champs[2] : null,
            });
        }

        var gestionnaireId = userManager.GetUserId(User)!;
        var rapport = await cohorteService.ImporterMembresAsync(id, membres, gestionnaireId, token =>
            Url.Page("/Compte/DefinirMotDePasse", null, new { token }, Request.Scheme) ?? $"/Compte/DefinirMotDePasse?token={token}");

        TempData["StatusMessage"] = $"Import terminé : {rapport.ComptesCrees} compte(s) créé(s), {rapport.ComptesExistantsRattaches} compte(s) existant(s) rattaché(s), {rapport.DejaMembres} déjà membre(s)." +
            (rapport.Erreurs.Count > 0 ? $" {rapport.Erreurs.Count} erreur(s) : {string.Join(" | ", rapport.Erreurs)}" : "");

        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- Demandes d'embarquement (prompt section H) ----

    [HttpGet("Embarquement")]
    [Authorize(Policy = "Droit:COHORTE.CONSULTER")]
    public async Task<IActionResult> Embarquement()
    {
        var demandes = await cohorteService.GetDemandesEmbarquementAsync();
        return View(demandes);
    }

    [HttpPost("Embarquement/{cohorteId:int}/Valider")]
    [Authorize(Policy = "Droit:COHORTE.VALIDER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ValiderEmbarquement(int cohorteId, string nom, DateTime dateLancement)
    {
        var lienFormations = Url.Action("Formations", "Home", null, Request.Scheme) ?? "/formations";
        var (success, errorMessage) = await cohorteService.ValiderEmbarquementAsync(cohorteId, nom, dateLancement, lienFormations);
        TempData["StatusMessage"] = success
            ? "Demande validée : la Cohorte est désormais ouverte à l'inscription publique."
            : errorMessage;

        return success ? RedirectToAction(nameof(Details), new { id = cohorteId }) : RedirectToAction(nameof(Embarquement));
    }

    [HttpPost("Embarquement/{cohorteId:int}/Refuser")]
    [Authorize(Policy = "Droit:COHORTE.SUPPRIMER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RefuserEmbarquement(int cohorteId)
    {
        var lienCatalogue = Url.Action("Formations", "Home", null, Request.Scheme) ?? "/formations";
        var (success, errorMessage) = await cohorteService.RefuserEmbarquementAsync(cohorteId, lienCatalogue);
        TempData["StatusMessage"] = success ? "Demande refusée et demandeurs notifiés." : errorMessage;
        return RedirectToAction(nameof(Embarquement));
    }

    [HttpPost("Membres/{utilisateurId}/RenvoyerInvitation")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RenvoyerInvitation(string utilisateurId, int cohorteId)
    {
        var (success, errorMessage) = await cohorteService.RenvoyerInvitationAsync(utilisateurId, token =>
            Url.Page("/Compte/DefinirMotDePasse", null, new { token }, Request.Scheme) ?? $"/Compte/DefinirMotDePasse?token={token}");

        TempData["StatusMessage"] = success ? "Invitation renvoyée." : errorMessage;
        return RedirectToAction(nameof(Details), new { id = cohorteId });
    }

    // ---- Personnalisation (parcours Bilan de competences individuel uniquement) ----

    // Point d'entree principal depuis la fiche Cohorte : liste TOUTES les etapes du Challenge
    // (pas seulement l'etape courante) pour que le Coach puisse preparer/ajuster les etapes
    // suivantes en avance, une etape a la fois (cf. GetEtapesPersonnalisationAsync).
    [HttpGet("{cohorteId:int}/Membres/{cohorteMembreId:int}/Personnalisation")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    public async Task<IActionResult> PersonnalisationMembre(int cohorteId, int cohorteMembreId)
    {
        var cohorte = await cohorteService.GetResumeAsync(cohorteId);
        if (cohorte is null)
        {
            return NotFound();
        }

        var etapes = await cohorteService.GetEtapesPersonnalisationAsync(cohorteId, cohorteMembreId);
        if (etapes is null)
        {
            return NotFound();
        }

        var membre = (await cohorteService.GetMembresAsync(cohorteId)).FirstOrDefault(m => m.Id == cohorteMembreId);
        if (membre is null)
        {
            return NotFound();
        }

        ViewData["Cohorte"] = cohorte;
        ViewData["Membre"] = membre;

        return View(etapes);
    }

    [HttpGet("{cohorteId:int}/Membres/{cohorteMembreId:int}/Etapes/{etapeId:int}/Cartes")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    public async Task<IActionResult> CartesSupplementairesMembre(int cohorteId, int cohorteMembreId, int etapeId, int? challengeSourceId, string? recherche)
    {
        var contexte = await cohorteService.GetContextePersonnalisationCartesAsync(cohorteId, cohorteMembreId, etapeId);
        if (contexte is null)
        {
            return NotFound();
        }

        List<CarteCompetence> cartesCandidates;
        if (challengeSourceId.HasValue)
        {
            // Navigue dans l'architecture d'un Challenge precis (y compris un autre que celui
            // de cette Cohorte) : permet de piocher une carte deja pensee pour un autre
            // parcours plutot que de la rechercher dans tout le catalogue.
            var challengeSource = await challengeService.GetByIdAsync(challengeSourceId.Value);
            cartesCandidates = challengeSource?.Etapes
                .SelectMany(e => e.Cartes.Select(c => c.CarteCompetence))
                .DistinctBy(c => c.Id)
                .OrderBy(c => c.Code)
                .ToList() ?? [];
        }
        else
        {
            var resultat = await carteCompetenceService.RechercherAsync(new CarteCompetenceFiltre { Recherche = recherche, TaillePage = 500 });
            cartesCandidates = resultat.Cartes;
        }

        ViewData["Contexte"] = contexte;
        ViewData["ChallengeSourceId"] = challengeSourceId;
        ViewData["Recherche"] = recherche;
        ViewData["IdsSelectionnes"] = contexte.CartesSupplementaires.Select(c => c.CarteCompetenceId).ToHashSet();
        ViewData["ChallengesSource"] = await ListeChallengesPublies();

        return View(cartesCandidates);
    }

    [HttpPost("{cohorteId:int}/Membres/{cohorteMembreId:int}/Etapes/{etapeId:int}/Cartes")]
    [Authorize(Policy = "Droit:COHORTE.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CartesSupplementairesMembre(int cohorteId, int cohorteMembreId, int etapeId, [FromForm] List<int>? carteIds, string? instructionsPersonnalisees)
    {
        var gestionnaireId = userManager.GetUserId(User)!;

        var (successCartes, errorMessageCartes) = await cohorteService.DefinirCartesSupplementairesMembreAsync(cohorteMembreId, etapeId, carteIds ?? [], gestionnaireId);
        var (successInstructions, errorMessageInstructions) = await cohorteService.DefinirInstructionsPersonnaliseesMembreAsync(cohorteMembreId, etapeId, instructionsPersonnalisees, gestionnaireId);

        TempData["StatusMessage"] = successCartes && successInstructions
            ? "Personnalisation mise à jour."
            : errorMessageCartes ?? errorMessageInstructions;

        return RedirectToAction(nameof(PersonnalisationMembre), new { cohorteId, cohorteMembreId });
    }

    private async Task<List<SelectListItem>> ListeChallengesPublies()
    {
        var challenges = await challengeService.GetAllAsync();
        return challenges
            .Where(c => c.Statut == StatutChallenge.Publie)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = $"{c.Titre} ({c.Mode})" })
            .ToList();
    }

    private async Task<List<SelectListItem>> ListeOrganisations()
    {
        var organisations = await organisationService.GetAllAsync();
        return organisations
            .Select(o => new SelectListItem { Value = o.Id.ToString(), Text = o.RaisonSociale })
            .ToList();
    }

    public sealed class CohorteFormModel
    {
        [Required(ErrorMessage = "Sélectionnez un Challenge publié.")]
        [Display(Name = "Challenge")]
        public int ChallengeId { get; set; }

        [Required(ErrorMessage = "Le nom de la Cohorte est obligatoire.")]
        [Display(Name = "Nom")]
        public string Nom { get; set; } = string.Empty;

        [Display(Name = "Date de lancement (informative)")]
        [DataType(DataType.Date)]
        public DateTime? DateLancement { get; set; }

        [Display(Name = "Entreprise (BtoB uniquement)")]
        public int? OrganisationId { get; set; }

        public List<SelectListItem> Challenges { get; set; } = [];
        public List<SelectListItem> Organisations { get; set; } = [];
    }

    public sealed class ImporterMembresFormModel
    {
        public int CohorteId { get; set; }
        public string CohorteNom { get; set; } = string.Empty;

        [Display(Name = "Emails (un par ligne, format : email,prénom,nom)")]
        public string? Lignes { get; set; }
    }
}
