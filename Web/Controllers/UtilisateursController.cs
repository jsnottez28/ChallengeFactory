using System.Security.Cryptography;
using System.Text;
using Application.Common.Interfaces;
using Infrastructure.ExternalServices.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Web.Data;

namespace Web.Controllers;

[Route("Administration/[controller]")]
public class UtilisateursController(
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager,
    ICarteCompetenceService carteCompetenceService,
    IDiscService discService,
    IRiasecService riasecService,
    IBigFiveService bigFiveService,
    IScheinService scheinService,
    IKilmannService kilmannService,
    IDriversService driversService,
    IEmailService emailService,
    ICohorteService cohorteService,
    IPreuveService preuveService,
    IEmargementService emargementService,
    IQuestionnaireMiParcoursService questionnaireMiParcoursService) : Controller
{
    [HttpGet("{userId}/Roles")]
    [Authorize(Policy = "Droit:UTILISATEUR.CONSULTER")]
    public async Task<IActionResult> Roles(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return NotFound();
        }

        var toutesLesRoles = await roleManager.Roles
            .OrderBy(role => role.Name)
            .ToListAsync();

        var rolesActuelles = await userManager.GetRolesAsync(user);

        var displayName = string.Join(" ", new[] { user.Prenom, user.Nom }.Where(value => !string.IsNullOrWhiteSpace(value)));

        var model = new UserRolesViewModel
        {
            UserId = user.Id,
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? (user.Email ?? user.UserName ?? "Utilisateur") : displayName,
            Email = user.Email ?? "-",
            Roles = toutesLesRoles.Select(role => new RoleCheckboxViewModel
            {
                RoleId = role.Id,
                RoleName = role.Name ?? role.Id,
                EstCoche = rolesActuelles.Contains(role.Name ?? role.Id),
            }).ToList(),
        };

        return View(model);
    }

    [HttpPost("{userId}/Roles")]
    [Authorize(Policy = "Droit:UTILISATEUR.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Roles(string userId, [FromForm] List<string>? roleNames)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return NotFound();
        }

        var rolesSouhaitees = roleNames ?? [];
        var rolesActuelles = await userManager.GetRolesAsync(user);

        var rolesAAjouter = rolesSouhaitees.Except(rolesActuelles).ToList();
        var rolesARetirer = rolesActuelles.Except(rolesSouhaitees).ToList();

        if (rolesAAjouter.Count > 0)
        {
            await userManager.AddToRolesAsync(user, rolesAAjouter);
        }

        if (rolesARetirer.Count > 0)
        {
            await userManager.RemoveFromRolesAsync(user, rolesARetirer);
        }

        TempData["StatusMessage"] = "Roles de l'utilisateur mis a jour.";
        return RedirectToAction(nameof(Roles), new { userId });
    }

    // Reutilise exactement le mecanisme de Web/Areas/Identity/Pages/Account/ForgotPassword.cshtml.cs
    // (meme token + meme template email), declenche par un admin depuis la liste des
    // utilisateurs plutot que par l'utilisateur lui-meme (cas : utilisateur bloque qui a
    // encore acces a sa boite mail).
    [HttpPost("{userId}/ReinitialiserMotDePasse")]
    [Authorize(Policy = "Droit:UTILISATEUR.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReinitialiserMotDePasse(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null || string.IsNullOrWhiteSpace(user.Email))
        {
            TempData["StatusMessage"] = "Utilisateur introuvable ou sans adresse email.";
            return RedirectToPage("/Admin/Utilisateurs");
        }

        var code = await userManager.GeneratePasswordResetTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        var callbackUrl = Url.Page("/Account/ResetPassword", pageHandler: null, values: new { area = "Identity", code }, protocol: Request.Scheme)
            ?? "/Identity/Account/ResetPassword";

        var nomUtilisateur = user.Prenom ?? user.Email;
        var corpsEmail = EmailTemplates.ResetMotDePasse(nomUtilisateur, callbackUrl);
        await emailService.EnvoyerAsync(user.Email, "Réinitialisation de votre mot de passe — Challenges Factory", corpsEmail);

        TempData["StatusMessage"] = $"Email de réinitialisation envoyé à {user.Email}.";
        return RedirectToPage("/Admin/Utilisateurs");
    }

    // Mot de passe temporaire genere cote serveur (jamais saisi en clair par l'admin) -
    // pour aider un utilisateur bloque a se reconnecter sans dependre de sa boite mail
    // (ex. au telephone). N'est JAMAIS envoye par email : affiche une seule fois a
    // l'admin via TempData, a communiquer oralement. Un email de notification neutre
    // (sans le mot de passe) est envoye a l'utilisateur pour transparence/securite.
    [HttpPost("{userId}/DefinirMotDePasseTemporaire")]
    [Authorize(Policy = "Droit:UTILISATEUR.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DefinirMotDePasseTemporaire(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            TempData["StatusMessage"] = "Utilisateur introuvable.";
            return RedirectToPage("/Admin/Utilisateurs");
        }

        var motDePasseTemporaire = GenererMotDePasseTemporaire();
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var resultat = await userManager.ResetPasswordAsync(user, token, motDePasseTemporaire);
        if (!resultat.Succeeded)
        {
            TempData["StatusMessage"] = string.Join(" ", resultat.Errors.Select(e => e.Description));
            return RedirectToPage("/Admin/Utilisateurs");
        }

        // Debloque aussi un compte verrouille suite a des tentatives de connexion
        // echouees - sinon le nouveau mot de passe resterait inutilisable.
        if (await userManager.IsLockedOutAsync(user))
        {
            await userManager.SetLockoutEndDateAsync(user, null);
        }

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            var nomUtilisateur = user.Prenom ?? user.Email;
            await emailService.EnvoyerAsync(user.Email, "Votre mot de passe a été modifié — Challenges Factory", EmailTemplates.MotDePasseModifieParAdmin(nomUtilisateur));
        }

        TempData["MotDePasseTemporaire"] = motDePasseTemporaire;
        TempData["MotDePasseTemporaireEmail"] = user.Email;
        return RedirectToPage("/Admin/Utilisateurs");
    }

    private static string GenererMotDePasseTemporaire()
    {
        // Garantit les 4 categories exigees par la politique Identity par defaut
        // (majuscule, minuscule, chiffre, caractere special), puis complete et melange -
        // RandomNumberGenerator plutot que Random : c'est un secret d'authentification.
        const string majuscules = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string minuscules = "abcdefghijkmnpqrstuvwxyz";
        const string chiffres = "23456789";
        const string speciaux = "!?#%*-_";
        const string toutes = majuscules + minuscules + chiffres + speciaux;

        var caracteres = new[]
        {
            majuscules[RandomNumberGenerator.GetInt32(majuscules.Length)],
            minuscules[RandomNumberGenerator.GetInt32(minuscules.Length)],
            chiffres[RandomNumberGenerator.GetInt32(chiffres.Length)],
            speciaux[RandomNumberGenerator.GetInt32(speciaux.Length)],
        }.ToList();

        for (var i = caracteres.Count; i < 12; i++)
        {
            caracteres.Add(toutes[RandomNumberGenerator.GetInt32(toutes.Length)]);
        }

        for (var i = caracteres.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (caracteres[i], caracteres[j]) = (caracteres[j], caracteres[i]);
        }

        return new string(caracteres.ToArray());
    }

    [HttpGet("{userId}/Cartes")]
    [Authorize(Policy = "Droit:CARTE.CONSULTER")]
    public async Task<IActionResult> Cartes(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return NotFound();
        }

        var displayName = string.Join(" ", new[] { user.Prenom, user.Nom }.Where(value => !string.IsNullOrWhiteSpace(value)));

        var toutesLesCartes = (await carteCompetenceService.RechercherAsync(new CarteCompetenceFiltre { TaillePage = int.MaxValue })).Cartes;
        var attributions = await carteCompetenceService.GetAttributionsPourUtilisateurAsync(userId);
        var cartesDejaAttribuees = attributions.Where(a => a.EstActif).Select(a => a.CarteCompetenceId).ToHashSet();

        var model = new UserCartesViewModel
        {
            UserId = user.Id,
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? (user.Email ?? user.UserName ?? "Utilisateur") : displayName,
            Cartes = toutesLesCartes.Select(c => new CarteCheckboxViewModel
            {
                CarteId = c.Id,
                Code = c.Code,
                TitreTheorie = c.TitreTheorie,
                EstCoche = cartesDejaAttribuees.Contains(c.Id),
            }).ToList(),
            Attributions = attributions.Where(a => a.EstActif).OrderByDescending(a => a.AttribueLe).ToList(),
        };

        return View(model);
    }

    [HttpPost("{userId}/Cartes/Attribuer")]
    [Authorize(Policy = "Droit:CARTE.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AttribuerCartes(string userId, [FromForm] List<int>? carteIds, string? contexte)
    {
        var attribuePar = userManager.GetUserId(User);
        if (attribuePar is null)
        {
            return Forbid();
        }

        var (success, errorMessage) = await carteCompetenceService.AttribuerAsync(
            carteIds ?? [], [userId], attribuePar, contexte);

        TempData["StatusMessage"] = success ? "Attribution enregistrée." : errorMessage;
        return RedirectToAction(nameof(Cartes), new { userId });
    }

    [HttpPost("{userId}/Cartes/Desattribuer/{attributionId:int}")]
    [Authorize(Policy = "Droit:CARTE.MODIFIER")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DesattribuerCarte(string userId, int attributionId)
    {
        var (success, errorMessage) = await carteCompetenceService.DesattribuerAsync(attributionId);
        TempData["StatusMessage"] = success ? "Attribution retirée." : errorMessage;
        return RedirectToAction(nameof(Cartes), new { userId });
    }

    // Point d'acces unique aux resultats de tous les tests psychotechniques d'un stagiaire
    // (DISC, RIASEC, Big Five, ancres de carriere Schein, Thomas-Kilmann, Drivers) - c'est
    // ici (et non via une Cohorte) qu'un Gestionnaire/Coach consulte le resultat d'un
    // utilisateur qui a passe un test hors de tout parcours (lien fixe envoye directement,
    // cf. IDiscService/IScheinService/...).
    [HttpGet("{userId}/Tests")]
    [Authorize(Policy = "Droit:TEST.CONSULTER")]
    public async Task<IActionResult> Tests(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return NotFound();
        }

        var displayName = string.Join(" ", new[] { user.Prenom, user.Nom }.Where(value => !string.IsNullOrWhiteSpace(value)));

        var model = new UserTestsViewModel
        {
            UserId = user.Id,
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? (user.Email ?? user.UserName ?? "Utilisateur") : displayName,
            ResultatDisc = await discService.GetDernierResultatAsync(userId),
            ResultatRiasec = await riasecService.GetDernierResultatAsync(userId),
            ResultatBigFive = await bigFiveService.GetDernierResultatAsync(userId),
            ResultatSchein = await scheinService.GetDernierResultatAsync(userId),
            ResultatKilmann = await kilmannService.GetDernierResultatAsync(userId),
            ResultatDrivers = await driversService.GetDernierResultatAsync(userId),
        };

        return View(model);
    }

    // Point d'acces unique a toutes les Cohortes suivies par un utilisateur (preuves
    // deposees, emargements, questionnaire mi-parcours), toutes Cohortes confondues - y
    // compris celles dont il a ete retire (historique, cf. CohorteMembreDetailInfo).
    // Complement cote administration a "Mon parcours en cours" (cote apprenant), qui ne
    // montre que la Cohorte active en cours de l'utilisateur lui-meme.
    [HttpGet("{userId}/Cohortes")]
    [Authorize(Policy = "Droit:COHORTE.CONSULTER")]
    public async Task<IActionResult> Cohortes(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return NotFound();
        }

        var displayName = string.Join(" ", new[] { user.Prenom, user.Nom }.Where(value => !string.IsNullOrWhiteSpace(value)));

        var membres = await cohorteService.GetCohortesUtilisateurAsync(userId);
        var cohortesViewModel = new List<UserCohorteItemViewModel>();
        foreach (var membre in membres)
        {
            var recap = await emargementService.GetRecapCohorteAsync(membre.Cohorte.Id);
            cohortesViewModel.Add(new UserCohorteItemViewModel
            {
                Membre = membre,
                Preuves = await preuveService.GetPreuvesUtilisateurCohorteAsync(userId, membre.Cohorte.Id),
                Emargements = recap.FirstOrDefault(r => r.UtilisateurId == userId),
                Questionnaire = await questionnaireMiParcoursService.GetReponseAsync(membre.Cohorte.Id, userId),
            });
        }

        var model = new UserCohortesViewModel
        {
            UserId = user.Id,
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? (user.Email ?? user.UserName ?? "Utilisateur") : displayName,
            Cohortes = cohortesViewModel,
        };

        return View(model);
    }

    public sealed class UserCohortesViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public List<UserCohorteItemViewModel> Cohortes { get; set; } = [];
    }

    public sealed class UserCohorteItemViewModel
    {
        public CohorteMembreDetailInfo Membre { get; set; } = null!;
        public List<PreuveResumeMembreInfo> Preuves { get; set; } = [];
        public RecapEmargementMembreInfo? Emargements { get; set; }
        public QuestionnaireMiParcoursReponseInfo? Questionnaire { get; set; }
    }

    public sealed class UserTestsViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public RiasecResultatInfo? ResultatRiasec { get; set; }
        public DiscResultatInfo? ResultatDisc { get; set; }
        public BigFiveResultatInfo? ResultatBigFive { get; set; }
        public ScheinResultatInfo? ResultatSchein { get; set; }
        public KilmannResultatInfo? ResultatKilmann { get; set; }
        public DriversResultatInfo? ResultatDrivers { get; set; }
    }

    public sealed class UserCartesViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public List<CarteCheckboxViewModel> Cartes { get; set; } = [];
        public List<CarteAttributionInfo> Attributions { get; set; } = [];
    }

    public sealed class CarteCheckboxViewModel
    {
        public int CarteId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string TitreTheorie { get; set; } = string.Empty;
        public bool EstCoche { get; set; }
    }

    public sealed class UserRolesViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<RoleCheckboxViewModel> Roles { get; set; } = [];
    }

    public sealed class RoleCheckboxViewModel
    {
        public string RoleId { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public bool EstCoche { get; set; }
    }
}
