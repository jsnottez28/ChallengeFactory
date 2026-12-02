using System.Net;
using Application.Common.Interfaces;
using Domain.Entities;

namespace Web.Services;

// Templates HTML des emails du moteur de Challenges, isoles du code metier
// (ICohorteService) pour rester facilement modifiables par l'equipe contenu/marketing
// sans toucher a la logique d'envoi.
public static class ChallengeEmailTemplates
{
    public static (string Sujet, string CorpsHtml) NouvelleEtape(
        string challengeTitre,
        string etapeTitre,
        List<string> carteTitres,
        string lienMonParcours)
    {
        var sujet = $"{challengeTitre} — Nouvelle étape disponible";

        var listeCartes = carteTitres.Count > 0
            ? "<ul>" + string.Join("", carteTitres.Select(titre => $"<li>{WebUtility.HtmlEncode(titre)}</li>")) + "</ul>"
            : "";

        var corps = $"""
            <p>Bonjour,</p>
            <p>Une nouvelle étape de votre Challenge <strong>{WebUtility.HtmlEncode(challengeTitre)}</strong> vient de s'ouvrir : <strong>{WebUtility.HtmlEncode(etapeTitre)}</strong>.</p>
            {listeCartes}
            <p><a href="{lienMonParcours}">Accéder à mon parcours en cours</a></p>
            """;

        return (sujet, corps);
    }

    // Email de lancement (etape 1), distinct de NouvelleEtape : explique le principe du
    // Challenge-Based Learning et le fonctionnement concret de la plateforme avant de
    // presenter la premiere etape - un stagiaire qui arrive n'a jamais utilise l'outil,
    // contrairement aux etapes suivantes ou il connait deja le fonctionnement.
    public static (string Sujet, string CorpsHtml) LancementParcours(
        string challengeTitre,
        string etapeTitre,
        List<string> carteTitres,
        string lienMonParcours)
    {
        var sujet = $"{challengeTitre} — Votre Challenge démarre, bienvenue !";

        var listeCartes = carteTitres.Count > 0
            ? "<ul>" + string.Join("", carteTitres.Select(titre => $"<li>{WebUtility.HtmlEncode(titre)}</li>")) + "</ul>"
            : "";

        var corps = $"""
            <p>Bonjour,</p>
            <p>Bienvenue sur <strong>{WebUtility.HtmlEncode(challengeTitre)}</strong> ! Voici comment ça va se passer.</p>

            <p><strong>Le principe :</strong> vous n'allez pas suivre une formation passive. Chaque semaine, vous
            recevez un petit nombre de <em>Cartes de Compétences</em> — des ressources courtes et concrètes — et un
            <em>défi individuel</em> à réaliser directement sur le terrain, dans votre quotidien professionnel.</p>

            <p><strong>Comment ça avance :</strong> après avoir relevé votre défi, vous déposez une <em>preuve</em>
            (photo, vidéo, texte ou capture d'écran) sur la plateforme. Cette preuve est ensuite validée par vos
            pairs de la cohorte ou par un Tuteur/Coach — jamais uniquement par une machine. Une fois l'étape
            validée pour l'ensemble de la cohorte, l'étape suivante s'ouvre avec de nouvelles cartes.</p>

            <p><strong>La cohorte :</strong> vous progressez avec un groupe, pas seul. L'entraide entre pairs
            (relire, valider, encourager) fait partie intégrante du parcours.</p>

            <p>Votre première étape est ouverte dès maintenant : <strong>{WebUtility.HtmlEncode(etapeTitre)}</strong>.</p>
            {listeCartes}
            <p><a href="{lienMonParcours}">Accéder à mon parcours</a></p>
            """;

        return (sujet, corps);
    }

    // Test de connaissances amont/aval (Methode Miroir, cf. CLAUDE.md "Mesure d'impact &
    // KPI") : auto-evaluation par etape du Challenge (son objectif pedagogique), jamais un
    // QCM note - cf. TypeTestPositionnement.
    public static (string Sujet, string CorpsHtml) DemandeTestPositionnement(
        string challengeTitre,
        Domain.Entities.TypeTestPositionnement type,
        string lien)
    {
        var estAmont = type == Domain.Entities.TypeTestPositionnement.Amont;

        var sujet = estAmont
            ? $"{challengeTitre} — Test de connaissances avant de démarrer"
            : $"{challengeTitre} — Test de connaissances de fin de parcours";

        var intro = estAmont
            ? "Avant de démarrer votre Challenge, merci de faire le point sur votre niveau actuel de connaissances."
            : "Vous arrivez au terme de votre Challenge : merci de refaire le point sur vos connaissances, pour mesurer votre progression depuis le début.";

        var corps = $"""
            <p>Bonjour,</p>
            <p>{intro}</p>
            <p>Ce test rapide (quelques minutes) évalue votre niveau sur l'objectif pédagogique de chaque étape du
            parcours <strong>{WebUtility.HtmlEncode(challengeTitre)}</strong> — il n'y a pas de bonne ou de mauvaise
            réponse, c'est un point de départ pour mesurer votre progression.</p>
            <p><a href="{lien}">Répondre au test</a></p>
            """;

        return (sujet, corps);
    }

    public static (string Sujet, string CorpsHtml) Cloture(string challengeTitre, string lienBibliotheque, string lienAttestation)
    {
        var sujet = $"{challengeTitre} — Challenge terminé, félicitations !";

        var corps = $"""
            <p>Bonjour,</p>
            <p>Félicitations, vous avez terminé le Challenge <strong>{WebUtility.HtmlEncode(challengeTitre)}</strong> !</p>
            <p>Toutes les cartes de compétences que vous avez débloquées restent accessibles dans votre bibliothèque personnelle.</p>
            <p><a href="{lienBibliotheque}">Accéder à ma bibliothèque de cartes</a></p>
            <p><a href="{lienAttestation}">Voir et imprimer mon attestation de fin de parcours</a></p>
            """;

        return (sujet, corps);
    }

    // 5e declencheur email : enquete de satisfaction a la cloture (critere 7 du
    // Referentiel National Qualite Qualiopi - recueil des appreciations des
    // beneficiaires). Envoyee une seule fois, en meme temps que l'email de cloture.
    public static (string Sujet, string CorpsHtml) DemandeSatisfaction(string challengeTitre, string lienSatisfaction)
    {
        var sujet = $"{challengeTitre} — Votre avis compte";

        var corps = $"""
            <p>Bonjour,</p>
            <p>Vous venez de terminer le Challenge <strong>{WebUtility.HtmlEncode(challengeTitre)}</strong>. Avant de continuer, une dernière chose : votre avis nous aide à améliorer le parcours pour les prochaines Cohortes.</p>
            <p><a href="{lienSatisfaction}">Répondre en 1 minute</a></p>
            """;

        return (sujet, corps);
    }

    // 3e declencheur email (cf. prompt "Depot de preuves, points et forum", section C) :
    // objectif explicite d'inciter au retour regulier sur la plateforme - appel a l'action
    // direct, pas une simple information passive.
    public static (string Sujet, string CorpsHtml) PreuveValideeParLesPairs(
        string challengeTitre,
        string etapeTitre,
        string lienSuiviPreuve)
    {
        var sujet = $"{challengeTitre} — Ta preuve a été validée par tes pairs !";

        var corps = $"""
            <p>Bonne nouvelle,</p>
            <p>Ta preuve pour l'étape <strong>{WebUtility.HtmlEncode(etapeTitre)}</strong> du Challenge <strong>{WebUtility.HtmlEncode(challengeTitre)}</strong> vient d'être validée par tes pairs !</p>
            <p>Il ne reste plus que la validation finale de ton Coach pour la rendre définitive.</p>
            <p><a href="{lienSuiviPreuve}">Voir le détail sur "Suivi de ma preuve"</a></p>
            """;

        return (sujet, corps);
    }

    // 4e declencheur email (demande d'embarquement acceptee, prompt section H) : meme
    // esprit qu'ailleurs - annonce directe et appel a l'action, pas une simple information.
    public static (string Sujet, string CorpsHtml) EmbarquementValide(
        string challengeTitre,
        string cohorteNom,
        DateTime dateLancement,
        string lienFormations)
    {
        var sujet = $"{challengeTitre} — Ta session est confirmée !";

        var corps = $"""
            <p>Bonne nouvelle,</p>
            <p>Ta demande d'embarquement pour le Challenge <strong>{WebUtility.HtmlEncode(challengeTitre)}</strong> a été validée : la session <strong>{WebUtility.HtmlEncode(cohorteNom)}</strong> est confirmée, avec un lancement prévu le <strong>{dateLancement:dd/MM/yyyy}</strong>.</p>
            <p>Tu es déjà inscrit·e : tu seras prévenu·e dès le lancement de la première étape.</p>
            <p><a href="{lienFormations}">Voir le Challenge</a></p>
            """;

        return (sujet, corps);
    }

    // 6e declencheur email : Rituel Synchrone (visio) de l'etape (cf. CLAUDE.md, "Boucle CBL
    // hebdomadaire" - Temps 3, Action). Le lien est externe (Zoom/Teams/Meet...), saisi par
    // le Gestionnaire - la plateforme n'heberge jamais elle-meme de visio.
    public static (string Sujet, string CorpsHtml) LienVisio(
        string challengeTitre,
        string etapeTitre,
        DateTime? dateVisio,
        string lienVisio)
    {
        var sujet = $"{challengeTitre} — Lien de connexion pour la visio de l'étape";

        var dateHtml = dateVisio is not null
            ? $"<p>Rendez-vous le <strong>{dateVisio.Value.ToLocalTime():dd/MM/yyyy à HH:mm}</strong>.</p>"
            : "";

        var corps = $"""
            <p>Bonjour,</p>
            <p>Une visio est proposée pour l'étape <strong>{WebUtility.HtmlEncode(etapeTitre)}</strong> du Challenge <strong>{WebUtility.HtmlEncode(challengeTitre)}</strong>.</p>
            {dateHtml}
            <p><a href="{lienVisio}">Rejoindre la visio</a></p>
            """;

        return (sujet, corps);
    }

    // 7e declencheur email : demande d'emargement numerique (suivi de l'execution, exigence
    // Qualiopi) - une carte de l'etape = une ligne a signer, cf. IEmargementService.
    public static (string Sujet, string CorpsHtml) DemandeEmargement(
        string challengeTitre,
        string etapeTitre,
        List<string> carteTitres,
        string lienEmargement)
    {
        var sujet = $"{challengeTitre} — Merci de signer votre émargement";

        var listeCartes = carteTitres.Count > 0
            ? "<ul>" + string.Join("", carteTitres.Select(titre => $"<li>{WebUtility.HtmlEncode(titre)}</li>")) + "</ul>"
            : "";

        var corps = $"""
            <p>Bonjour,</p>
            <p>Merci de confirmer votre participation à la séance <strong>{WebUtility.HtmlEncode(etapeTitre)}</strong> du Challenge <strong>{WebUtility.HtmlEncode(challengeTitre)}</strong> et l'acquisition des cartes suivantes :</p>
            {listeCartes}
            <p><a href="{lienEmargement}">Signer mon émargement</a></p>
            """;

        return (sujet, corps);
    }

    // 8e declencheur email : point d'etape a mi-parcours, envoye automatiquement des que la
    // Cohorte atteint son etape mediane (cf. CohorteService.
    // EnvoyerQuestionnaireMiParcoursSiEtapeMedianeAsync).
    public static (string Sujet, string CorpsHtml) DemandeQuestionnaireMiParcours(string challengeTitre, string lienQuestionnaire)
    {
        var sujet = $"{challengeTitre} — Petit point d'étape à mi-parcours";

        var corps = $"""
            <p>Bonjour,</p>
            <p>Vous êtes à mi-parcours du Challenge <strong>{WebUtility.HtmlEncode(challengeTitre)}</strong>. Un petit point s'impose : quelques minutes pour faire le bilan de cette première moitié et ajuster la suite si besoin.</p>
            <p><a href="{lienQuestionnaire}">Répondre en 2 minutes</a></p>
            """;

        return (sujet, corps);
    }

    // Test psychotechnique DISC : envoye automatiquement des que le stagiaire termine le
    // test (cf. DiscService.RepondreAsync) - jamais de lien de reponse ici, le test est deja
    // termine, seul le resultat est communique.
    public static (string Sujet, string CorpsHtml) ResultatDisc(Application.Common.Interfaces.DiscResultatInfo resultat)
    {
        const string sujet = "Votre profil DISC";

        var traits = string.Join(", ", resultat.ProfilDominantTraits);

        var corps = $"""
            <p>Bonjour,</p>
            <p>Merci d'avoir complété le test DISC. Voici votre résultat :</p>
            <p><strong>Profil dominant : {WebUtility.HtmlEncode(resultat.ProfilDominant)} – {WebUtility.HtmlEncode(resultat.ProfilDominantNom)}</strong></p>
            <p>{WebUtility.HtmlEncode(resultat.ProfilDominantDescription)}</p>
            <p><em>{WebUtility.HtmlEncode(traits)}</em></p>
            <p>Détail de vos scores (sur 25 points chacun) :</p>
            <ul>
                <li>D – Dominant : {resultat.ScoreD}</li>
                <li>I – Influent : {resultat.ScoreI}</li>
                <li>S – Stable : {resultat.ScoreS}</li>
                <li>C – Consciencieux : {resultat.ScoreC}</li>
            </ul>
            """;

        return (sujet, corps);
    }

    // Test psychotechnique RIASEC : envoye automatiquement des que le stagiaire termine le
    // test (cf. RiasecService.RepondreAsync).
    public static (string Sujet, string CorpsHtml) ResultatRiasec(Application.Common.Interfaces.RiasecResultatInfo resultat)
    {
        const string sujet = "Votre profil RIASEC";

        var topTrois = resultat.Dimensions
            .OrderByDescending(d => d.Score)
            .Take(3)
            .ToList();

        var listeDimensions = string.Join("", resultat.Dimensions.Select(d =>
            $"<li>{WebUtility.HtmlEncode(d.Code)} – {WebUtility.HtmlEncode(d.Nom)} : {d.Score}/10</li>"));

        var listeTopTrois = string.Join("", topTrois.Select(d =>
        {
            var metiers = d.Metiers.Count > 0
                ? $"<br><span style=\"color:#5f5e5a; font-size:13px;\">Exemples de métiers : {WebUtility.HtmlEncode(string.Join(", ", d.Metiers))}</span>"
                : "";
            return $"<p><strong>{WebUtility.HtmlEncode(d.Code)} – {WebUtility.HtmlEncode(d.Nom)}</strong><br>{WebUtility.HtmlEncode(d.Description)}{metiers}</p>";
        }));

        var listeSynergies = resultat.Synthese.Synergies.Count > 0
            ? $"<ul>{string.Join("", resultat.Synthese.Synergies.Select(s => $"<li>{WebUtility.HtmlEncode(s)}</li>"))}</ul>"
            : "";

        var corps = $"""
            <p>Bonjour,</p>
            <p>Merci d'avoir complété le test RIASEC. Voici votre résultat :</p>
            <p><strong>Code Holland : {WebUtility.HtmlEncode(resultat.CodeHolland)}</strong> (vos 3 dimensions dominantes) — <strong>Profil {WebUtility.HtmlEncode(resultat.Synthese.TypeProfil)}</strong></p>
            {listeTopTrois}
            <p>{WebUtility.HtmlEncode(resultat.Synthese.TypeProfilDescription)}</p>
            {listeSynergies}
            <p>Détail de vos scores (sur 10 points chacun) :</p>
            <ul>
                {listeDimensions}
            </ul>
            <p>{WebUtility.HtmlEncode(resultat.Synthese.Resume)}</p>
            <p style="color:#888780; font-size:12px;">Retrouvez le détail complet (motivations, tâches, environnement idéal, points de vigilance) sur votre espace.</p>
            <p style="color:#888780; font-size:12px;">Cohérence des réponses : {resultat.NombrePairesCoherentes}/{resultat.NombrePairesControle} (indicateur de fiabilité, sans incidence sur votre profil)</p>
            <p style="color:#888780; font-size:12px;">Test basé sur l'O*NET Interest Profiler Short Form, U.S. Department of Labor — National Center for O*NET Development, sous licence Creative Commons Attribution 4.0.</p>
            """;

        return (sujet, corps);
    }

    // Test psychotechnique Big Five (modele OCEAN) : envoye automatiquement des que
    // l'utilisateur termine le test (cf. BigFiveService.RepondreAsync).
    public static (string Sujet, string CorpsHtml) ResultatBigFive(Application.Common.Interfaces.BigFiveResultatInfo resultat)
    {
        const string sujet = "Votre profil de personnalité (Big Five)";

        var listeDomaines = string.Join("", resultat.Domaines.Select(d =>
            $"""
            <p><strong>{WebUtility.HtmlEncode(d.Nom)} — {WebUtility.HtmlEncode(d.Niveau)}</strong><br>
            {WebUtility.HtmlEncode(d.Description)}</p>
            """));

        var listePointsForts = resultat.Synthese.PointsForts.Count > 0
            ? $"<p><strong>Points forts</strong></p><ul>{string.Join("", resultat.Synthese.PointsForts.Select(p => $"<li>{WebUtility.HtmlEncode(p)}</li>"))}</ul>"
            : "";

        var listePointsVigilance = resultat.Synthese.PointsVigilance.Count > 0
            ? $"<p><strong>Points de vigilance</strong></p><ul>{string.Join("", resultat.Synthese.PointsVigilance.Select(p => $"<li>{WebUtility.HtmlEncode(p)}</li>"))}</ul>"
            : "";

        var corps = $"""
            <p>Bonjour,</p>
            <p>Merci d'avoir complété le test de personnalité Big Five. Voici votre résultat :</p>
            {listeDomaines}
            {listePointsForts}
            {listePointsVigilance}
            <p>{WebUtility.HtmlEncode(resultat.Synthese.Resume)}</p>
            <p style="color:#888780; font-size:12px;">Ce test mesure des traits de personnalité dans la population générale, pas une pathologie — un score élevé en Névrosisme ne signifie pas un trouble psychologique. Les scores reflètent une position sur l'échelle théorique de l'instrument, pas un percentile par rapport à un échantillon de référence.</p>
            <p style="color:#888780; font-size:12px;">{WebUtility.HtmlEncode(resultat.IndiceAcquiescementCommentaire)}</p>
            <p style="color:#888780; font-size:12px;">Cohérence des réponses : {resultat.NombrePairesCoherentes}/{resultat.NombrePairesControle} (indicateur de fiabilité, sans incidence sur votre profil)</p>
            <p style="color:#888780; font-size:12px;">Retrouvez le détail par facette sur votre espace.</p>
            <p style="color:#888780; font-size:12px;">Test basé sur l'IPIP-NEO-60 (Maples-Keller et al., 2017), issu de l'International Personality Item Pool (ipip.ori.org), domaine public.</p>
            """;

        return (sujet, corps);
    }

    // Test des ancres de carriere (Schein, 1990 / Cerdin, 2007) : envoye automatiquement des
    // que l'utilisateur termine le test (cf. ScheinService.RepondreAsync).
    public static (string Sujet, string CorpsHtml) ResultatSchein(Application.Common.Interfaces.ScheinResultatInfo resultat)
    {
        const string sujet = "Votre profil d'ancres de carrière";

        var listeAncres = string.Join("", resultat.Ancres.Select(a =>
            $"""
            <p><strong>{WebUtility.HtmlEncode(a.Nom)}{(a.EstDominante ? " ★" : "")} — {a.Score}/{a.ScoreMax}</strong><br>
            {WebUtility.HtmlEncode(a.Description)}</p>
            """));

        var corps = $"""
            <p>Bonjour,</p>
            <p>Merci d'avoir complété le test des ancres de carrière. Voici votre résultat :</p>
            <p>{WebUtility.HtmlEncode(resultat.Resume)}</p>
            {listeAncres}
            <p style="color:#888780; font-size:12px;">Une ancre de carrière évolue parfois au fil du temps : ce résultat reflète votre situation au moment où vous avez passé le test.</p>
            <p style="color:#888780; font-size:12px;">Test adapté de Schein, E. H. (1990), Career Anchors: Discovering Your Real Values, et de Cerdin, J.-L. (2007), S'expatrier en toute connaissance de cause, Eyrolles.</p>
            """;

        return (sujet, corps);
    }

    // Test des Drivers (Analyse Transactionnelle) : envoye automatiquement des que le
    // stagiaire termine le test (cf. DriversService.RepondreAsync).
    public static (string Sujet, string CorpsHtml) ResultatDrivers(Application.Common.Interfaces.DriversResultatInfo resultat)
    {
        const string sujet = "Votre profil de Drivers (Analyse Transactionnelle)";

        var listeCategories = string.Join("", resultat.Categories.Select(c =>
            $"""
            <p><strong>{WebUtility.HtmlEncode(c.Nom)}{(c.EstDominante ? " ★" : "")} — {c.Score}/{c.ScoreMax}</strong><br>
            {WebUtility.HtmlEncode(c.Description)}</p>
            """));

        var corps = $"""
            <p>Bonjour,</p>
            <p>Merci d'avoir complété le test des Drivers. Voici votre résultat :</p>
            <p>{WebUtility.HtmlEncode(resultat.Resume)}</p>
            {listeCategories}
            <p style="color:#888780; font-size:12px;">Un driver n'est pas un trait de personnalité figé : ce résultat reflète votre situation au moment où vous avez passé le test.</p>
            <p style="color:#888780; font-size:12px;">Test adapté de Kahler, T. &amp; Capers, H. (1974), "The Miniscript", Transactional Analysis Journal.</p>
            """;

        return (sujet, corps);
    }

    // Test de gestion des conflits Thomas-Kilmann (TKI) : envoye automatiquement des que le
    // stagiaire termine le test (cf. KilmannService.RepondreAsync).
    public static (string Sujet, string CorpsHtml) ResultatKilmann(Application.Common.Interfaces.KilmannResultatInfo resultat)
    {
        const string sujet = "Votre profil de gestion des conflits (Thomas-Kilmann)";

        var dominant = resultat.Modes.First(m => m.Code == resultat.ProfilDominant);

        var listeModes = string.Join("", resultat.Modes
            .OrderByDescending(m => m.Score)
            .Select(m => $"<li>{WebUtility.HtmlEncode(m.Nom)} : {m.Score}/12</li>"));

        var corps = $"""
            <p>Bonjour,</p>
            <p>Merci d'avoir complété le test de gestion des conflits Thomas-Kilmann. Voici votre résultat :</p>
            <p><strong>Mode dominant : {WebUtility.HtmlEncode(dominant.Nom)}</strong></p>
            <p>{WebUtility.HtmlEncode(dominant.Description)}</p>
            <p>Détail de vos scores (sur 12 points chacun) :</p>
            <ul>{listeModes}</ul>
            <p style="color:#888780; font-size:12px;">Le résultat de ce test peut varier d'une situation à l'autre — il reflète votre attitude face à un conflit précis, pas un trait fixe.</p>
            """;

        return (sujet, corps);
    }

    // Pre-diagnostic carbone : jamais nomme "Bilan Carbone®" (marque deposee de
    // l'Association Bilan Carbone, reservee a la methode complete realisee par un
    // praticien) - cf. IPreBilanCarboneService.
    public static (string Sujet, string CorpsHtml) ResultatPreBilanCarbone(PreBilanResultatInfo resultat)
    {
        const string sujet = "Votre pré-diagnostic carbone";

        var totalTonnes = resultat.TotalEmissionsKgCO2e / 1000m;

        var listePostes = string.Join("", resultat.ParPoste.Select(p =>
            $"<li>{WebUtility.HtmlEncode(LibellePoste(p.Poste))} : <strong>{(p.EmissionsTotalesKgCO2e / 1000m):N1} t CO2e</strong></li>"));

        var listeLignes = string.Join("", resultat.Lignes.Take(5).Select(l =>
            $"<li>{WebUtility.HtmlEncode(l.Nom)} : {(l.EmissionsKgCO2e / 1000m):N2} t CO2e</li>"));

        var corps = $"""
            <p>Bonjour,</p>
            <p>Merci d'avoir complété votre pré-diagnostic carbone. Voici votre estimation :</p>
            <p style="font-size:22px;"><strong>{totalTonnes:N1} tonnes CO2e / an</strong></p>
            <p>Répartition par poste :</p>
            <ul>
                {listePostes}
            </ul>
            <p>Principaux postes contributeurs :</p>
            <ul>
                {listeLignes}
            </ul>
            <p style="color:#888780; font-size:12px;">Cette estimation est une approche monétaire simplifiée (ratios d'émission par euro dépensé), utile pour prioriser vos actions. Elle ne remplace pas un Bilan Carbone® complet réalisé par un praticien certifié, qui reste nécessaire pour toute démarche réglementaire ou de certification.</p>
            <p style="color:#888780; font-size:12px;">Facteurs d'émission : ADEME, Base Carbone, France continentale — données publiques (licence ouverte).</p>
            <p>Notre équipe peut vous accompagner pour aller plus loin : <a href="https://calendar.google.com/calendar/u/0/appointments/schedules/AcZssZ1u9jEGikHh9zntfc83AKshY3SRBsLas_LlZm9v1x2LypnjeaP73YWl4_EDdPWFdEG2aato2wvo">réserver un échange</a>.</p>
            """;

        return (sujet, corps);
    }

    private static string LibellePoste(PosteEmission poste) => poste switch
    {
        PosteEmission.AchatsBiensEtServices => "Achats de biens et services",
        PosteEmission.Immobilisations => "Immobilisations",
        PosteEmission.Energie => "Énergie",
        PosteEmission.Deplacements => "Déplacements",
        _ => poste.ToString(),
    };

    public static (string Sujet, string CorpsHtml) InvitationDefinirMotDePasse(string lienActivation)
    {
        const string sujet = "Bienvenue sur Challenges Factory — Définissez votre mot de passe";

        var corps = $"""
            <p>Bonjour,</p>
            <p>Un accès à Challenges Factory vient de vous être créé. Pour l'activer, définissez votre mot de passe :</p>
            <p><a href="{lienActivation}">Définir mon mot de passe</a></p>
            <p>Ce lien est valable 7 jours.</p>
            """;

        return (sujet, corps);
    }

    // Ouverture d'un espace client Bilan Carbone(R) (compte ClientCarbone) depuis un
    // Pre-diagnostic - cf. ICollecteCarboneService.OuvrirCompteClientAsync.
    public static (string Sujet, string CorpsHtml) BienvenueEspaceClientCarbone(string? prenom, string identifiant, string raisonSociale, string lienActivation)
    {
        const string sujet = "Votre espace client Bilan Carbone® — Challenges Factory";

        var salutation = string.IsNullOrWhiteSpace(prenom) ? "Bonjour," : $"Bonjour {WebUtility.HtmlEncode(prenom)},";

        var corps = $"""
            <p>{salutation}</p>
            <p>Suite à votre pré-diagnostic carbone, nous avons ouvert l'espace client de <strong>{WebUtility.HtmlEncode(raisonSociale)}</strong> sur Challenges Factory. C'est depuis cet espace que nous préparerons ensemble votre Bilan Carbone®, puis votre plan d'action de décarbonation.</p>
            <p>Votre identifiant de connexion : <strong>{WebUtility.HtmlEncode(identifiant)}</strong></p>
            <p>Pour activer votre accès, définissez votre mot de passe :</p>
            <p><a href="{lienActivation}">Définir mon mot de passe</a></p>
            <p>Ce lien est valable 7 jours. Vous recevrez ensuite un second email vous invitant à compléter le questionnaire de préparation de votre Bilan Carbone®.</p>
            """;

        return (sujet, corps);
    }

    // Meme ouverture d'espace, mais le compte existait deja avec un mot de passe deja defini
    // (ex. deja Participant sur un parcours) : pas de lien d'activation a renvoyer, juste
    // prevenir le client que son espace Bilan Carbone(R) est pret et qu'il se connecte avec
    // ses identifiants existants - cf. CollecteCarboneService.OuvrirCompteClientInterneAsync.
    public static (string Sujet, string CorpsHtml) EspaceClientCarboneOuvertCompteExistant(string? prenom, string raisonSociale, string lienConnexion)
    {
        const string sujet = "Votre espace client Bilan Carbone® — Challenges Factory";

        var salutation = string.IsNullOrWhiteSpace(prenom) ? "Bonjour," : $"Bonjour {WebUtility.HtmlEncode(prenom)},";

        var corps = $"""
            <p>{salutation}</p>
            <p>Suite à votre pré-diagnostic carbone, nous avons ouvert l'espace client de <strong>{WebUtility.HtmlEncode(raisonSociale)}</strong> sur Challenges Factory. C'est depuis cet espace que nous préparerons ensemble votre Bilan Carbone®, puis votre plan d'action de décarbonation.</p>
            <p>Vous avez déjà un compte Challenges Factory avec cette adresse email : connectez-vous avec votre identifiant et votre mot de passe habituels, votre nouvel espace y est maintenant accessible.</p>
            <p><a href="{lienConnexion}">Me connecter</a></p>
            <p>Vous recevrez ensuite un second email vous invitant à compléter le questionnaire de préparation de votre Bilan Carbone®.</p>
            """;

        return (sujet, corps);
    }

    // Invitation d'un collaborateur sur un dossier Bilan Carbone(R) deja ouvert - par le
    // contact principal lui-meme ou par un Gestionnaire, cf.
    // ICollecteCarboneService.InviterCollaborateurAsync. Compte sans mot de passe (nouveau ou
    // existant) : lien d'activation a definir.
    public static (string Sujet, string CorpsHtml) InvitationCollaborateurCarbone(string? prenom, string raisonSociale, string? inviteParNom, string lienActivation)
    {
        const string sujet = "Vous avez été invité(e) sur l'espace Bilan Carbone® — Challenges Factory";

        var salutation = string.IsNullOrWhiteSpace(prenom) ? "Bonjour," : $"Bonjour {WebUtility.HtmlEncode(prenom)},";
        var parQui = string.IsNullOrWhiteSpace(inviteParNom) ? string.Empty : $" par {WebUtility.HtmlEncode(inviteParNom)}";

        var corps = $"""
            <p>{salutation}</p>
            <p>Vous avez été invité(e){parQui} à contribuer au dossier Bilan Carbone® de <strong>{WebUtility.HtmlEncode(raisonSociale)}</strong> sur Challenges Factory. Vous pourrez y compléter les données qui vous concernent, au même titre que les autres personnes déjà invitées.</p>
            <p>Pour activer votre accès, définissez votre mot de passe :</p>
            <p><a href="{lienActivation}">Définir mon mot de passe</a></p>
            <p>Ce lien est valable 7 jours.</p>
            """;

        return (sujet, corps);
    }

    // Meme invitation, mais le compte existait deja avec un mot de passe deja defini.
    public static (string Sujet, string CorpsHtml) InvitationCollaborateurCarboneCompteExistant(string? prenom, string raisonSociale, string? inviteParNom, string lienConnexion)
    {
        const string sujet = "Vous avez été invité(e) sur l'espace Bilan Carbone® — Challenges Factory";

        var salutation = string.IsNullOrWhiteSpace(prenom) ? "Bonjour," : $"Bonjour {WebUtility.HtmlEncode(prenom)},";
        var parQui = string.IsNullOrWhiteSpace(inviteParNom) ? string.Empty : $" par {WebUtility.HtmlEncode(inviteParNom)}";

        var corps = $"""
            <p>{salutation}</p>
            <p>Vous avez été invité(e){parQui} à contribuer au dossier Bilan Carbone® de <strong>{WebUtility.HtmlEncode(raisonSociale)}</strong> sur Challenges Factory.</p>
            <p>Vous avez déjà un compte Challenges Factory avec cette adresse email : connectez-vous avec votre identifiant et votre mot de passe habituels, ce dossier y est maintenant accessible.</p>
            <p><a href="{lienConnexion}">Me connecter</a></p>
            """;

        return (sujet, corps);
    }

    public static (string Sujet, string CorpsHtml) QuestionnaireCollecteCarbone(string? prenom, string raisonSociale, string lienQuestionnaire)
    {
        const string sujet = "Préparez votre Bilan Carbone® : votre questionnaire est disponible";

        var salutation = string.IsNullOrWhiteSpace(prenom) ? "Bonjour," : $"Bonjour {WebUtility.HtmlEncode(prenom)},";

        var corps = $"""
            <p>{salutation}</p>
            <p>Le questionnaire de préparation du Bilan Carbone® de <strong>{WebUtility.HtmlEncode(raisonSociale)}</strong> est disponible dans votre espace client.</p>
            <p>Une vingtaine de questions simples (oui / non, quelques chiffres) nous permettent d'identifier les postes d'émissions qui vous concernent et de vous remettre la liste précise des documents à rassembler. Comptez 5 à 10 minutes ; vous pouvez enregistrer et reprendre plus tard.</p>
            <p><a href="{lienQuestionnaire}">Remplir mon questionnaire</a></p>
            <p>Vous devrez vous connecter avec l'identifiant et le mot de passe de votre espace client.</p>
            """;

        return (sujet, corps);
    }
}
