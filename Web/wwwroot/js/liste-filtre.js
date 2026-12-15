// Filtre de recherche cote client, generalise a toute page de liste : un champ portant
// data-filtre-liste="#idDuTbody" filtre en direct les lignes [data-searchable] de ce
// conteneur ; data-filtre-vide="#idLigneVide" (optionnel) affiche/masque un message
// "aucun resultat". Plusieurs champs independants peuvent coexister sur une meme page.
// Remplace le script dedie par page (cf. ancien admin-organisations-list.js) : une seule
// implementation, reutilisee partout - sans effet si aucune page n'a l'attribut.
(function () {
    'use strict';

    document.querySelectorAll('[data-filtre-liste]').forEach(function (input) {
        var cible = document.querySelector(input.getAttribute('data-filtre-liste'));
        if (!cible) {
            return;
        }

        var videSelecteur = input.getAttribute('data-filtre-vide');
        var vide = videSelecteur ? document.querySelector(videSelecteur) : null;
        var lignes = Array.prototype.slice.call(cible.querySelectorAll('[data-searchable]'));

        input.addEventListener('input', function () {
            var terme = input.value.trim().toLocaleLowerCase('fr-FR');
            var visibles = 0;

            lignes.forEach(function (ligne) {
                var correspond = terme === '' || ligne.textContent.toLocaleLowerCase('fr-FR').indexOf(terme) !== -1;
                ligne.classList.toggle('d-none', !correspond);
                if (correspond) {
                    visibles += 1;
                }
            });

            if (vide) {
                vide.classList.toggle('d-none', visibles !== 0);
            }
        });
    });
})();
