using Application.Common.Interfaces;
using Domain.Entities;
using Infrastructure.ExternalServices.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Web.Data;

namespace Web.Pages.Admin;

[Authorize]
public class UtilisateursModel(
    UserManager<ApplicationUser> userManager,
    IAuthorizationService authorizationService,
    IEmailService emailService) : PageModel
{
    public List<UserRow> Users { get; private set; } = [];

    [TempData]
    public string? StatusMessage { get; set; }

    // Affiche par Web/Controllers/UtilisateursController.cs (DefinirMotDePasseTemporaire)
    // - une seule fois (TempData), jamais persiste ni renvoye par email.
    [TempData]
    public string? MotDePasseTemporaire { get; set; }

    [TempData]
    public string? MotDePasseTemporaireEmail { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var authResult = await authorizationService.AuthorizeAsync(User, "Droit:UTILISATEUR.CONSULTER");
        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateStatutAsync(string userId, StatutUtilisateur statut)
    {
        var authResult = await authorizationService.AuthorizeAsync(User, "Droit:UTILISATEUR.MODIFIER");
        if (!authResult.Succeeded)
        {
            return Forbid();
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            StatusMessage = "Utilisateur introuvable.";
            return RedirectToPage();
        }

        var statutPrecedent = user.Statut;
        user.Statut = statut;
        await userManager.UpdateAsync(user);

        // Un seul email par vrai changement d'etat, pas a chaque clic (evite de spammer
        // si l'admin re-clique sur un statut deja applique).
        if (statutPrecedent != statut && !string.IsNullOrWhiteSpace(user.Email))
        {
            if (statut == StatutUtilisateur.Actif)
            {
                var lienConnexion = Url.Page("/Account/Login", pageHandler: null, values: new { area = "Identity" }, protocol: Request.Scheme)
                    ?? "/Identity/Account/Login";
                var nomUtilisateur = user.Prenom ?? user.Email;
                var corpsEmail = EmailTemplates.AccesValide(nomUtilisateur, lienConnexion);
                await emailService.EnvoyerAsync(user.Email, "Votre accès Challenges Factory est activé", corpsEmail);
            }
            else if (statut == StatutUtilisateur.Inactif)
            {
                var nomUtilisateur = user.Prenom ?? user.Email;
                var corpsEmail = EmailTemplates.AccesSuspendu(nomUtilisateur);
                await emailService.EnvoyerAsync(user.Email, "Votre accès Challenges Factory a été suspendu", corpsEmail);
            }
        }

        StatusMessage = statut == StatutUtilisateur.Actif
            ? "Compte validé : l'utilisateur peut désormais se connecter."
            : "Statut du compte mis à jour.";
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        var users = await userManager.Users
            .OrderBy(user => user.Statut == StatutUtilisateur.Modere ? 0 : 1)
            .ThenBy(user => user.Nom)
            .ThenBy(user => user.Prenom)
            .ThenBy(user => user.Email)
            .ToListAsync();

        Users = [];
        foreach (var user in users)
        {
            var fullName = string.Join(" ", new[] { user.Prenom, user.Nom }.Where(value => !string.IsNullOrWhiteSpace(value)));
            var displayName = !string.IsNullOrWhiteSpace(fullName) ? fullName : user.Email ?? user.UserName ?? "Utilisateur";

            Users.Add(new UserRow(
                user.Id,
                displayName,
                user.Email ?? "-",
                user.Statut,
                user.EmailConfirmed));
        }
    }

    public sealed record UserRow(string Id, string DisplayName, string Email, StatutUtilisateur Statut, bool EmailConfirmed);
}
